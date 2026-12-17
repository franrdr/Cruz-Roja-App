using CruzRojaSyE.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CruzRojaSyE.Api.Datos;

public class DatosInicialesOptions
{
    public bool Crear { get; set; } = true;
    /// <summary>Productos, vehículos y stock de ejemplo. Solo para desarrollo.</summary>
    public bool DatosDeEjemplo { get; set; }
    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
}

/// <summary>
/// Crea los catálogos comunes, la primera asamblea y su gestor si la base de datos está vacía.
/// </summary>
public static class DatosIniciales
{
    public static async Task CrearAsync(IServiceProvider sp, DatosInicialesOptions opt, ILogger logger)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = sp.GetRequiredService<UserManager<CuentaUsuario>>();

        foreach (var rol in Roles.Todos)
            if (!await roles.RoleExistsAsync(rol))
                await roles.CreateAsync(new IdentityRole<Guid>(rol));

        if (!await db.Organizaciones.IgnoreQueryFilters().AnyAsync())
        {
            db.Organizaciones.AddRange(
                Org("Cruz Roja", "cruz_roja", "#DC143C"),
                Org("Policía Local", "policia_local", "#1E3A8A"),
                Org("Policía Nacional", "policia_nacional", "#1D4ED8"),
                Org("Guardia Civil", "guardia_civil", "#166534"),
                Org("GES", "ges", "#EA580C"),
                Org("Bomberos", "bomberos", "#B91C1C"),
                Org("Protección Civil", "proteccion_civil", "#CA8A04"),
                Org("SAMU / 061", "samu", "#0E7490"),
                Org("Otra", "otra", "#6B7280"));
        }

        if (!await db.Sintomas.IgnoreQueryFilters().AnyAsync())
        {
            string[] sintomas = ["Heridas", "Intoxicación", "Malestar general", "Cardiaco", "Digestivo",
                "Respiratorio", "Pérdida de consciencia", "Quemaduras", "Trauma", "Otros"];
            db.Sintomas.AddRange(sintomas.Select((s, i) => new Sintoma { Nombre = s, Orden = i }));
        }

        if (!await db.CategoriasProducto.IgnoreQueryFilters().AnyAsync())
        {
            string[] categorias = ["Cardiovascular", "Respiratorio", "Analgésico", "Antibiótico", "Instrumental",
                "Vendaje", "Desinfección", "Diagnóstico", "Otro"];
            db.CategoriasProducto.AddRange(categorias.Select(c => new CategoriaProducto { Nombre = c }));
        }
        await db.SaveChangesAsync();

        if (await db.Asambleas.IgnoreQueryFilters().AnyAsync()) return;

        if (string.IsNullOrWhiteSpace(opt.AdminEmail) || string.IsNullOrWhiteSpace(opt.AdminPassword))
        {
            logger.LogWarning("Base de datos sin asamblea: configura DatosIniciales:AdminEmail y AdminPassword para crear el primer gestor.");
            return;
        }

        var asamblea = new Asamblea { Nombre = "Cruz Roja Noia", Provincia = "A Coruña" };
        var baseNoia = new Base { AsambleaId = asamblea.Id, Nombre = "Base Noia", Direccion = "Noia (A Coruña)" };
        db.Asambleas.Add(asamblea);
        db.Bases.Add(baseNoia);
        db.Almacenes.Add(new Almacen { AsambleaId = asamblea.Id, Nombre = "Almacén general", BaseId = baseNoia.Id,
            TemperaturaMin = 15, TemperaturaMax = 25, HumedadMax = 60 });
        db.Neveras.Add(new Nevera { AsambleaId = asamblea.Id, Nombre = "Nevera de medicación", BaseId = baseNoia.Id,
            TemperaturaMin = 2, TemperaturaMax = 8 });
        await db.SaveChangesAsync();

        var cuenta = new CuentaUsuario { UserName = opt.AdminEmail, Email = opt.AdminEmail, EmailConfirmed = true, AsambleaId = asamblea.Id };
        var r = await users.CreateAsync(cuenta, opt.AdminPassword);
        if (!r.Succeeded)
            throw new InvalidOperationException("No se pudo crear el gestor inicial: " + string.Join("; ", r.Errors.Select(e => e.Description)));
        await users.AddToRolesAsync(cuenta, [Roles.Gestor, Roles.AdministradorGlobal]);
        db.Usuarios.Add(new Usuario
        {
            Id = cuenta.Id, AsambleaId = asamblea.Id, Email = opt.AdminEmail, NombreCompleto = "Administrador",
            TipoProfesional = TipoProfesional.Voluntario, BaseId = baseNoia.Id,
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Creada la asamblea {Asamblea} con el gestor {Email}", asamblea.Nombre, opt.AdminEmail);

        if (opt.DatosDeEjemplo) await CrearEjemploAsync(db, asamblea, baseNoia);
    }

    private static Organizacion Org(string nombre, string codigo, string color) =>
        new() { Nombre = nombre, Codigo = codigo, Color = color };

    /// <summary>Datos ficticios para probar la app en desarrollo.</summary>
    private static async Task CrearEjemploAsync(AppDbContext db, Asamblea asamblea, Base baseNoia)
    {
        var cat = await db.CategoriasProducto.IgnoreQueryFilters().ToDictionaryAsync(c => c.Nombre, c => c.Id);
        Producto P(string nombre, TipoProducto tipo, string categoria, UnidadMedida um, decimal minimo, bool frio = false, string? principio = null) =>
            new() { Nombre = nombre, Tipo = tipo, CategoriaId = cat[categoria], UnidadMedida = um, StockMinimoGeneral = minimo, RequiereFrio = frio, PrincipioActivo = principio };

        var adrenalina = P("Adrenalina 1 mg/ml", TipoProducto.Medicamento, "Cardiovascular", UnidadMedida.Ampollas, 10, principio: "Epinefrina");
        var gasas = P("Gasas estériles 20x20", TipoProducto.MaterialSanitario, "Vendaje", UnidadMedida.Unidades, 100);
        var suero = P("Suero fisiológico 10 ml", TipoProducto.MaterialSanitario, "Desinfección", UnidadMedida.Unidades, 50);
        var insulina = P("Insulina rápida 100 UI/ml", TipoProducto.Medicamento, "Otro", UnidadMedida.Frascos, 2, frio: true, principio: "Insulina");
        var tiras = P("Tiras de glucemia", TipoProducto.MaterialSanitario, "Diagnóstico", UnidadMedida.Unidades, 50);
        db.Productos.AddRange(adrenalina, gasas, suero, insulina, tiras);

        var svb = new Vehiculo { AsambleaId = asamblea.Id, Nombre = "SVB-1", Tipo = TipoVehiculo.AmbulanciaSvb, Matricula = "0000-XXX", Indicativo = "Alfa 1", BaseId = baseNoia.Id };
        var logistico = new Vehiculo { AsambleaId = asamblea.Id, Nombre = "Logístico", Tipo = TipoVehiculo.Logistico, BaseId = baseNoia.Id, Estado = EstadoVehiculo.EnMantenimiento };
        db.Vehiculos.AddRange(svb, logistico);
        db.Botiquines.Add(new Botiquin { AsambleaId = asamblea.Id, Nombre = "Botiquín SVB-1", Tipo = TipoBotiquin.Avanzado, BaseId = baseNoia.Id, VehiculoAsignadoId = svb.Id, TieneAmpulario = true, TieneDesa = true });

        var almacen = await db.Almacenes.IgnoreQueryFilters().FirstAsync(a => a.AsambleaId == asamblea.Id);
        var nevera = await db.Neveras.IgnoreQueryFilters().FirstAsync(a => a.AsambleaId == asamblea.Id);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        ItemStock S(Producto p, Ubicacion u, decimal cantidad, string? lote, int? diasCaducidad) => new()
        {
            AsambleaId = asamblea.Id, ProductoId = p.Id, UbicacionId = u.Id, Cantidad = cantidad, NumeroLote = lote,
            FechaCaducidad = diasCaducidad is { } d ? hoy.AddDays(d) : null, FechaEntrada = hoy.AddDays(-30),
        };
        db.Stock.AddRange(
            S(adrenalina, almacen, 6, "L2401", 15),
            S(adrenalina, almacen, 10, "L2502", 400),
            S(adrenalina, svb, 2, "L2401", 15),
            S(gasas, almacen, 240, null, 900),
            S(suero, almacen, 30, "SF77", -5),
            S(suero, almacen, 12, "SF81", 200),
            S(insulina, nevera, 1, "INS9", 60),
            S(tiras, almacen, 80, "TG3", 120));
        await db.SaveChangesAsync();
    }
}
