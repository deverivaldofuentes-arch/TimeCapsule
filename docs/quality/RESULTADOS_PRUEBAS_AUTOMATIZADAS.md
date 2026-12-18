# Resultados de Pruebas Automatizadas — Actividad 3 (Fase 1)

> **Corte histórico:** este informe describe la ejecución del 16 de diciembre de 2026, anterior a la migración local-first. No representa el inventario actual: desde entonces se retiró `WhatsAppSenderTests` y se añadieron pruebas de recuperación local e invitaciones locales. El estado actual y sus límites PostgreSQL se registran en [README.md](../../README.md).

**Proyecto:** TimeCapsule (`TimeCapsule.csproj` / `TimeCapsule.Tests/TimeCapsule.Tests.csproj`)  
**Fecha de ejecución:** 16 de diciembre de 2026 (`23:42:25` – `23:42:33` `-04:00`)  
**Evidencia TRX:** `TestResults/Actividad3/Actividad3_Automatizadas.trx`

---

## 1. Objetivo

Implementar, compilar desde cero (`dotnet clean` + `dotnet test` sin `--no-build`), ejecutar de forma aislada y documentar al menos cinco pruebas automatizadas adicionales orientadas al comportamiento real del negocio en **TimeCapsule**, cubriendo las áreas prioritarias **PR-01 a PR-05** sin modificar código productivo, sin alterar migraciones ni el proveedor PostgreSQL y sin exponer credenciales ni acceder a la base de datos de desarrollo o producción.

---

## 2. Entorno de ejecución

- **Sistema operativo:** Windows (arquitectura 64-bit).
- **SDK de .NET instalado:** `11.0.101`.
- **Target Framework:** `net10.0` (runtime `.NET 10.0.16` 64-bit).
- **Control de versiones y respaldo:** El directorio `C:\UPDS\TimeCapsule` no contiene repositorio Git (`.git` inexistente). Antes de crear archivos nuevos, se verificó y generó una copia de seguridad del estado previo en `C:\UPDS\TimeCapsule_Backup_PreActividad3.zip` (excluyendo `bin`, `obj`, `.vs` y `TestResults`).
- **Aislamiento de datos y servicios externos:**
  - En User Secrets únicamente existe `ConnectionStrings:DefaultConnection` apuntando a la base local de desarrollo (`timecapsule_v2`); no existe una base PostgreSQL dedicada exclusivamente a pruebas configurada en el entorno.
  - Ninguna prueba ejecutada se conecta a PostgreSQL, lee secretos reales ni envía correos o mensajes de WhatsApp reales.
  - Las pruebas que requieren `ApplicationDbContext` usan **EF Core InMemory** (`Microsoft.EntityFrameworkCore.InMemory 10.0.15`) con un nombre de base único (`Guid.NewGuid()`) por caso de prueba, y los servicios dependientes de correo utilizan un stub (`DisabledEmailSender` con `IsConfigured = false`).

---

## 3. Framework utilizado

- **Framework de pruebas:** `xUnit` (`xunit 2.9.3`).
- **Adaptador VSTest:** `xunit.runner.visualstudio 3.1.4` (`xUnit.net VSTest Adapter v3.1.4+50e68bbb8b`).
- **Test SDK:** `Microsoft.NET.Test.Sdk 17.14.1`.
- **Proveedor en memoria para casos compatibles:** `Microsoft.EntityFrameworkCore.InMemory 10.0.15`.
- **Cobertura / análisis instalado en el proyecto de pruebas:** `coverlet.collector 6.0.4`.

---

## 4. Inventario de pruebas anteriores

Las pruebas existentes en `TimeCapsule.Tests/` suman **30 casos** distribuidos en 5 archivos y se conservaron intactas:

| Archivo | Casos | Qué evalúa realmente | Clasificación funcional |
|---|---:|---|---|
| `AccountRecoveryStatusTests.cs` | 10 | 1 prueba por reflexión de `[Authorize(Roles = "Admin")]` en `AdminRecoveryController`; 6 casos `[InlineData]` sobre `Enum.IsDefined(AccountRecoveryStatus)`; 3 casos `[InlineData]` sobre `Enum.IsDefined(WhatsAppDeliveryStatus)`. | Insuficiente (reflexión y enumeraciones; no ejecuta lógica de negocio). |
| `GoalInvitationTests.cs` | 10 | 1 prueba por reflexión de `[Authorize]` en `GoalInvitationsController`; 1 prueba sobre un arreglo local en memoria que excluye `GoalParticipantRole.Owner`; 5 casos sobre `GoalInvitationStatus` y 3 sobre `GoalParticipantRole`. | Insuficiente (reflexión, constantes locales y enumeraciones). |
| `ImageProcessingTests.cs` | 5 | Prueba `ImageService.UploadAsync` con `ApplicationDbContext` InMemory y `SkiaSharp`: conversión de PNG/JPEG a WebP, rechazo de bytes inválidos, rechazo de dimensiones > 4096 px y rechazo de archivos > 10 MB. | Funcional real (lógica real de procesamiento y validación). |
| `SecurityHashTests.cs` | 4 | Prueba `SecurityHash`: longitud/formato SHA-256 (64 hex), normalización de teléfono, enmascaramiento parcial (`MaskPhone`) e insensibilidad a mayúsculas/espacios en `Sha256NormalizedIdentifier`. | Funcional real (lógica unitaria criptográfica/formato). |
| `WhatsAppSenderTests.cs` | 1 | Prueba `MetaWhatsAppSender.SendTemplateAsync` con `WhatsAppOptions { Enabled = false }`, verificando que no simula éxito y retorna `NOT_CONFIGURED`. | Funcional real (guarda de configuración). |

Resumen del inventario previo: **30 casos totales** (20 casos de reflexión/enumeraciones/arreglos locales y **10 casos de comportamiento real**).

---

## 5. Pruebas nuevas implementadas

Se agregaron **5 archivos de prueba** nuevos en `TimeCapsule.Tests/` que aportan **31 casos de ejecución reales** (16 métodos `[Fact]`/`[Theory]`, expandidos a 31 ejecuciones xUnit):

| ID | Archivo nuevo | Método de prueba | Casos |
|---|---|---|---:|
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `CalculateAutomaticProgress_HandlesMilestonesAndBounds` (`[Theory]`, 9 filas) | 9 |
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `RecalculateAutomaticGoalState_WhenNoMilestones_SetsZeroProgressAndKeepsActive` | 1 |
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `RecalculateAutomaticGoalState_WhenAllMilestonesCompleted_CompletesGoalAndPreservesFirstCompletionTimestamp` | 1 |
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `RecalculateAutomaticGoalState_WhenCompletedGoalHasPendingMilestone_ReactivatesGoal` | 1 |
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `RecalculateAutomaticGoalState_WhenPaused_UpdatesProgressWithoutAutoCompleting` | 1 |
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `RecalculateAutomaticGoalState_WhenManualMode_LeavesGoalUntouched` | 1 |
| PR-01 | `TimeCapsule.Tests/GoalProgressCalculatorTests.cs` | `ReactivateAutomaticGoalState_WhenPausedWithAllMilestonesCompleted_TransitionsToCompleted` | 1 |
| PR-02 | `TimeCapsule.Tests/GoalAuthorizationServiceTests.cs` | `GetPermissionsForGoalAsync_PersonalGoal_AllowsOwnerAndDeniesOutsider` | 1 |
| PR-02 | `TimeCapsule.Tests/GoalAuthorizationServiceTests.cs` | `GetPermissionsForGoalAsync_SharedJourneyRoles_EnforceOwnerEditorReaderAndOutsider` | 1 |
| PR-02 | `TimeCapsule.Tests/GoalAuthorizationServiceTests.cs` | `GetPermissionsForGoalAsync_DirectGoalParticipants_EnforceEditorReaderAndDenyOutsider` | 1 |
| PR-02 | `TimeCapsule.Tests/GoalAuthorizationServiceTests.cs` | `CanCreateInSharedJourneyAsync_RespectsMembershipRoleAndArchiveFlag` | 1 |
| PR-03 | `TimeCapsule.Tests/TimeCapsuleServiceTests.cs` | `CreateAsync_WithFutureDate_CreatesSealedCapsule_AndRejectsPastDate` | 1 |
| PR-03 | `TimeCapsule.Tests/TimeCapsuleServiceTests.cs` | `GetDetailsAsync_WhenSealed_DoesNotExposeContentOrAllowOpening_AndHidesFromOtherUsers` | 1 |
| PR-03 | `TimeCapsule.Tests/TimeCapsuleServiceTests.cs` | `GetIndexAsync_TransitionsStatusFromSealedToAvailableWhenOpeningDateElapses` | 1 |
| PR-03 | `TimeCapsule.Tests/TimeCapsuleServiceTests.cs` | `GetDetailsAsync_WhenAlreadyOpened_ExposesContentToOwnerOnly` | 1 |
| PR-04 | `TimeCapsule.Tests/GoalInvitationServiceTests.cs` | `InviteUsersAsync_RejectsOwnerRole_AndRejectsUnauthorizedReader` | 1 |
| PR-04 | `TimeCapsule.Tests/GoalInvitationServiceTests.cs` | `AcceptAsync_ValidPendingInvitation_CreatesParticipantWithAssignedRoleAndMarksAccepted` | 1 |
| PR-04 | `TimeCapsule.Tests/GoalInvitationServiceTests.cs` | `AcceptAsync_ExpiredInvitation_MarksExpiredAndDoesNotAddParticipant` | 1 |
| PR-04 | `TimeCapsule.Tests/GoalInvitationServiceTests.cs` | `AcceptAsync_DifferentUserOrRevokedInvitation_IsRejectedWithoutAddingParticipant` | 1 |
| PR-05 | `TimeCapsule.Tests/DataIsolationTests.cs` | `GoalService_IsolatesPersonalGoalsFromExternalUsers_AndBlocksReaderEdit` | 1 |
| PR-05 | `TimeCapsule.Tests/DataIsolationTests.cs` | `JournalService_IsolatesPersonalEntriesAndPreventsExternalDelete` | 1 |
| PR-05 | `TimeCapsule.Tests/DataIsolationTests.cs` | `SharedJourneyService_DeniesNonMembersAndBlocksRoleChangesByNonOwners` | 1 |
| PR-05 | `TimeCapsule.Tests/DataIsolationTests.cs` | `MediaController_Get_ProtectsPrivateAssetsAndServesPublicProfilePhoto` | 1 |

---

## 6. Código y método evaluado

- **PR-01 (`GoalProgressCalculator`, `Services/Goals/GoalProgressCalculator.cs`):**
  - `CalculateAutomaticProgress(int completedMilestones, int totalMilestones)`
  - `RecalculateAutomaticGoalState(Goal goal, int completedMilestones, int totalMilestones, DateTimeOffset now)`
  - `ReactivateAutomaticGoalState(Goal goal, int completedMilestones, int totalMilestones, DateTimeOffset now)`
- **PR-02 (`GoalAuthorizationService`, `Services/Goals/GoalAuthorizationService.cs`):**
  - `GetPermissionsForGoalAsync(Guid goalOwnerId, int? sharedJourneyId, Guid currentUserId, CancellationToken cancellationToken, int? goalId)`
  - `CanCreateInSharedJourneyAsync(int sharedJourneyId, Guid currentUserId, CancellationToken cancellationToken)`
- **PR-03 (`TimeCapsuleService`, `Services/TimeCapsules/TimeCapsuleService.cs`):**
  - `CreateAsync(Guid userId, TimeCapsuleFormViewModel model, CancellationToken cancellationToken)`
  - `GetDetailsAsync(int capsuleId, Guid userId, CancellationToken cancellationToken)`
  - `GetIndexAsync(Guid userId, CancellationToken cancellationToken)`
- **PR-04 (`GoalInvitationService`, `Services/Goals/GoalInvitationService.cs`):**
  - `InviteUsersAsync(int goalId, Guid currentUserId, CreateGoalInvitationsViewModel model, CancellationToken cancellationToken)`
  - `AcceptAsync(Guid invitationId, Guid currentUserId, CancellationToken cancellationToken)`
- **PR-05 (`GoalService`, `JournalService`, `SharedJourneyService`, `MediaController`):**
  - `GoalService.GetGoalsAsync`, `GoalService.GetGoalDetailsAsync`, `GoalService.GetGoalForEditAsync` (`Services/Goals/GoalService.cs`)
  - `JournalService.GetIndexAsync`, `JournalService.GetDetailsAsync`, `JournalService.DeleteAsync` (`Services/Journal/JournalService.cs`)
  - `SharedJourneyService.GetDetailsAsync`, `SharedJourneyService.ChangeMemberRoleAsync` (`Services/SharedJourneys/SharedJourneyService.cs`)
  - `MediaController.Get` (`Controllers/MediaController.cs`)

---

## 7. Resultado esperado

- **PR-01:** `0%` sin hitos o con valores negativos/cero; redondeo `MidpointRounding.AwayFromZero`; `100%` y estado `Completed` (conservando `CompletedAt`) al completar todos los hitos; reactivación a `Active` al quedar hitos pendientes; respeto a estado `Paused` y modo `Manual`.
- **PR-02:** El propietario recibe permisos completos; `Editor` recibe permisos de lectura/edición/progreso/estado pero `CanDelete = false`; `Reader` solo recibe `CanView = true`; usuarios ajenos reciben `GoalPermissions.None`; `CanCreateInSharedJourneyAsync` bloquea lectores, usuarios externos, recorridos archivados e inexistentes.
- **PR-03:** `CreateAsync` exige fecha futura y guarda como `Sealed`; mientras la cápsula está sellada, `GetDetailsAsync` devuelve `Content = null` y `CanOpen = false`, y oculta el registro a terceros (`NotFound`); al vencer `OpeningDate`, `GetIndexAsync` refleja la transición a `Available`; cuando está `Opened`, expone `Content` al propietario.
- **PR-04:** `InviteUsersAsync` rechaza `GoalParticipantRole.Owner` (`ValidationFailed`) y bloquea a `Reader` (`Forbidden`); `AcceptAsync` sobre invitación vigente crea `GoalParticipant` con el rol asignado y marca `Accepted`; sobre invitación vencida marca `Expired` sin crear participante; rechaza usuario distinto (`Forbidden`) o invitación revocada (`ValidationFailed`).
- **PR-05:** Un usuario externo no ve ni accede a metas, entradas de diario, recorridos ni imágenes privadas ajenas (`Forbidden` / `404 NotFound`); los miembros `Reader` no pueden editar metas ni entradas; los miembros `Editor` no pueden cambiar roles en `SharedJourneyService`; las imágenes de perfil públicas sí son accesibles cuando `PublicProfileEnabled = true`.

---

## 8. Resultado real

Todos los comportamientos esperados se cumplieron exactamente según lo diseñado y verificado en las aserciones:

- **Limpieza (`dotnet clean`):** Exitosa (`0 Advertencia(s)`, `0 Errores`, tiempo `00:00:01.56`).
- **Compilación + Ejecución (`dotnet test` sin `--no-build`):** Exitosa (`Compilación` de `TimeCapsule.dll` y `TimeCapsule.Tests.dll` completada sin errores; ejecución de 61 pruebas completada con **61 aprobadas, 0 fallidas, 0 omitidas**).
- **Duración:** `8,4182` segundos reportados por VSTest (`6.42` s de ejecución interna en xUnit).

---

## 9. Comando de ejecución

```powershell
dotnet clean TimeCapsule.Tests/TimeCapsule.Tests.csproj
dotnet test TimeCapsule.Tests/TimeCapsule.Tests.csproj --configuration Debug --logger "console;verbosity=normal" --logger "trx;LogFileName=Actividad3_Automatizadas.trx" --results-directory TestResults/Actividad3
```

---

## 10. Total de pruebas aprobadas y fallidas

| Métrica | Valor observado |
|---|---:|
| **Total descubiertas / ejecutadas** | **61** |
| **Aprobadas (Passed)** | **61** (30 previas + 31 nuevas) |
| **Fallidas (Failed)** | **0** |
| **Omitidas (Skipped / NotExecuted)** | **0** |
| **Resultado global TRX** | `Completed` (`0` errores) |

---

## 11. Defectos o problemas detectados

Durante la inspección y ejecución en esta fase se registraron los siguientes hallazgos técnicos (sin modificar código de producción):

1. **Dependencia de operaciones relacionales específicas de PostgreSQL en servicios de dominio:**
   - `TimeCapsuleService.OpenAsync` y la sincronización `Sealed -> Available` en `TimeCapsuleService.GetDetailsAsync` utilizan `ExecuteUpdateAsync(...)`, método no soportado por EF Core InMemory.
   - `GoalInvitationService` (`SearchUsersAsync`, `GetAvailableUsersAsync`), `GoalService.GetGoalsAsync` (con `Search`) y `JournalService.GetIndexAsync` (con `search`) utilizan `EF.Functions.ILike(...)` específico de Npgsql/PostgreSQL.
   - Varios servicios (`GoalInvitationService`, `GoalService`, `JournalService`, `MilestoneService`, `SharedJourneyService`) abren transacciones explícitas (`BeginTransactionAsync`) y capturan `PostgresException` por violación de unicidad/integridad.
2. **Advertencias de vulnerabilidades conocidas en paquetes NuGet durante la restauración/compilación:**
   - `NU1902` (gravedad moderada, `GHSA-47j5-f64q-w7xc`) en `Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15` y `Microsoft.Extensions.Identity.Core 10.0.15`.
   - `NU1903` (gravedad alta, `GHSA-fq9x-gv3c-8fxr`) en `Microsoft.Extensions.Identity.Core 10.0.15`.
3. **Cobertura previa mayoritariamente estructural:**
   - 20 de los 30 casos históricos validaban enumeraciones, atributos `[Authorize]` por reflexión o arreglos locales sin ejercitar reglas de negocio.

---

## 12. Pruebas pendientes y limitaciones

Por falta de una base de datos **PostgreSQL dedicada exclusivamente a pruebas** (únicamente existe `DefaultConnection` apuntando a `timecapsule_v2` en User Secrets, y la consigna prohíbe operar contra producción/desarrollo o inventar conexiones), quedan pendientes como **pruebas de integración contra PostgreSQL real**:

1. **`TimeCapsuleService.OpenAsync` y persistencia de transición `Sealed -> Available` en `GetDetailsAsync`:**
   - Rechazo directo en `OpenAsync` cuando la cápsula sigue sellada (`OpeningDate > now`).
   - Apertura efectiva y persistencia de `Status = Opened` y `OpenedAt` tras vencer `OpeningDate`.
   - Validación de restricciones CHECK (`ck_time_capsules_opened_after_opening_date`, `ck_time_capsules_opened_at_consistency`) y trigger `tr_time_capsules_validate_goal` en PostgreSQL.
2. **Búsquedas insensibles a mayúsculas con `EF.Functions.ILike`:**
   - `GoalInvitationService.SearchUsersAsync` y `GetAvailableUsersAsync` con filtro `query` no vacío.
   - `GoalService.GetGoalsAsync` y `JournalService.GetIndexAsync` con parámetro de búsqueda textual.
3. **Integridad transaccional, concurrencia optimista e índices únicos filtrados en PostgreSQL:**
   - Atomicidad/rollback real de transacciones en `GoalInvitationService`, `GoalService`, `MilestoneService`, `JournalService` y `SharedJourneyService`.
   - Restricciones de unicidad (`ux_goal_invitations_pending_goal_user`), CHECK (`ck_goal_invitations_role`), tokens de concurrencia (`UpdatedAt`) y manejo de `PostgresException`.
4. **Flujos de identidad, recuperación y notificaciones con dobles HTTP/SMTP/PostgreSQL:**
   - `AccountRecoveryService` completo con `UserManager` real sobre PostgreSQL y verificación de mensajes HTTP/SMTP simulados.
   - Pruebas end-to-end HTTP de controladores MVC (`WebApplicationFactory<Program>`) sobre base de pruebas aislada.
