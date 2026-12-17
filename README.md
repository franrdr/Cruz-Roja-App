# Cruz Roja SyE

Aplicación del departamento de **Socorros y Emergencias** para gestionar el **almacén de
medicamentos y material sanitario** y los **servicios** (preventivos y guardias).
Primera asamblea: Cruz Roja Noia. Preparada para varias asambleas.

Sustituye a la versión preliminar hecha en Base44 (su modelo y código de referencia están en
[`docs/base44`](docs/base44)). El diseño del modelo de datos está en
[`docs/modelo-datos.md`](docs/modelo-datos.md).

## Plataformas

Una sola base de código en C# (.NET 10, versión LTS):

| Plataforma | Proyecto | Cómo se ejecuta |
|---|---|---|
| Android (móvil y tablet) | `CruzRojaSyE.App` | .NET MAUI |
| iOS / iPadOS | `CruzRojaSyE.App` | .NET MAUI (requiere un Mac con Xcode) |
| macOS | `CruzRojaSyE.App` | .NET MAUI, Mac Catalyst (requiere un Mac) |
| Windows | `CruzRojaSyE.App` | .NET MAUI, WinUI (requiere Windows) |
| Navegador | `CruzRojaSyE.Web` | Blazor Server |

Las pantallas se escriben una sola vez en `CruzRojaSyE.UI` (componentes Blazor) y las usan
tanto la app nativa como la web.

## Estructura

```
src/
  CruzRojaSyE.Domain     Entidades y reglas del negocio (sin dependencias)
  CruzRojaSyE.Contracts  DTO compartidos entre la API y las apps
  CruzRojaSyE.Api        API REST: ASP.NET Core, EF Core, Identity (usuario y contraseña)
  CruzRojaSyE.UI         Pantallas, menú y estilos (Razor Class Library)
  CruzRojaSyE.App        App nativa .NET MAUI Blazor Hybrid
  CruzRojaSyE.Web        Versión web (Blazor Server)
tests/
  CruzRojaSyE.Api.Tests  Pruebas de reglas, permisos y separación entre asambleas
docs/                    Diseño y referencia de Base44
```

## Puesta en marcha (desarrollo)

Requisitos: [.NET SDK 10](https://dotnet.microsoft.com/download).

1. Arrancar la API (crea una base de datos SQLite local con datos de ejemplo):

   ```bash
   dotnet run --project src/CruzRojaSyE.Api
   ```

2. En otra terminal, arrancar la web:

   ```bash
   dotnet run --project src/CruzRojaSyE.Web --launch-profile http
   ```

3. Abrir <http://localhost:5085> y entrar con el usuario de desarrollo:
   `admin@cruzrojasye.local` / `Desarrollo2026!`
   (solo existe en desarrollo; se define en `src/CruzRojaSyE.Api/appsettings.Development.json`).

### App nativa

Instalar las cargas de trabajo de MAUI de cada plataforma, por ejemplo:

```bash
dotnet workload install maui
```

```bash
dotnet build src/CruzRojaSyE.App -t:Run -f net10.0-android
```

En desarrollo la app busca la API en `http://localhost:5080` (en el emulador de Android,
`http://10.0.2.2:5080`). Se cambia en `src/CruzRojaSyE.App/MauiProgram.cs`.

### Pruebas

```bash
dotnet test tests/CruzRojaSyE.Api.Tests
```

## Compilación automática

GitHub Actions ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) en cada cambio:
ejecuta las pruebas, compila la web y compila la app para Android (genera un APK descargable),
Windows, iOS y macOS.

## Seguridad y datos

- **Usuario y contraseña** con ASP.NET Core Identity; bloqueo tras 5 intentos fallidos.
  No hay registro abierto: los usuarios los da de alta un gestor.
- **Roles:** `Gestor` (usuarios, configuración), `Autorizado` (movimientos de stock, productos),
  `Basico` (consulta). Los permisos se comprueban en la API, no solo en el menú.
- **Separación por asamblea:** cada usuario solo ve y modifica los datos de su asamblea
  (filtro global en la base de datos). El catálogo de productos es común.
- **Stock trazable:** el stock solo cambia mediante movimientos, que no se pueden editar ni
  borrar; las salidas usan primero el lote que caduca antes (FEFO).
- **Borrado lógico** en todas las tablas.
- En la app nativa los tokens se guardan en el almacenamiento seguro del sistema
  (Keychain, Keystore, DPAPI).
- Los partes de atención contienen **datos de salud** (categoría especial del RGPD): antes de
  usar la app con pacientes reales hay que completar el cifrado de esos datos, el registro de
  accesos y la política de conservación.

## Estado

| Área | Estado |
|---|---|
| Modelo de datos completo (≈30 tablas) | ✅ |
| Inicio de sesión, roles, multi-asamblea | ✅ |
| Panel principal (caducidades, stock bajo) | ✅ |
| Almacén: stock por lote y ubicación, movimientos | ✅ |
| Productos: catálogo y búsqueda (también por código de barras) | ✅ consulta · alta por API |
| Vehículos, botiquines y revisiones | ⏳ |
| Servicios: preventivos, guardias, mapa, GPS | ⏳ |
| Parte de atención (`NuevaAtencion`) | ⏳ |
| Comunicaciones y notificaciones push | ⏳ |
| Usuarios, bases, configuración (pantallas) | ⏳ API de usuarios lista |
| Escáner de códigos de barras / DataMatrix | ⏳ |
| Funcionamiento sin conexión | ⏳ |
| Migraciones de base de datos y despliegue | ⏳ |
