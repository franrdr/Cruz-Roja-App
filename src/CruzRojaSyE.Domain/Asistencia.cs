using CruzRojaSyE.Domain.Comun;

namespace CruzRojaSyE.Domain;

/// <summary>
/// Parte de atención (mismo formato para preventivos y guardias).
/// Contiene datos de salud: categoría especial según el RGPD.
/// </summary>
public class PacienteAtencion : EntidadDeAsamblea
{
    public Guid ServicioId { get; set; }
    public Servicio? Servicio { get; set; }
    public string? NumExpediente { get; set; }
    public DateTimeOffset FechaHoraAtencion { get; set; }

    // Filiación
    public string? Nombre { get; set; }
    public string? Apellidos { get; set; }
    public string? Dni { get; set; }
    public DateOnly? FechaNacimiento { get; set; }
    /// <summary>Solo si no se conoce la fecha de nacimiento.</summary>
    public int? EdadEstimada { get; set; }
    public Sexo? Sexo { get; set; }
    public string? Direccion { get; set; }
    public string? CodigoPostal { get; set; }
    public string? Municipio { get; set; }
    public string? Provincia { get; set; }

    // Clínica
    public List<Sintoma> Sintomas { get; set; } = [];
    public string? DescripcionSintomas { get; set; }
    public List<TomaConstantes> Constantes { get; set; } = [];
    public string? Alergias { get; set; }
    public string? Observaciones { get; set; }
    public string? Comentarios { get; set; }

    // Quién atiende
    public Guid? AsistidoPorId { get; set; }
    public Usuario? AsistidoPor { get; set; }
    /// <summary>Para personal externo que no es usuario de la app.</summary>
    public string? AsistidoPorTexto { get; set; }
    public string? NumColegiado { get; set; }

    // Transferencia
    public bool TransferidoAmbulancia { get; set; }
    public string? TransferidoPor { get; set; }
    public DateTimeOffset? HoraTransferencia { get; set; }
    public string? NumExpedienteTransferencia { get; set; }

    /// <summary>Ruta interna (cifrada) de la foto del parte en papel. Nunca una URL pública.</summary>
    public string? FotoParteRuta { get; set; }

    /// <summary>Edad a una fecha: calculada si hay fecha de nacimiento; si no, la estimada.</summary>
    public int? EdadEn(DateOnly fecha)
    {
        if (FechaNacimiento is not { } nac) return EdadEstimada;
        var edad = fecha.Year - nac.Year;
        if (fecha < nac.AddYears(edad)) edad--;
        return edad;
    }
}

/// <summary>Una toma de constantes vitales (puede haber varias por atención).</summary>
public class TomaConstantes : EntidadDeAsamblea
{
    public Guid AtencionId { get; set; }
    public DateTimeOffset Hora { get; set; }
    public int? Pulso { get; set; }
    public int? FrecuenciaRespiratoria { get; set; }
    public int? TensionSistolica { get; set; }
    public int? TensionDiastolica { get; set; }
    public int? SaturacionO2 { get; set; }
    public int? Glucemia { get; set; }
    public decimal? Temperatura { get; set; }
}

/// <summary>Catálogo compartido de síntomas (heridas, intoxicación, cardiaco…).</summary>
public class Sintoma : EntidadBase
{
    public required string Nombre { get; set; }
    public int Orden { get; set; }
}
