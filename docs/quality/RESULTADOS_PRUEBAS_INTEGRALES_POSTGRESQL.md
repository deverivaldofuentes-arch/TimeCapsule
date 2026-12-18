# Resultados de pruebas integrales PostgreSQL

**Fecha:** 17 de diciembre de 2026  
**Resultado:** base de pruebas configurada y migrada; administrador local creado y verificado; pruebas automatizadas aprobadas; aplicación Release publicada e iniciada correctamente.  
**Alcance:** validación local, no certificación de producción.

> **Actualización de auditoría (17 de diciembre de 2026):** después del corte documentado aquí se capturó un baseline no sensible de `timecapsule_test`, se retiró el test diagnóstico temporal y se volvió a ejecutar desde `clean` la suite Release con PostgreSQL habilitado. El resultado fue 72/72 aprobado; la cobertura agregada fue 11,01 % de líneas y 7,99 % de ramas. Véase [Evaluación de cobertura y calidad](EVALUACION_COBERTURA_SEGURIDAD_ACCESIBILIDAD_RENDIMIENTO.md). La prueba de los 12 escenarios funcionales de navegador, accesibilidad formal y rendimiento siguen pendientes.

## 1. Resumen ejecutivo

Se usó el PostgreSQL ya instalado en `localhost:5432`. No se usó Docker ni se instaló otro servidor.

- La conexión almacenada antes del trabajo apuntaba a `timecapsule_v2` con la identidad `postgres`. Allí solo se ejecutó la consulta de identidad solicitada; no se modificaron datos ni esquema.
- Se verificó por separado `SELECT current_database(), current_user` conectado a la base administrativa `postgres`, antes de preparar el entorno.
- Se creó `timecapsule_test`, propiedad de `timecapsule_app`. El rol puede iniciar sesión, pero no es superusuario, no puede crear bases ni roles, y no tiene permiso de replicación.
- User Secrets conserva la conexión administrativa bajo `ConnectionStrings:PostgreSqlAdmin` y ahora configura `ConnectionStrings:DefaultConnection` para `timecapsule_test` con el rol de aplicación. No se imprimieron ni guardaron credenciales en el repositorio.
- Se aplicaron las siete migraciones desde una base recién creada. El historial aplicado coincide con las migraciones del proyecto y no hay cambios de modelo pendientes.
- Tras crear el administrador, la regresión ejecutó **72 pruebas aprobadas, 0 fallidas y 0 omitidas**: 68 pruebas existentes y 4 pruebas PostgreSQL.
- Se corrigió el bloqueo de estilos inline impuesto por CSP y se actualizaron dependencias Identity vulnerables a .NET 10.0.16. La compilación Release finalizó con 0 advertencias y 0 errores; la publicación terminó correctamente.

**Límite importante:** estos resultados verifican migraciones, privilegios, restricciones, concurrencia optimista, comportamiento HTTP seleccionado y el arranque. No equivalen a una prueba exhaustiva de cada flujo autenticado, a una prueba de carga ni a una auditoría independiente que certifique producción. Las brechas restantes se detallan en la sección 8.

## 2. Entorno, conexión y protección de datos

| Comprobación | Resultado |
|---|---|
| Sistema | Windows |
| SDK | .NET 11.0.101 |
| Runtime usado por las pruebas | .NET 10.0.16 |
| PostgreSQL local | Servicio `postgresql-x64-19`, activo; puerto 5432 accesible |
| Proveedor | Npgsql EF Core 10.0.4 |
| Docker / servidor adicional | No usados |
| `timecapsule_v2` y otras bases existentes | No modificadas |

La conexión anterior se comprobó primero con `SELECT current_database(), current_user`; el resultado fue `timecapsule_v2` y `postgres`. La operación fue de solo lectura. Después se comprobó la identidad `postgres/postgres` en la base administrativa `postgres` y se restringieron las escrituras al destino nuevo.

La base de pruebas se creó como `timecapsule_test`, con propietario/rol de aplicación `timecapsule_app`. Las pruebas PostgreSQL verifican la identidad de conexión, que el rol no tenga `rolsuper`, `rolcreatedb` ni `rolcreaterole`, y que sea propietario de `timecapsule_test`.

El archivo de configuración versionado no contiene la contraseña. User Secrets contiene las claves `ConnectionStrings:DefaultConnection` y `ConnectionStrings:PostgreSqlAdmin`; sus valores no se incluyen en este informe.

## 3. Migraciones

`dotnet ef database update --no-build --verbose` aplicó las migraciones a `timecapsule_test`. La prueba relacional comparó el historial aplicado con el conjunto de migraciones del ensamblado. También se ejecutó `dotnet ef migrations has-pending-model-changes --no-build`, que informó que el modelo coincide con la última migración.

| Migración | Estado |
|---|---|
| `20261204135440_InitialCreate` | Aplicada |
| `20261204154518_AddGoalProgressMode` | Aplicada |
| `20261215180901_AddAccountRecovery` | Aplicada |
| `20261215182457_AddGoalInvitationsAndParticipants` | Aplicada |
| `20261215182604_BackfillGoalOwnerParticipants` | Aplicada |
| `20261215183442_AddMemoryBooksAndImageAssets` | Aplicada |
| `20261217152852_LocalFirstRecoveryAndInvitations` | Aplicada |

No se ejecutó `Down` ni una actualización desde un esquema histórico poblado. Por ello, la reversión de migraciones y la conservación de datos de una actualización real no quedan certificadas por esta ejecución.

## 4. Pruebas automatizadas

Se añadieron pruebas PostgreSQL optativas en `TimeCapsule.Tests`. Se ejecutan explícitamente con:

```powershell
$env:TIMECAPSULE_POSTGRES_TESTS = "1"
dotnet test TimeCapsule.Tests\TimeCapsule.Tests.csproj
```

La variable evita que las pruebas dependientes de una base local bloqueen la suite normal en máquinas sin PostgreSQL configurado.

| Ejecución | Aprobadas | Fallidas | Omitidas | Evidencia |
|---|---:|---:|---:|---|
| Suite completa con PostgreSQL habilitado, después de provisionar Admin | 72 | 0 | 0 | `TestResults\PostgreSQL-20261217-Final\integrales-postgresql-admin.trx` |
| Suite predeterminada, sin habilitar PostgreSQL, después de provisionar Admin | 68 | 0 | 4 | `TestResults\PostgreSQL-20261217-Final\unit-default-admin.trx` |

Las cuatro pruebas PostgreSQL verifican:

1. Conexión y consulta de identidad restringida a `timecapsule_test/timecapsule_app`.
2. Todas las migraciones aplicadas, ausencia de cambios pendientes en el historial y privilegios restringidos del rol.
3. Rechazo de un título de diario en blanco por la restricción PostgreSQL `ck_journal_entries_title_not_empty`, con limpieza posterior.
4. Rechazo de una actualización obsoleta de diario mediante `DbUpdateConcurrencyException`, con limpieza posterior.

Las 68 pruebas existentes cubren, mediante sus fixtures, recuperación local y códigos, hash y normalización de identificadores, autorización de objetivos, invitaciones, progreso, aislamiento de datos, procesamiento de imágenes y cápsulas temporales. Los archivos principales incluyen `LocalFirstRecoveryTests`, `GoalAuthorizationServiceTests`, `GoalInvitationServiceTests`, `GoalProgressCalculatorTests`, `DataIsolationTests`, `ImageProcessingTests`, `TimeCapsuleServiceTests` y `LocalInvitationTests`.

## 5. Datos de prueba y estado final

Los fixtures PostgreSQL de las pruebas se generaron con identificadores aleatorios y se eliminaron al finalizar cada prueba. Después se creó intencionalmente una cuenta de administrador local:

- Usuario: `admin`; correo: `admin@timecapsule.test`.
- Rol comprobado: `Admin`.
- La contraseña se almacenó con el hasher de ASP.NET Core Identity; no se guardó en el repositorio ni en este informe.
- Se verificó el inicio de sesión desde navegador, el dashboard y el acceso HTTP 200 a `/Admin/Recovery`.

Las migraciones insertan los roles de referencia `Admin` y `Support` en `asp_net_roles`. En una comprobación posterior del estado se detectaron también una segunda cuenta de usuario y filas de recuperación adicionales que no pertenecen a la cuenta `admin` creada aquí (10 códigos de recuperación, 1 intento y 1 evento de auditoría). No se inspeccionaron identificadores ni contenidos y **no se borraron** esos registros, porque su procedencia no pudo establecerse y el entorno puede estar compartido. La cuenta creada tiene 0 códigos de recuperación asociados.

Por tanto, el esquema está migrado y los fixtures de las pruebas se limpiaron, pero la base ya no está vacía: conserva la cuenta Admin solicitada, los roles semilla y los registros adicionales descritos arriba.

## 6. HTTP, navegador y seguridad

Se inició la aplicación publicada en loopback, puerto `5188`, y se detuvo al terminar las comprobaciones.

| Solicitud | Resultado |
|---|---|
| `GET /Account/Login` | 200; formulario y token antifalsificación presentes |
| `GET /Account/Register` | 200 |
| `GET /Account/Recovery` | 200 |
| `GET /Home/Privacy` | 200 |
| `GET /` | 302 a login |
| Dashboard, diario, objetivos, hitos, recorridos, libros, cápsulas y perfil sin sesión | Redirigen a login |
| Recuperación administrativa sin sesión | Redirige a login; la protección de rol Admin también está cubierta por prueba unitaria |
| API de invitaciones y búsqueda de usuarios sin sesión | 401 |
| Medio inexistente | 404 |
| `POST /Account/Login` sin token antifalsificación | 400 |

En navegador se comprobaron las páginas de inicio de sesión, registro, recuperación y privacidad. El inicio de sesión con una cuenta inexistente mostró el mensaje genérico “Correo electrónico o contraseña incorrectos.” y no creó datos. Los formularios mostraron el campo antifalsificación. No se registraron errores de consola después del arreglo CSP.

Las respuestas comprobadas incluyen `Content-Security-Policy`, `X-Frame-Options: DENY` y `X-Content-Type-Options: nosniff`. CSP mantiene los scripts limitados a self y nonce; se habilitó `style-src-attr 'unsafe-inline'` exclusivamente para atributos de estilo, necesarios para estilos estáticos/dinámicos de las vistas.

### Defectos corregidos

1. **CSP bloqueaba estilos de vistas.** El navegador reportó que el estilo del encabezado de login era rechazado, y la misma política impedía atributos usados por otras vistas. Se añadió la directiva limitada `style-src-attr 'unsafe-inline'`; el encabezado conservó la restricción de scripts. Tras el cambio, el encabezado se renderiza a 26 px y las páginas comprobadas no producen errores CSP en consola.
2. **Dependencias Identity afectadas por avisos de seguridad.** Los paquetes .NET 10.0.15 estaban dentro de los rangos vulnerables de [GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc) y [GHSA-fq9x-gv3c-8fxr). Se actualizaron `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design` y `Microsoft.EntityFrameworkCore.InMemory` a 10.0.16. `dotnet list package --vulnerable --include-transitive` no reportó paquetes vulnerables en los proyectos después de la actualización.

## 7. Compilación, publicación y arranque

Comandos ejecutados:

```powershell
dotnet build TimeCapsule.csproj --configuration Release --no-restore
dotnet publish TimeCapsule.csproj --configuration Release --no-build --no-restore
```

- **Build Release:** exitoso; 0 advertencias, 0 errores.
- **Publish:** exitoso en `bin\Release\net10.0\publish\`.
- **Arranque:** el DLL publicado inició en entorno Development y respondió a las rutas HTTP anteriores. El formulario de login realizó una consulta real a PostgreSQL para comprobar la cuenta inexistente.
- El proceso de smoke test se detuvo y el puerto 5188 quedó libre.

## 8. Inventario revisado y límites de cobertura

Se verificaron los 15 controladores, las 20 entidades, la configuración relacional, las siete migraciones, las rutas y los atributos de autorización mediante inventario y búsqueda estática. Los módulos identificados incluyen cuentas/Identity, recuperación, administración de recuperación, dashboard, objetivos e invitaciones, hitos, diario, recorridos compartidos, libros de recuerdos, cápsulas, perfiles, medios e API de búsqueda. Las pruebas existentes y nuevas ofrecen cobertura unitaria y relacional para una parte importante de estos flujos.

Lo que **no** se afirma como probado:

- No se completó un flujo autenticado CRUD de navegador para cada módulo ni una matriz de cada acción HTTP, rol y combinación de propietario/participante.
- Las pruebas de servicio existentes usan EF Core InMemory en numerosos escenarios; las cuatro pruebas PostgreSQL nuevas cubren proveedor real, migraciones, un CHECK y concurrencia optimista de diario, no todas las FKs, CHECKs, índices, transacciones ni servicios.
- No se ejecutó una prueba de carga o benchmark representativo. No se definieron objetivos de latencia, volumen ni concurrencia para afirmar rendimiento.
- La prueba de concurrencia cubre detección de actualización obsoleta, no estrés de carrera para cada reserva, invitación, código de recuperación o transición.
- No se probaron rollback de migraciones ni actualización desde una copia poblada de un esquema antiguo.
- No se probaron servicios SMTP/WhatsApp ni integraciones externas.
- La inspección no sustituye una auditoría de seguridad independiente ni una validación de preparación para producción.

## 9. Veredicto

**Aprobado para la validación local solicitada:** conexión aislada verificada, base dedicada migrada, rol de aplicación restringido, administrador local creado y autenticado, build/publicación Release correctos y arranque comprobado. Los fixtures generados por las pruebas se limpiaron.

**No equivale a aprobación de producción.** Antes de certificar producción, completar la cobertura autenticada de navegador, las pruebas relacionales/rollback restantes, la evaluación de rendimiento con objetivos definidos y una revisión independiente de seguridad. También debe confirmarse la procedencia de los registros adicionales de recuperación antes de eliminarlos.

## 10. Baseline PostgreSQL y regresión Release (17 de diciembre de 2026)

Antes de ejecutar la regresión se usó un test temporal de solo lectura y se eliminó después de guardar esta evidencia. Consultó `current_database()`, `current_user`, privilegios de rol/base de datos, recuentos por tabla mapeada y número de migraciones; no leyó IDs, nombres ni contenido de filas.

| Señal no sensible | Resultado antes y después de la regresión |
|---|---|
| Identidad | `timecapsule_test` / `timecapsule_app` |
| `rolsuper`, `rolcreatedb`, `rolcreaterole`, replicación, `rolbypassrls` | Todos `false` |
| Propietario de base | `true` para `timecapsule_app` |
| `CONNECT`, `CREATE`, `TEMP` sobre la base | `true`, `true`, `true` |
| Tablas mapeadas consultadas | 26 |
| Migraciones aplicadas | 7 |
| Tablas de Identity/recuperación con filas | `asp_net_users=2`, `asp_net_roles=2`, `asp_net_user_roles=1`, `account_recovery_codes=10`, `account_recovery_attempts=1`, `account_recovery_audit_events=1` |

El rol no tiene privilegios de servidor para crear roles o bases, pero al ser propietario conserva capacidades DDL dentro de `timecapsule_test`. La identidad no es DML-only. Separar el rol de ejecución y el propietario de esquema exigiría definir y verificar el procedimiento de migraciones y no se aplicó en esta ejecución.

El mismo snapshot no sensible se repitió después de la regresión final; los recuentos por tabla fueron idénticos antes/después, incluyendo `asp_net_users=2` y las filas de recuperación preexistentes. Esto confirma que los fixtures temporales de las pruebas no quedaron en la base. No se borraron ni se inspeccionaron los registros de procedencia desconocida; permanece la cuenta `admin` creada intencionalmente en la tarea anterior.

`dotnet clean TimeCapsule.Tests\TimeCapsule.Tests.csproj --configuration Release` terminó sin advertencias. Con `TIMECAPSULE_POSTGRES_TESTS=1`, `dotnet test` Release ejecutó **72 aprobadas, 0 fallidas, 0 omitidas**; se recogió Cobertura. Después de corregir las etiquetas de formularios se repitió la regresión final y volvió a pasar **72/72** (`TestResults\IntegralAudit-20261217-PostFix\regresion-final.trx`). Un snapshot posterior verificó los mismos recuentos; las pruebas PostgreSQL que insertan filas ejecutan su limpieza en `finally`.

`dotnet list package --vulnerable --include-transitive` se ejecutó sobre la aplicación y las pruebas y no reportó paquetes vulnerables en los orígenes consultados. La evaluación formal de accesibilidad, carga/rendimiento, SAST/DAST y los 12 casos completos de navegador permanecen pendientes; ver la evaluación de calidad vinculada arriba.

Después de esa regresión se corrigió una asociación accesible de las etiquetas de contraseña en las vistas Login/Register, detectada durante una comprobación Playwright. La versión publicada se volvió a compilar (0 advertencias/errores) y se comprobó en navegador: Login y Register expusieron etiqueta accesible para contraseña/confirmación y token antiforgery; los cuatro endpoints públicos de smoke test y `/` devolvieron HTTP 200 con CSP y `X-Frame-Options: DENY`. Esto no sustituye la ejecución completa de los escenarios TC ni una auditoría formal de accesibilidad.
