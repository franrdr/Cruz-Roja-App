namespace CruzRojaSyE.Domain;

// --- Personas ---

/// <summary>Formación del usuario: qué puede hacer clínicamente.</summary>
public enum TipoProfesional
{
    Voluntario,
    Tes,          // Técnico en Emergencias Sanitarias
    Enfermero,
    Medico,
    Farmaceutico,
}

/// <summary>Permisos dentro de la app. Se guardan como roles de Identity.</summary>
public static class Roles
{
    public const string AdministradorGlobal = nameof(AdministradorGlobal);
    public const string Gestor = nameof(Gestor);
    public const string Autorizado = nameof(Autorizado);
    public const string Basico = nameof(Basico);

    public static readonly string[] Todos = [AdministradorGlobal, Gestor, Autorizado, Basico];
}

// --- Servicios ---

public enum TipoServicio
{
    /// <summary>Dispositivo de riesgo previsible (eventos, conciertos, pruebas deportivas…) con varias unidades.</summary>
    Preventivo,
    /// <summary>Turno de guardia para atender urgencias.</summary>
    Guardia,
}

public enum TipoActividad { Asistencia, Formacion, Evento, Ejercicio, Mantenimiento, Reunion, Otro }

public enum EstadoPlanificacion { Planificado, EnCurso, Completado, Cancelado }

public enum TipoRecurso { Personal, Vehiculo, Dotacion, Otro }

public enum TipoUnidadMapa { Ambulancia, Uvr, Personal, PuestoFijo, VehiculoApoyo, Otro }

// --- Asistencia ---

public enum Sexo { Mujer, Hombre, NoBinario }

// --- Inventario ---

public enum TipoProducto { Medicamento, MaterialSanitario, Inventario, Equipos }

public enum UnidadMedida { Unidades, Cajas, Frascos, Ampollas, Comprimidos, Ml, Gr }

public enum TipoMovimiento
{
    /// <summary>Llega material de fuera (proveedor, donación…).</summary>
    Entrada,
    /// <summary>Consumo: sale del stock (p. ej. usado en una atención).</summary>
    Salida,
    /// <summary>Pasa de una ubicación a otra (almacén → vehículo, almacén → botiquín…).</summary>
    Transferencia,
    /// <summary>Corrección de inventario (positiva o negativa).</summary>
    Ajuste,
    /// <summary>Retirada definitiva (caducado, roto…).</summary>
    Baja,
}

public enum EstadoStock { Disponible, ProximoCaducar, Caducado, Retirado }

public enum TipoUbicacion { Almacen, Vehiculo, Botiquin, Nevera }

public enum TipoBotiquin { Basico, Avanzado, Emergencias, Portatil }

public enum EstadoBotiquin { Completo, RevisionPendiente, Incompleto }

public enum TipoVehiculo
{
    AmbulanciaSvb,
    AmbulanciaSva,
    Logistico,
    IntervencionRapida,
    Rescate,
    TransporteAdaptado,
    Transporte,
}

public enum EstadoVehiculo { Operativo, EnMantenimiento, FueraServicio }

// --- Notificaciones ---

public enum TipoNotificacion
{
    AtencionRegistrada,
    General,
    Sistema,
    Caducidad,
    StockBajo,
    RevisionVehiculo,
    RevisionBotiquin,
    TemperaturaFueraRango,
}

[Flags]
public enum CanalNotificacion
{
    Ninguno = 0,
    App = 1,
    Push = 2,
    Email = 4,
}
