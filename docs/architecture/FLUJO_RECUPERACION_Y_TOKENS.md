# Recuperación de cuentas y credenciales

## Canales y estado del teléfono

No existe una integración SMTP o WhatsApp. El administrador transmite manualmente el OTP y, tras la aprobación, la contraseña temporal o los nuevos códigos por WhatsApp al número que ya figura como confirmado en Identity. El panel registra la confirmación del envío manual; no recibe un acuse de un proveedor externo.

El registro y la edición de perfil no confirman teléfonos: `PhoneNumberConfirmed` permanece `false`. Una solicitud válida puede crearse con el teléfono registrado aunque aún no esté confirmado. Un administrador envía manualmente el OTP a ese número y, solo tras su validación, se establece `PhoneNumberConfirmed`; no se permite cambiar el número durante la recuperación ni aprobar o entregar secretos antes de completar la prueba.

## Códigos de recuperación del usuario

`RecoveryCodeService.GenerateAsync` genera exactamente 10 códigos aleatorios de 128 bits con `RandomNumberGenerator`, codificados en Base64 URL-safe (22 caracteres). Persiste únicamente hashes producidos por `IPasswordHasher<ApplicationUser>`. El valor original solo se devuelve para su presentación.

En el registro y en la rotación autenticada, `AccountController` muestra los códigos en la vista `RecoveryCodes`, con opciones para copiarlos y descargarlos. Una rotación requiere la contraseña actual, revoca los códigos anteriores, cancela solicitudes abiertas, libera reservas y revoca sus desafíos OTP.

Una solicitud de recuperación de contraseña valida el código contra los hashes y solo acepta códigos no revocados, no consumidos y sin reserva. El código se vincula mediante `ReservedByRequestId`; se consume al aprobar la solicitud. El rechazo libera la reserva y la rotación revoca las solicitudes y desafíos anteriores.

La solicitud de renovación “No tengo mis códigos” no requiere uno de esos códigos: entra directamente a revisión manual, pero exige OTP del teléfono confirmado y aprobación por un segundo administrador. Al aprobarse, revoca los códigos anteriores y genera 10 nuevos. Solo se muestran una vez al administrador para su entrega manual; no se guarda ningún valor en claro.

## OTP de prueba de posesión

Un administrador emite un OTP aleatorio de 8 dígitos mediante `AccountRecoveryPhoneProofService`. El valor se presenta solo en la respuesta de emisión para que el administrador lo envíe manualmente. En PostgreSQL se almacena el hash Identity del código, nunca el valor plano; la auditoría registra emisión, entrega y resultado, sin incluir el OTP.

El OTP vence como máximo a los 10 minutos (10 por defecto), solo puede verificarse después de que el administrador registre el envío, permite hasta cinco intentos fallidos y se consume una vez. Las reemisiones se limitan por un cooldown de 60 segundos por defecto (configurable entre 10 y 300) y revocan el desafío anterior. Para verificar también se requiere el identificador y la credencial de continuación, que la interfaz muestra una sola vez al solicitar. Una verificación correcta confirma el teléfono registrado en Identity.

## Credencial de continuación

`AccountRecoveryService` crea una credencial aleatoria independiente de 32 bytes, codificada Base64 URL-safe. Almacenamiento: SHA-256 en `AccountRecoveryRequest.TokenHash`. La respuesta pública es genérica; cuando los datos no coinciden presenta valores señuelo no persistidos.

Su vigencia se mide desde la solicitud y se configura con `AccountRecovery:ContinuationLifetimeMinutes` (60 minutos por defecto, acotado entre 5 y 1440). Se valida junto con el OTP; al verificar el teléfono se elimina el hash y se marca `PhoneProofVerifiedAt`. No es el código de recuperación ni la contraseña temporal.

## Aprobación y contraseña temporal

La aprobación de una recuperación de contraseña requiere código reservado disponible, teléfono todavía confirmado y prueba OTP verificada. El primer administrador no puede aprobar ni rechazar una solicitud que haya derivado a `ManualReview`.

Después de la aprobación, `AccountRecoveryService` genera una contraseña aleatoria que satisface la política actual de Identity y la cambia usando un token de restablecimiento de Identity generado y consumido dentro del servicio. Ese token interno no se entrega ni persiste. La contraseña temporal resultante es independiente del OTP, del código inicial y de la credencial de continuación; Identity almacena únicamente su hash. Se guardan en el usuario `RequiresPasswordChange` y `TemporaryPasswordExpiresAt` (15 minutos por defecto, configurable y acotado entre 5 y 120).

La contraseña temporal se devuelve únicamente a la vista administrativa de respuesta única, para que el administrador la envíe manualmente al teléfono confirmado. La confirmación de entrega cambia el estado de WhatsApp a `Sent` y genera auditoría, sin almacenar la contraseña. No se puede volver a consultar el valor desde el panel.

Al iniciar sesión con la contraseña temporal, `TemporaryPasswordChangeMiddleware` consulta el estado vigente del usuario y permite únicamente los recursos estáticos, el cambio obligatorio de contraseña y el cierre de sesión. Si expiró, invalida la sesión. El cambio obligatorio usa Identity, limpia las marcas temporales e invalida sesiones anteriores; después cierra la sesión actual y exige un nuevo inicio de sesión. El cambio normal de contraseña es un flujo separado que exige contraseña actual.

Tras el cambio de contraseña, la solicitud conserva el estado `Approved`; el código reservado queda consumido. `Used` permanece por compatibilidad con el historial del esquema, pero no representa el nuevo flujo de cambio obligatorio.

## Revisión administrativa y visibilidad

`/Admin/Recovery` requiere el rol global `Admin`. La cola es compartida y no filtra por administrador asignado; permite buscar por solicitud/cuenta y filtrar por estado y fechas, ordena solicitudes `Pending` y `ManualReview` antes del historial, con máximo 200 resultados. Las solicitudes válidas se crean sin asignación inicial. El panel muestra el teléfono enmascarado; el número completo solo se presenta en las vistas efímeras que el administrador necesita para entregar un secreto. Las acciones de revisión se muestran según el estado y el administrador asignado, solicitan confirmación y auditan la consulta de detalle.

Las solicitudes pendientes o en revisión expiran desde su creación. El panel las pasa al historial al expirar. Las solicitudes aprobadas no se expiran usando la vigencia de la credencial de continuación; la expiración de la contraseña temporal se controla por separado.

## Auditoría y pruebas

La auditoría registra solicitud, reserva, prueba telefónica, revisión, aprobación/rechazo, emisión y entrega de secretos, expiración y rotación. No almacena los códigos en claro, OTP, credencial de continuación ni contraseña temporal.

Para pruebas unitarias: `dotnet test TimeCapsule.Tests/TimeCapsule.Tests.csproj`. Las pruebas PostgreSQL requieren habilitación explícita mediante `TIMECAPSULE_POSTGRES_TESTS=1` y la base aislada `timecapsule_test`; nunca deben apuntar a producción.
