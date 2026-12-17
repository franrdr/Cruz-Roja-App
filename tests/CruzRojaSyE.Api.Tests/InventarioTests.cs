using System.Net;
using System.Net.Http.Json;
using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CruzRojaSyE.Api.Tests;

public class InventarioTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _api;
    public InventarioTests(ApiFactory api) => _api = api;

    private async Task<(HttpClient Http, Guid Almacen, Guid Botiquin, Guid Svb)> PrepararAsync()
    {
        var http = await _api.ClienteAsync();
        var ubicaciones = await (await http.GetAsync("/api/ubicaciones")).LeerAsync<List<UbicacionDto>>();
        return (http,
            ubicaciones.Single(u => u.Nombre == "Almacén general").Id,
            ubicaciones.Single(u => u.Tipo == TipoUbicacion.Botiquin).Id,
            ubicaciones.Single(u => u.Nombre == "SVB-1").Id);
    }

    private static async Task<Guid> CrearProductoAsync(HttpClient http, string nombre)
    {
        var p = await (await http.PostAsJsonAsync("/api/productos", new GuardarProductoRequest(nombre, TipoProducto.MaterialSanitario,
            null, null, $"84{Random.Shared.NextInt64(10_000_000_000, 99_999_999_999)}", null, null, null, UnidadMedida.Unidades,
            null, 10, false, null), ApiFactory.Json)).LeerAsync<ProductoDto>();
        return p.Id;
    }

    private static CrearMovimientoRequest Mov(TipoMovimiento tipo, Guid producto, decimal cantidad, Guid? origen = null,
        Guid? destino = null, string? lote = null, DateOnly? caducidad = null, string? motivo = null, bool positivo = false) =>
        new(tipo, producto, cantidad, origen, destino, lote, null, caducidad, null, motivo, null, positivo);

    private static async Task<List<ItemStockDto>> StockAsync(HttpClient http, Guid producto) =>
        await (await http.GetAsync($"/api/stock?productoId={producto}")).LeerAsync<List<ItemStockDto>>();

    [Fact]
    public async Task Entrada_crea_stock_y_otra_entrada_del_mismo_lote_lo_suma()
    {
        var (http, almacen, _, _) = await PrepararAsync();
        var p = await CrearProductoAsync(http, "Vendas de prueba");
        var cad = new DateOnly(2028, 5, 1);

        (await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 10, destino: almacen, lote: "A1", caducidad: cad), ApiFactory.Json)).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 5, destino: almacen, lote: "A1", caducidad: cad), ApiFactory.Json)).EnsureSuccessStatusCode();

        var stock = await StockAsync(http, p);
        var item = Assert.Single(stock);
        Assert.Equal(15, item.Cantidad);
        Assert.Equal("A1", item.NumeroLote);
    }

    [Fact]
    public async Task Transferencia_sin_lote_saca_primero_el_que_caduca_antes()
    {
        var (http, almacen, botiquin, _) = await PrepararAsync();
        var p = await CrearProductoAsync(http, "Suero de prueba");
        await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 10, destino: almacen, lote: "TARDE", caducidad: new(2029, 1, 1)), ApiFactory.Json);
        await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 4, destino: almacen, lote: "PRONTO", caducidad: new(2027, 6, 1)), ApiFactory.Json);

        var movs = await (await http.PostAsJsonAsync("/api/movimientos",
            Mov(TipoMovimiento.Transferencia, p, 6, origen: almacen, destino: botiquin), ApiFactory.Json)).LeerAsync<List<MovimientoDto>>();

        Assert.Collection(movs,
            m => { Assert.Equal("PRONTO", m.NumeroLote); Assert.Equal(4, m.Cantidad); },
            m => { Assert.Equal("TARDE", m.NumeroLote); Assert.Equal(2, m.Cantidad); });

        var stock = await StockAsync(http, p);
        Assert.Equal(8, stock.Single(s => s.UbicacionId == almacen).Cantidad);
        Assert.Equal(6, stock.Where(s => s.UbicacionId == botiquin).Sum(s => s.Cantidad));
        // En el botiquín se conservan lote y caducidad
        Assert.Equal(new DateOnly(2027, 6, 1), stock.Single(s => s.UbicacionId == botiquin && s.NumeroLote == "PRONTO").FechaCaducidad);
    }

    [Fact]
    public async Task No_se_puede_sacar_mas_de_lo_que_hay_y_no_cambia_nada()
    {
        var (http, almacen, _, _) = await PrepararAsync();
        var p = await CrearProductoAsync(http, "Guantes de prueba");
        await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 3, destino: almacen), ApiFactory.Json);

        var resp = await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Salida, p, 5, origen: almacen), ApiFactory.Json);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("Stock insuficiente", await resp.Content.ReadAsStringAsync());
        Assert.Equal(3, (await StockAsync(http, p)).Single().Cantidad);
    }

    [Theory]
    [InlineData(TipoMovimiento.Baja, "motivo")]
    [InlineData(TipoMovimiento.Ajuste, "motivo")]
    public async Task Bajas_y_ajustes_exigen_motivo(TipoMovimiento tipo, string textoError)
    {
        var (http, almacen, _, _) = await PrepararAsync();
        var p = await CrearProductoAsync(http, "Producto motivo");
        await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 3, destino: almacen), ApiFactory.Json);

        var resp = await http.PostAsJsonAsync("/api/movimientos", Mov(tipo, p, 1, origen: almacen), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains(textoError, await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ajuste_positivo_y_negativo_corrigen_el_stock()
    {
        var (http, almacen, _, _) = await PrepararAsync();
        var p = await CrearProductoAsync(http, "Producto recuento");
        await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 10, destino: almacen), ApiFactory.Json);

        (await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Ajuste, p, 2, origen: almacen, motivo: "Recuento"), ApiFactory.Json)).EnsureSuccessStatusCode();
        Assert.Equal(8, (await StockAsync(http, p)).Single().Cantidad);

        (await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Ajuste, p, 5, destino: almacen, motivo: "Aparecieron", positivo: true), ApiFactory.Json)).EnsureSuccessStatusCode();
        Assert.Equal(13, (await StockAsync(http, p)).Single().Cantidad);
    }

    [Fact]
    public async Task Buscar_producto_por_codigo_alternativo()
    {
        var http = await _api.ClienteAsync();
        var p = await (await http.PostAsJsonAsync("/api/productos", new GuardarProductoRequest("Mascarilla", TipoProducto.MaterialSanitario,
            null, null, "1111", null, null, null, UnidadMedida.Unidades, null, null, false, ["2222", "3333"]), ApiFactory.Json)).LeerAsync<ProductoDto>();

        var encontrado = await (await http.GetAsync("/api/productos/codigo/3333")).LeerAsync<ProductoDto>();
        Assert.Equal(p.Id, encontrado.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/productos/codigo/9999")).StatusCode);
    }

    [Fact]
    public async Task Los_movimientos_no_se_pueden_modificar()
    {
        var (http, almacen, _, _) = await PrepararAsync();
        var p = await CrearProductoAsync(http, "Producto inmutable");
        await http.PostAsJsonAsync("/api/movimientos", Mov(TipoMovimiento.Entrada, p, 1, destino: almacen), ApiFactory.Json);

        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mov = await db.Movimientos.IgnoreQueryFilters().FirstAsync(m => m.ProductoId == p);
        mov.Cantidad = 100;
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}
