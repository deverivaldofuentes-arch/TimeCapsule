# TimeCapsule

**TimeCapsule** es una aplicación web para registrar recuerdos, organizar objetivos, colaborar en recorridos compartidos y crear cápsulas temporales que se abren en una fecha futura.

> **Estado:** proyecto en desarrollo. Este repositorio documenta el alcance y las evidencias disponibles; no implica que todas las funciones estén listas para producción.

## Vista previa

### Dashboard

| Prototipo en Pencil | Aplicación en ejecución |
|---|---|
| ![Dashboard diseñado en Pencil](docs/images/pencil-dashboard-desktop.png) | ![Dashboard ejecutándose en escritorio](docs/images/app-dashboard-desktop.png) |

### Inicio de sesión

| Prototipo en Pencil | Aplicación en ejecución |
|---|---|
| ![Login diseñado en Pencil](docs/images/pencil-login-desktop.png) | ![Login ejecutándose en escritorio](docs/images/app-login-desktop.png) |

### Registro

| Prototipo en Pencil | Aplicación en ejecución |
|---|---|
| ![Registro diseñado en Pencil](docs/images/pencil-register-desktop.png) | ![Registro ejecutándose en escritorio](docs/images/app-register-desktop.png) |

### Diseño móvil

| Prototipo móvil | Aplicación en ejecución |
|---|---|
| ![Login móvil diseñado en Pencil](docs/images/pencil-login-mobile.png) | ![Login móvil ejecutándose](docs/images/app-login-mobile.png) |
| ![Registro móvil diseñado en Pencil](docs/images/pencil-register-mobile.png) | ![Dashboard móvil ejecutándose](docs/images/app-dashboard-mobile.png) |

## Funcionalidades y módulos

- **Autenticación y cuenta:** registro con nombre completo, usuario, correo y teléfono internacional; inicio y cierre de sesión mediante ASP.NET Core Identity.
- **Dashboard:** resumen de actividad y navegación hacia los módulos.
- **Journal (Diario):** registro y consulta de recuerdos.
- **Libros de recuerdos:** organización de entradas en diarios con portada WebP.
- **Goals (Objetivos):** creación de objetivos y seguimiento de hitos.
- **Invitaciones a objetivos:** búsqueda de usuarios registrados y gestión de participantes.
- **Shared Journeys (Recorridos compartidos):** espacios colaborativos con roles Owner, Editor y Reader; invitaciones locales en la bandeja de la cuenta.
- **Time Capsules (Cápsulas temporales):** cápsulas personales con fecha futura de apertura.
- **Recuperación local:** diez códigos de un solo uso, almacenados solo como hashes y mostrados una sola vez; solicitudes con revisión administrativa.
- **Perfil público:** nombre visible, descripción breve e imágenes públicas mediante un identificador público.

La disponibilidad y el nivel de validación de cada flujo pueden variar mientras el proyecto continúa en desarrollo.

## Tecnologías

- C# y ASP.NET Core MVC
- Razor Views
- HTML, CSS y JavaScript
- Bootstrap 5.3
- Entity Framework Core
- PostgreSQL y Npgsql
- ASP.NET Core Identity
- SkiaSharp para validación y conversión de imágenes a WebP
- Pencil para prototipado

## Arquitectura

La aplicación sigue el patrón MVC:

- **Controllers:** reciben y coordinan solicitudes HTTP.
- **Services:** encapsulan operaciones y reglas de negocio.
- **Models / Entities:** representan entidades y datos.
- **ViewModels:** preparan los datos requeridos por las vistas.
- **Views:** interfaces Razor.
- **Data / Configurations:** persistencia y configuración de Entity Framework Core.
- **Tests:** pruebas automatizadas.

## Reglas de negocio documentadas

- Los recorridos compartidos contemplan los roles Owner, Editor y Reader.
- Las invitaciones a recorridos y objetivos están destinadas a usuarios con cuenta registrada.
- El progreso de los hitos compartidos se mantiene como progreso colectivo/global.
- Las cápsulas compartidas no forman parte del alcance implementado completo.
- Las imágenes de perfil, portadas de perfil y portadas de libros se almacenan como WebP en `BYTEA`.
- Los permisos deben comprobarse en el backend; ocultar controles en la interfaz no reemplaza la autorización del servidor.

Los cambios en estas reglas deben revisarse antes de modificar la implementación.

## Requisitos para desarrollo local

- SDK de .NET 10.
- PostgreSQL 10 o superior.
- Git.

## Instalación

Clonar el repositorio:

```bash
git clone https://github.com/deverivaldofuentes-arch/TimeCapsule.git
cd TimeCapsule
```

Restaurar paquetes:

```bash
dotnet restore
```

Configurar la conexión a PostgreSQL localmente mediante User Secrets o variables de entorno. No guardar contraseñas ni cadenas de conexión en el repositorio.

Ejemplo mediante User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TimeCapsuleLocal;Username=postgres;Password=TU_CONTRASENA" --project TimeCapsule.csproj
```

La variable de entorno equivalente es:

```text
ConnectionStrings__DefaultConnection
```

Aplicar migraciones después de verificar que la conexión apunta a la base local correcta:

```bash
dotnet ef database update
```

Ejecutar la aplicación desde la raíz del repositorio:

```bash
dotnet run --project TimeCapsule.csproj
```

También puede utilizarse:

```bash
dotnet watch run --project TimeCapsule.csproj
```

La aplicación requiere una cadena `ConnectionStrings:DefaultConnection` configurada.

> Comprueba los nombres de proyectos y la configuración de inicio del repositorio antes de ejecutar los comandos. Nunca ejecutes migraciones contra una base de producción por accidente.

La migración `LocalFirstRecoveryAndInvitations` agrega el almacenamiento de códigos y revisión manual. Al aplicarla, las solicitudes antiguas pendientes/aprobadas se cancelan para invalidar enlaces externos previos; las invitaciones vigentes a cuentas registradas se conservan en su bandeja local, mientras que los enlaces pendientes a cuentas no registradas se revocan.

## Pruebas

El proyecto incluye el proyecto de pruebas `TimeCapsule.Tests`.

Ejecutar:

```bash
dotnet test
```

Las pruebas de comportamiento usan EF Core InMemory. Las pruebas etiquetadas `PostgreSqlFact` cubren conexión e identidad, historial de migraciones, privilegios del rol de aplicación, restricciones relacionales y escrituras concurrentes reales. Se omiten por defecto; solo se conectan a la base configurada en User Secrets cuando se habilitan expresamente.

En PowerShell, habilitar las pruebas de PostgreSQL:

```bash
$env:TIMECAPSULE_POSTGRES_TESTS = "1"
dotnet test TimeCapsule.Tests/TimeCapsule.Tests.csproj
```

La conexión usada por estas pruebas debe apuntar exclusivamente a una base de pruebas dedicada, nunca a datos personales o de producción.

La ejecución integral disponible y sus límites se documentan en [Resultados de pruebas PostgreSQL](docs/quality/RESULTADOS_PRUEBAS_INTEGRALES_POSTGRESQL.md) y [Evaluación de cobertura y calidad](docs/quality/EVALUACION_COBERTURA_SEGURIDAD_ACCESIBILIDAD_RENDIMIENTO.md). El [inventario técnico para diagramas](docs/architecture/INVENTARIO_TECNICO_PARA_DIAGRAMAS.md) describe módulos, persistencia y rutas detectadas.

## Seguridad y configuración

- No subir contraseñas, tokens, claves ni cadenas de conexión.
- Mantener secretos fuera del control de versiones.
- No publicar datos personales ni credenciales de prueba.
- Usar una base de datos independiente para pruebas.
- Aplicar autorización en el backend para cada operación protegida.
- Revisar migraciones y cambios de configuración antes de integrarlos.
- La migración local-first está aplicada en `timecapsule_test`. Al revertirla, las solicitudes en revisión manual se cancelan y sus credenciales se invalidan; no se reactivan enlaces externos.
- Las imágenes JPG/JPEG/PNG se validan por contenido real, se convierten a WebP y se guardan como `BYTEA` en PostgreSQL.
- Los perfiles públicos se devuelven mediante DTO y no exponen correo, teléfono, zona horaria ni datos administrativos.
- No se envían mensajes SMTP ni WhatsApp; no hay emisores ni claves de esos proveedores registrados.
- Las cuentas nuevas no confirman automáticamente el correo ni el teléfono. El teléfono se conserva sin confirmar y cambiarlo exige reautenticación.
- Las solicitudes de recuperación requieren correo/usuario, teléfono registrado y un código válido. La respuesta pública es genérica; el código se reserva atómicamente y un administrador debe aprobarla.
- Los códigos de recuperación se generan con 128 bits aleatorios, se verifican con `IPasswordHasher` y nunca se vuelven a mostrar. Su rotación exige contraseña actual.
- Las aprobaciones de recuperación registran justificación; la revisión manual requiere un segundo administrador distinto. No existe una ruta de recuperación sin código hasta definir un procedimiento manual verificable.
- La credencial de continuación se muestra una sola vez, solo se almacena como hash y expira según `AccountRecovery:ContinuationLifetimeMinutes` (60 minutos por defecto). El restablecimiento usa `UserManager` y fuerza la validación del sello de seguridad en la siguiente petición autenticada.
- Las invitaciones a recorridos compartidos solo se dirigen a cuentas existentes, permanecen en la bandeja local del destinatario y se aceptan/rechazan con sesión autenticada.

### Roles administrativos

La asignación del rol `Admin` no se realiza desde la interfaz web. Debe asignarse mediante una operación administrativa controlada, como una consola administrativa temporal con acceso a `UserManager` e `IdentityRole<Guid>`.

No se recomienda exponer un formulario público para crear administradores o cambiar roles.

## Pendiente de validación / fuera del alcance actual

- Cápsulas compartidas.
- Adjuntos completos de cápsulas y evidencias.
- Carga completa de archivos privados con almacenamiento adicional.
- Cobertura de extremo a extremo en navegador para todos los flujos autenticados y de administración.
- Pruebas unitarias aisladas de todos los servicios que utilizan EF Core.
- Revisión independiente de seguridad y preparación para producción.

## Estructura de documentación

```text
TimeCapsule/
├── README.md
└── docs/
    └── images/
        ├── pencil-dashboard-desktop.png
        ├── pencil-login-desktop.png
        ├── pencil-register-desktop.png
        ├── pencil-login-mobile.png
        ├── pencil-register-mobile.png
        ├── app-dashboard-desktop.png
        ├── app-login-desktop.png
        ├── app-register-desktop.png
        ├── app-login-mobile.png
        └── app-dashboard-mobile.png
```

## Repositorio

[deverivaldofuentes-arch/TimeCapsule](https://github.com/deverivaldofuentes-arch/TimeCapsule)

## Licencia

La licencia del proyecto aún debe definirse. Hasta que se agregue un archivo de licencia, no se debe asumir que el código puede reutilizarse o redistribuirse libremente.
