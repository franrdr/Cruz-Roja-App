using System.Net;
using System.Net.Http.Json;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;

namespace CruzRojaSyE.Api.Tests;

public class SeguridadTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _api;
    public SeguridadTests(ApiFactory api) => _api = api;

    [Theory]
    [InlineData("/api/productos")]
    [InlineData("/api/stock")]
    [InlineData("/api/panel/resumen")]
    [InlineData("/api/usuarios")]
    public async Task Sin_sesion_no_hay_acceso(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync(url)).StatusCode);

    [Fact]
    public async Task Contrasena_incorrecta_no_entra()
    {
        var resp = await _api.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.AdminEmail, "otra-contraseña"), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Usuario_dado_de_baja_no_puede_entrar()
    {
        var email = await _api.CrearUsuarioAsync(Roles.Basico, activo: false);
        var resp = await _api.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, ApiFactory.Password), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Usuario_basico_consulta_pero_no_mueve_stock_ni_gestiona_usuarios()
    {
        var http = await _api.ClienteAsync(await _api.CrearUsuarioAsync(Roles.Basico));

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/stock")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/api/usuarios")).StatusCode);

        var producto = (await (await http.GetAsync("/api/productos")).LeerAsync<List<ProductoDto>>()).First();
        var almacen = (await (await http.GetAsync("/api/ubicaciones")).LeerAsync<List<UbicacionDto>>()).First();
        var resp = await http.PostAsJsonAsync("/api/movimientos", new CrearMovimientoRequest(TipoMovimiento.Entrada,
            producto.Id, 1, null, almacen.Id, null, null, null, null, null, null), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Usuario_autorizado_puede_mover_stock_pero_no_gestionar_usuarios()
    {
        var http = await _api.ClienteAsync(await _api.CrearUsuarioAsync(Roles.Autorizado));
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/api/usuarios")).StatusCode);

        var producto = (await (await http.GetAsync("/api/productos")).LeerAsync<List<ProductoDto>>()).First();
        var almacen = (await (await http.GetAsync("/api/ubicaciones")).LeerAsync<List<UbicacionDto>>()).First();
        var resp = await http.PostAsJsonAsync("/api/movimientos", new CrearMovimientoRequest(TipoMovimiento.Entrada,
            producto.Id, 1, null, almacen.Id, "AUT", null, null, null, null, null), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Cada_asamblea_solo_ve_y_toca_sus_datos()
    {
        var (otraAsamblea, almacenAjeno) = await _api.CrearOtraAsambleaAsync();
        var httpOtra = await _api.ClienteAsync(await _api.CrearUsuarioAsync(Roles.Gestor, otraAsamblea));
        var httpNoia = await _api.ClienteAsync();

        // La otra asamblea no ve el stock ni las ubicaciones de Noia…
        Assert.Empty(await (await httpOtra.GetAsync("/api/stock")).LeerAsync<List<ItemStockDto>>());
        var ubicacionesOtra = await (await httpOtra.GetAsync("/api/ubicaciones")).LeerAsync<List<UbicacionDto>>();
        Assert.Equal(almacenAjeno, Assert.Single(ubicacionesOtra).Id);

        // …ni Noia las suyas.
        var ubicacionesNoia = await (await httpNoia.GetAsync("/api/ubicaciones")).LeerAsync<List<UbicacionDto>>();
        Assert.DoesNotContain(ubicacionesNoia, u => u.Id == almacenAjeno);

        // Noia no puede meter stock en un almacén de otra asamblea.
        var producto = (await (await httpNoia.GetAsync("/api/productos")).LeerAsync<List<ProductoDto>>()).First();
        var resp = await httpNoia.PostAsJsonAsync("/api/movimientos", new CrearMovimientoRequest(TipoMovimiento.Entrada,
            producto.Id, 1, null, almacenAjeno, null, null, null, null, null, null), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        // El catálogo común de productos sí se comparte.
        var productosOtra = await (await httpOtra.GetAsync("/api/productos")).LeerAsync<List<ProductoDto>>();
        Assert.Contains(productosOtra, p => p.Nombre == "Adrenalina 1 mg/ml");
    }

    [Fact]
    public async Task Gestor_crea_usuarios_y_exige_colegiado_a_sanitarios()
    {
        var http = await _api.ClienteAsync();

        var sinColegiado = await http.PostAsJsonAsync("/api/usuarios", new CrearUsuarioRequest("medica@pruebas.local", "Médica",
            null, TipoProfesional.Medico, null, Roles.Autorizado, null, "ClaveSegura1"), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.BadRequest, sinColegiado.StatusCode);

        var tes = await http.PostAsJsonAsync("/api/usuarios", new CrearUsuarioRequest("tes@pruebas.local", "Técnico TES",
            null, TipoProfesional.Tes, null, Roles.Basico, null, "ClaveSegura1"), ApiFactory.Json);
        Assert.Equal(HttpStatusCode.Created, tes.StatusCode);

        // El nuevo usuario puede iniciar sesión
        var nuevo = await _api.ClienteAsync("tes@pruebas.local", "ClaveSegura1");
        var yo = await (await nuevo.GetAsync("/api/auth/yo")).LeerAsync<UsuarioActualDto>();
        Assert.Equal(TipoProfesional.Tes, yo.TipoProfesional);
        Assert.Equal(Roles.Basico, yo.Rol);
    }
}
