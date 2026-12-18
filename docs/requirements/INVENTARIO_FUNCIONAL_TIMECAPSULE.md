# Inventario funcional de TimeCapsule

## 1. Objetivo y alcance

Este documento audita exclusivamente el comportamiento demostrable en la versiÃ³n actual del repositorio. No modifica ni propone cambios al cÃ³digo fuente y no convierte diseÃ±os, prototipos o documentaciÃ³n histÃ³rica en funcionalidades implementadas.

Estados utilizados:

- **Implementado:** existe un flujo MVC/API respaldado por controlador y servicio o persistencia.
- **Parcial:** existe una parte del flujo, pero faltan operaciones, vistas, consumidores o validaciÃ³n.
- **Modelado:** existe entidad, configuraciÃ³n o migraciÃ³n sin flujo funcional confirmado.
- **Pendiente:** falta evidencia suficiente o requiere decisiÃ³n del proyecto.

## 2. MetodologÃ­a y fuentes inspeccionadas

Se inspeccionaron controladores, servicios, interfaces, entidades, enums, ViewModels, vistas, configuraciÃ³n EF Core, migraciones, Identity, pruebas y documentaciÃ³n. Para la delimitaciÃ³n del estado actual se priorizÃ³ cÃ³digo ejecutable sobre informes y README.

Fuentes principales:

- Arquitectura y arranque: [Program.cs](../../Program.cs), [ApplicationDbContext.cs](../../Data/ApplicationDbContext.cs), [TimeCapsule.csproj](../../TimeCapsule.csproj), [appsettings.json](../../appsettings.json).
- Controladores: carpeta [Controllers](../../Controllers).
- Servicios: carpetas [Services](../../Services).
- Modelos: carpetas [Models](../../Models).
- Persistencia: [Data/Configurations](../../Data/Configurations) y [Migrations](../../Migrations).
- Interfaz: [Views](../../Views) y archivos estÃ¡ticos.
- Pruebas: [TimeCapsule.Tests](../../TimeCapsule.Tests).
- Documentos contrastados: [README.md](../../README.md), [AUDITORÃA_REPORT.md](../../AUDITORÃA_REPORT.md) y documentaciÃ³n bajo [docs](../../).

## 3. DescripciÃ³n del sistema

TimeCapsule es una aplicaciÃ³n web ASP.NET Core MVC con PostgreSQL y ASP.NET Core Identity. Permite registro e inicio de sesiÃ³n, recuperaciÃ³n local de cuentas, perfil pÃºblico y privado, diario, etiquetas, objetivos, hitos, recorridos compartidos, invitaciones, libros de recuerdos, imÃ¡genes WebP y cÃ¡psulas temporales personales.

La aplicación no expone un proveedor SMTP/WhatsApp automático ni almacenamiento externo. La recuperación registra la entrega manual por WhatsApp de OTP y secretos. No hay cápsulas compartidas.

## 4. Arquitectura funcional

### Componentes

| Capa | Evidencia | FunciÃ³n |
|---|---|---|
| MVC/API | 15 controladores bajo [Controllers](../../Controllers) | AutenticaciÃ³n, vistas, API de invitaciones y usuarios, archivos multimedia. |
| Servicios | 26 archivos bajo [Services](../../Services) | LÃ³gica de autenticaciÃ³n, recuperaciÃ³n, objetivos, hitos, diario, recorridos, cÃ¡psulas e imÃ¡genes. |
| Entidades | 21 entidades bajo [Models/Entities](../../Models/Entities) | Persistencia EF Core e Identity. |
| ViewModels | 20 archivos bajo [Models/ViewModels](../../Models/ViewModels) | Transporte de datos entre vistas/controladores. |
| Persistencia | [ApplicationDbContext.cs](../../Data/ApplicationDbContext.cs), 21 configuraciones EF Core | Mapeo PostgreSQL, relaciones, Ã­ndices y restricciones. |
| Identidad | `AddIdentity<ApplicationUser, IdentityRole<Guid>>` en [Program.cs](../../Program.cs:46) | Registro, autenticaciÃ³n, bloqueo y autorizaciÃ³n por rol. |
| Middleware | [Program.cs](../../Program.cs:139) | HSTS, redirecciÃ³n HTTPS, CSP, cabeceras, rate limiting, antiforgery, autorizaciÃ³n. |

### Arranque e integraciÃ³n

- PostgreSQL mediante `AddDbContext<ApplicationDbContext>` y Npgsql en [Program.cs](../../Program.cs:29).
- Identity con correo Ãºnico y polÃ­tica de contraseÃ±as en [Program.cs](../../Program.cs:46).
- Cookie autenticada con HttpOnly, SameSite Lax y Secure segÃºn entorno en [Program.cs](../../Program.cs:84).
- Antiforgery global mediante `AutoValidateAntiforgeryTokenAttribute` en [Program.cs](../../Program.cs:132).
- Rate limiting fijo por IP en operaciones etiquetadas `"auth"` en [Program.cs](../../Program.cs:113).
- HSTS y HTTPS fuera de Development en [Program.cs](../../Program.cs:144).
- CSP con nonce por peticiÃ³n y cabeceras `nosniff`, `DENY` y `strict-origin-when-cross-origin` en [Program.cs](../../Program.cs:152).

## 5. Inventario completo de mÃ³dulos

### 5.1 Cuentas e identidad

**PropÃ³sito:** registro, autenticaciÃ³n y cierre de sesiÃ³n.

**Implementado:** `Register`, `Login`, `Logout`, rotaciÃ³n de cÃ³digos de recuperaciÃ³n y pÃ¡gina de acceso denegado. Evidencia: [AccountController.cs](../../Controllers/AccountController.cs:39), mÃ©todos `Register`, `Login`, `RotateRecoveryCodes` y `Logout`.

**Rutas:** `/Account/Register`, `/Account/Login`, `/Account/Logout`, `/Account/RotateRecoveryCodes`, `/Account/AccessDenied`.

**Validaciones:** datos Identity, correo Ãºnico, contraseÃ±a de al menos 8 caracteres con dÃ­gito, minÃºscula, mayÃºscula, carÃ¡cter especial y 4 caracteres Ãºnicos. Evidencia: [Program.cs](../../Program.cs:46).

**AutorizaciÃ³n:** registro/login anÃ³nimos; cierre de sesiÃ³n y rotaciÃ³n autenticados.

**Pruebas:** reflexiÃ³n de autorizaciÃ³n y recuperaciÃ³n en [AccountRecoveryStatusTests.cs](../../TimeCapsule.Tests/AccountRecoveryStatusTests.cs); pruebas de recuperaciÃ³n local en [LocalFirstRecoveryTests.cs](../../TimeCapsule.Tests/LocalFirstRecoveryTests.cs).

### 5.2 RecuperaciÃ³n de cuentas

**PropÃ³sito:** recuperación local de contraseña o renovación de códigos, con confirmación de posesión del teléfono registrado mediante OTP.

**Implementado:** solicitud genérica con límite por IP/identificador, reserva de código, OTP hash de un solo uso, aprobación administrativa, rechazo, contraseña temporal y cambio obligatorio. La renovación de códigos requiere segundo administrador. Evidencia: [AccountRecoveryController.cs](../../Controllers/AccountRecoveryController.cs), [AccountRecoveryService.cs](../../Services/Identity/AccountRecoveryService.cs), [AccountRecoveryPhoneProofService.cs](../../Services/Identity/AccountRecoveryPhoneProofService.cs), [RecoveryCodeService.cs](../../Services/Identity/RecoveryCodeService.cs).

**Rutas:** `/Account/Recovery`, `/Account/Recovery/NoCodes`, `/Account/Recovery/VerifyPhoneProof`, `/Account/ChangeTemporaryPassword`, `/Account/ChangePassword`.

**Estados:** Pending, Approved, Rejected, Expired, Used, Cancelled y ManualReview. Evidencia: [AccountRecoveryStatus.cs](../../Models/Enums/AccountRecoveryStatus.cs).

**Pruebas:** [LocalFirstRecoveryTests.cs](../../TimeCapsule.Tests/LocalFirstRecoveryTests.cs), [PostgreSqlRecoveryFlowTests.cs](../../TimeCapsule.Tests/PostgreSqlRecoveryFlowTests.cs).

### 5.3 AdministraciÃ³n de recuperaciÃ³n

**PropÃ³sito:** revisar solicitudes, emitir OTP para envío manual, decidir aprobación/revisión/rechazo y entregar una sola vez la contraseña temporal o los nuevos códigos.

**Implementado:** índice limitado a 200 solicitudes, detalle con auditoría y datos enmascarados, emisión/confirmación de entrega OTP, aprobación, rechazo, derivación y confirmación de entrega de secretos. Evidencia: [AdminRecoveryController.cs](../../Controllers/AdminRecoveryController.cs).

**AutorizaciÃ³n:** rol global Identity `Admin`.

**Restricciones:** administrador no puede resolver su propia solicitud; revisiÃ³n manual exige segundo administrador; justificaciÃ³n/rechazo requieren texto.

### 5.4 Perfil de usuario

**PropÃ³sito:** ediciÃ³n de datos privados y perfil pÃºblico.

**Implementado:** consulta/actualizaciÃ³n de perfil, zona horaria, slug pÃºblico, biografÃ­a, telÃ©fono con contraseÃ±a, fotografÃ­a y portada. Evidencia: [ProfileController.cs](../../Controllers/ProfileController.cs:34).

**Ruta pÃºblica:** `/u/{slug}` mediante [ProfileController.cs](../../Controllers/ProfileController.cs:241).

**Privacidad:** el DTO pÃºblico selecciona nombre, biografÃ­a, imÃ¡genes y fecha de ingreso; no expone correo, telÃ©fono, zona horaria ni datos administrativos.

**Pruebas:** aislamiento multimedia y protecciÃ³n de activos privados en [DataIsolationTests.cs](../../TimeCapsule.Tests/DataIsolationTests.cs:234).

### 5.5 Dashboard

**PropÃ³sito:** resumen personalizado.

**Implementado:** objetivos activos accesibles, prÃ³ximos hitos, recuerdos recientes y cÃ¡psulas. Evidencia: [DashboardController.cs](../../Controllers/DashboardController.cs:18), [DashboardService.cs](../../Services/Dashboard/DashboardService.cs:18).

**Consultas principales:** lÃ­mites de 5 elementos y conteos en DashboardService.

### 5.6 Goals

**PropÃ³sito:** objetivos personales o asociados a recorridos.

**Implementado:** listar, filtrar, crear, consultar, editar, actualizar progreso, cambiar estado/modo, eliminar. Evidencia: [GoalsController.cs](../../Controllers/GoalsController.cs:27), [GoalService.cs](../../Services/Goals/GoalService.cs).

**Estados:** Active, Paused, Completed. Evidencia: [GoalStatus.cs](../../Models/Enums/GoalStatus.cs).

**Modos:** Manual y Automatic. Evidencia: [GoalProgressMode.cs](../../Models/Enums/GoalProgressMode.cs).

**Permisos:** propietario personal; roles Owner/Editor/Reader de recorrido; participantes directos Owner/Editor/Reader. Evidencia: [GoalAuthorizationService.cs](../../Services/Goals/GoalAuthorizationService.cs:33).

**Pruebas:** autorizaciÃ³n y aislamiento en [GoalAuthorizationServiceTests.cs](../../TimeCapsule.Tests/GoalAuthorizationServiceTests.cs) y [DataIsolationTests.cs](../../TimeCapsule.Tests/DataIsolationTests.cs).

### 5.7 Hitos

**PropÃ³sito:** descomponer objetivos y recalcular progreso automÃ¡tico.

**Implementado:** crear, consultar, editar, cambiar estado y eliminar dentro de objetivos accesibles. Evidencia: [MilestonesController.cs](../../Controllers/MilestonesController.cs:24), [MilestoneService.cs](../../Services/Milestones/MilestoneService.cs).

**Estados:** Pending, InProgress, Completed.

**Pruebas:** cÃ¡lculo automÃ¡tico en [GoalProgressCalculatorTests.cs](../../TimeCapsule.Tests/GoalProgressCalculatorTests.cs).

### 5.8 Invitaciones a objetivos

**PropÃ³sito:** participaciÃ³n directa en objetivos.

**Implementado:** bÃºsqueda de usuarios disponibles, invitaciÃ³n, consulta de invitaciones/participantes, aceptaciÃ³n, rechazo y revocaciÃ³n. Evidencia: [GoalInvitationsController.cs](../../Controllers/GoalInvitationsController.cs:21), [GoalInvitationService.cs](../../Services/Goals/GoalInvitationService.cs).

**Estados:** Pending, Accepted, Rejected, Revoked, Expired. Evidencia: [GoalInvitationStatus.cs](../../Models/Enums/GoalInvitationStatus.cs).

**Restricciones:** invitaciÃ³n local a usuario registrado; no permite rol Owner; vigencia 7 dÃ­as; invitaciÃ³n pendiente Ãºnica por usuario/objetivo.

**Pruebas:** [GoalInvitationServiceTests.cs](../../TimeCapsule.Tests/GoalInvitationServiceTests.cs) y [GoalInvitationTests.cs](../../TimeCapsule.Tests/GoalInvitationTests.cs).

### 5.9 Journal

**PropÃ³sito:** registrar recuerdos asociados a usuario, recorrido, objetivo y libro de recuerdos.

**Implementado:** Ã­ndice paginado/buscable por texto y etiqueta, creaciÃ³n, detalles, ediciÃ³n y eliminaciÃ³n optimista. Evidencia: [JournalController.cs](../../Controllers/JournalController.cs:19), [JournalService.cs](../../Services/Journal/JournalService.cs).

**AutorizaciÃ³n:** propietario; Editor/Owner de recorrido pueden escribir en entradas compartidas; Reader no puede escribir.

**Pruebas:** aislamiento personal y eliminaciÃ³n en [DataIsolationTests.cs](../../TimeCapsule.Tests/DataIsolationTests.cs:130).

### 5.10 Tags

**PropÃ³sito:** clasificaciÃ³n de entradas.

**Implementado:** parseo de nombres, reutilizaciÃ³n por usuario y relaciÃ³n muchos-a-muchos con JournalEntry mediante JournalEntryTag.

**ValidaciÃ³n:** mÃ¡ximo 10 etiquetas, mÃ¡ximo 30 caracteres por etiqueta y nombres normalizados sin separadores consecutivos. Evidencia: `TryParseTagNames` en [JournalService.cs](../../Services/Journal/JournalService.cs:628).

**Estado:** implementado como parte de Journal; no existe CRUD independiente.

### 5.11 Shared Journeys

**PropÃ³sito:** espacios colaborativos de objetivos y recuerdos.

**Implementado:** creaciÃ³n, listado, detalle, invitaciÃ³n local, cambio de rol de miembro, revocaciÃ³n y aceptaciÃ³n/rechazo. Evidencia: [SharedJourneysController.cs](../../Controllers/SharedJourneysController.cs:20), [SharedJourneyService.cs](../../Services/SharedJourneys/SharedJourneyService.cs).

**Archivar:** existe entidad y flujo de consulta, pero no se encontrÃ³ acciÃ³n MVC para cambiar `IsArchived`.

**Pruebas:** aislamiento y permisos en [DataIsolationTests.cs](../../TimeCapsule.Tests/DataIsolationTests.cs:194), [LocalInvitationTests.cs](../../TimeCapsule.Tests/LocalInvitationTests.cs).

### 5.12 Miembros e invitaciones de recorridos

**Roles:** Owner, Editor y Reader. Evidencia: [SharedJourneyRole.cs](../../Models/Enums/SharedJourneyRole.cs).

**Regla confirmada:** solo Owner crea invitaciones, cambia roles de Editor/Reader y revoca invitaciones.

**No implementado:** transferencia de propiedad; la interfaz rechaza asignar Owner.

**InvitaciÃ³n:** solo cuentas registradas, bandeja local, vigencia 7 dÃ­as y aceptaciÃ³n/rechazo autenticado.

### 5.13 Memory Books

**PropÃ³sito:** agrupar entradas de diario.

**Implementado:** crear, listar, editar, subir/eliminar portada. Evidencia: [MemoryBooksController.cs](../../Controllers/MemoryBooksController.cs:25), [MemoryBookService.cs](../../Services/Journal/MemoryBookService.cs).

**Estados:** Active, Archived. Evidencia: [MemoryBookStatus.cs](../../Models/Enums/MemoryBookStatus.cs).

**RestricciÃ³n:** entradas solo pueden asociarse a libros activos propios.

### 5.14 Time Capsules

**PropÃ³sito:** mensajes personales sellados hasta una fecha futura.

**Implementado:** crear, listar, consultar detalle y abrir. Evidencia: [TimeCapsulesController.cs](../../Controllers/TimeCapsulesController.cs:19), [TimeCapsuleService.cs](../../Services/TimeCapsules/TimeCapsuleService.cs).

**Estados:** Sealed, Available, Opened.

**RestricciÃ³n:** solo puede asociarse a objetivos personales propios; no existen cÃ¡psulas compartidas.

**Pruebas:** creaciÃ³n, privacidad y transiciÃ³n de estados en [TimeCapsuleServiceTests.cs](../../TimeCapsule.Tests/TimeCapsuleServiceTests.cs).

### 5.15 Attachments y evidencias

**Evidence:** entidad modelada con relaciÃ³n opcional a JournalEntry o Milestone y restricciÃ³n de exclusividad. Evidencia: [Evidence.cs](../../Models/Entities/Evidence.cs), [EvidenceConfiguration.cs](../../Data/Configurations/EvidenceConfiguration.cs).

**TimeCapsuleAttachment:** entidad modelada con relaciÃ³n a una cÃ¡psula y usuario. Evidencia: [TimeCapsuleAttachment.cs](../../Models/Entities/TimeCapsuleAttachment.cs).

**Estado:** modelado; no se encontrÃ³ controlador, servicio o flujo funcional confirmado para carga/consulta/eliminaciÃ³n.

### 5.16 Image Assets y medios

**Implementado:** carga JPG/JPEG/PNG, conversiÃ³n a WebP y almacenamiento `BYTEA`; lÃ­mites de 10 MB, 4096Ã—4096 y 16 millones de pÃ­xeles; entrega pÃºblica solo para perfiles pÃºblicos y privada por propietario. Evidencia: [ImageService.cs](../../Services/Media/ImageService.cs), [MediaController.cs](../../Controllers/MediaController.cs:20).

**Tipos:** ProfilePhoto, ProfileCover, MemoryBookCover, JournalCover.

**Pruebas:** conversiÃ³n y rechazo en [ImageProcessingTests.cs](../../TimeCapsule.Tests/ImageProcessingTests.cs).

### 5.17 BÃºsqueda de usuarios

**Implementado:** API autenticada `/api/users/search` para usuarios registrados. Evidencia: [UsersApiController.cs](../../Controllers/UsersApiController.cs:20), `SearchUsersAsync` en GoalInvitationService.

## 6. ClasificaciÃ³n de las 21 entidades

| Entidad | ClasificaciÃ³n |
|---|---|
| ApplicationUser | Implementada |
| SharedJourney | Implementada parcialmente |
| SharedJourneyMember | Implementada |
| Goal | Implementada |
| GoalParticipant | Implementada |
| GoalInvitation | Implementada |
| Milestone | Implementada |
| JournalEntry | Implementada |
| JournalEntryTag | Implementada |
| Tag | Implementada como parte de Journal |
| MemoryBook | Implementada |
| ImageAsset | Implementada |
| TimeCapsule | Implementada personal |
| TimeCapsuleAttachment | Modelada |
| Evidence | Modelada |
| Invitation | Implementada para recorridos |
| AccountRecoveryRequest | Implementada |
| AccountRecoveryCode | Implementada |
| AccountRecoveryAttempt | Implementada |
| AccountRecoveryAuditEvent | Implementada |
| AccountRecoveryVerificationChallenge | Implementada |

## 7. Actores y roles

| Actor | Evidencia y alcance |
|---|---|
| Visitante | Acceso a login, registro, recuperaciÃ³n, acceso denegado y perfil pÃºblico habilitado. |
| Usuario autenticado | Accede a dashboard, perfil privado, objetivos, hitos, diario, libros, recorridos y cÃ¡psulas propias o compartidas segÃºn permisos. |
| Admin | Rol Identity global; administra solicitudes de recuperaciÃ³n. No se creÃ³ una interfaz de asignaciÃ³n global. |
| Owner de recorrido | Crea recorrido, invita, revoca invitaciones, cambia roles de participantes y puede gestionar objetivos del recorrido. |
| Editor de recorrido | Consulta y puede editar objetivos/recuerdos segÃºn permisos especÃ­ficos. |
| Reader de recorrido | Solo consulta objetivos/recuerdos compartidos; no modifica ni elimina. |
| Owner de objetivo directo | Permisos completos sobre objetivo personal/participaciÃ³n directa. |
| Editor de objetivo directo | Consulta, edita, cambia progreso/estado, pero no elimina. |
| Reader de objetivo directo | Solo consulta. |

El rol global `Admin` no debe confundirse con Owner/Editor/Reader.

## 8. Matriz de permisos

| OperaciÃ³n | Visitante | Usuario autenticado | Owner recorrido/objetivo | Editor recorrido/objetivo | Reader |
|---|---:|---:|---:|---:|---:|
| Registrar/iniciar sesiÃ³n | SÃ­ | SÃ­, rutas redirigen si ya autenticado | SÃ­ | SÃ­ | SÃ­ |
| RecuperaciÃ³n local | SÃ­ | SÃ­ | SÃ­ | SÃ­ | SÃ­ |
| GestiÃ³n administrativa de recuperaciÃ³n | No | No salvo rol Admin | N/A | N/A | N/A |
| Perfil privado | No | SÃ­ propio | SÃ­ propio | SÃ­ propio | SÃ­ propio |
| Perfil pÃºblico habilitado | SÃ­ | SÃ­ | SÃ­ | SÃ­ | SÃ­ |
| Ver objetivo personal propio | No | SÃ­ | SÃ­ | N/A | N/A |
| Editar objetivo personal propio | No | SÃ­ | SÃ­ | N/A | N/A |
| Ver objetivo compartido | No | SegÃºn participaciÃ³n | SÃ­ | SÃ­ | SÃ­ |
| Editar objetivo compartido | No | SegÃºn participaciÃ³n | SÃ­ | SÃ­ | No |
| Cambiar progreso/estado | No | SegÃºn participaciÃ³n | SÃ­ | SÃ­ | No |
| Eliminar objetivo compartido | No | SegÃºn participaciÃ³n | SÃ­; Owner de recorrido tambiÃ©n | No | No |
| Crear hito | No | SegÃºn objetivo writable | SÃ­ | SÃ­ | No |
| Editar/cambiar/eliminar hito | No | SegÃºn objetivo writable | SÃ­ | SÃ­ | No |
| Crear recorrido | No | SÃ­ | SÃ­ | SÃ­ | SÃ­ |
| Gestionar miembros/invitaciones recorrido | No | No salvo Owner | SÃ­ | No | No |
| Crear entrada personal | No | SÃ­ | SÃ­ | SÃ­ | SÃ­ |
| Editar/eliminar entrada compartida | No | SegÃºn recorrido/propietario | SÃ­ | SÃ­ | No |
| Ver cÃ¡psula personal propia | No | SÃ­ | SÃ­ | N/A | N/A |
| Abrir cÃ¡psula propia disponible | No | SÃ­ | SÃ­ | N/A | N/A |

## 9. Requisitos funcionales

La prioridad se marca `Pendiente` cuando no existe una prioridad de negocio en cÃ³digo/documentaciÃ³n; no se infiere una prioridad distinta.

| ID | Nombre | DescripciÃ³n | Actor | Estado | Evidencia |
|---|---|---|---|---|---|
| RF-AUT-001 | Registro | Crear usuario y mostrar cÃ³digos iniciales de recuperaciÃ³n una sola vez. | Visitante | Implementado | AccountController.Register |
| RF-AUT-002 | Inicio de sesiÃ³n | Identificar usuario por correo y contraseÃ±a con bloqueo tras intentos fallidos. | Visitante | Implementado | AccountController.Login, Program Identity options |
| RF-AUT-003 | Cierre de sesiÃ³n | Terminar la sesiÃ³n autenticada. | Usuario autenticado | Implementado | AccountController.Logout |
| RF-AUT-004 | RotaciÃ³n de cÃ³digos | Revocar cÃ³digos anteriores y generar nuevos tras verificar contraseÃ±a. | Usuario autenticado | Implementado | AccountController.RotateRecoveryCodes, RecoveryCodeService |
| RF-REC-001 | Solicitud de recuperaciÃ³n | Crear solicitud local genÃ©rica usando correo/usuario, telÃ©fono y cÃ³digo. | Visitante | Implementado | AccountRecoveryController.Submit, AccountRecoveryService.RequestAsync |
| RF-REC-002 | Reserva segura | Reservar atÃ³micamente un cÃ³digo disponible e invalidar solicitudes previas. | Sistema | Implementado | AccountRecoveryService.RequestAsync |
| RF-REC-003 | Aprobar recuperaciÃ³n | Aprobar con justificaciÃ³n y no aceptar revisiÃ³n propia. | Admin | Implementado | AdminRecoveryController.Approve, AccountRecoveryService.ApproveAsync |
| RF-REC-004 | RevisiÃ³n manual | Derivar una solicitud a segundo administrador. | Admin | Implementado | AccountRecoveryService.MarkForManualReviewAsync |
| RF-REC-005 | Rechazar recuperaciÃ³n | Rechazar con motivo y liberar cÃ³digo reservado. | Admin | Implementado | AccountRecoveryService.RejectAsync |
| RF-REC-006 | Emitir contraseña temporal | Aprobar tras OTP, emitir contraseña temporal expirable y exigir cambio antes de continuar. | Admin/usuario | Implementado | AccountRecoveryService.ApproveAsync, TemporaryPasswordChangeMiddleware |
| RF-REC-007 | Probar posesión del teléfono | Enviar manualmente y verificar OTP hash de un solo uso, con caducidad e intentos limitados. | Admin/usuario | Implementado | AccountRecoveryPhoneProofService |
| RF-REC-008 | Renovar códigos perdidos | Aprobar renovación tras prueba telefónica por dos administradores y emitir 10 códigos nuevos. | Admin | Implementado | AccountRecoveryService.ApproveCodeRenewalAsync |
| RF-REC-009 | Cambiar contraseña | Exigir cambio de contraseña temporal o contraseña actual en los flujos separados. | Usuario autenticado | Implementado | AccountController.ChangeTemporaryPassword, ChangePassword |
| RF-PER-001 | Editar perfil | Actualizar nombre, zona horaria, perfil pÃºblico y biografÃ­a. | Usuario autenticado | Implementado | ProfileController.Index |
| RF-PER-002 | Perfil pÃºblico | Exponer una vista pÃºblica mediante slug cuando estÃ© habilitado. | Visitante | Implementado | ProfileController.PublicProfile |
| RF-PER-003 | Cambiar telÃ©fono | Actualizar telÃ©fono con contraseÃ±a y cancelar recuperaciones vigentes. | Usuario autenticado | Implementado | ProfileController.UpdatePhone |
| RF-PER-004 | Gestionar fotos | Subir/reemplazar/eliminar fotografÃ­a y portada. | Usuario autenticado | Implementado | ProfileController.UploadPhoto/RemovePhoto/UploadCover/RemoveCover |
| RF-DAS-001 | Consultar dashboard | Mostrar resumen limitado de objetivos, hitos, diarios y cÃ¡psulas accesibles. | Usuario autenticado | Implementado | DashboardController.Index, DashboardService.GetAsync |
| RF-GOL-001 | Crear objetivo | Crear objetivo personal o asociado a recorrido editable. | Usuario autenticado | Implementado | GoalService.CreateGoalAsync |
| RF-GOL-002 | Consultar objetivos | Listar objetivos visibles con filtros y permisos. | Usuario autenticado | Implementado | GoalService.GetGoalsAsync |
| RF-GOL-003 | Editar objetivo | Modificar datos si tiene permiso. | Owner/Editor | Implementado | GoalService.UpdateGoalAsync |
| RF-GOL-004 | Actualizar progreso manual | Cambiar progreso entre 0 y 100 con concurrencia. | Owner/Editor | Implementado | GoalsController.UpdateProgress, GoalService.UpdateProgressAsync |
| RF-GOL-005 | Cambiar estado | Transicionar objetivo Active/Paused/Completed segÃºn reglas. | Owner/Editor | Implementado | GoalService.ChangeStatusAsync |
| RF-GOL-006 | Cambiar modo progreso | Alternar Manual/Automatic y recalcular si corresponde. | Owner/Editor | Implementado | GoalService.ChangeProgressModeAsync |
| RF-GOL-007 | Eliminar objetivo | Eliminar objetivo si el usuario tiene permiso de borrado. | Owner | Implementado | GoalService.DeleteGoalAsync |
| RF-MIL-001 | Crear hito | Crear hito asociado a objetivo editable. | Owner/Editor | Implementado | MilestoneService.CreateMilestoneAsync |
| RF-MIL-002 | Gestionar hito | Consultar, editar, cambiar estado o eliminar hito. | Owner/Editor | Implementado | MilestonesController, MilestoneService |
| RF-MIL-003 | Recalcular progreso | Actualizar progreso del objetivo automÃ¡tico al cambiar hitos. | Sistema | Implementado | MilestoneService.RecalculateGoalInsideTransactionAsync |
| RF-INV-001 | Invitar a objetivo | Invitar usuarios registrados con rol Editor/Reader. | Owner/Editor segÃºn implementaciÃ³n | Implementado | GoalInvitationService.InviteUsersAsync |
| RF-INV-002 | Responder invitaciÃ³n objetivo | Aceptar/rechazar invitaciÃ³n pendiente vigente. | Usuario invitado | Implementado | GoalInvitationService.AcceptAsync/RejectAsync |
| RF-INV-003 | Revocar invitaciÃ³n objetivo | Revocar invitaciÃ³n pendiente. | Usuario autorizador | Implementado | GoalInvitationService.RevokeAsync |
| RF-INV-004 | Invitar a recorrido | Invitar cuenta registrada con vigencia de 7 dÃ­as. | Owner recorrido | Implementado | SharedJourneyService.InviteAsync |
| RF-INV-005 | Responder invitaciÃ³n recorrido | Aceptar/rechazar invitaciÃ³n local. | Usuario invitado | Implementado | SharedJourneyService.AcceptInvitationAsync/RejectInvitationAsync |
| RF-JOU-001 | Crear recuerdo | Crear entrada personal o compartida con fecha local y etiquetas. | Usuario autenticado | Implementado | JournalService.CreateAsync |
| RF-JOU-002 | Consultar recuerdos | Buscar, filtrar por etiqueta y paginar. | Usuario autenticado | Implementado | JournalService.GetIndexAsync |
| RF-JOU-003 | Editar/eliminar recuerdo | Modificar o borrar con comprobaciÃ³n de autorizaciÃ³n y concurrencia. | Usuario autorizado | Implementado | JournalService.UpdateAsync/DeleteAsync |
| RF-TAG-001 | Gestionar etiquetas de entrada | Normalizar, reutilizar y asociar hasta 10 etiquetas. | Usuario autenticado | Implementado | JournalService.TryParseTagNames/AddTagsAsync |
| RF-SHJ-001 | Crear recorrido | Crear recorrido y agregar al creador como Owner. | Usuario autenticado | Implementado | SharedJourneyService.CreateAsync |
| RF-SHJ-002 | Consultar recorrido | Mostrar miembros, objetivos e invitaciones vigentes segÃºn rol. | Miembro | Implementado | SharedJourneyService.GetDetailsAsync |
| RF-SHJ-003 | Cambiar rol | Asignar Editor/Reader a miembro existente. | Owner recorrido | Implementado | SharedJourneyService.ChangeMemberRoleAsync |
| RF-SHJ-004 | Revocar miembro invitado | Revocar invitaciÃ³n pendiente de recorrido. | Owner recorrido | Implementado | SharedJourneyService.RevokeInvitationAsync |
| RF-MBK-001 | Crear/editar libro | Crear o actualizar libro Active/Archived. | Usuario propietario | Implementado | MemoryBookService.CreateAsync/UpdateAsync |
| RF-MBK-002 | Gestionar portada | Subir/reemplazar/eliminar portada WebP propia. | Usuario propietario | Implementado | MemoryBookService.SetCoverAsync/RemoveCoverAsync |
| RF-CAP-001 | Crear cÃ¡psula | Sellar mensaje personal con fecha futura y objetivo personal opcional. | Usuario autenticado | Implementado | TimeCapsuleService.CreateAsync |
| RF-CAP-002 | Consultar cÃ¡psula | Mostrar estado sin exponer contenido sellado. | Usuario propietario | Implementado | TimeCapsuleService.GetDetailsAsync |
| RF-CAP-003 | Abrir cÃ¡psula | Cambiar a Opened solo cuando la fecha llegÃ³. | Usuario propietario | Implementado | TimeCapsuleService.OpenAsync |
| RF-EVI-001 | Evidencias | Entidad disponible para relacionar archivos a diario/hito. | Pendiente de actor | Modelado | Evidence.cs, EvidenceConfiguration.cs |
| RF-MED-001 | Procesar imagen | Validar y convertir JPG/PNG a WebP de hasta 5 MB almacenado. | Usuario autenticado | Implementado | ImageService.UploadAsync |
| RF-MED-002 | Servir imagen | Servir perfil pÃºblico o activo privado segÃºn propiedad. | Visitante/usuario | Implementado | MediaController.Get |
| RF-USR-001 | Buscar usuarios registrados | Buscar candidatos autenticados para invitaciones. | Usuario autenticado | Implementado | UsersApiController.Search |

La respuesta pública de recuperación conserva una forma genérica: muestra identificador y credencial señuelo cuando no se crea una solicitud, y los valores reales cuando sí se crea. Una revisión manual requiere un segundo administrador distinto tanto para aprobar como para rechazar. Véase [AUDITORIA_Y_CORRECCION_RECUPERACION.md](AUDITORIA_Y_CORRECCION_RECUPERACION.md) y [FLUJO_RECUPERACION_Y_TOKENS.md](../architecture/FLUJO_RECUPERACION_Y_TOKENS.md).

No se identificaron requisitos implementados adicionales para evidencias, adjuntos o CRUD independiente de etiquetas.

## 10. Requisitos no funcionales

| ID | CategorÃ­a | Estado demostrado | Evidencia |
|---|---|---|---|
| RNF-SEG-001 | Identidad | ContraseÃ±as, bloqueo, sello, correo Ãºnico y token temporal. | Program.cs, AccountController, RecoveryCodeService |
| RNF-SEG-002 | AutorizaciÃ³n | `[Authorize]`, roles Admin y comprobaciones por recurso. | 15 controladores y servicios |
| RNF-SEG-003 | Antiforgery | ValidaciÃ³n global y cookies HttpOnly/SameSite. | Program.cs |
| RNF-SEG-004 | Rate limiting | 10 intentos por 60 segundos por IP por defecto, configurable. | Program.cs |
| RNF-SEG-005 | Cabeceras/CSP | CSP nonce, nosniff, frame deny, referrer y HSTS. | Program.cs |
| RNF-SEG-006 | Privacidad de medios | Activos privados reservados al propietario; perfiles pÃºblicos controlados. | MediaController.Get |
| RNF-SEG-007 | Hashing | Identificadores/cÃ³digos/credenciales con SHA-256 o PasswordHasher donde corresponde. | SecurityHash, RecoveryCodeService |
| RNF-SEG-008 | ProtecciÃ³n de entradas | DataAnnotations, validaciÃ³n manual de fechas y normalizaciÃ³n. | ViewModels y controladores |
| RNF-DAT-001 | Persistencia | PostgreSQL con EF Core y migraciones versionadas. | TimeCapsule.csproj, ApplicationDbContext, Migrations |
| RNF-DAT-002 | Integridad relacional | Claves forÃ¡neas, restricciones DELETE y Ã­ndices. | Data/Configurations |
| RNF-DAT-003 | Restricciones | CHECK para estados, tamaÃ±os, dimensiones y fechas. | 21 configuraciones EF Core |
| RNF-DAT-004 | Concurrencia | `UpdatedAt` o `Version` usados como tokens y nuevas filas generan Guid. | GoalConfiguration, JournalEntryConfiguration, Recovery configurations |
| RNF-DAT-005 | Transacciones | Transacciones explÃ­citas en registro, recuperaciÃ³n, diarios y recorridos. | AccountController, AccountRecoveryService, SharedJourneyService, JournalService |
| RNF-DAT-006 | Almacenamiento de imagen | BYTEA para contenido WebP y metadatos en PostgreSQL. | ImageAssetConfiguration |
| RNF-REN-001 | PaginaciÃ³n | Journal usa pÃ¡gina, tamaÃ±o y cÃ¡lculo de pÃ¡ginas. | JournalService.GetIndexAsync |
| RNF-REN-002 | LÃ­mites de consulta | Dashboard limita objetivos/hitos/diario/cÃ¡psulas a 5 filas. | DashboardService |
| RNF-REN-003 | Procesamiento de imagen | Decodifica, valida lÃ­mites y codifica a WebP. | ImageService |
| RNF-REN-004 | Modo asÃ­ncrono | Operaciones de base de datos usan EF Core async y CancellationToken. | Servicios/controladores |
| RNF-REN-005 | Manejo de concurrencia | Conflictos devueltos como errores y no como fallback silencioso. | Servicios de objetivos, hitos, diarios y recuperaciÃ³n |
| RNF-DISP-001 | Disponibilidad | No se encontraron mÃ©tricas, SLA ni pruebas de carga; pendiente. | Evidencia insuficiente |
| RNF-USAB-001 | Responsive | Layout Razor y componentes mÃ³viles; existencia visual no mÃ©trica. | Views/Shared, Views |
| RNF-USAB-002 | Mensajes | TempData y ModelState muestran errores/confirmaciones. | Controladores |
| RNF-USAB-003 | NavegaciÃ³n | Redirecciones, menÃºs lateral y mÃ³vil, perfiles y detalles. | Views/Shared y controladores |
| RNF-ACC-001 | Accesibilidad | No se encontraron auditorÃ­as automatizadas ni etiquetado completo verificable. | Evidencia insuficiente |
| RNF-DISP-002 | Dependencias externas | No hay proveedores externos activos registrados. | Program.cs, README |

## 11. Reglas de negocio

| ID | Regla | MÃ³dulos | Evidencia |
|---|---|---|---|
| RB-001 | Cada objetivo personal pertenece a un Ãºnico propietario y solo Ã©l tiene permisos completos. | Goals | GoalAuthorizationService |
| RB-002 | Objetivos compartidos permiten Owner/Editor/Reader; Reader no modifica. | Goals, Shared Journeys | GoalAuthorizationService |
| RB-003 | Un goal Editor puede editar progreso/estado, pero no eliminar. | Goals | GoalAuthorizationService |
| RB-004 | Participantes directos de objetivo admiten Owner/Editor/Reader. | Goals, invitations | GoalAuthorizationService, IGoalInvitationService |
| RB-005 | Invitaciones directas no permiten rol Owner. | Goal invitations | GoalInvitationTests, GoalInvitationService |
| RB-006 | Invitaciones pendientes vencen a los 7 dÃ­as. | Goal/Shared invitations | GoalInvitationService, SharedJourneyService |
| RB-007 | Solo se invitan cuentas ya registradas. | Goal/Shared invitations | SharedJourneyService.InviteAsync |
| RB-008 | No se permite auto-invitaciÃ³n. | Shared journeys | SharedJourneyService.InviteAsync |
| RB-009 | GoalActive/Paused/Completed tienen transiciÃ³n controlada. | Goals | GoalService.IsTransitionAllowed |
| RB-010 | El progreso manual admite valores 0â€“100. | Goals | GoalsController.UpdateProgress |
| RB-011 | El progreso automÃ¡tico se calcula por hitos completados dentro de 0â€“100. | Goals/Milestones | GoalProgressCalculator |
| RB-012 | Completar todos los hitos completa automÃ¡ticamente el objetivo; reactivar pendiente puede reabrirlo. | Goals/Milestones | GoalProgressCalculator |
| RB-013 | Los estados de hito son Pending/InProgress/Completed. | Milestones | MilestoneStatus |
| RB-014 | Las entradas compartidas requieren recorrido no archivado y permiso Owner/Editor. | Journal | JournalService.CanWriteInJourneyAsync |
| RB-015 | Las etiquetas permiten mÃ¡ximo 10 y 30 caracteres cada una. | Journal/Tags | JournalService.TryParseTagNames |
| RB-016 | Un recuerdo solo puede asociarse a un libro activo propio. | Journal/Memory Books | JournalService.CreateAsync/UpdateAsync |
| RB-017 | El recorrido local solo permite invitaciones Editor/Reader. | Shared Journeys | SharedJourneyService.InviteAsync |
| RB-018 | Solo Owner puede cambiar roles, revocar invitaciones o gestionar participantes. | Shared Journeys | SharedJourneyService |
| RB-019 | No hay transferencia de propiedad de recorrido desde la interfaz. | Shared Journeys | ChangeMemberRoleAsync |
| RB-020 | Los recorridos archivados no permiten invitaciÃ³n ni creaciÃ³n de objetivos. | Shared Journeys/Goals | SharedJourneyService, GoalAuthorizationService |
| RB-021 | Las cÃ¡psulas personales solo usan fecha futura y objetivos personales propios. | Time Capsules | TimeCapsuleService.CreateAsync |
| RB-022 | El contenido sellado no se expone antes de la apertura. | Time Capsules | TimeCapsuleService.GetDetailsAsync |
| RB-023 | Solo el propietario puede abrir su cÃ¡psula una vez disponible. | Time Capsules | TimeCapsuleService.OpenAsync |
| RB-024 | Las imÃ¡genes admiten solo JPG/JPEG/PNG de entrada y se almacenan como WebP. | Media | ImageService |
| RB-025 | MÃ¡ximo 10 MB por carga y 5 MB WebP almacenado. | Media | ImageService, ImageAssetConfiguration |
| RB-026 | Los activos privados solo se sirven al propietario; perfil pÃºblico sirve activos vinculados a perfil habilitado. | Media | MediaController.Get |
| RB-027 | Las solicitudes de recuperaciÃ³n son genÃ©ricas ante coincidencia fallida. | Recovery | AccountRecoveryService.GenericSuccess |
| RB-028 | Los cÃ³digos de recuperaciÃ³n se muestran una sola vez y se reservan por solicitud. | Recovery | AccountController.Register, RecoveryCodeService |
| RB-029 | La revisiÃ³n manual requiere otro administrador distinto. | Recovery | AccountRecoveryService.ApproveAsync/MarkForManualReviewAsync |
| RB-030 | Una solicitud aprobada vence segÃºn configuraciÃ³n (60 minutos por defecto). | Recovery | AccountRecoveryController, appsettings.json |
| RB-031 | Cambiar telÃ©fono cancela solicitudes vigentes y libera reservas. | Profile/Recovery | ProfileController.UpdatePhone |
| RB-032 | Concurrencia: objetivos, hitos, diarios y recuperaciones usan valores/tokens de concurrencia. | Goals/Milestones/Journal/Recovery | Configurations |
| RB-033 | Eliminar un usuario no estÃ¡ implementado como operaciÃ³n funcional. | Identity | Evidencia insuficiente |
| RB-034 | ConservaciÃ³n/eliminaciÃ³n de datos personales no tiene polÃ­tica funcional completa documentada en cÃ³digo. | Global | Evidencia insuficiente |

## 12. Estados y ciclos de vida

| Entidad | Estados | Transiciones/condiciones confirmadas | AutorizaciÃ³n |
|---|---|---|---|
| Goal | Active, Paused, Completed | Cambios permitidos por GoalService; progresos automÃ¡ticos pueden completar/reactivar. | Owner/Editor; Reader no |
| Milestone | Pending, InProgress, Completed | Cambio de estado; recalculo inmediato del objetivo automÃ¡tico. | Owner/Editor |
| Goal invitation | Pendingâ†’Accepted/Rejected/Revoked/Expired | Expira por tiempo; invitado acepta/rechaza; autorizador revoca. | Invitado o autorizador |
| Shared Journey invitation | Pendingâ†’Accepted/Rejected/Revoked/Expired | Expira a 7 dÃ­as; destinatario acepta/rechaza; Owner revoca. | Owner/destinatario |
| Recovery request | Pending, Approved, Rejected, Expired, Used, Cancelled, ManualReview | AprobaciÃ³n, rechazo, derivaciÃ³n, expiraciÃ³n, uso o cancelaciÃ³n por cÃ³digo/telÃ©fono. | Usuario solicita; Admin decide |
| Recovery code | Disponibleâ†’Reservadoâ†’Consumido/Revocado | Reserva atÃ³mica, consumo al restablecer, revocaciÃ³n por rotaciÃ³n/cancelaciÃ³n. | Sistema/usuario |
| Time capsule | Sealedâ†’Availableâ†’Opened | Sealed hasta fecha; Available al llegar; Opened al acciÃ³n del propietario. | Propietario |
| Memory book | Active, Archived | Seleccionables al crear/editar. | Propietario |

No existe estado confirmable para Evidence ni TimeCapsuleAttachment.

## 13. Integraciones y procesos externos

| IntegraciÃ³n | Estado | Evidencia |
|---|---|---|
| PostgreSQL/Npgsql | Existente | Program.cs, ApplicationDbContext |
| ASP.NET Core Identity | Existente | Program.cs |
| SkiaSharp | Existente para procesamiento de imÃ¡genes | ImageService |
| SMTP | No registrado ni activo | README, ausencia de clases/registro |
| WhatsApp/Meta | Modelado remanente; no activo | Enum/campos sin servicio registrado |
| Almacenamiento externo | No registrado | imÃ¡genes usan BYTEA |
| API externa autenticaciÃ³n | No encontrada | no hay proveedor externo |

La afirmaciÃ³n de envÃ­o SMTP/WhatsApp en [AUDITORÃA_REPORT.md](../../AUDITORÃA_REPORT.md) contradice el cÃ³digo actual y README: no existen clases ni registros de esos servicios.

## 14. Matriz de trazabilidad

| Ãrea | CÃ³digo | Pruebas |
|---|---|---|
| Identidad/recuperaciÃ³n | AccountController, RecoveryCodeService, AccountRecoveryService, AdminRecoveryController | AccountRecoveryStatusTests, LocalFirstRecoveryTests |
| Objetivos/permisos | GoalService, GoalAuthorizationService, GoalProgressCalculator | GoalAuthorizationServiceTests, GoalProgressCalculatorTests, DataIsolationTests |
| Invitaciones objetivos | GoalInvitationService, GoalInvitationsController | GoalInvitationServiceTests, GoalInvitationTests |
| Recorridos e invitaciones | SharedJourneyService, SharedJourneysController | LocalInvitationTests, DataIsolationTests |
| Diario/tags | JournalService, JournalController | DataIsolationTests; no existe suite especÃ­fica de Journal create/update/tagging |
| Hitos | MilestoneService, MilestonesController | No existe suite especÃ­fica dedicada |
| CÃ¡psulas | TimeCapsuleService, TimeCapsulesController | TimeCapsuleServiceTests |
| Libros/medios | MemoryBookService, ImageService, MediaController | ImageProcessingTests |
| PostgreSQL/concurrencia | Configurations, migrations | PostgreSqlConnectivityTests |
| Dashboard/perfiles | DashboardService, ProfileController | Sin pruebas especÃ­ficas identificadas |

## 15. Funcionalidades incompletas

| Hallazgo | ClasificaciÃ³n | Evidencia necesaria |
|---|---|---|
| CÃ¡psulas compartidas no implementadas | Pendiente | README explÃ­citamente fuera de alcance; TimeCapsule solo permite objetivo personal y SharedJourneyId=null |
| Evidence sin flujo | Modelado | entidad/configuraciÃ³n/migraciÃ³n, no controlador/servicio |
| TimeCapsuleAttachment sin flujo | Modelado | entidad/configuraciÃ³n/migraciÃ³n, no controlador/servicio |
| Adjuntos completos de cÃ¡psulas | Fuera de alcance actual | README y ausencia de flujo |
| Carga completa de evidencias | Fuera de alcance actual | README y ausencia de flujo |
| CRUD independiente de Tag | Parcial | tags existen solo dentro de Journal |
| Archivar recorrido | No se encontrÃ³ acciÃ³n | IsArchived existe pero no hay mÃ©todo de cambio |
| Transferencia de propiedad | No implementada | ChangeMemberRoleAsync rechaza Owner |
| EliminaciÃ³n de cuenta | No determinada | no existe flujo |
| EliminaciÃ³n y retenciÃ³n integral de datos | No determinada | no existe polÃ­tica funcional completa en cÃ³digo |
| CancelaciÃ³n/salida de miembro | No encontrada | no existe operaciÃ³n confirmada |
| EliminaciÃ³n de libro de recuerdos | No encontrada | no hay acciÃ³n ni mÃ©todo confirmados |
| Evidencias/attachments en migraciones | Pendiente de validar uso | las entidades existen, el flujo no |
| Cobertura browser E2E | Pendiente | README y reportes indican cobertura incompleta |

## 16. Brechas, contradicciones y decisiones pendientes

1. **AUDITORÃA_REPORT.md es histÃ³rico y contradice el cÃ³digo:** menciona servicios SMTP/WhatsApp y archivos que no existen. Estado actual: README y cÃ³digo indican que fueron retirados o nunca estÃ¡n registrados.
2. **Informe tÃ©cnico de patrones no forma parte de inventario funcional:** el documento `AUDITORÃA_REPORT.md` contiene afirmaciones sin correspondencia actual y no debe usarse como fuente funcional.
3. **Shared Journey.archive:** la entidad tiene `IsArchived`, pero no se encontrÃ³ acciÃ³n para archivarla/desarchivarla.
4. **Propiedad de recorrido:** no hay transferencia confirmada.
5. **CÃ¡psulas:** las rutas son personales; no existe flujo compartido.
6. **Evidencias/adjuntos:** falta decisiÃ³n sobre formato, propiedad, almacenamiento, eliminaciÃ³n y privacidad.
7. **Retention/deletion:** falta decisiÃ³n sobre borrado lÃ³gico, borrado definitivo y conservaciÃ³n.
8. **Admin de recuperaciÃ³n:** asignaciÃ³n global Admin requiere operaciÃ³n externa; no existe UI.
9. **WhatsApp:** no existe proveedor automático; los estados y auditoría registran entregas manuales del flujo de recuperación.
10. **Prioridad de requisitos:** no existe prioridad formal ni criterios de aceptaciÃ³n en cÃ³digo; pendiente de responsable.
11. **Accesibilidad:** no hay auditorÃ­a verificable ni mÃ©tricas.
12. **Disponibilidad/rendimiento:** no hay SLA, carga ni umbrales medidos.

## 17. Conclusiones

- El nÃºcleo de identidad, recuperaciÃ³n local, objetivos, hitos, diarios, recorridos, invitaciones, libros, imÃ¡genes y cÃ¡psulas personales estÃ¡ implementado.
- La autorizaciÃ³n se aplica en backend por rol global y por rol/propiedad de recursos; no depende solo de ocultar controles.
- La recuperaciÃ³n usa controles locales fuertes: cÃ³digos hash, reserva atÃ³mica, aprobaciÃ³n manual y control de concurrencia.
- Evidencias, adjuntos de cÃ¡psulas, SMTP/WhatsApp y cÃ¡psulas compartidas no deben considerarse implementados.
- El proyecto requiere decisiones formales sobre eliminaciÃ³n/retenciÃ³n, archivado, propiedad compartida y adjuntos.

## 18. Control de calidad realizado

- Revisados los 15 controladores.
- Revisados los servicios registrados en `Program.cs` y carpetas adicionales.
- Clasificadas las 21 entidades.
- Inspeccionadas las 21 configuraciones EF Core y las 8 migraciones numeradas mÃ¡s el snapshot.
- Diferenciados roles Identity y roles de participaciÃ³n.
- Contrastada documentaciÃ³n histÃ³rica y cÃ³digo actual.
- Excluidos requisitos futuros o solo documentados.

## 19. Actualización del flujo de recuperación

Esta sección sustituye el resumen de recuperación de las secciones 5.2 y 5.3 y el requisito RF-REC-006 de la sección 9, que describían el flujo anterior de restablecimiento directo.

- El registro y rotación siguen generando 10 códigos aleatorios y mostrando sus valores una sola vez con opciones para copiar y descargar. Solo se guardan hashes.
- La recuperación de contraseña requiere código disponible y coincidencia con el teléfono registrado. Si aún no está confirmado, el OTP enviado manualmente lo confirma antes de aprobar. Los datos no coincidentes producen la misma respuesta genérica con valores señuelo no persistidos.
- La solicitud de renovación “No tengo mis códigos” no requiere código, pero requiere OTP enviado al teléfono registrado y aprobación por un segundo administrador.
- El OTP de ocho dígitos se envía manualmente por un administrador, se almacena solo como hash, dura hasta 10 minutos y se consume una vez con un máximo de cinco intentos fallidos.
- La aprobación de recuperación emite una contraseña temporal independiente, expirable y de un solo uso para iniciar sesión, y obliga a cambiarla antes de acceder al resto de la aplicación.
- El cambio normal de contraseña requiere la contraseña actual y es un flujo separado.
- El panel administrativo es una cola compartida para rol `Admin`, limitada a 200 solicitudes recientes. El teléfono no confirmado bloquea la aprobación y la entrega hasta completar la prueba OTP.

El diseño y las transiciones se documentan en [FLUJO_RECUPERACION_Y_TOKENS.md](../architecture/FLUJO_RECUPERACION_Y_TOKENS.md).

