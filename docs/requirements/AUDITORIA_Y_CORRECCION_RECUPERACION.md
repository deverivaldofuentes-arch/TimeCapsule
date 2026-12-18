# Auditoría y corrección de recuperación de cuentas

## Alcance

Se revisó el flujo de registro y emisión/rotación de códigos, solicitud de recuperación, persistencia, panel administrativo, prueba telefónica, aprobación/rechazo, entrega manual y cambio de contraseña temporal.

## Hallazgos sobre los códigos de registro

- `Register` llama a `RecoveryCodeService.GenerateAsync`, que crea 10 códigos aleatorios de 128 bits codificados Base64 URL-safe.
- Se guardan únicamente hashes Identity en `AccountRecoveryCodes`; el texto plano solo se devuelve a la vista `RecoveryCodes` en esa respuesta.
- La vista mantiene las opciones existentes para copiar y descargar.
- La rotación exige contraseña actual y revoca códigos activos, reservas, solicitudes abiertas y desafíos OTP asociados.
- El código introducido para recuperar contraseña se compara con hashes usando `IPasswordHasher`, y solo puede reservarse si está disponible. Se consume al aprobar.
- Los códigos no son la credencial de continuación, el OTP ni la contraseña temporal.

## Solicitudes y panel administrativo

Las solicitudes válidas se persisten en `AccountRecoveryRequests`; no se presenta el código original al administrador. La cola `/Admin/Recovery` requiere rol `Admin`, es compartida y no filtra por `AssignedAdminUserId`. Ordena pendientes y revisiones manuales antes del historial, con máximo 200 solicitudes recientes.

La respuesta pública conserva su forma genérica. Los datos no coincidentes producen valores señuelo no persistidos; no crean solicitudes. Las solicitudes persistidas empiezan en `Pending` para recuperación de contraseña o `ManualReview` para renovación de códigos. Las solicitudes pendientes y manuales expiran desde su creación; las aprobadas no se expiran usando la vigencia de la credencial de continuación.

Una revisión manual asigna el primer administrador y exige que un segundo administrador distinto apruebe o rechace. Ningún administrador puede resolver su propia solicitud.

## Prueba de posesión telefónica

La emisión de un OTP de ocho dígitos se hace solo por administrador y requiere un teléfono registrado. El valor se presenta en la respuesta de emisión para su envío manual por WhatsApp; se conserva únicamente su hash. Debe registrarse el envío antes de verificarlo. El OTP dura como máximo diez minutos, admite cinco intentos fallidos y se consume una vez. Las reemisiones tienen un cooldown configurable (60 segundos por defecto) que también se aplica si el desafío previo fue revocado. No se registra el valor plano en auditoría. Una verificación correcta marca `PhoneNumberConfirmed=true`.

La solicitud puede persistirse aunque el teléfono aún no esté confirmado, siempre que coincidan la cuenta, el número registrado y, para recuperación de contraseña, un código disponible. Hasta verificar el OTP no se puede aprobar ni entregar credenciales. La recuperación no cambia el número ni admite una prueba alternativa.

## Aprobación y entrega posterior

La credencial de continuación (32 bytes aleatorios, hash SHA-256 persistido) se muestra una sola vez al solicitar. Se valida junto con el OTP; al verificar el teléfono se invalida. No es el código de registro ni la contraseña posterior.

La aprobación de contraseña genera una contraseña aleatoria conforme a la política Identity, cambia la contraseña mediante un token interno de Identity y guarda solamente el hash de contraseña de Identity. Se fija una expiración temporal (15 minutos por defecto) y se exige cambio obligatorio. El secreto se muestra una vez al administrador para envío manual; la confirmación del envío queda auditada, pero el valor no se almacena.

El middleware restringe en el servidor las sesiones con contraseña temporal a cambio obligatorio, cierre de sesión y recursos estáticos. La expiración invalida la sesión. El usuario establece su nueva contraseña mediante Identity; al guardarla se invalida la sesión actual y debe iniciar sesión nuevamente. El cambio normal de contraseña es separado y requiere contraseña actual.

La aprobación de renovación revoca los códigos anteriores, genera 10 nuevos y los muestra una sola vez al administrador para entrega manual. La renovación exige prueba telefónica y segundo administrador.

## Correcciones aplicadas

- Se mantiene intacta la generación y presentación inicial de los 10 códigos, incluyendo copiar/descargar.
- Se conserva la respuesta genérica de recuperación y los valores señuelo no persistidos.
- Se permite persistir solicitudes con el teléfono aún no confirmado, pero se bloquean aprobación y entrega hasta validar un OTP enviado al número registrado.
- Se incorporaron desafío OTP con hash, vigencia, intentos, entrega, consumo, revocación y auditoría.
- Se sustituyó el cambio directo de contraseña mediante credencial de continuación por una contraseña temporal independiente, con expiración y cambio obligatorio.
- Se añadió la solicitud administrativa de renovación de códigos y se mantuvo el cambio normal de contraseña separado.
- Se añadieron filtros de estado/fecha y búsqueda a la cola administrativa, estados visibles de OTP/código y controles de emisión con cooldown.
- Se puede regenerar una contraseña temporal solo si sigue pendiente de entrega; la anterior se invalida antes de mostrar la nueva una vez.
- Se evita que la limpieza por expiración de la credencial de continuación cambie a `Expired` una solicitud ya aprobada con entrega pendiente.

## Pruebas y ejecución PostgreSQL

Las pruebas locales cubren hashes/rotación, reserva, respuesta genérica, teléfono no confirmado, OTP no entregado/incorrecto/reutilizado, revisión de dos administradores, contraseña temporal y renovación de códigos. La prueba PostgreSQL cubre persistencia del flujo de extremo a extremo y limpia las filas de sus cuentas de prueba.

Las pruebas con `PostgreSqlFact` están deshabilitadas por defecto. Solo deben habilitarse con `TIMECAPSULE_POSTGRES_TESTS=1` cuando la conexión apunte a `timecapsule_test`, nunca a una base de producción.
