using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;

namespace CruzRojaSyE.UI.Services;

/// <summary>
/// Dónde se guardan los tokens. En móvil y escritorio: almacenamiento seguro del sistema
/// (Keychain, Keystore, DPAPI). En la web: memoria de la sesión.
/// </summary>
public interface IAlmacenTokens
{
    Task<TokenResponse?> LeerAsync();
    Task GuardarAsync(TokenResponse tokens);
    Task BorrarAsync();
}

public class AlmacenTokensEnMemoria : IAlmacenTokens
{
    private TokenResponse? _tokens;
    public Task<TokenResponse?> LeerAsync() => Task.FromResult(_tokens);
    public Task GuardarAsync(TokenResponse tokens) { _tokens = tokens; return Task.CompletedTask; }
    public Task BorrarAsync() { _tokens = null; return Task.CompletedTask; }
}

public static class Json
{
    public static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}

/// <summary>Sesión del usuario: inicio/cierre, renovación del token y datos del usuario actual.</summary>
public class SesionService(HttpClient http, IAlmacenTokens almacen)
{
    private TokenResponse? _tokens;
    private bool _inicializada;

    public UsuarioActualDto? Usuario { get; private set; }
    public bool Autenticado => Usuario is not null;
    public event Action? Cambio;

    public bool PuedeGestionar => Usuario?.Rol is Roles.Gestor or Roles.AdministradorGlobal;
    public bool PuedeOperar => PuedeGestionar || Usuario?.Rol == Roles.Autorizado;

    /// <summary>Recupera una sesión guardada (al abrir la app).</summary>
    public async Task InicializarAsync()
    {
        if (_inicializada) return;
        _inicializada = true;
        _tokens = await almacen.LeerAsync();
        if (_tokens is null) return;
        if (!await CargarUsuarioAsync() && await RenovarAsync()) await CargarUsuarioAsync();
        if (Usuario is null) await CerrarAsync();
    }

    public async Task<string?> IniciarAsync(string email, string password)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password), Json.Opciones);
        }
        catch (HttpRequestException)
        {
            return "No se puede conectar con el servidor. Comprueba la conexión.";
        }

        if (!resp.IsSuccessStatusCode)
        {
            var problema = await LeerProblemaAsync(resp);
            return problema ?? "No se ha podido iniciar sesión.";
        }

        _tokens = await resp.Content.ReadFromJsonAsync<TokenResponse>(Json.Opciones);
        if (_tokens is null) return "Respuesta no válida del servidor.";
        await almacen.GuardarAsync(_tokens);
        _inicializada = true;
        return await CargarUsuarioAsync() ? null : "No se han podido cargar los datos del usuario.";
    }

    public async Task CerrarAsync()
    {
        _tokens = null;
        Usuario = null;
        await almacen.BorrarAsync();
        Cambio?.Invoke();
    }

    /// <summary>Envía una petición autenticada; si el token ha caducado, lo renueva una vez y reintenta.</summary>
    public async Task<HttpResponseMessage> EnviarAsync(Func<HttpRequestMessage> crear)
    {
        var resp = await http.SendAsync(Autenticar(crear()));
        if (resp.StatusCode != HttpStatusCode.Unauthorized || _tokens is null) return resp;

        if (!await RenovarAsync())
        {
            await CerrarAsync();
            return resp;
        }
        return await http.SendAsync(Autenticar(crear()));
    }

    private HttpRequestMessage Autenticar(HttpRequestMessage req)
    {
        if (_tokens is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.AccessToken);
        return req;
    }

    private async Task<bool> RenovarAsync()
    {
        if (_tokens is null) return false;
        try
        {
            var resp = await http.PostAsJsonAsync("api/auth/refresh", new RefreshRequest(_tokens.RefreshToken), Json.Opciones);
            if (!resp.IsSuccessStatusCode) return false;
            _tokens = await resp.Content.ReadFromJsonAsync<TokenResponse>(Json.Opciones);
            if (_tokens is null) return false;
            await almacen.GuardarAsync(_tokens);
            return true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    private async Task<bool> CargarUsuarioAsync()
    {
        try
        {
            var resp = await http.SendAsync(Autenticar(new HttpRequestMessage(HttpMethod.Get, "api/auth/yo")));
            if (!resp.IsSuccessStatusCode) return false;
            Usuario = await resp.Content.ReadFromJsonAsync<UsuarioActualDto>(Json.Opciones);
            Cambio?.Invoke();
            return Usuario is not null;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    internal static async Task<string?> LeerProblemaAsync(HttpResponseMessage resp)
    {
        try
        {
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("errors", out var errores))
                return string.Join(" ", errores.EnumerateObject().SelectMany(p => p.Value.EnumerateArray()).Select(e => e.GetString()));
            if (doc.RootElement.TryGetProperty("detail", out var detalle)) return detalle.GetString();
        }
        catch (JsonException) { }
        return null;
    }
}
