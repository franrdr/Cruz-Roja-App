using CruzRojaSyE.Domain.Comun;

namespace CruzRojaSyE.Domain;

/// <summary>
/// Catálogo de productos. Es compartido entre asambleas (AsambleaId = null);
/// una asamblea puede añadir productos propios (AsambleaId = la suya).
/// </summary>
public class Producto : EntidadBase
{
    public Guid? AsambleaId { get; set; }

    public required string Nombre { get; set; }
    public TipoProducto Tipo { get; set; }
    public string? Descripcion { get; set; }
    /// <summary>Código nacional del medicamento (CN).</summary>
    public string? CodigoNacional { get; set; }
    /// <summary>Código de barras principal. Los alternativos van en <see cref="CodigosAlternativos"/>.</summary>
    public string? CodigoBarras { get; set; }
    public string? PrincipioActivo { get; set; }
    public string? Presentacion { get; set; }
    public string? Fabricante { get; set; }
    public UnidadMedida UnidadMedida { get; set; } = UnidadMedida.Unidades;
    public Guid? CategoriaId { get; set; }
    public CategoriaProducto? Categoria { get; set; }
    public decimal? StockMinimoGeneral { get; set; }
    public bool RequiereFrio { get; set; }

    public List<CodigoBarras> CodigosAlternativos { get; set; } = [];
}

/// <summary>Código de barras alternativo de un producto (antes "Sinonimo" en Base44).</summary>
public class CodigoBarras : EntidadBase
{
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public required string Codigo { get; set; }
}

public class CategoriaProducto : EntidadBase
{
    public required string Nombre { get; set; }
}

/// <summary>Stock mínimo de un producto en una ubicación concreta.</summary>
public class StockMinimoUbicacion : EntidadDeAsamblea
{
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public Guid UbicacionId { get; set; }
    public Ubicacion? Ubicacion { get; set; }
    public decimal Cantidad { get; set; }
}

/// <summary>
/// Cualquier sitio que guarda stock: almacén, vehículo, botiquín o nevera.
/// Sustituye a las parejas "ubicacion_tipo + ubicacion_id" de Base44.
/// </summary>
public abstract class Ubicacion : EntidadDeAsamblea
{
    public required string Nombre { get; set; }
    public abstract TipoUbicacion TipoUbicacion { get; }

    /// <summary>Base a la que pertenece (obligatoria salvo en vehículos).</summary>
    public Guid? BaseId { get; set; }
    public Base? Base { get; set; }

    // Rangos ambientales permitidos (si se registran lecturas)
    public decimal? TemperaturaMin { get; set; }
    public decimal? TemperaturaMax { get; set; }
    public decimal? HumedadMax { get; set; }

    public List<ItemStock> Stock { get; set; } = [];

    public bool LecturaFueraDeRango(decimal temperatura, decimal humedad) =>
        temperatura < TemperaturaMin || temperatura > TemperaturaMax || humedad > HumedadMax;
}

public class Almacen : Ubicacion
{
    public override TipoUbicacion TipoUbicacion => TipoUbicacion.Almacen;
}

public class Nevera : Ubicacion
{
    public override TipoUbicacion TipoUbicacion => TipoUbicacion.Nevera;
}

/// <summary>Stock real de un producto, por lote y ubicación.</summary>
public class ItemStock : EntidadDeAsamblea
{
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public Guid UbicacionId { get; set; }
    public Ubicacion? Ubicacion { get; set; }
    public string? NumeroLote { get; set; }
    public string? NumeroSerie { get; set; }
    public DateOnly? FechaCaducidad { get; set; }

    /// <summary>Solo cambia mediante un <see cref="Movimiento"/>.</summary>
    public decimal Cantidad { get; set; }
    public DateOnly FechaEntrada { get; set; }
    public bool Retirado { get; set; }

    /// <summary>Control de concurrencia: evita que dos movimientos simultáneos pisen la cantidad.</summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    /// <summary>El estado se calcula (no se guarda) porque depende de la fecha de hoy.</summary>
    public EstadoStock EstadoEn(DateOnly hoy, int diasAvisoCaducidad)
    {
        if (Retirado) return EstadoStock.Retirado;
        if (FechaCaducidad is not { } cad) return EstadoStock.Disponible;
        if (cad < hoy) return EstadoStock.Caducado;
        if (cad <= hoy.AddDays(diasAvisoCaducidad)) return EstadoStock.ProximoCaducar;
        return EstadoStock.Disponible;
    }
}

/// <summary>
/// Movimiento de stock. Es inmutable: los errores se corrigen con un <see cref="TipoMovimiento.Ajuste"/>.
/// </summary>
public class Movimiento : EntidadDeAsamblea
{
    public TipoMovimiento Tipo { get; set; }
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }

    public Guid? OrigenUbicacionId { get; set; }
    public Ubicacion? OrigenUbicacion { get; set; }
    public Guid? DestinoUbicacionId { get; set; }
    public Ubicacion? DestinoUbicacion { get; set; }
    /// <summary>Para entradas: proveedor, donación, farmacia…</summary>
    public string? Procedencia { get; set; }

    /// <summary>Positiva. En los ajustes, el signo lo indica <see cref="AjustePositivo"/>.</summary>
    public decimal Cantidad { get; set; }
    public bool AjustePositivo { get; set; }
    public string? NumeroLote { get; set; }
    public string? NumeroSerie { get; set; }
    public DateOnly? FechaCaducidad { get; set; }

    public string? Motivo { get; set; }
    public Guid? AutorizadoPorId { get; set; }
    public string? Observaciones { get; set; }
    public DateTimeOffset Fecha { get; set; }

    // De dónde viene el consumo
    public Guid? AtencionId { get; set; }
    public Guid? RevisionBotiquinId { get; set; }
    public Guid? RevisionVehiculoId { get; set; }
}

public class LecturaAmbiental : EntidadDeAsamblea
{
    public Guid UbicacionId { get; set; }
    public Ubicacion? Ubicacion { get; set; }
    public decimal Temperatura { get; set; }
    public decimal Humedad { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public Guid? RegistradoPorId { get; set; }
    public Usuario? RegistradoPor { get; set; }
    public bool FueraDeRango { get; set; }
    public string? Observaciones { get; set; }
}
