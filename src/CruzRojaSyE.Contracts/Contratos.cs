using System.ComponentModel.DataAnnotations;
using CruzRojaSyE.Domain;

namespace CruzRojaSyE.Contracts;

// Contratos (DTO) compartidos entre la API y las apps cliente.

// --- Autenticación ---

public record LoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required] string Password);

public record TokenResponse(string AccessToken, long ExpiresIn, string RefreshToken);

public record RefreshRequest([property: Required] string RefreshToken);

public record UsuarioActualDto(
    Guid Id,
    string Email,
    string NombreCompleto,
    TipoProfesional TipoProfesional,
    string Rol,
    Guid AsambleaId,
    string AsambleaNombre);

// --- Usuarios ---

public record UsuarioDto(
    Guid Id,
    string Email,
    string NombreCompleto,
    string? Telefono,
    TipoProfesional TipoProfesional,
    string? NumeroColegiado,
    string Rol,
    Guid? BaseId,
    bool Activo);

public record CrearUsuarioRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required, StringLength(200)] string NombreCompleto,
    string? Telefono,
    TipoProfesional TipoProfesional,
    string? NumeroColegiado,
    [property: Required] string Rol,
    Guid? BaseId,
    [property: Required, MinLength(8)] string PasswordInicial);

// --- Productos ---

public record ProductoDto(
    Guid Id,
    string Nombre,
    TipoProducto Tipo,
    string? Descripcion,
    string? CodigoNacional,
    string? CodigoBarras,
    string? PrincipioActivo,
    string? Presentacion,
    string? Fabricante,
    UnidadMedida UnidadMedida,
    Guid? CategoriaId,
    string? CategoriaNombre,
    decimal? StockMinimoGeneral,
    bool RequiereFrio,
    bool EsCatalogoComun,
    IReadOnlyList<string> CodigosAlternativos);

public record GuardarProductoRequest(
    [property: Required, StringLength(200)] string Nombre,
    TipoProducto Tipo,
    string? Descripcion,
    string? CodigoNacional,
    string? CodigoBarras,
    string? PrincipioActivo,
    string? Presentacion,
    string? Fabricante,
    UnidadMedida UnidadMedida,
    Guid? CategoriaId,
    decimal? StockMinimoGeneral,
    bool RequiereFrio,
    IReadOnlyList<string>? CodigosAlternativos);

public record CategoriaDto(Guid Id, string Nombre);

// --- Ubicaciones y stock ---

public record UbicacionDto(Guid Id, string Nombre, TipoUbicacion Tipo, string? Detalle);

public record ItemStockDto(
    Guid Id,
    Guid ProductoId,
    string ProductoNombre,
    UnidadMedida UnidadMedida,
    Guid UbicacionId,
    string UbicacionNombre,
    TipoUbicacion UbicacionTipo,
    string? NumeroLote,
    string? NumeroSerie,
    DateOnly? FechaCaducidad,
    decimal Cantidad,
    EstadoStock Estado);

public record CrearMovimientoRequest(
    TipoMovimiento Tipo,
    Guid ProductoId,
    decimal Cantidad,
    Guid? OrigenUbicacionId,
    Guid? DestinoUbicacionId,
    string? NumeroLote,
    string? NumeroSerie,
    DateOnly? FechaCaducidad,
    string? Procedencia,
    string? Motivo,
    string? Observaciones,
    bool AjustePositivo = false,
    Guid? AtencionId = null);

public record MovimientoDto(
    Guid Id,
    TipoMovimiento Tipo,
    Guid ProductoId,
    string ProductoNombre,
    decimal Cantidad,
    string? Origen,
    string? Destino,
    string? NumeroLote,
    DateOnly? FechaCaducidad,
    string? Motivo,
    DateTimeOffset Fecha);

// --- Panel principal ---

public record AlertaStockDto(
    Guid ProductoId,
    string ProductoNombre,
    string UbicacionNombre,
    string? NumeroLote,
    DateOnly? FechaCaducidad,
    decimal Cantidad,
    EstadoStock Estado);

public record StockBajoDto(Guid ProductoId, string ProductoNombre, decimal Total, decimal Minimo);

public record ResumenPanelDto(
    int TotalProductos,
    int ProximosACaducar,
    int Caducados,
    int ProductosStockBajo,
    int VehiculosOperativos,
    int VehiculosTotales,
    int ServiciosProximos,
    IReadOnlyList<AlertaStockDto> AlertasCaducidad,
    IReadOnlyList<StockBajoDto> StockBajo);
