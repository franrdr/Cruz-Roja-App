using CruzRojaSyE.Domain.Comun;

namespace CruzRojaSyE.Domain;

/// <summary>
/// Contenido de una notificación. No incluye datos de pacientes: enlaza a la entidad
/// y solo quien tenga permiso ve el detalle al abrirla.
/// </summary>
public class Notificacion : EntidadDeAsamblea
{
    public TipoNotificacion Tipo { get; set; }
    public required string Titulo { get; set; }
    public required string Mensaje { get; set; }
    public Guid? ServicioId { get; set; }
    public Guid? AtencionId { get; set; }
    /// <summary>Ruta de la pantalla a abrir, p. ej. "/almacen/stock/{id}".</summary>
    public string? Enlace { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public List<NotificacionDestinatario> Destinatarios { get; set; } = [];
}

/// <summary>Estado de lectura por persona (en Base44 era un campo único compartido).</summary>
public class NotificacionDestinatario : EntidadDeAsamblea
{
    public Guid NotificacionId { get; set; }
    public Notificacion? Notificacion { get; set; }
    public Guid UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public bool Leida { get; set; }
    public DateTimeOffset? FechaLectura { get; set; }
}

public class PreferenciaNotificacion : EntidadDeAsamblea
{
    public Guid UsuarioId { get; set; }
    public TipoNotificacion Tipo { get; set; }
    public bool Activa { get; set; } = true;
    public CanalNotificacion Canales { get; set; } = CanalNotificacion.App | CanalNotificacion.Push;
    /// <summary>Para avisos de caducidad.</summary>
    public int? DiasAnticipacion { get; set; }
}
