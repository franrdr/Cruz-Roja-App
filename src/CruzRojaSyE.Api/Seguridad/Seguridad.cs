using System.Security.Claims;
using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CruzRojaSyE.Api.Seguridad;

public static class ClaimsSyE
{
    public const string Asamblea = "syE:asamblea";
}

public static class Politicas
{
    /// <summary>Usuarios, configuración, bases: Gestor o Administrador global.</summary>
    public const string Gestion = nameof(Gestion);
    /// <summary>Movimientos de stock, revisiones, productos: Autorizado o superior.</summary>
    public const string Operacion = nameof(Operacion);
}

/// <summary>Quién hace la petición actual.</summary>
public interface IUsuarioActual
{
    Guid? UsuarioId { get; }
    Guid? AsambleaId { get; }
    bool EnRol(string rol);
}

public class UsuarioActualHttp(IHttpContextAccessor accessor) : IUsuarioActual
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public Guid? UsuarioId =>
        Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public Guid? AsambleaId =>
        Guid.TryParse(User?.FindFirstValue(ClaimsSyE.Asamblea), out var id) ? id : null;

    public bool EnRol(string rol) => User?.IsInRole(rol) ?? false;
}

/// <summary>Añade la asamblea del usuario a sus claims (va dentro del token).</summary>
public class ClaimsFactorySyE(
    UserManager<CuentaUsuario> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<CuentaUsuario, IdentityRole<Guid>>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(CuentaUsuario user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(ClaimsSyE.Asamblea, user.AsambleaId.ToString()));
        return identity;
    }
}

public static class ExtensionesSeguridad
{
    public static IServiceCollection AddSeguridadSyE(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioActual, UsuarioActualHttp>();

        services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme, o =>
            {
                o.BearerTokenExpiration = TimeSpan.FromHours(1);
                o.RefreshTokenExpiration = TimeSpan.FromDays(14);
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser().Build())
            .AddPolicy(Politicas.Gestion, p => p.RequireRole(Roles.Gestor, Roles.AdministradorGlobal))
            .AddPolicy(Politicas.Operacion, p => p.RequireRole(Roles.Autorizado, Roles.Gestor, Roles.AdministradorGlobal));

        services.AddIdentityCore<CuentaUsuario>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<ClaimsFactorySyE>()
            .AddDefaultTokenProviders();

        return services;
    }
}
