# Modelo de datos — propuesta para la versión C# (.NET)

Este documento traduce las 17 entidades de la app preliminar de Base44 (guardadas tal cual en
[`docs/base44/entities`](base44/entities)) al modelo que usará la nueva aplicación en C#.

**Estado:** borrador para revisión. Las decisiones tomadas están en
[Decisiones](#decisiones); quedan algunas [preguntas abiertas](#preguntas-abiertas).

**Objetivo de la app:** gestionar el almacén de medicamentos y productos sanitarios del
departamento de **Socorros y Emergencias** y los **servicios** de ese departamento
(preventivos y guardias). Primer usuario: Cruz Roja Noia; preparada para más asambleas.

## Principios

1. **Relaciones reales, no texto.** Donde Base44 guardaba un nombre o un ID en texto
   (`responsable`, `base`, `vehiculo_id`…), se usa una clave foránea a la entidad.
2. **Sin datos copiados.** Se eliminan los campos "cacheados" (`producto_nombre`,
   `ubicacion_nombre`, `servicio_titulo`…): se obtienen por la relación.
3. **Lo que depende de la fecha se calcula.** `estado` de caducidad, edad del paciente,
   `personal_total` de una base… no se guardan.
4. **Historial en vez de sobrescribir.** Revisiones, posiciones GPS y lecturas se guardan como
   registros nuevos, no machacando el anterior.
5. **El stock solo cambia mediante `Movimiento`**, en una transacción, y los movimientos son
   inmutables (los errores se corrigen con un `ajuste`).
6. **Catálogos editables** en lugar de listas fijas en el código cuando el usuario querrá
   ampliarlas (organizaciones, categorías, roles de función, síntomas).
7. **Privacidad (RGPD) desde el diseño** para los datos de salud y DNI.

## Multi-asamblea

**`Asamblea`** *(nuevo)* — `Nombre` (p. ej. "Cruz Roja Noia"), `Provincia`, `Activa`.

- Las entidades operativas (bases, usuarios, vehículos, botiquines, almacenes, stock,
  movimientos, servicios, actividades, atenciones, notificaciones…) llevan `AsambleaId`.
- Un filtro global en la capa de datos hace que **cada usuario solo vea los datos de su
  asamblea**; un rol `AdministradorGlobal` puede gestionar varias.
- El **catálogo de productos** (`Producto`, `CodigoBarras`, `CategoriaProducto`) y los
  catálogos generales (`Organizacion`, `Sintoma`) son **compartidos** entre asambleas: el CN
  de un medicamento es el mismo en todas. Cada asamblea puede añadir los suyos.

## Campos comunes (`EntidadBase`)

Toda entidad hereda de:

| Campo | Tipo | Notas |
|---|---|---|
| `Id` | `Guid` | Generado en el cliente, permite crear registros sin conexión |
| `FechaCreacion` | `DateTimeOffset` | |
| `FechaActualizacion` | `DateTimeOffset` | |
| `CreadoPorId` | `Guid?` → `Usuario` | |
| `Eliminado` | `bool` | Borrado lógico (necesario para sincronizar offline) |

## Diagrama de relaciones

```mermaid
erDiagram
    Asamblea ||--o{ Base : "tiene"
    Asamblea ||--o{ Usuario : "miembros"
    Asamblea ||--o{ Servicio : "organiza"
    Base ||--o{ Usuario : "pertenecen"
    Base ||--o{ Vehiculo : "asignados"
    Base ||--o{ Almacen : "tiene"

    Servicio ||--o{ RecursoServicio : "recursos"
    Servicio ||--o{ RutaServicio : "rutas"
    Servicio ||--o{ PuntoMapaServicio : "puntos"
    Servicio ||--o{ PacienteAtencion : "atenciones"
    Servicio ||--o{ PosicionDispositivo : "seguimiento"
    RecursoServicio }o--o| Vehiculo : "si es de CR"
    RecursoServicio }o--o| Usuario : "si es de CR"
    RecursoServicio }o--|| Organizacion : ""
    PuntoMapaServicio }o--|| Organizacion : ""
    PuntoMapaServicio }o--o| RecursoServicio : "unidad en el punto"

    Actividad }o--o{ Vehiculo : "utiliza"

    PacienteAtencion ||--o{ TomaConstantes : "constantes"
    PacienteAtencion }o--o{ Sintoma : "síntomas"
    PacienteAtencion ||--o{ Movimiento : "material usado"

    Producto ||--o{ CodigoBarras : "códigos alternativos"
    Producto ||--o{ ItemStock : "stock por lote/ubicación"
    Producto ||--o{ Movimiento : ""
    Producto }o--|| CategoriaProducto : ""

    Ubicacion ||--o{ ItemStock : "contiene"
    Ubicacion ||--o{ LecturaAmbiental : "lecturas"
    Vehiculo ||--|| Ubicacion : "es"
    Botiquin ||--|| Ubicacion : "es"
    Almacen ||--|| Ubicacion : "es"

    Botiquin }o--|| Base : "se guarda en"
    Botiquin }o--o| Vehiculo : "asignado a"
    Botiquin ||--o{ Compartimento : ""
    Botiquin ||--o{ RevisionBotiquin : "historial"
    Compartimento ||--o{ MaterialPrevisto : ""
    MaterialPrevisto }o--|| Producto : ""
    Vehiculo ||--o{ RevisionVehiculo : "historial"

    Notificacion ||--o{ NotificacionDestinatario : ""
    NotificacionDestinatario }o--|| Usuario : ""
    Usuario ||--o{ PreferenciaNotificacion : ""
```

## Entidades por área

### 1. Organización y personas

**`Usuario`** (antes `User`)
- `Email`, `NombreCompleto`, `Telefono`
- `AsambleaId` → `Asamblea`
- `TipoProfesional`: Medico, Enfermero, Farmaceutico, Tes (Técnico en Emergencias Sanitarias — el antiguo `tecnico`), Voluntario
- Inicio de sesión con **usuario y contraseña** (ASP.NET Core Identity), con recuperación de contraseña por email; se podrá añadir Microsoft Entra ID más adelante sin cambiar el modelo
- `Rol` (permisos en la app): Gestor, Autorizado, Basico — sustituye a `nivel_permiso` y al `role` admin/user de Base44
- `NumeroColegiado` — **obligatorio solo** para Medico/Enfermero/Farmaceutico (en Base44 era obligatorio para todos)
- `BaseId` → `Base` *(nuevo)*
- `Activo` *(nuevo: dar de baja sin perder historial)*
- Las 6 preferencias `alertas_*` / `dias_alerta_caducidad` / `notificaciones_email` pasan a `PreferenciaNotificacion`

**`Base`**
- `Nombre`, `Direccion`, `Latitud`/`Longitud` *(nuevo)*, `Telefono`, `Email`, `Horario`, `ZonaCobertura`, `Notas`
- `ResponsableId` → `Usuario`
- ~~`personal_total`~~ → se calcula contando usuarios activos de la base

**`Organizacion`** *(nuevo catálogo)* — Cruz Roja, Policía Local, Policía Nacional, Guardia Civil,
GES, Bomberos, Protección Civil, SAMU, Otra… + `Color`/`Icono` para el mapa. Sustituye la lista
repetida en `RecursoServicio` y `PuntoMapaServicio`.

### 2. Servicios y actividades

`Servicio` y `Actividad` comparten casi todos los campos → clase base abstracta **`EventoPlanificado`**:
`Titulo`, `Descripcion`, `FechaInicio`, `FechaFin`, `Ubicacion`, `ResponsableId` → `Usuario`,
`Estado` (Planificado, EnCurso, Completado, Cancelado — unificado; en Base44 uno era masculino y otro femenino), `Observaciones`.

**`Servicio`** : EventoPlanificado
- `Tipo`:
  - **Preventivo** — dispositivo de riesgo previsible (eventos, conciertos, pruebas deportivas…) con **varias unidades** asignadas, entre ellas ambulancias. Usa recursos, mapa, rutas, puntos y seguimiento GPS.
  - **Guardia** (antes `ambulancia`) — turno de guardia para atender urgencias, normalmente una unidad con su dotación. Usa recursos y atenciones; el mapa es opcional.
- `CodigoAcceso` *(nuevo: para el acceso rápido de unidades por código/QR — pantalla `AccesoUnidades`)*
- ~~`vehiculo_id`~~, ~~`personal_asignado`~~ → sustituidos por `RecursoServicio`

**`Actividad`** : EventoPlanificado
- `Tipo`: Asistencia, Formacion, Evento, Ejercicio, Mantenimiento, Reunion, Otro
- `Participantes`, `MaterialUtilizado`
- `vehiculos_utilizados` → relación N:M con `Vehiculo`

**`RecursoServicio`**
- `ServicioId`, `Tipo` (Personal, Vehiculo, Dotacion, Otro), `OrganizacionId`
- `VehiculoId?` / `UsuarioId?` — si es un recurso propio de Cruz Roja, se enlaza
- `Nombre`, `Identificacion` (DNI/matrícula/nº serie — **dato protegido**), `RolFuncion`, `Cantidad`, `Descripcion`

**`RutaServicio`** — `ServicioId`, `Nombre`, `Color`, `Puntos: List<Coordenada>` (en Base44 eran textos `"lat,lng"`)

**`PuntoMapaServicio`** — `ServicioId`, `Latitud`, `Longitud`, `Nombre`,
`TipoUnidad` (Ambulancia, Uvr, Personal, PuestoFijo, VehiculoApoyo, Otro), `OrganizacionId`,
`RecursoServicioId?` *(nuevo)*, `Descripcion`

**`PosicionDispositivo`** — se divide en dos:
- `PosicionActual` (una fila por dispositivo, para pintar el mapa rápido): `DispositivoId`, `UsuarioId`, `ServicioId?`, `Latitud`, `Longitud`, `Precision`, `Fecha`
- `PosicionHistorico` (recorrido): mismas columnas, solo inserción, con caducidad configurable

### 3. Asistencia sanitaria — ⚠️ datos de categoría especial (RGPD)

**`PacienteAtencion`**
- `ServicioId`, `NumExpediente`, `FechaHoraAtencion` *(nuevo)*
- Filiación: `Nombre`, `Apellidos`, `Dni`, `FechaNacimiento`, `EdadEstimada` (solo si no se conoce la fecha), `Sexo` (M, H, NB), `Direccion`, `Cp`, `Municipio`, `Provincia`
- `Sintomas` → N:M con catálogo `Sintoma` (sustituye a los 10 booleanos `sintoma_*`) + `DescripcionSintomas`
- `Alergias`, `Observaciones`, `Comentarios`
- `AsistidoPorId` → `Usuario` (+ `AsistidoPorTexto` y `NumColegiado` para personal externo)
- Transferencia: `TransferidoAmbulancia`, `TransferidoPor`, `HoraTransferencia` (`DateTimeOffset`, en Base44 era texto), `NumExpedienteTransferencia`
- `FotoParte` → archivo cifrado (no URL pública)
- `material_utilizado` → `Movimiento`s de tipo salida enlazados a la atención (descuenta stock)

**`TomaConstantes`** *(nuevo — varias tomas por atención)*: `AtencionId`, `Hora`, `Pulso`,
`FrecuenciaRespiratoria`, `TensionSistolica`, `TensionDiastolica`, `SaturacionO2`, `Glucemia`, `Temperatura`

Medidas: cifrado en dispositivo y servidor, acceso por rol, registro de accesos (auditoría),
plazo de conservación configurable, nunca datos del paciente en notificaciones push.

### 4. Inventario

**`Producto`**
- `Nombre`, `Tipo` (Medicamento, MaterialSanitario, Inventario, Equipos), `Descripcion`
- `CodigoNacional`, `CodigoBarras` (principal), `PrincipioActivo`, `Presentacion`, `Fabricante`
- `UnidadMedida` (Unidades, Cajas, Frascos, Ampollas, Comprimidos, Ml, Gr)
- `CategoriaId` → catálogo `CategoriaProducto` (antes lista fija)
- `StockMinimoGeneral`, `RequiereFrio`
- `StockMinimoUbicacion` *(nuevo, opcional)*: mínimo por almacén/vehículo/botiquín

**`CodigoBarras`** (antes `Sinonimo`) — `ProductoId`, `Codigo`. Códigos alternativos del mismo
producto (otro fabricante/presentación). ~~`producto_nombre`~~ eliminado (era una copia).
Al escanear, se busca primero en `Producto.CodigoBarras` y luego aquí. Se añade lectura de
**DataMatrix** de medicamentos (CN + lote + caducidad + nº serie).

**`Ubicacion`** *(nuevo, abstracción)* — todo sitio que guarda stock: `Almacen`, `Vehiculo`,
`Botiquin` y `Nevera` *(nuevo)*. Sustituye las parejas `ubicacion_tipo` + `ubicacion_id` por una
sola clave foránea validada.

**`ItemStock`** — `ProductoId`, `UbicacionId`, `NumeroLote`, `NumeroSerie`, `FechaCaducidad`,
`Cantidad`, `FechaEntrada`, `Retirado` (bool)
- ~~`ubicacion_nombre`~~ eliminado
- `Estado` **calculado**: Disponible / ProximoCaducar (según días configurables) / Caducado / Retirado
- `Cantidad` no se edita a mano: solo cambia vía `Movimiento`

**`Movimiento`** (inmutable)
- `ProductoId`, `ItemStockId?` (lote concreto), `Tipo` (Entrada, Salida, Transferencia, Ajuste, Baja, Revision)
- `OrigenUbicacionId?` / `ProveedorId?`, `DestinoUbicacionId?` (null = baja)
- `Cantidad`, `NumeroLote`, `NumeroSerie`, `Motivo`, `AutorizadoPorId` → `Usuario`, `Observaciones`
- `AtencionId?`, `RevisionId?` *(nuevo: de dónde viene el consumo)*
- Al hacer una salida se sugiere el lote que caduca antes (FEFO)

### 5. Botiquines y vehículos

**`Botiquin`** (es una `Ubicacion`)
- `Nombre`, `Tipo` (Basico, Avanzado, Emergencias, Portatil), `ResponsableId`
- `BaseId` → `Base` (obligatorio): donde se guarda
- `VehiculoAsignadoId?` → `Vehiculo`: vehículo al que va asignado (casi siempre)
- `AsignacionPermanente` (bool): el botiquín vive siempre en ese vehículo
- `UbicacionDetalle` (texto opcional, p. ej. "armario 2")
- El historial de asignaciones a vehículos se guarda para saber dónde estaba cada botiquín en cada servicio
- `TieneAmpulario`, `TieneDesa` (antes array `organizacion`)
- `ProximaRevision`; `Estado` **calculado** a partir de la última revisión y del stock real vs previsto
- `Compartimento` *(entidad)*: `BotiquinId`, `Nombre`, `Descripcion`, `Orden`
- `MaterialPrevisto` *(entidad)*: `CompartimentoId`, `ProductoId` (antes nombre libre), `CantidadPrevista`
- `PlantillaBotiquin` *(nuevo, opcional)*: material estándar por tipo, para crear botiquines rápido

**`RevisionBotiquin`** *(nuevo)* — `BotiquinId`, `Fecha`, `RevisadoPorId`, líneas con
previsto / encontrado / repuesto / caducado, `Observaciones`. Lo repuesto genera `Movimiento`s.

**`Vehiculo`** (es una `Ubicacion`)
- `Nombre`, `Tipo` (AmbulanciaSvb, AmbulanciaSva, Logistico, IntervencionRapida, Rescate, TransporteAdaptado, Transporte)
- `Matricula`, `Indicativo`, `BaseId` → `Base` (antes texto), `Estado` (Operativo, EnMantenimiento, FueraServicio)
- *(nuevos, opcionales)* `FechaItv`, `VencimientoSeguro`, `Kilometros`, `ProximaRevisionMecanica`
- `RevisionVehiculo` *(nuevo)*: historial de checklist de material (sustituye `ultima_revision_material` / `responsable_revision`)

**`LecturaAmbiental`**
- `UbicacionId` (almacén, vehículo o nevera), `Temperatura`, `Humedad`, `Fecha`, `RegistradoPorId`, `Observaciones`
- Registro **manual** (formulario rápido; recordatorio diario opcional). Se deja un campo `Origen` (Manual por defecto) por si algún día se añaden sensores.
- Rangos permitidos por ubicación (`TempMin/Max`, `HumedadMax`) → alerta si se sale

### 6. Notificaciones

**`Notificacion`** — `Tipo` (AtencionRegistrada, General, Sistema, Caducidad, StockBajo,
RevisionVehiculo, RevisionBotiquin, TemperaturaFueraRango), `Titulo`, `Mensaje`,
`ServicioId?`, `AtencionId?`, `EntidadEnlazada` (para abrir el detalle)
- ~~`servicio_titulo`~~, ~~`paciente_nombre`~~, ~~`destinatario_nombre`~~ eliminados (copias; el nombre del paciente además expone datos de salud)

**`NotificacionDestinatario`** *(nuevo)* — `NotificacionId`, `UsuarioId`, `Leida`, `FechaLectura`.
En Base44 `leida` era un único campo compartido: si un gestor la leía, desaparecía para todos.

**`PreferenciaNotificacion`** *(nuevo)* — `UsuarioId`, `Tipo`, `Activa`, `Canales` (App, Push, Email),
`DiasAnticipacion` (para caducidades).

## Resumen de cambios respecto a Base44

| Base44 | Nueva versión |
|---|---|
| 17 entidades | ~30 tablas (se separan historiales, catálogos y relaciones N:M) |
| IDs y nombres en texto | Claves foráneas validadas |
| Campos "cacheados" | Eliminados, se consultan por relación |
| Estados de caducidad guardados | Calculados |
| Última revisión sobrescrita | Historial de revisiones |
| `leida` compartida | Lectura por destinatario |
| 10 booleanos de síntomas | Catálogo de síntomas |
| Una toma de constantes | Varias tomas con hora |
| Listas fijas (organizaciones, categorías) | Catálogos editables |

## Decisiones

| # | Tema | Decisión |
|---|---|---|
| 1 | Tipos de servicio | **Preventivo** (riesgo previsible, varias unidades) y **Guardia** (turno para urgencias) |
| 2 | Botiquines | Se guardan en una **base** y se **asignan a un vehículo** (casi siempre); algunos de forma permanente |
| 3 | Temperatura/humedad | **Registro manual** |
| 4 | Tipo profesional | `tecnico` pasa a **TES** (Técnico en Emergencias Sanitarias) |
| 5 | Inicio de sesión | **Usuario y contraseña** para empezar |
| 6 | Ámbito | Cruz Roja Noia primero, **preparada para varias asambleas** |

## Preguntas abiertas

1. **Nombre de la app.** Objetivo: almacén sanitario + servicios de Socorros y Emergencias. Ideas: *SocorrosApp*, *CR Socorros*, *Botica* (almacén) + *Dispositivo* (servicios)…
2. **Acceso de unidades en el terreno** (`AccesoUnidades`): ¿con su usuario, con un código del servicio o eligiendo de una lista?
3. **Guardias:** ¿se registran también las atenciones de una guardia con el mismo parte que en un preventivo?
