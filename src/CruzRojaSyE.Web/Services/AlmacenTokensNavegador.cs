using System.Security.Cryptography;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.UI.Services;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace CruzRojaSyE.Web.Services;

/// <summary>
/// Guarda los tokens en el almacenamiento de la pestaña del navegador, cifrados por el servidor.
/// La sesión se mantiene al recargar y se pierde al cerrar la pestaña.
/// </summary>
public class AlmacenTokensNavegador(ProtectedSessionStorage almacen) : IAlmacenTokens
{
    private const string Clave = "sesion";

    public async Task<TokenResponse?> LeerAsync()
    {
        try
        {
            var r = await almacen.GetAsync<TokenResponse>(Clave);
            return r.Success ? r.Value : null;
        }
        catch (CryptographicException)
        {
            // Claves del servidor rotadas: se pide iniciar sesión de nuevo.
            await BorrarAsync();
            return null;
        }
    }

    public async Task GuardarAsync(TokenResponse tokens) => await almacen.SetAsync(Clave, tokens);

    public async Task BorrarAsync() => await almacen.DeleteAsync(Clave);
}
