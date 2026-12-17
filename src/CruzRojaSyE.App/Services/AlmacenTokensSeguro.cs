using System.Text.Json;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.UI.Services;

namespace CruzRojaSyE.Services;

/// <summary>
/// Guarda los tokens en el almacenamiento seguro del sistema:
/// Keychain (iOS/macOS), Keystore (Android) o DPAPI (Windows).
/// </summary>
public class AlmacenTokensSeguro : IAlmacenTokens
{
    private const string Clave = "cruzrojasye.sesion";

    public async Task<TokenResponse?> LeerAsync()
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(Clave);
            return json is null ? null : JsonSerializer.Deserialize<TokenResponse>(json, Json.Opciones);
        }
        catch (Exception)
        {
            // Almacén dañado o restaurado desde copia de seguridad: se pide iniciar sesión de nuevo.
            SecureStorage.Default.Remove(Clave);
            return null;
        }
    }

    public Task GuardarAsync(TokenResponse tokens) =>
        SecureStorage.Default.SetAsync(Clave, JsonSerializer.Serialize(tokens, Json.Opciones));

    public Task BorrarAsync()
    {
        SecureStorage.Default.Remove(Clave);
        return Task.CompletedTask;
    }
}
