using CruzRojaSyE.Domain.Comun;

namespace CruzRojaSyE.Domain;

/// <summary>Campos comunes a servicios y actividades.</summary>
public abstract class EventoPlanificado : EntidadDeAsamblea
{
    public required string Titulo { get; set; }
    public string? Descripcion { get; set; }
    public DateTimeOffset FechaInicio { get; set; }
    public DateTimeOffset? FechaFin { get; set; }
    public string? Ubicacion { get; set; }
    public Guid? ResponsableId { get; set; }
    public Usuario? Responsable { get; set; }
    public EstadoPlanificacion Estado { get; set; } = EstadoPlanificacion.Planificado;
    public string? Observaciones { get; set; }
}

/// <summary>Servicio preventivo o guardia.</summary>
public class Servicio : EventoPlanificado
{
    public TipoServicio Tipo { get; set; }

    /// <summary>Código para el acceso rápido de las unidades en el terreno.</summary>
    public string? CodigoAcceso { get; set; }

    public List<RecursoServicio> Recursos { get; set; } = [];
    public List<RutaServicio> Rutas { get; set; } = [];
    public List<PuntoMapaServicio> Puntos { get; set; } = [];
    public List<PacienteAtencion> Atenciones { get; set; } = [];
}

public class Actividad : EventoPlanificado
{
    public TipoActividad Tipo { get; set; }
    public int? Participantes { get; set; }
    public string? MaterialUtilizado { get; set; }
    public List<Vehiculo> VehiculosUtilizados { get; set; } = [];
}

/// <summary>Personal, vehículo o dotación asignado a un servicio (propio o de otra organización).</summary>
public class RecursoServicio : EntidadDeAsamblea
{
    public Guid ServicioId { get; set; }
    public Servicio? Servicio { get; set; }
    public TipoRecurso Tipo { get; set; }
    public Guid OrganizacionId { get; set; }
    public Organizacion? Organizacion { get; set; }

    /// <summary>Si el recurso es un vehículo propio.</summary>
    public Guid? VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }

    /// <summary>Si el recurso es una persona usuaria de la app.</summary>
    public Guid? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public required string Nombre { get; set; }
    /// <summary>DNI, matrícula o nº de serie. Dato protegido.</summary>
    public string? Identificacion { get; set; }
    public string? RolFuncion { get; set; }
    public int Cantidad { get; set; } = 1;
    public string? Descripcion { get; set; }
}

public class RutaServicio : EntidadDeAsamblea
{
    public Guid ServicioId { get; set; }
    public Servicio? Servicio { get; set; }
    public string? Nombre { get; set; }
    public List<Coordenada> Puntos { get; set; } = [];
    public string Color { get; set; } = "#F23E5C";
}

/// <summary>Posición prevista de una unidad en el mapa de un servicio.</summary>
public class PuntoMapaServicio : EntidadDeAsamblea
{
    public Guid ServicioId { get; set; }
    public Servicio? Servicio { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public string? Nombre { get; set; }
    public TipoUnidadMapa TipoUnidad { get; set; }
    public Guid OrganizacionId { get; set; }
    public Organizacion? Organizacion { get; set; }
    public Guid? RecursoServicioId { get; set; }
    public RecursoServicio? RecursoServicio { get; set; }
    public string? Descripcion { get; set; }
}

/// <summary>Última posición conocida de cada dispositivo (para pintar el mapa rápido).</summary>
public class PosicionActual : EntidadDeAsamblea
{
    public required string DispositivoId { get; set; }
    public Guid? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public Guid? ServicioId { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public double? PrecisionMetros { get; set; }
    public DateTimeOffset Fecha { get; set; }
}

/// <summary>Recorrido: solo inserción, con caducidad configurable.</summary>
public class PosicionHistorico : EntidadDeAsamblea
{
    public required string DispositivoId { get; set; }
    public Guid? UsuarioId { get; set; }
    public Guid? ServicioId { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public double? PrecisionMetros { get; set; }
    public DateTimeOffset Fecha { get; set; }
}
