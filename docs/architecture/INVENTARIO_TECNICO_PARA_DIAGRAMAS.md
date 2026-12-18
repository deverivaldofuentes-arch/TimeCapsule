# Inventario técnico para diagramas

**Corte del inventario:** 17 de diciembre de 2026  
**Base:** código fuente actual de TimeCapsule; los totales excluyen `bin` y `obj`.  
**Propósito:** servir como insumo verificable para diagramas de arquitectura, componentes, rutas y datos; no es una especificación de funciones no implementadas.

## 1. Contexto y límites del sistema

TimeCapsule es una aplicación web ASP.NET Core MVC con vistas Razor. `Program.cs` configura Identity, autorización, EF Core/Npgsql, servicios de dominio, limitación de solicitudes de autenticación y el pipeline HTTP. La aplicación requiere `ConnectionStrings:DefaultConnection`; no contiene una migración automática al arrancar.

```text
Navegador
   │ HTTP / cookies Identity / antiforgery
   ▼
ASP.NET Core middleware ── rutas MVC / API
   │                         │
   │                         ├── Controllers (15)
   │                         ├── Services (reglas de negocio)
   │                         └── Razor Views (51)
   ▼
ApplicationDbContext / EF Core
   │ Npgsql
   ▼
PostgreSQL
```

Los mensajes SMTP y WhatsApp no se envían en el flujo actual. Imágenes WebP y algunos adjuntos se persisten en PostgreSQL. No se identificó un proveedor de almacenamiento externo registrado en `Program.cs`.

## 2. Componentes de aplicación

### Controladores y superficie HTTP

| Controlador | Responsabilidad / rutas observadas |
|---|---|
| `AccountController` | `/Account/Login`, `/Account/Register`, cierre de sesión y rotación de códigos. Acciones de escritura con antiforgery y limitación `auth`. |
| `AccountRecoveryController` | `/Account/Recovery` y restablecimiento; accesible anónimamente y con POST protegido por antiforgery. |
| `AdminRecoveryController` | `/Admin/Recovery`; requiere rol `Admin`, sin caché y POST protegidos por antiforgery. |
| `HomeController` | Inicio y privacidad; acceso anónimo para esas vistas. |
| `DashboardController` | Dashboard autenticado. |
| `GoalsController` | CRUD/estado de objetivos; autenticación y antiforgery en escrituras. |
| `GoalInvitationsController` | `/api/goals/...` y `/api/invitations/...`; requiere autenticación y antiforgery en escrituras. |
| `MilestonesController` | CRUD/estado de hitos; autenticación y antiforgery en escrituras. |
| `JournalController` | CRUD, búsqueda y etiquetas del diario; autenticación y antiforgery en escrituras. |
| `MemoryBooksController` | Libros de recuerdos y portada; autenticación y antiforgery en escrituras. |
| `SharedJourneysController` | Recorridos compartidos, miembros e invitaciones locales; autenticación y antiforgery en escrituras. |
| `TimeCapsulesController` | Cápsulas temporales; autenticación y antiforgery en escrituras. |
| `ProfileController` | Perfil privado, imágenes y `/u/{slug}` público. Las escrituras requieren antiforgery. |
| `UsersApiController` | `/api/users/search`; autenticado. |
| `MediaController` | `/media/{guid}`; anónimo solo si el activo corresponde a una foto/portada de perfil habilitada públicamente; de lo contrario exige propietario y devuelve 404 ante falta de autorización. |

La aplicación registra rutas MVC convencionales `{controller=Home}/{action=Index}/{id?}` además de rutas por atributo. El filtro global `AutoValidateAntiforgeryTokenAttribute` protege acciones MVC inseguras salvo exclusión explícita.

### Servicios de aplicación

| Área | Tipos principales |
|---|---|
| Identidad y recuperación | `AccountRecoveryService`, `RecoveryCodeService` |
| Objetivos | `GoalService`, `GoalAuthorizationService`, `GoalInvitationService`, `GoalProgressCalculator` |
| Diario y recuerdos | `JournalService`, `MemoryBookService` |
| Recorridos | `SharedJourneyService` |
| Hitos | `MilestoneService` |
| Cápsulas | `TimeCapsuleService` |
| Dashboard | `DashboardService` |
| Medios | `ImageService` |
| Soporte | `SecurityHash`, `UserTimeZoneConverter` |

La inyección de dependencias y las interfaces de los servicios están registradas en `Program.cs`.

## 3. Modelo de datos y persistencia

`ApplicationDbContext` hereda de `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`. Hay 20 entidades de dominio y 20 clases de configuración EF Core; la consulta de inventario no sensible comprobó las 26 tablas mapeadas y las 7 migraciones aplicadas a `timecapsule_test`.

### Entidades de dominio

- **Identidad/recuperación:** `ApplicationUser`, `AccountRecoveryRequest`, `AccountRecoveryCode`, `AccountRecoveryAttempt`, `AccountRecoveryAuditEvent`.
- **Objetivos y colaboración:** `Goal`, `GoalParticipant`, `GoalInvitation`, `Milestone`, `SharedJourney`, `SharedJourneyMember`, `Invitation`.
- **Contenido:** `JournalEntry`, `JournalEntryTag`, `Tag`, `MemoryBook`, `TimeCapsule`, `TimeCapsuleAttachment`, `Evidence`, `ImageAsset`.

Las tablas de ASP.NET Core Identity completan las 26 tablas relacionales mapeadas.

### Relaciones principales para un ERD

```text
ApplicationUser
 ├── Goals ── Milestones
 │    ├── GoalParticipants ── ApplicationUser
 │    └── GoalInvitations ── ApplicationUser (invitado / emisor)
 ├── SharedJourneys ── SharedJourneyMembers ── ApplicationUser
 │    ├── Invitations ── ApplicationUser (invitado / emisor)
 │    └── Goals
 ├── JournalEntries ── JournalEntryTags ── Tags
 │    ├── Goal (opcional)
 │    ├── SharedJourney (opcional)
 │    └── MemoryBook (opcional)
 ├── MemoryBooks ── ImageAsset (portada opcional)
 ├── TimeCapsules ── TimeCapsuleAttachments
 ├── ImageAssets (propietario)
 └── AccountRecoveryRequests ── códigos / intentos / eventos de auditoría
```

Los nombres y reglas físicos se definen en `Data/Configurations/`. Entre las reglas relacionales observadas hay CHECK constraints, índices únicos/filtrados, claves foráneas, columnas `UpdatedAt` como tokens de concurrencia y triggers PostgreSQL para validar asociaciones de diario/cápsula con objetivos. Las reglas exactas por entidad deben consultarse en esas configuraciones y migraciones antes de dibujar cardinalidades opcionales o políticas de borrado.

### Migraciones

El ensamblado contiene siete migraciones, desde `InitialCreate` hasta `LocalFirstRecoveryAndInvitations`. En la ejecución de PostgreSQL del 17-12-2026 el historial aplicado coincidía con el ensamblado. No se ejecutó rollback ni se probó upgrade sobre una copia poblada de un esquema antiguo en esta fase.

## 4. Seguridad y límites de confianza relevantes para diagramas

- Cookie de autenticación HttpOnly, SameSite Lax; Secure en entornos no Development.
- Antiforgery cookie HttpOnly/SameSite Lax y filtro global para acciones MVC inseguras.
- CSP con nonce por respuesta para scripts; `style-src-attr 'unsafe-inline'` habilita atributos de estilo, no scripts inline.
- Cabeceras observadas en middleware: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` y CSP.
- Rate limit de ventana fija para acciones de autenticación; configuración por IP.
- La autorización del dominio de objetivos y recorridos se decide en servicios, no solo en la interfaz.
- El acceso a medios privados se comprueba por propietario; recursos no autorizados se ocultan con 404.
- Contraseñas y códigos de recuperación se manejan con Identity/hasher; no incluir secretos ni identificadores personales en diagramas.
- `timecapsule_app` no es superusuario ni puede crear bases o roles, pero es propietario de `timecapsule_test` y tiene `CREATE`/`TEMP` en esa base. Esto permite DDL dentro de su base y debe mostrarse como permiso de ejecución/migración, no como rol estrictamente DML-only.

## 5. Diagramas sugeridos

1. **Componentes:** navegador → middleware → controladores → servicios → `ApplicationDbContext` → PostgreSQL.
2. **ERD:** identidad como raíz; separar contenido personal, colaboración y recuperación de cuenta.
3. **Secuencia de recuperación:** solicitud genérica → reserva de código → revisión Admin → credencial temporal → restablecimiento con Identity; la revisión manual requiere un segundo administrador.
4. **Secuencia de invitación:** propietario/Editor autorizado → invitación en PostgreSQL → acción autenticada del destinatario → participante/miembro con rol.
5. **Secuencia de imágenes:** formulario autenticado → validación de bytes/dimensiones y conversión WebP → `ImageAsset` → lectura pública limitada o privada por propietario.

## 6. Evidencia y límites

El inventario se obtuvo de los controladores, servicios, entidades, configuraciones EF, vistas Razor, `Program.cs`, migraciones y proyecto de pruebas presentes. No es una prueba de cobertura completa del código ni una auditoría independiente. La cobertura automatizada medida para la ejecución registrada es 11,01 % de líneas y 7,99 % de ramas agregadas; ver [Evaluación de cobertura y calidad](../quality/EVALUACION_COBERTURA_SEGURIDAD_ACCESIBILIDAD_RENDIMIENTO.md).
