using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Api.Servicios;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CruzRojaSyE.Api.Endpoints;

public static class PanelEndpoints
{
    public static void MapPanel(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/panel/resumen", async (AppDbContext db, IOptions<InventarioOptions> opt, TimeProvider reloj) =>
        {
            var ahora = reloj.GetUtcNow();
            var hoy = DateOnly.FromDateTime(ahora.UtcDateTime);
            var dias = opt.Value.DiasAvisoCaducidad;

            var stock = await db.Stock.Include(s => s.Producto).Include(s => s.Ubicacion)
                .Where(s => s.Cantidad > 0).ToListAsync();

            var alertas = stock
                .Select(s => (Item: s, Estado: s.EstadoEn(hoy, dias)))
                .Where(x => x.Estado is EstadoStock.Caducado or EstadoStock.ProximoCaducar)
                .OrderBy(x => x.Item.FechaCaducidad)
                .Select(x => new AlertaStockDto(x.Item.ProductoId, x.Item.Producto!.Nombre, x.Item.Ubicacion!.Nombre,
                    x.Item.NumeroLote, x.Item.FechaCaducidad, x.Item.Cantidad, x.Estado))
                .ToList();

            // Stock bajo: total disponible (no caducado) por producto frente a su mínimo general.
            var productosConMinimo = await db.Productos.Where(p => p.StockMinimoGeneral != null).ToListAsync();
            var stockBajo = productosConMinimo
                .Select(p => new StockBajoDto(p.Id, p.Nombre,
                    stock.Where(s => s.ProductoId == p.Id && s.EstadoEn(hoy, dias) != EstadoStock.Caducado).Sum(s => s.Cantidad),
                    p.StockMinimoGeneral!.Value))
                .Where(x => x.Total < x.Minimo)
                .OrderBy(x => x.Total / (x.Minimo == 0 ? 1 : x.Minimo))
                .ToList();

            var vehiculos = await db.Vehiculos.Select(v => v.Estado).ToListAsync();
            var limite = ahora.AddDays(7);
            var serviciosProximos = await db.Servicios.CountAsync(s =>
                s.Estado != EstadoPlanificacion.Cancelado && s.Estado != EstadoPlanificacion.Completado
                && s.FechaInicio <= limite && (s.FechaFin == null || s.FechaFin >= ahora));

            return new ResumenPanelDto(
                TotalProductos: stock.Select(s => s.ProductoId).Distinct().Count(),
                ProximosACaducar: alertas.Count(a => a.Estado == EstadoStock.ProximoCaducar),
                Caducados: alertas.Count(a => a.Estado == EstadoStock.Caducado),
                ProductosStockBajo: stockBajo.Count,
                VehiculosOperativos: vehiculos.Count(e => e == EstadoVehiculo.Operativo),
                VehiculosTotales: vehiculos.Count,
                ServiciosProximos: serviciosProximos,
                AlertasCaducidad: alertas.Take(20).ToList(),
                StockBajo: stockBajo.Take(20).ToList());
        }).WithTags("Panel");
    }
}
