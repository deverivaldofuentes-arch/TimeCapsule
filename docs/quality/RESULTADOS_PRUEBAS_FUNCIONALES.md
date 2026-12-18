# Resultados de Pruebas Funcionales — Actividad 3 (Fase 2)

> **Actualización de vigencia (17 de diciembre de 2026):** este informe conserva los resultados históricos de la evaluación del 16 de diciembre. El bloqueo por ausencia de una base dedicada quedó superado posteriormente al crear y migrar `timecapsule_test`. Sin embargo, los casos `TC-01` a `TC-12` no se reejecutaron todos en esta fase, por lo que siguen **pendientes de ejecución**, no aprobados. Las instrucciones históricas de crear la base y preparar cuentas ya no describen el entorno actual; no se deben repetir sin revisar [el informe PostgreSQL](RESULTADOS_PRUEBAS_INTEGRALES_POSTGRESQL.md).

> **Corte histórico:** esta verificación corresponde al 16 de diciembre de 2026, antes del flujo local-first. No se ejecutó ni se conectó a `timecapsule_v2` durante los cambios posteriores. La recuperación ahora requiere código y aprobación administrativa; las invitaciones están en la bandeja local.

**Proyecto:** TimeCapsule (`TimeCapsule.csproj`)  
**Fecha de evaluación:** 16 de diciembre de 2026  
**Tipo de ejecución:** Verificación previa de aislamiento/preparación y registro formal de bloqueo conforme a las reglas de seguridad de la Fase 2.

---

## 1. Verificación previa y reglas de seguridad (Preparación)

Antes de iniciar pruebas en navegador se comprobaron los requisitos de aislamiento y preparación sin exponer contraseñas, tokens ni cadenas de conexión:

| Requisito de preparación / seguridad | Estado verificado | Evidencia observada |
|---|---|---|
| Compilación del proyecto | **Cumplido** | `dotnet build TimeCapsule.csproj --configuration Debug --verbosity minimal` finalizó con `0 Errores` (`2` advertencias `NU1902` sobre `Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15`). |
| Entorno local de pruebas | **Parcial** | Servicio `postgresql-x64-19` activo en `localhost:5432`; perfiles `http://localhost:5184` y `https://localhost:7078` en `Properties/launchSettings.json` con `ASPNETCORE_ENVIRONMENT=Development`; `Email:Enabled=false`, `WhatsApp:Enabled=false`. |
| Base de datos exclusiva para pruebas | **No cumplido** | Las únicas bases no plantilla en PostgreSQL son `anota_dev`, `postgres` y `timecapsule_v2`. `ConnectionStrings:DefaultConnection` en User Secrets apunta a `timecapsule_v2`, donde ya existen 2 usuarios en `asp_net_users` (incluido 1 usuario con rol `Admin`). No existe una base dedicada a pruebas (`timecapsule_test`). |
| Migraciones y estado del esquema | **Verificado (sin ejecutar cambios)** | Existen 6 migraciones en `Migrations/` (`InitialCreate`, `AddGoalProgressMode`, `AddAccountRecovery`, `AddGoalInvitationsAndParticipants`, `BackfillGoalOwnerParticipants`, `AddMemoryBooksAndImageAssets`) y 26 tablas en `timecapsule_v2` (incluida `__EFMigrationsHistory`). No se ejecutaron migraciones sobre `timecapsule_v2`. |
| Cuenta administrativa de pruebas | **No cumplido** | Existe 1 rol `Admin` asignado en `timecapsule_v2` (y `Support` con 0 asignaciones), pero no corresponde a una base aislada de pruebas y las reglas prohíben utilizar cuentas existentes o crear administradores sin una base de pruebas aislada. |
| Cuentas ficticias normal y adicional | **No cumplido** | No existen cuentas ficticias aisladas en una base exclusiva para pruebas; la regla exige documentar el requisito antes de crear datos y detener la ejecución cuando no pueda garantizarse el aislamiento. |

**Decisión de cumplimiento de seguridad:**  
De acuerdo con la regla *"Si no puedes garantizar el aislamiento, detén la ejecución del caso afectado y marca `BLOQUEADO`"* y el requisito *"Verifica que PostgreSQL apunta a una base de datos exclusiva para pruebas"*, se detuvo la ejecución en navegador de los **12 casos funcionales (`TC-01` a `TC-12`)** para no escribir usuarios ficticios, intentos fallidos de inicio de sesión, archivos WebP, objetivos, cápsulas ni solicitudes de recuperación dentro de `timecapsule_v2`.

---

## 2. Registro de los 12 casos funcionales (`TC-01` a `TC-12`)

> Ningún caso se marcó como `APROBADO` por inspección de código fuente y no se generaron capturas ficticias en `docs/quality/evidencias/funcionales/`.

### TC-01 — Registro e inicio de sesión
| Campo | Contenido |
|---|---|
| **Identificador** | TC-01 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (pendiente cuenta ficticia en BD exclusiva de pruebas) |
| **Precondiciones** | Aplicación apuntando a una base PostgreSQL exclusiva de pruebas con esquema migrado. |
| **Resultado esperado** | Registro y autenticación correctos; mensajes adecuados ante credenciales inválidas; bloqueo aplicado conforme a la configuración real de Identity. |
| **Resultado real** | Ejecución detenida antes de interactuar en navegador: `DefaultConnection` apunta a `timecapsule_v2` (base compartida/existente con 2 cuentas previas), por lo que no existe aislamiento para registrar usuarios o probar bloqueos por intentos fallidos. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-01-registro-login.png` pendiente hasta contar con BD aislada). |
| **Defecto relacionado** | N/A (bloqueo de entorno/aislamiento previo a ejecución). |

### TC-02 — Protección de rutas y roles
| Campo | Contenido |
|---|---|
| **Identificador** | TC-02 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuenta normal ficticia en BD exclusiva de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas y cuenta de usuario normal ficticio sin rol `Admin`. |
| **Resultado esperado** | Usuario anónimo redirigido al Login al solicitar Dashboard; usuario sin rol `Admin` bloqueado en `/AdminRecovery`. |
| **Resultado real** | Ejecución detenida: no existe BD exclusiva de pruebas ni usuario normal ficticio aislado para autenticar sesión sin tocar `timecapsule_v2`. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-02-autorizacion.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-03 — Recuperación asistida de contraseña
| Campo | Contenido |
|---|---|
| **Identificador** | TC-03 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No disponible (requiere usuario normal ficticio con teléfono verificado y cuenta `Admin` de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas, cuenta normal ficticia y cuenta administrativa de pruebas (no se deben usar cuentas reales ni crear administradores fuera de la BD de pruebas autorizada). |
| **Resultado esperado** | Solicitud registrada; token protegido y de un solo uso; con `WhatsApp:Enabled=false` registrar estado real de envío sin simular entrega exitosa. |
| **Resultado real** | Ejecución detenida por falta de BD exclusiva de pruebas y ausencia de cuenta `Admin` dedicada a pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-03-recuperacion.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-04 — Diario personal
| Campo | Contenido |
|---|---|
| **Identificador** | TC-04 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere usuario normal ficticio y usuario secundario en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas y al menos dos cuentas ficticias aisladas. |
| **Resultado esperado** | Creación, etiquetado, consulta, edición y eliminación de entrada con persistencia y fechas coherentes y restricción al propietario. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-04-diario.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-05 — Libros de recuerdos e imágenes
| Campo | Contenido |
|---|---|
| **Identificador** | TC-05 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere dos cuentas ficticias en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas, dos cuentas ficticias y archivo JPG/PNG de prueba. |
| **Resultado esperado** | Libro creado; imagen validada y convertida a WebP (`BYTEA`); visualización correcta para el propietario y acceso restringido para otra cuenta. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-05-libros-imagenes.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-06 — Objetivos y progreso
| Campo | Contenido |
|---|---|
| **Identificador** | TC-06 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuenta ficticia en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas y usuario ficticio autenticado. |
| **Resultado esperado** | Progreso manual y automático coherentes; actualización automática al completar hitos; rechazo de combinaciones de modos no admitidas. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-06-objetivos.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-07 — Concurrencia en objetivos
| Campo | Contenido |
|---|---|
| **Identificador** | TC-07 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuenta ficticia en BD de pruebas con dos sesiones de navegador) |
| **Precondiciones** | Base exclusiva de pruebas y objetivo de prueba abierto simultáneamente en dos pestañas/sesiones. |
| **Resultado esperado** | La segunda actualización con token `UpdatedAt` obsoleto detecta conflicto y no sobrescribe silenciosamente la modificación previa. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-07-concurrencia.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-08 — Invitaciones a objetivos
| Campo | Contenido |
|---|---|
| **Identificador** | TC-08 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere usuario propietario, usuario invitado y usuario ajeno en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas, recorrido compartido, objetivo compartido y 3 cuentas ficticias aisladas (atención especial a posible DEF-02 al ejecutarlo). |
| **Resultado esperado** | Invitación válida aceptada con rol `Editor` o `Reader` (rechazo de `Owner`); el participante autorizado ve el objetivo en su lista/Dashboard y el usuario ajeno no accede. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas y cuentas ficticias aisladas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-08-invitaciones.png` pendiente). |
| **Defecto relacionado** | Pendiente de verificación en ejecución (consigna señala atención a DEF-02). |

### TC-09 — Recorridos compartidos
| Campo | Contenido |
|---|---|
| **Identificador** | TC-09 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuentas ficticias Owner, Editor y Reader en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas, 3 cuentas ficticias y `Email` configurado o mecanismo de aceptación aplicable en entorno de pruebas. |
| **Resultado esperado** | `Owner` y `Editor` ejecutan únicamente las operaciones permitidas; `Reader` consulta sin poder modificar recursos. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas (además `Email:Enabled=false` en `appsettings.json`, lo que impide enviar invitaciones de recorrido por correo salvo prueba controlada). |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-09-recorridos.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-10 — Cápsula temporal sellada
| Campo | Contenido |
|---|---|
| **Identificador** | TC-10 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuenta ficticia en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas y usuario ficticio autenticado. |
| **Resultado esperado** | Cápsula futura en estado `Sealed` y contenido privado ausente del HTML devuelto por el servidor. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-10-capsula-sellada.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-11 — Apertura de cápsula vencida
| Campo | Contenido |
|---|---|
| **Identificador** | TC-11 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuenta ficticia y preparación controlada de cápsula vencida en BD exclusiva de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas; no alterar la fecha del sistema operativo; preparar una cápsula vencida exclusivamente en la BD de pruebas respetando las restricciones de integridad (`opening_date >= created_at`). |
| **Resultado esperado** | Apertura anticipada rechazada; apertura exitosa tras vencer `OpeningDate` con registro de `OpenedAt`. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas donde preparar de forma segura una cápsula con fecha de apertura cumplida. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-11-apertura-capsula.png` pendiente). |
| **Defecto relacionado** | N/A |

### TC-12 — Perfil y perfil público
| Campo | Contenido |
|---|---|
| **Identificador** | TC-12 |
| **Fecha** | 2026-12-16 |
| **Usuario de prueba** | No creado (requiere cuenta ficticia en BD de pruebas) |
| **Precondiciones** | Base exclusiva de pruebas y usuario ficticio autenticado. |
| **Resultado esperado** | Actualización de zona horaria e imágenes; `/u/{slug}` sin sesión muestra solo campos públicos permitidos sin exponer correo, teléfono ni datos privados. |
| **Resultado real** | Ejecución detenida por ausencia de BD exclusiva para pruebas. |
| **Estado** | **BLOQUEADO** |
| **Evidencia** | Sin captura generada (`docs/quality/evidencias/funcionales/TC-12-perfil-publico.png` pendiente). |
| **Defecto relacionado** | N/A |

---

## 3. Evidencias

- Directorio previsto: `docs/quality/evidencias/funcionales/`.
- Estado actual: **0 capturas generadas**, dado que la ejecución en navegador fue bloqueada antes de modificar datos al detectarse que `DefaultConnection` apunta a `timecapsule_v2` y no existe una base exclusiva para pruebas ni cuentas ficticias preconfiguradas.

---

## 4. Defectos detectados y casos bloqueados

- **Casos bloqueados:** **12 de 12** (`TC-01` a `TC-12`), todos por incumplimiento previo de los requisitos de aislamiento y cuentas de prueba:
  1. Falta de base de datos PostgreSQL exclusiva para pruebas (solo existen `anota_dev`, `postgres` y `timecapsule_v2`).
  2. Ausencia de cuenta administrativa dedicada a pruebas y prohibición de usar cuentas existentes o crear administradores sin autorización en BD de pruebas.
  3. Ausencia de cuentas ficticias aisladas (usuario normal y usuario adicional) en un entorno de pruebas separado.
  4. Dependencia adicional en `TC-09`: `Email:Enabled` está en `false` en `appsettings.json`, lo cual bloquea el envío real de invitaciones de `SharedJourneys` si no se configura un entorno SMTP de pruebas local (sin envíos reales externos).
- **Defectos funcionales confirmados en ejecución en navegador:** Ninguno confirmado aún en navegador porque los 12 casos quedaron `BLOQUEADO` antes de ejecutarse (incluyendo la verificación pendiente de `DEF-02` en `TC-08`).

---

## 5. Observaciones de seguridad y usabilidad (del entorno verificado)

1. **Riesgo de aislamiento en configuración local:** La cadena `ConnectionStrings:DefaultConnection` en User Secrets apunta directamente a `timecapsule_v2`, que contiene datos/cuentas preexistentes. Ejecutar pruebas funcionales o `dotnet ef` sin sobrescribir la conexión hacia una base dedicada (`timecapsule_test`) mezclaría datos de prueba con datos existentes.
2. **Limitación temporal de tasa en desarrollo:** `appsettings.Development.json` eleva `RateLimiting:AuthPermitLimit` a `100` por ventana de `60` segundos (frente a `10` en `appsettings.json`), lo cual debe tenerse en cuenta si se valida comportamiento de limitación de peticiones frente a bloqueo de cuenta (`Lockout.MaxFailedAccessAttempts = 5` en `Program.cs`).
3. **Mensajería externa deshabilitada por defecto:** `Email:Enabled=false` y `WhatsApp:Enabled=false` previenen envíos accidentales reales, lo cual es seguro, pero requiere contemplar estados pendientes (`WhatsAppDeliveryStatus.Pending` en `TC-03`) o un sumidero SMTP local de pruebas para `TC-09`.
4. **Advertencia de paquetes NuGet:** La compilación reporta `NU1902` sobre `Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15`.

---

## 6. Recomendaciones e instrucciones para desbloquear y ejecutar manualmente

Para habilitar la ejecución real de `TC-01` a `TC-12` de forma aislada:

1. **Crear una base de datos exclusiva para pruebas en PostgreSQL** (sin tocar `timecapsule_v2`):
   ```sql
   CREATE DATABASE timecapsule_test;
   ```
2. **Apuntar la sesión de terminal únicamente a la base de pruebas mediante variable de entorno** (sin modificar `appsettings.json` ni `UserSecrets`):
   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=timecapsule_test;Username=postgres;Password=<TU_PASSWORD_LOCAL>"
   ```
3. **Aplicar las migraciones a `timecapsule_test`:**
   ```powershell
   dotnet ef database update --project TimeCapsule.csproj
   ```
4. **Preparar las cuentas ficticias de prueba exclusivamente en `timecapsule_test`:**
   - Registrar desde `/Account/Register` las cuentas ficticias: usuario normal (p. ej. `qa.user1@example.test`), usuario secundario (`qa.user2@example.test`) y usuario tercero (`qa.outsider@example.test`).
   - Asignar el rol `Admin` únicamente a una cuenta ficticia de pruebas en `timecapsule_test` (p. ej. `qa.admin@example.test`) mediante operación administrativa controlada con `UserManager` e `IdentityRole<Guid>`.
5. **Para `TC-11` (cápsula vencida sin cambiar la fecha del SO):** crear la cápsula en el futuro cercano o insertar/ajustar en `timecapsule_test` una cápsula de prueba perteneciente al usuario ficticio con `created_at` en el pasado y `opening_date` ya cumplida (`created_at <= opening_date <= now()`), respetando las restricciones CHECK de `time_capsules`.
6. **Iniciar la aplicación apuntando a `timecapsule_test` y ejecutar `TC-01` a `TC-12` en navegador**, guardando cada captura en `docs/quality/evidencias/funcionales/TC-XX-*.png` y actualizando este informe.

---

## 7. Matriz de resultados y porcentaje de casos aprobados

| Caso | Descripción | Estado | Evidencia |
|---|---|---|---|
| TC-01 | Registro e inicio de sesión | **BLOQUEADO** | Pendiente (`TC-01-registro-login.png`) |
| TC-02 | Protección de rutas y roles | **BLOQUEADO** | Pendiente (`TC-02-autorizacion.png`) |
| TC-03 | Recuperación asistida de contraseña | **BLOQUEADO** | Pendiente (`TC-03-recuperacion.png`) |
| TC-04 | Diario personal | **BLOQUEADO** | Pendiente (`TC-04-diario.png`) |
| TC-05 | Libros de recuerdos e imágenes | **BLOQUEADO** | Pendiente (`TC-05-libros-imagenes.png`) |
| TC-06 | Objetivos y progreso | **BLOQUEADO** | Pendiente (`TC-06-objetivos.png`) |
| TC-07 | Concurrencia en objetivos | **BLOQUEADO** | Pendiente (`TC-07-concurrencia.png`) |
| TC-08 | Invitaciones a objetivos | **BLOQUEADO** | Pendiente (`TC-08-invitaciones.png`) |
| TC-09 | Recorridos compartidos | **BLOQUEADO** | Pendiente (`TC-09-recorridos.png`) |
| TC-10 | Cápsula temporal sellada | **BLOQUEADO** | Pendiente (`TC-10-capsula-sellada.png`) |
| TC-11 | Apertura de cápsula vencida | **BLOQUEADO** | Pendiente (`TC-11-apertura-capsula.png`) |
| TC-12 | Perfil y perfil público | **BLOQUEADO** | Pendiente (`TC-12-perfil-publico.png`) |

### Resumen cuantitativo y fórmula de cálculo

- **Total de casos del plan:** `12`
- **Casos APROBADO:** `0`
- **Casos FALLIDO:** `0`
- **Casos BLOQUEADO:** `12`

**Cálculo expreso del porcentaje de casos aprobados:**

$$\text{Porcentaje de aprobados} = \frac{\text{Casos APROBADO}}{\text{Total de casos}} \times 100 = \frac{0}{12} \times 100 = 0\%$$
