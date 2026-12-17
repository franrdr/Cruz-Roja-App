using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Api.Seguridad;
using CruzRojaSyE.Api.Servicios;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CruzRojaSyE.Api.Endpoints;

public static class InventarioEndpoints
{
    public static void MapInventario(this IEndpointRouteBuilder app)
    {
        MapProductos(app.MapGroup("/api/productos").WithTags("Productos"));

        app.MapGet("/api/categorias", (AppDbContext db) =>
            db.CategoriasProducto.OrderBy(c => c.Nombre).Select(c => new CategoriaDto(c.Id, c.Nombre)).ToListAsync())
            .WithTags("Productos");

        app.MapGet("/api/ubicaciones", async (AppDbContext db) =>
        {
            var lista = await db.Ubicaciones.Include(u => u.Base).OrderBy(u => u.Nombre).ToListAsync();
            return lista.Select(u => new UbicacionDto(u.Id, u.Nombre, u.TipoUbicacion, u.Base?.Nombre));
        }).WithTags("Stock");

        app.MapGet("/api/stock", async (Guid? ubicacionId, Guid? productoId, EstadoStock? estado,
            AppDbContext db, IOptions<InventarioOptions> opt, TimeProvider reloj) =>
        {
            var q = db.Stock.Include(s => s.Producto).Include(s => s.Ubicacion).Where(s => s.Cantidad > 0);
            if (ubicacionId is not null) q = q.Where(s => s.UbicacionId == ubicacionId);
            if (productoId is not null) q = q.Where(s => s.ProductoId == productoId);
            var hoy = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime);
            var items = (await q.ToListAsync())
                .Select(s => ADto(s, s.EstadoEn(hoy, opt.Value.DiasAvisoCaducidad)))
                .Where(s => estado is null || s.Estado == estado)
                .OrderBy(s => s.ProductoNombre).ThenBy(s => s.FechaCaducidad ?? DateOnly.MaxValue);
            return items.ToList();
        }).WithTags("Stock");

        var mov = app.MapGroup("/api/movimientos").WithTags("Stock");

        mov.MapGet("/", async (Guid? productoId, Guid? ubicacionId, int? take, AppDbContext db) =>
        {
            var q = db.Movimientos.Include(m => m.Producto).Include(m => m.OrigenUbicacion).Include(m => m.DestinoUbicacion).AsQueryable();
            if (productoId is not null) q = q.Where(m => m.ProductoId == productoId);
            if (ubicacionId is not null) q = q.Where(m => m.OrigenUbicacionId == ubicacionId || m.DestinoUbicacionId == ubicacionId);
            var lista = await q.OrderByDescending(m => m.Fecha).Take(Math.Clamp(take ?? 50, 1, 500)).ToListAsync();
            return lista.Select(ADto);
        });

        mov.MapPost("/", async Task<Results<Ok<List<MovimientoDto>>, ValidationProblem>> (
            CrearMovimientoRequest req, InventarioService inventario, AppDbContext db) =>
        {
            var r = await inventario.RegistrarMovimientoAsync(req);
            if (!r.Ok)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Movimiento"] = [.. r.Errores] });

            var ids = r.Valor!.Select(m => m.Id).ToList();
            var guardados = await db.Movimientos.Include(m => m.Producto).Include(m => m.OrigenUbicacion)
                .Include(m => m.DestinoUbicacion).Where(m => ids.Contains(m.Id)).ToListAsync();
            // Mismo orden en que se registraron (FEFO: primero el lote que caduca antes).
            return TypedResults.Ok(guardados.OrderBy(m => ids.IndexOf(m.Id)).Select(ADto).ToList());
        }).RequireAuthorization(Politicas.Operacion);
    }

    private static void MapProductos(RouteGroupBuilder g)
    {
        g.MapGet("/", async (string? q, TipoProducto? tipo, AppDbContext db) =>
        {
            var consulta = db.Productos.Include(p => p.Categoria).Include(p => p.CodigosAlternativos).AsQueryable();
            if (tipo is not null) consulta = consulta.Where(p => p.Tipo == tipo);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var texto = q.Trim().ToLower();
                consulta = consulta.Where(p => p.Nombre.ToLower().Contains(texto)
                    || (p.PrincipioActivo != null && p.PrincipioActivo.ToLower().Contains(texto))
                    || p.CodigoNacional == q.Trim() || p.CodigoBarras == q.Trim()
                    || p.CodigosAlternativos.Any(c => c.Codigo == q.Trim()));
            }
            var lista = await consulta.OrderBy(p => p.Nombre).Take(500).ToListAsync();
            return lista.Select(ADto);
        });

        g.MapGet("/{id:guid}", async Task<Results<Ok<ProductoDto>, NotFound>> (Guid id, AppDbContext db) =>
            await db.Productos.Include(p => p.Categoria).Include(p => p.CodigosAlternativos).FirstOrDefaultAsync(p => p.Id == id)
                is { } p ? TypedResults.Ok(ADto(p)) : TypedResults.NotFound());

        // Para el escáner: busca por código de barras principal, alternativos o código nacional.
        g.MapGet("/codigo/{codigo}", async Task<Results<Ok<ProductoDto>, NotFound>> (string codigo, AppDbContext db) =>
        {
            var p = await db.Productos.Include(x => x.Categoria).Include(x => x.CodigosAlternativos)
                .FirstOrDefaultAsync(x => x.CodigoBarras == codigo || x.CodigoNacional == codigo
                                          || x.CodigosAlternativos.Any(c => c.Codigo == codigo));
            return p is null ? TypedResults.NotFound() : TypedResults.Ok(ADto(p));
        });

        g.MapPost("/", async Task<Created<ProductoDto>> (GuardarProductoRequest req, AppDbContext db, IUsuarioActual actual) =>
        {
            var p = new Producto { Nombre = req.Nombre, AsambleaId = actual.AsambleaId };
            Aplicar(p, req);
            db.Productos.Add(p);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/productos/{p.Id}", ADto(p));
        }).RequireAuthorization(Politicas.Operacion);

        g.MapPut("/{id:guid}", async Task<Results<Ok<ProductoDto>, NotFound, ForbidHttpResult>> (
            Guid id, GuardarProductoRequest req, AppDbContext db, IUsuarioActual actual) =>
        {
            var p = await db.Productos.Include(x => x.CodigosAlternativos).Include(x => x.Categoria).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return TypedResults.NotFound();
            // El catálogo común solo lo edita un administrador global.
            if (p.AsambleaId is null && !actual.EnRol(Roles.AdministradorGlobal)) return TypedResults.Forbid();
            Aplicar(p, req);
            await db.SaveChangesAsync();
            return TypedResults.Ok(ADto(p));
        }).RequireAuthorization(Politicas.Operacion);
    }

    private static void Aplicar(Producto p, GuardarProductoRequest req)
    {
        p.Nombre = req.Nombre.Trim();
        p.Tipo = req.Tipo;
        p.Descripcion = req.Descripcion;
        p.CodigoNacional = Vacio(req.CodigoNacional);
        p.CodigoBarras = Vacio(req.CodigoBarras);
        p.PrincipioActivo = req.PrincipioActivo;
        p.Presentacion = req.Presentacion;
        p.Fabricante = req.Fabricante;
        p.UnidadMedida = req.UnidadMedida;
        p.CategoriaId = req.CategoriaId;
        p.StockMinimoGeneral = req.StockMinimoGeneral;
        p.RequiereFrio = req.RequiereFrio;

        var nuevos = (req.CodigosAlternativos ?? []).Select(c => c.Trim()).Where(c => c.Length > 0).Distinct().ToList();
        p.CodigosAlternativos.RemoveAll(c => !nuevos.Contains(c.Codigo));
        foreach (var c in nuevos.Where(c => p.CodigosAlternativos.All(x => x.Codigo != c)))
            p.CodigosAlternativos.Add(new CodigoBarras { Codigo = c });
    }

    private static string? Vacio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    internal static ProductoDto ADto(Producto p) => new(p.Id, p.Nombre, p.Tipo, p.Descripcion, p.CodigoNacional,
        p.CodigoBarras, p.PrincipioActivo, p.Presentacion, p.Fabricante, p.UnidadMedida, p.CategoriaId,
        p.Categoria?.Nombre, p.StockMinimoGeneral, p.RequiereFrio, p.AsambleaId is null,
        p.CodigosAlternativos.Select(c => c.Codigo).ToList());

    internal static ItemStockDto ADto(ItemStock s, EstadoStock estado) => new(s.Id, s.ProductoId, s.Producto!.Nombre,
        s.Producto.UnidadMedida, s.UbicacionId, s.Ubicacion!.Nombre, s.Ubicacion.TipoUbicacion, s.NumeroLote,
        s.NumeroSerie, s.FechaCaducidad, s.Cantidad, estado);

    private static MovimientoDto ADto(Movimiento m) => new(m.Id, m.Tipo, m.ProductoId, m.Producto?.Nombre ?? "",
        m.Cantidad, m.OrigenUbicacion?.Nombre ?? m.Procedencia, m.DestinoUbicacion?.Nombre, m.NumeroLote,
        m.FechaCaducidad, m.Motivo, m.Fecha);
}
