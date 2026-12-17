using System.Security.Claims;
using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Api.Seguridad;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CruzRojaSyE.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth").WithTags("Autenticación");

        // Inicio de sesión con email y contraseña: devuelve un token de acceso y uno de refresco.
        g.MapPost("/login", async Task<Results<EmptyHttpResult, ProblemHttpResult>> (
            LoginRequest req, SignInManager<CuentaUsuario> signIn, AppDbContext db) =>
        {
            signIn.AuthenticationScheme = IdentityConstants.BearerScheme;
            var cuenta = await signIn.UserManager.FindByEmailAsync(req.Email);
            if (cuenta is not null)
            {
                var activo = await db.Usuarios.IgnoreQueryFilters()
                    .AnyAsync(u => u.Id == cuenta.Id && u.Activo && !u.Eliminado);
                if (!activo) cuenta = null;
            }

            var resultado = cuenta is null
                ? SignInResult.Failed
                : await signIn.PasswordSignInAsync(cuenta, req.Password, isPersistent: false, lockoutOnFailure: true);

            if (resultado.Succeeded) return TypedResults.Empty; // El token lo escribe el manejador Bearer.

            var detalle = resultado.IsLockedOut
                ? "Cuenta bloqueada temporalmente por demasiados intentos. Prueba en unos minutos."
                : "Email o contraseña incorrectos.";
            return TypedResults.Problem(detalle, statusCode: StatusCodes.Status401Unauthorized);
        }).AllowAnonymous();

        // Renovar el token de acceso con el token de refresco.
        g.MapPost("/refresh", async Task<Results<EmptyHttpResult, UnauthorizedHttpResult, SignInHttpResult>> (
            RefreshRequest req, SignInManager<CuentaUsuario> signIn,
            IOptionsMonitor<BearerTokenOptions> opciones, TimeProvider reloj) =>
        {
            var protector = opciones.Get(IdentityConstants.BearerScheme).RefreshTokenProtector;
            var ticket = protector.Unprotect(req.RefreshToken);

            if (ticket?.Properties?.ExpiresUtc is not { } expira || reloj.GetUtcNow() >= expira ||
                await signIn.ValidateSecurityStampAsync(ticket.Principal) is not { } cuenta)
                return TypedResults.Unauthorized();

            var principal = await signIn.CreateUserPrincipalAsync(cuenta);
            return TypedResults.SignIn(principal, authenticationScheme: IdentityConstants.BearerScheme);
        }).AllowAnonymous();

        g.MapGet("/yo", async Task<Results<Ok<UsuarioActualDto>, NotFound>> (
            ClaimsPrincipal user, IUsuarioActual actual, AppDbContext db) =>
        {
            var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Id == actual.UsuarioId);
            if (u is null) return TypedResults.NotFound();
            var asamblea = await db.Asambleas.Where(a => a.Id == u.AsambleaId).Select(a => a.Nombre).FirstAsync();
            var rol = Roles.Todos.FirstOrDefault(user.IsInRole) ?? Roles.Basico;
            return TypedResults.Ok(new UsuarioActualDto(u.Id, u.Email, u.NombreCompleto, u.TipoProfesional, rol, u.AsambleaId, asamblea));
        });
    }
}
