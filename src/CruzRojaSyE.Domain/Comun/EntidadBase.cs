namespace CruzRojaSyE.Domain.Comun;

/// <summary>
/// Campos comunes a todas las entidades. El Id se genera en el cliente para poder
/// crear registros sin conexión y sincronizarlos después.
/// </summary>
public abstract class EntidadBase
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset FechaActualizacion { get; set; }
    public Guid? CreadoPorId { get; set; }

    /// <summary>Borrado lógico: necesario para sincronizar dispositivos sin conexión.</summary>
    public bool Eliminado { get; set; }
}

/// <summary>
/// Entidad cuyos datos pertenecen a una asamblea. La capa de datos filtra
/// automáticamente por la asamblea del usuario y rellena este campo al guardar.
/// </summary>
public interface IPerteneceAsamblea
{
    Guid AsambleaId { get; set; }
}

public abstract class EntidadDeAsamblea : EntidadBase, IPerteneceAsamblea
{
    public Guid AsambleaId { get; set; }
}

public readonly record struct Coordenada(double Latitud, double Longitud);
