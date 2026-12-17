using CruzRojaSyE.Domain.Comun;

namespace CruzRojaSyE.Domain;

public class Vehiculo : Ubicacion
{
    public override TipoUbicacion TipoUbicacion => TipoUbicacion.Vehiculo;

    public TipoVehiculo Tipo { get; set; }
    public string? Matricula { get; set; }
    /// <summary>Indicativo de radio.</summary>
    public string? Indicativo { get; set; }
    public EstadoVehiculo Estado { get; set; } = EstadoVehiculo.Operativo;

    public DateOnly? FechaItv { get; set; }
    public DateOnly? VencimientoSeguro { get; set; }
    public int? Kilometros { get; set; }
    public DateOnly? ProximaRevisionMecanica { get; set; }

    public List<RevisionVehiculo> Revisiones { get; set; } = [];

    public bool DisponibleParaServicio => Estado == EstadoVehiculo.Operativo && !Eliminado;
}

public class Botiquin : Ubicacion
{
    public override TipoUbicacion TipoUbicacion => TipoUbicacion.Botiquin;

    public TipoBotiquin Tipo { get; set; }
    public Guid? ResponsableId { get; set; }
    public Usuario? Responsable { get; set; }

    // La base donde se guarda es Ubicacion.BaseId (obligatoria para botiquines).

    /// <summary>Vehículo al que va asignado (casi siempre).</summary>
    public Guid? VehiculoAsignadoId { get; set; }
    public Vehiculo? VehiculoAsignado { get; set; }
    /// <summary>El botiquín va siempre en ese vehículo.</summary>
    public bool AsignacionPermanente { get; set; }
    /// <summary>Detalle libre, p. ej. "armario 2".</summary>
    public string? UbicacionDetalle { get; set; }

    public bool TieneAmpulario { get; set; }
    public bool TieneDesa { get; set; }
    public DateOnly? ProximaRevision { get; set; }

    public List<Compartimento> Compartimentos { get; set; } = [];
    public List<RevisionBotiquin> Revisiones { get; set; } = [];
    public List<AsignacionBotiquin> HistorialAsignaciones { get; set; } = [];
}

public class Compartimento : EntidadDeAsamblea
{
    public Guid BotiquinId { get; set; }
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public List<MaterialPrevisto> Material { get; set; } = [];
}

/// <summary>Material que debería haber en un compartimento.</summary>
public class MaterialPrevisto : EntidadDeAsamblea
{
    public Guid CompartimentoId { get; set; }
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public decimal CantidadPrevista { get; set; }
}

/// <summary>Historial: en qué vehículo estuvo cada botiquín y cuándo.</summary>
public class AsignacionBotiquin : EntidadDeAsamblea
{
    public Guid BotiquinId { get; set; }
    public Guid VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public DateTimeOffset Desde { get; set; }
    public DateTimeOffset? Hasta { get; set; }
}

public class RevisionBotiquin : EntidadDeAsamblea
{
    public Guid BotiquinId { get; set; }
    public Botiquin? Botiquin { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public Guid? RevisadoPorId { get; set; }
    public Usuario? RevisadoPor { get; set; }
    public EstadoBotiquin Resultado { get; set; }
    public string? Observaciones { get; set; }
    public List<LineaRevision> Lineas { get; set; } = [];
}

public class RevisionVehiculo : EntidadDeAsamblea
{
    public Guid VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public Guid? RevisadoPorId { get; set; }
    public Usuario? RevisadoPor { get; set; }
    public string? Observaciones { get; set; }
    public List<LineaRevision> Lineas { get; set; } = [];
}

/// <summary>Línea de una revisión (de botiquín o de vehículo).</summary>
public class LineaRevision : EntidadDeAsamblea
{
    public Guid? RevisionBotiquinId { get; set; }
    public Guid? RevisionVehiculoId { get; set; }
    public Guid ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public decimal CantidadPrevista { get; set; }
    public decimal CantidadEncontrada { get; set; }
    public decimal CantidadRepuesta { get; set; }
    public decimal CantidadCaducada { get; set; }

    public decimal Faltan => Math.Max(0, CantidadPrevista - CantidadEncontrada - CantidadRepuesta);
}
