using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CruzRojaSyE.Api.Tests;

/// <summary>API real con una base de datos SQLite temporal y los datos de ejemplo.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "gestor@pruebas.local";
    public const string Password = "Pruebas2026!";

    private readonly string _rutaDb = Path.Combine(Path.GetTempPath(), $"cruzrojasye-test-{Guid.NewGuid():N}.db");

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_rutaDb}");
        builder.UseSetting("DatosIniciales:AdminEmail", AdminEmail);
        builder.UseSetting("DatosIniciales:AdminPassword", Password);
        builder.UseSetting("DatosIniciales:DatosDeEjemplo", "true");
    }

    public async Task<HttpClient> ClienteAsync(string email = AdminEmail, string password = Password)
    {
        var http = CreateClient();
        var resp = await http.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Json);
        resp.EnsureSuccessStatusCode();
        var tokens = await resp.Content.ReadFromJsonAsync<TokenResponse>(Json);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        return http;
    }

    /// <summary>Crea un usuario en la asamblea indicada (por defecto, la del gestor).</summary>
    public async Task<string> CrearUsuarioAsync(string rol, Guid? asambleaId = null, bool activo = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<CuentaUsuario>>();
        asambleaId ??= db.Asambleas.IgnoreQueryFiltersList().First().Id;

        var email = $"{rol.ToLowerInvariant()}-{Guid.NewGuid():N}@pruebas.local";
        var cuenta = new CuentaUsuario { UserName = email, Email = email, AsambleaId = asambleaId.Value };
        (await users.CreateAsync(cuenta, Password)).Succeeded.ShouldBeTrue();
        await users.AddToRoleAsync(cuenta, rol);
        db.Usuarios.Add(new Usuario
        {
            Id = cuenta.Id, AsambleaId = asambleaId.Value, Email = email, NombreCompleto = rol, Activo = activo,
        });
        await db.SaveChangesAsync();
        return email;
    }

    /// <summary>Crea otra asamblea con un almacén y stock propio.</summary>
    public async Task<(Guid AsambleaId, Guid AlmacenId)> CrearOtraAsambleaAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var asamblea = new Asamblea { Nombre = "Cruz Roja Otra" };
        var almacen = new Almacen { AsambleaId = asamblea.Id, Nombre = "Almacén de la otra asamblea" };
        db.Asambleas.Add(asamblea);
        db.Almacenes.Add(almacen);
        await db.SaveChangesAsync();
        return (asamblea.Id, almacen.Id);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var f in new[] { _rutaDb, _rutaDb + "-shm", _rutaDb + "-wal" })
            if (File.Exists(f)) File.Delete(f);
    }
}

internal static class Extensiones
{
    public static List<T> IgnoreQueryFiltersList<T>(this IQueryable<T> q) where T : class =>
        Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q).ToList();

    public static void ShouldBeTrue(this bool valor) => Assert.True(valor);

    public static async Task<T> LeerAsync<T>(this HttpResponseMessage resp)
    {
        var cuerpo = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"{(int)resp.StatusCode}: {cuerpo}");
        return JsonSerializer.Deserialize<T>(cuerpo, ApiFactory.Json)!;
    }
}
