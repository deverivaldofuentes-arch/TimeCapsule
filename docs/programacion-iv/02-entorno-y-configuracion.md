# Clase 2 - Entorno y configuración

## Evidencia verificable

- SDK observado: `11.0.101`.
- Target Framework: `net10.0`.
- Gestor de paquetes: NuGet mediante PackageReference.
- EF Core: `10.0.15`; Npgsql EF: `10.0.4`.
- UI: Bootstrap 5.3 y Razor.
- Pruebas: xUnit y coverlet.
- El directorio no contiene `.git`; el repositorio remoto no pudo verificarse.
- Antes de modificar se creó `C:\UPDS\TimeCapsule-backup-20261217-103508`.

## Configuración segura

La aplicación requiere `ConnectionStrings:DefaultConnection`. No debe guardarse en `appsettings*.json`. En desarrollo se usa User Secrets; en despliegue, variables de entorno.

Ejemplo:

```text
ConnectionStrings__DefaultConnection=...
AccountRecovery__ContinuationLifetimeMinutes=60
RateLimiting__AuthPermitLimit=10
RateLimiting__AuthWindowSeconds=60
```

No se requieren credenciales de SMTP ni Meta WhatsApp. El User Secret existente de conexión a PostgreSQL no se modifica. El rol administrativo no debe exponerse mediante registro público. Las cuentas de base de datos deben tener permisos mínimos sobre la base de aplicación, excluyendo operaciones administrativas de esquema fuera de migraciones controladas.

La suite automatizada local utiliza EF Core InMemory. No ejecutar pruebas ni migraciones contra `timecapsule_v2`; las pruebas PostgreSQL requieren un destino dedicado `timecapsule_test`.
