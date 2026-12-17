using System.Linq.Expressions;
using System.Text.Json;
using CruzRojaSyE.Api.Seguridad;
using CruzRojaSyE.Domain;
using CruzRojaSyE.Domain.Comun;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CruzRojaSyE.Api.Datos;

/// <summary>Credenciales de acceso (ASP.NET Core Identity). Comparte Id con <see cref="Usuario"/>.</summary>
public class CuentaUsuario : IdentityUser<Guid>
{
    public Guid AsambleaId { get; set; }
}

public class AppDbContext(DbContextOptions<AppDbContext> options, IUsuarioActual usuarioActual)
    : IdentityDbContext<CuentaUsuario, IdentityRole<Guid>, Guid>(options)
{
    /// <summary>Asamblea del usuario que hace la petición. Los filtros globales la usan.</summary>
    internal Guid AsambleaActual => usuarioActual.AsambleaId ?? Guid.Empty;

    public DbSet<Asamblea> Asambleas => Set<Asamblea>();
    public DbSet<Base> Bases => Set<Base>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Organizacion> Organizaciones => Set<Organizacion>();

    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Actividad> Actividades => Set<Actividad>();
    public DbSet<RecursoServicio> RecursosServicio => Set<RecursoServicio>();
    public DbSet<RutaServicio> RutasServicio => Set<RutaServicio>();
    public DbSet<PuntoMapaServicio> PuntosMapaServicio => Set<PuntoMapaServicio>();
    public DbSet<PosicionActual> PosicionesActuales => Set<PosicionActual>();
    public DbSet<PosicionHistorico> PosicionesHistorico => Set<PosicionHistorico>();

    public DbSet<PacienteAtencion> Atenciones => Set<PacienteAtencion>();
    public DbSet<TomaConstantes> TomasConstantes => Set<TomaConstantes>();
    public DbSet<Sintoma> Sintomas => Set<Sintoma>();

    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<CodigoBarras> CodigosBarras => Set<CodigoBarras>();
    public DbSet<CategoriaProducto> CategoriasProducto => Set<CategoriaProducto>();
    public DbSet<StockMinimoUbicacion> StockMinimos => Set<StockMinimoUbicacion>();
    public DbSet<Ubicacion> Ubicaciones => Set<Ubicacion>();
    public DbSet<Almacen> Almacenes => Set<Almacen>();
    public DbSet<Nevera> Neveras => Set<Nevera>();
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<Botiquin> Botiquines => Set<Botiquin>();
    public DbSet<ItemStock> Stock => Set<ItemStock>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();
    public DbSet<LecturaAmbiental> LecturasAmbientales => Set<LecturaAmbiental>();

    public DbSet<Compartimento> Compartimentos => Set<Compartimento>();
    public DbSet<MaterialPrevisto> MaterialPrevisto => Set<MaterialPrevisto>();
    public DbSet<AsignacionBotiquin> AsignacionesBotiquin => Set<AsignacionBotiquin>();
    public DbSet<RevisionBotiquin> RevisionesBotiquin => Set<RevisionBotiquin>();
    public DbSet<RevisionVehiculo> RevisionesVehiculo => Set<RevisionVehiculo>();
    public DbSet<LineaRevision> LineasRevision => Set<LineaRevision>();

    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<NotificacionDestinatario> NotificacionesDestinatarios => Set<NotificacionDestinatario>();
    public DbSet<PreferenciaNotificacion> PreferenciasNotificacion => Set<PreferenciaNotificacion>();

    protected override void ConfigureConventions(ModelConfigurationBuilder cfg)
    {
        // Enums como texto: la base de datos se entiende sin el código.
        foreach (var tipoEnum in typeof(EntidadBase).Assembly.GetTypes().Where(t => t.IsEnum))
            cfg.Properties(tipoEnum).HaveConversion<string>().HaveMaxLength(60);

        // SQLite (solo desarrollo y pruebas) no sabe ordenar DateTimeOffset ni sumar decimal.
        if (Database.IsSqlite())
        {
            cfg.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
            cfg.Properties<DateTimeOffset?>().HaveConversion<DateTimeOffsetToBinaryConverter>();
            cfg.Properties<decimal>().HaveConversion<double>();
            cfg.Properties<decimal?>().HaveConversion<double>();
        }
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<CuentaUsuario>().HasIndex(c => c.AsambleaId);

        // Organización
        mb.Entity<Base>().HasOne(b => b.Responsable).WithMany().HasForeignKey(b => b.ResponsableId);
        mb.Entity<Usuario>().HasOne(u => u.Base).WithMany().HasForeignKey(u => u.BaseId);
        mb.Entity<Usuario>().HasIndex(u => new { u.AsambleaId, u.Email }).IsUnique();
        mb.Entity<Usuario>().HasMany(u => u.PreferenciasNotificacion).WithOne().HasForeignKey(p => p.UsuarioId);

        // Servicios
        mb.Entity<EventoPlanificado>().UseTpcMappingStrategy();
        mb.Entity<Servicio>().ToTable("Servicios");
        mb.Entity<Actividad>().ToTable("Actividades");
        mb.Entity<Actividad>().HasMany(a => a.VehiculosUtilizados).WithMany()
            .UsingEntity(j => j.ToTable("ActividadVehiculos"));
        mb.Entity<Servicio>().HasIndex(s => new { s.AsambleaId, s.FechaInicio });
        mb.Entity<RutaServicio>().Property(r => r.Puntos).HasConversion(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<List<Coordenada>>(v, (JsonSerializerOptions?)null) ?? new List<Coordenada>(),
            new ValueComparer<List<Coordenada>>(
                (a, b) => a!.SequenceEqual(b!),
                v => v.Aggregate(0, (h, c) => HashCode.Combine(h, c.GetHashCode())),
                v => v.ToList()));
        mb.Entity<PosicionActual>().HasIndex(p => p.DispositivoId).IsUnique();
        mb.Entity<PosicionHistorico>().HasIndex(p => new { p.ServicioId, p.Fecha });

        // Asistencia
        mb.Entity<PacienteAtencion>().HasMany(a => a.Sintomas).WithMany()
            .UsingEntity(j => j.ToTable("AtencionSintomas"));
        mb.Entity<PacienteAtencion>().HasMany(a => a.Constantes).WithOne().HasForeignKey(t => t.AtencionId);
        mb.Entity<PacienteAtencion>().HasOne(a => a.AsistidoPor).WithMany().HasForeignKey(a => a.AsistidoPorId);

        // Inventario
        mb.Entity<Producto>().HasIndex(p => p.CodigoBarras);
        mb.Entity<Producto>().HasIndex(p => p.CodigoNacional);
        mb.Entity<CodigoBarras>().HasIndex(c => c.Codigo);
        mb.Entity<Ubicacion>().Ignore(u => u.TipoUbicacion);
        mb.Entity<Ubicacion>().HasDiscriminator<string>("Clase")
            .HasValue<Almacen>(nameof(Almacen))
            .HasValue<Nevera>(nameof(Nevera))
            .HasValue<Vehiculo>(nameof(Vehiculo))
            .HasValue<Botiquin>(nameof(Botiquin));
        mb.Entity<Ubicacion>().HasOne(u => u.Base).WithMany().HasForeignKey(u => u.BaseId);
        mb.Entity<Botiquin>().HasOne(b => b.VehiculoAsignado).WithMany().HasForeignKey(b => b.VehiculoAsignadoId);
        mb.Entity<Botiquin>().HasOne(b => b.Responsable).WithMany().HasForeignKey(b => b.ResponsableId);
        mb.Entity<ItemStock>().Property(i => i.Version).IsConcurrencyToken();
        mb.Entity<ItemStock>().HasIndex(i => new { i.UbicacionId, i.ProductoId });
        mb.Entity<ItemStock>().HasIndex(i => i.FechaCaducidad);
        mb.Entity<Movimiento>().HasOne(m => m.OrigenUbicacion).WithMany().HasForeignKey(m => m.OrigenUbicacionId);
        mb.Entity<Movimiento>().HasOne(m => m.DestinoUbicacion).WithMany().HasForeignKey(m => m.DestinoUbicacionId);
        mb.Entity<Movimiento>().HasIndex(m => new { m.ProductoId, m.Fecha });

        // Botiquines y vehículos
        mb.Entity<Botiquin>().HasMany(b => b.Compartimentos).WithOne().HasForeignKey(c => c.BotiquinId);
        mb.Entity<Botiquin>().HasMany(b => b.Revisiones).WithOne(r => r.Botiquin).HasForeignKey(r => r.BotiquinId);
        mb.Entity<Botiquin>().HasMany(b => b.HistorialAsignaciones).WithOne().HasForeignKey(a => a.BotiquinId);
        mb.Entity<AsignacionBotiquin>().HasOne(a => a.Vehiculo).WithMany().HasForeignKey(a => a.VehiculoId);
        mb.Entity<Compartimento>().HasMany(c => c.Material).WithOne().HasForeignKey(m => m.CompartimentoId);
        mb.Entity<Vehiculo>().HasMany(v => v.Revisiones).WithOne(r => r.Vehiculo).HasForeignKey(r => r.VehiculoId);
        mb.Entity<RevisionBotiquin>().HasMany(r => r.Lineas).WithOne().HasForeignKey(l => l.RevisionBotiquinId);
        mb.Entity<RevisionVehiculo>().HasMany(r => r.Lineas).WithOne().HasForeignKey(l => l.RevisionVehiculoId);

        // Notificaciones
        mb.Entity<Notificacion>().HasMany(n => n.Destinatarios).WithOne(d => d.Notificacion).HasForeignKey(d => d.NotificacionId);
        mb.Entity<NotificacionDestinatario>().HasIndex(d => new { d.UsuarioId, d.Leida });

        // Nada se borra en cascada: se usa borrado lógico.
        foreach (var fk in mb.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys())
                     .Where(fk => fk.DeclaringEntityType.ClrType.IsAssignableTo(typeof(EntidadBase))))
            fk.DeleteBehavior = DeleteBehavior.Restrict;

        AplicarFiltrosGlobales(mb);
    }

    /// <summary>
    /// Cada usuario solo ve los datos de su asamblea, y nunca lo borrado.
    /// Los productos del catálogo común (AsambleaId = null) los ven todas.
    /// </summary>
    private void AplicarFiltrosGlobales(ModelBuilder mb)
    {
        foreach (var tipo in mb.Model.GetEntityTypes().Where(t => t.BaseType is null).Select(t => t.ClrType))
        {
            if (!tipo.IsAssignableTo(typeof(EntidadBase))) continue;

            var e = Expression.Parameter(tipo, "e");
            Expression filtro = Expression.Not(Expression.Property(e, nameof(EntidadBase.Eliminado)));
            var asambleaActual = Expression.Property(Expression.Constant(this), nameof(AsambleaActual));

            if (tipo.IsAssignableTo(typeof(IPerteneceAsamblea)))
            {
                filtro = Expression.AndAlso(filtro,
                    Expression.Equal(Expression.Property(e, nameof(IPerteneceAsamblea.AsambleaId)), asambleaActual));
            }
            else if (tipo == typeof(Producto))
            {
                var asambleaProducto = Expression.Property(e, nameof(Producto.AsambleaId));
                filtro = Expression.AndAlso(filtro, Expression.OrElse(
                    Expression.Equal(asambleaProducto, Expression.Constant(null, typeof(Guid?))),
                    Expression.Equal(asambleaProducto, Expression.Convert(asambleaActual, typeof(Guid?)))));
            }

            mb.Entity(tipo).HasQueryFilter(Expression.Lambda(filtro, e));
        }
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        AplicarReglasAlGuardar();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AplicarReglasAlGuardar();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    private void AplicarReglasAlGuardar()
    {
        var ahora = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntidadBase>())
        {
            if (entry.Entity is Movimiento && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Los movimientos de stock no se pueden modificar ni borrar; registra un ajuste.");

            if (entry.State == EntityState.Deleted)
            {
                // Borrado lógico
                entry.State = EntityState.Modified;
                entry.Entity.Eliminado = true;
            }

            if (entry.State == EntityState.Added)
            {
                entry.Entity.FechaCreacion = ahora;
                entry.Entity.CreadoPorId ??= usuarioActual.UsuarioId;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.FechaActualizacion = ahora;

                if (entry.Entity is ItemStock item && entry.State == EntityState.Modified)
                    item.Version = Guid.NewGuid();

                if (entry.Entity is IPerteneceAsamblea delAsamblea && usuarioActual.AsambleaId is { } miAsamblea)
                {
                    if (delAsamblea.AsambleaId == Guid.Empty)
                        delAsamblea.AsambleaId = miAsamblea;
                    else if (delAsamblea.AsambleaId != miAsamblea)
                        throw new UnauthorizedAccessException("No se pueden modificar datos de otra asamblea.");
                }
            }
        }
    }
}
