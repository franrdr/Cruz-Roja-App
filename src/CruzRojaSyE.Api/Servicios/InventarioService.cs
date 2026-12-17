using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Api.Seguridad;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.EntityFrameworkCore;

namespace CruzRojaSyE.Api.Servicios;

public class InventarioOptions
{
    public int DiasAvisoCaducidad { get; set; } = 30;
}

/// <summary>Resultado de una operación: éxito con valor, o lista de errores para el usuario.</summary>
public record Resultado<T>(T? Valor, IReadOnlyList<string> Errores)
{
    public bool Ok => Errores.Count == 0;
    public static Resultado<T> Exito(T valor) => new(valor, []);
    public static Resultado<T> Error(params string[] errores) => new(default, errores);
}

/// <summary>
/// Reglas del inventario. El stock (<see cref="ItemStock.Cantidad"/>) solo cambia aquí,
/// a través de movimientos, y cada operación se guarda en una única transacción.
/// </summary>
public class InventarioService(AppDbContext db, IUsuarioActual usuario, TimeProvider reloj)
{
    /// <summary>
    /// Registra un movimiento. Si es una salida, baja o transferencia sin lote indicado,
    /// consume primero el lote que caduca antes (FEFO), y puede generar varios movimientos.
    /// </summary>
    public async Task<Resultado<IReadOnlyList<Movimiento>>> RegistrarMovimientoAsync(
        CrearMovimientoRequest req, CancellationToken ct = default)
    {
        var errores = Validar(req);
        if (errores.Count > 0) return Resultado<IReadOnlyList<Movimiento>>.Error([.. errores]);

        var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == req.ProductoId, ct);
        if (producto is null) return Resultado<IReadOnlyList<Movimiento>>.Error("El producto no existe.");

        foreach (var idUbicacion in new[] { req.OrigenUbicacionId, req.DestinoUbicacionId }.OfType<Guid>())
            if (!await db.Ubicaciones.AnyAsync(u => u.Id == idUbicacion, ct))
                return Resultado<IReadOnlyList<Movimiento>>.Error("La ubicación indicada no existe.");

        var ahora = reloj.GetUtcNow();
        var movimientos = new List<Movimiento>();

        switch (req.Tipo)
        {
            case TipoMovimiento.Entrada:
                await SumarAsync(req.DestinoUbicacionId!.Value, req, req.Cantidad, req.NumeroLote, req.FechaCaducidad, ct);
                movimientos.Add(Crear(req, req.Cantidad, req.NumeroLote, req.FechaCaducidad, ahora));
                break;

            case TipoMovimiento.Ajuste when req.AjustePositivo:
                await SumarAsync(UbicacionAjuste(req), req, req.Cantidad, req.NumeroLote, req.FechaCaducidad, ct);
                movimientos.Add(Crear(req, req.Cantidad, req.NumeroLote, req.FechaCaducidad, ahora));
                break;

            default: // Salida, Baja, Transferencia, Ajuste negativo: hay que restar de un origen
                var origen = req.Tipo == TipoMovimiento.Ajuste ? UbicacionAjuste(req) : req.OrigenUbicacionId!.Value;
                var lotes = await LotesOrdenadosFefoAsync(origen, req, ct);
                var disponible = lotes.Sum(l => l.Cantidad);
                if (disponible < req.Cantidad)
                    return Resultado<IReadOnlyList<Movimiento>>.Error(
                        $"Stock insuficiente: hay {disponible:0.##} y se piden {req.Cantidad:0.##}.");

                var pendiente = req.Cantidad;
                foreach (var lote in lotes)
                {
                    if (pendiente <= 0) break;
                    var tomar = Math.Min(pendiente, lote.Cantidad);
                    lote.Cantidad -= tomar;
                    pendiente -= tomar;

                    if (req.Tipo == TipoMovimiento.Transferencia)
                        await SumarAsync(req.DestinoUbicacionId!.Value, req, tomar, lote.NumeroLote, lote.FechaCaducidad, ct, lote.NumeroSerie);

                    movimientos.Add(Crear(req, tomar, lote.NumeroLote, lote.FechaCaducidad, ahora, lote.NumeroSerie));
                }
                break;
        }

        db.Movimientos.AddRange(movimientos);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Resultado<IReadOnlyList<Movimiento>>.Error(
                "Otra persona ha modificado este stock a la vez. Vuelve a intentarlo.");
        }

        return Resultado<IReadOnlyList<Movimiento>>.Exito(movimientos);
    }

    private static List<string> Validar(CrearMovimientoRequest req)
    {
        var errores = new List<string>();
        if (req.Cantidad <= 0) errores.Add("La cantidad debe ser mayor que cero.");

        switch (req.Tipo)
        {
            case TipoMovimiento.Entrada:
                if (req.DestinoUbicacionId is null) errores.Add("Una entrada necesita una ubicación de destino.");
                if (req.OrigenUbicacionId is not null) errores.Add("Una entrada no tiene ubicación de origen (usa la procedencia).");
                break;
            case TipoMovimiento.Salida or TipoMovimiento.Baja:
                if (req.OrigenUbicacionId is null) errores.Add("Hay que indicar de qué ubicación sale el material.");
                if (req.DestinoUbicacionId is not null) errores.Add("Una salida o baja no tiene destino (usa una transferencia).");
                if (req.Tipo == TipoMovimiento.Baja && string.IsNullOrWhiteSpace(req.Motivo))
                    errores.Add("Indica el motivo de la baja (caducado, roto…).");
                break;
            case TipoMovimiento.Transferencia:
                if (req.OrigenUbicacionId is null || req.DestinoUbicacionId is null)
                    errores.Add("Una transferencia necesita origen y destino.");
                else if (req.OrigenUbicacionId == req.DestinoUbicacionId)
                    errores.Add("El origen y el destino no pueden ser el mismo.");
                break;
            case TipoMovimiento.Ajuste:
                if ((req.OrigenUbicacionId ?? req.DestinoUbicacionId) is null)
                    errores.Add("Un ajuste necesita la ubicación que se corrige.");
                if (string.IsNullOrWhiteSpace(req.Motivo))
                    errores.Add("Indica el motivo del ajuste.");
                break;
        }
        return errores;
    }

    private static Guid UbicacionAjuste(CrearMovimientoRequest req) =>
        (req.OrigenUbicacionId ?? req.DestinoUbicacionId)!.Value;

    /// <summary>Lotes con stock de un producto en una ubicación, el que caduca antes primero.</summary>
    private async Task<List<ItemStock>> LotesOrdenadosFefoAsync(Guid ubicacionId, CrearMovimientoRequest req, CancellationToken ct)
    {
        var q = db.Stock.Where(s => s.UbicacionId == ubicacionId && s.ProductoId == req.ProductoId
                                    && s.Cantidad > 0 && !s.Retirado);
        if (!string.IsNullOrWhiteSpace(req.NumeroLote)) q = q.Where(s => s.NumeroLote == req.NumeroLote);
        if (!string.IsNullOrWhiteSpace(req.NumeroSerie)) q = q.Where(s => s.NumeroSerie == req.NumeroSerie);

        var lotes = await q.ToListAsync(ct);
        // Sin caducidad, al final.
        return [.. lotes.OrderBy(l => l.FechaCaducidad ?? DateOnly.MaxValue).ThenBy(l => l.FechaEntrada)];
    }

    private async Task SumarAsync(Guid ubicacionId, CrearMovimientoRequest req, decimal cantidad,
        string? lote, DateOnly? caducidad, CancellationToken ct, string? serie = null)
    {
        serie ??= req.NumeroSerie;
        var item = db.Stock.Local.FirstOrDefault(s => Coincide(s, ubicacionId, req.ProductoId, lote, serie, caducidad))
                   ?? await db.Stock.FirstOrDefaultAsync(s =>
                       s.UbicacionId == ubicacionId && s.ProductoId == req.ProductoId &&
                       s.NumeroLote == lote && s.NumeroSerie == serie && s.FechaCaducidad == caducidad && !s.Retirado, ct);

        if (item is null)
        {
            item = new ItemStock
            {
                ProductoId = req.ProductoId,
                UbicacionId = ubicacionId,
                NumeroLote = lote,
                NumeroSerie = serie,
                FechaCaducidad = caducidad,
                FechaEntrada = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime),
            };
            db.Stock.Add(item);
        }
        item.Cantidad += cantidad;
    }

    private static bool Coincide(ItemStock s, Guid ubicacionId, Guid productoId, string? lote, string? serie, DateOnly? caducidad) =>
        s.UbicacionId == ubicacionId && s.ProductoId == productoId && s.NumeroLote == lote &&
        s.NumeroSerie == serie && s.FechaCaducidad == caducidad && !s.Retirado;

    private Movimiento Crear(CrearMovimientoRequest req, decimal cantidad, string? lote, DateOnly? caducidad,
        DateTimeOffset fecha, string? serie = null) => new()
    {
        Tipo = req.Tipo,
        ProductoId = req.ProductoId,
        Cantidad = cantidad,
        AjustePositivo = req.AjustePositivo,
        OrigenUbicacionId = req.Tipo == TipoMovimiento.Ajuste
            ? (req.AjustePositivo ? null : UbicacionAjuste(req))
            : req.OrigenUbicacionId,
        DestinoUbicacionId = req.Tipo == TipoMovimiento.Ajuste
            ? (req.AjustePositivo ? UbicacionAjuste(req) : null)
            : req.DestinoUbicacionId,
        Procedencia = req.Procedencia,
        NumeroLote = lote,
        NumeroSerie = serie ?? req.NumeroSerie,
        FechaCaducidad = caducidad,
        Motivo = req.Motivo,
        Observaciones = req.Observaciones,
        AtencionId = req.AtencionId,
        AutorizadoPorId = usuario.UsuarioId,
        Fecha = fecha,
    };
}
