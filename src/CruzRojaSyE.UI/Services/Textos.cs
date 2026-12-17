using CruzRojaSyE.Domain;

namespace CruzRojaSyE.UI.Services;

/// <summary>Nombres de los valores para mostrar en pantalla.</summary>
public static class Textos
{
    public static string Nombre(TipoProducto t) => t switch
    {
        TipoProducto.Medicamento => "Medicamento",
        TipoProducto.MaterialSanitario => "Material sanitario",
        TipoProducto.Inventario => "Inventario",
        TipoProducto.Equipos => "Equipos",
        _ => t.ToString(),
    };

    public static string Nombre(UnidadMedida u) => u switch
    {
        UnidadMedida.Unidades => "uds.",
        UnidadMedida.Cajas => "cajas",
        UnidadMedida.Frascos => "frascos",
        UnidadMedida.Ampollas => "ampollas",
        UnidadMedida.Comprimidos => "comp.",
        UnidadMedida.Ml => "ml",
        UnidadMedida.Gr => "g",
        _ => u.ToString(),
    };

    public static string Nombre(EstadoStock e) => e switch
    {
        EstadoStock.Disponible => "Disponible",
        EstadoStock.ProximoCaducar => "Próximo a caducar",
        EstadoStock.Caducado => "Caducado",
        EstadoStock.Retirado => "Retirado",
        _ => e.ToString(),
    };

    public static string Clase(EstadoStock e) => e switch
    {
        EstadoStock.Disponible => "etiqueta-ok",
        EstadoStock.ProximoCaducar => "etiqueta-aviso",
        EstadoStock.Caducado => "etiqueta-peligro",
        _ => "etiqueta-neutra",
    };

    public static string Nombre(TipoUbicacion t) => t switch
    {
        TipoUbicacion.Almacen => "Almacén",
        TipoUbicacion.Vehiculo => "Vehículo",
        TipoUbicacion.Botiquin => "Botiquín",
        TipoUbicacion.Nevera => "Nevera",
        _ => t.ToString(),
    };

    public static string Nombre(TipoMovimiento t) => t switch
    {
        TipoMovimiento.Entrada => "Entrada",
        TipoMovimiento.Salida => "Salida",
        TipoMovimiento.Transferencia => "Transferencia",
        TipoMovimiento.Ajuste => "Ajuste",
        TipoMovimiento.Baja => "Baja",
        _ => t.ToString(),
    };

    public static string Nombre(TipoProfesional t) => t switch
    {
        TipoProfesional.Voluntario => "Voluntario/a",
        TipoProfesional.Tes => "TES",
        TipoProfesional.Enfermero => "Enfermero/a",
        TipoProfesional.Medico => "Médico/a",
        TipoProfesional.Farmaceutico => "Farmacéutico/a",
        _ => t.ToString(),
    };

    public static string NombreRol(string rol) => rol switch
    {
        Roles.AdministradorGlobal => "Administrador",
        Roles.Gestor => "Gestor",
        Roles.Autorizado => "Autorizado",
        _ => "Básico",
    };

    public static string Fecha(DateOnly? f) => f?.ToString("dd/MM/yyyy") ?? "—";

    public static string Cantidad(decimal c) => c.ToString("0.##");
}
