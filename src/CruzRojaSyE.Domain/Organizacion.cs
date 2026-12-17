using CruzRojaSyE.Domain.Comun;

namespace CruzRojaSyE.Domain;

public class Asamblea : EntidadBase
{
    public required string Nombre { get; set; }
    public string? Provincia { get; set; }
    public bool Activa { get; set; } = true;
}

/// <summary>Base o destacamento.</summary>
public class Base : EntidadDeAsamblea
{
    public required string Nombre { get; set; }
    public required string Direccion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Horario { get; set; }
    public string? ZonaCobertura { get; set; }
    public string? Notas { get; set; }

    public Guid? ResponsableId { get; set; }
    public Usuario? Responsable { get; set; }
}

/// <summary>
/// Perfil de una persona usuaria. Las credenciales (contraseña, roles) las gestiona
/// ASP.NET Core Identity en la API, con el mismo Id.
/// </summary>
public class Usuario : EntidadDeAsamblea
{
    public required string Email { get; set; }
    public required string NombreCompleto { get; set; }
    public string? Telefono { get; set; }
    public TipoProfesional TipoProfesional { get; set; } = TipoProfesional.Voluntario;

    /// <summary>Obligatorio solo para médico, enfermero y farmacéutico.</summary>
    public string? NumeroColegiado { get; set; }

    public Guid? BaseId { get; set; }
    public Base? Base { get; set; }

    /// <summary>Dar de baja sin perder el historial.</summary>
    public bool Activo { get; set; } = true;

    public List<PreferenciaNotificacion> PreferenciasNotificacion { get; set; } = [];

    public static bool RequiereColegiado(TipoProfesional tipo) =>
        tipo is TipoProfesional.Medico or TipoProfesional.Enfermero or TipoProfesional.Farmaceutico;
}

/// <summary>Catálogo compartido: Cruz Roja, Policía Local, Guardia Civil, Bomberos, SAMU…</summary>
public class Organizacion : EntidadBase
{
    public required string Nombre { get; set; }
    public string? Codigo { get; set; }
    public string Color { get; set; } = "#DC143C";
    public string? Icono { get; set; }
}
