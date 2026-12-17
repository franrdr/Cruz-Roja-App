using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Api.Seguridad;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CruzRojaSyE.Api.Endpoints;

public static class UsuariosEndpoints
{
    public static void MapUsuarios(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/usuarios").WithTags("Usuarios").RequireAuthorization(Politicas.Gestion);

        g.MapGet("/", async (AppDbContext db, UserManager<CuentaUsuario> users) =>
        {
            var lista = await db.Usuarios.OrderBy(u => u.NombreCompleto).ToListAsync();
            var roles = await db.UserRoles
                .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .ToListAsync();
            return lista.Select(u => new UsuarioDto(u.Id, u.Email, u.NombreCompleto, u.Telefono, u.TipoProfesional,
                u.NumeroColegiado, roles.FirstOrDefault(r => r.UserId == u.Id)?.Name ?? Roles.Basico, u.BaseId, u.Activo));
        });

        // Los usuarios los da de alta un gestor (no hay registro abierto).
        g.MapPost("/", async Task<Results<Created<UsuarioDto>, ValidationProblem>> (
            CrearUsuarioRequest req, AppDbContext db, UserManager<CuentaUsuario> users, IUsuarioActual actual) =>
        {
            var errores = new Dictionary<string, string[]>();
            if (!Roles.Todos.Contains(req.Rol))
                errores[nameof(req.Rol)] = ["Rol no válido."];
            else if (req.Rol == Roles.AdministradorGlobal && !actual.EnRol(Roles.AdministradorGlobal))
                errores[nameof(req.Rol)] = ["Solo un administrador global puede crear otro."];
            if (Usuario.RequiereColegiado(req.TipoProfesional) && string.IsNullOrWhiteSpace(req.NumeroColegiado))
                errores[nameof(req.NumeroColegiado)] = ["El número de colegiado es obligatorio para este tipo de profesional."];
            if (errores.Count > 0) return TypedResults.ValidationProblem(errores);

            var asambleaId = actual.AsambleaId!.Value;
            await using var tx = await db.Database.BeginTransactionAsync();

            var cuenta = new CuentaUsuario { UserName = req.Email, Email = req.Email, AsambleaId = asambleaId, EmailConfirmed = true };
            var creado = await users.CreateAsync(cuenta, req.PasswordInicial);
            if (!creado.Succeeded)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    { ["Cuenta"] = creado.Errors.Select(e => e.Description).ToArray() });
            await users.AddToRoleAsync(cuenta, req.Rol);

            var usuario = new Usuario
            {
                Id = cuenta.Id,
                Email = req.Email,
                NombreCompleto = req.NombreCompleto,
                Telefono = req.Telefono,
                TipoProfesional = req.TipoProfesional,
                NumeroColegiado = req.NumeroColegiado,
                BaseId = req.BaseId,
            };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var dto = new UsuarioDto(usuario.Id, usuario.Email, usuario.NombreCompleto, usuario.Telefono,
                usuario.TipoProfesional, usuario.NumeroColegiado, req.Rol, usuario.BaseId, usuario.Activo);
            return TypedResults.Created($"/api/usuarios/{usuario.Id}", dto);
        });
    }
}
