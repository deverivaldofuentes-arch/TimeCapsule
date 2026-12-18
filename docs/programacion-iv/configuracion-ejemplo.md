# Configuración reproducible sin secretos

No copie credenciales reales en este archivo. Ejecute:

```powershell
dotnet user-secrets init --project TimeCapsule.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=timecapsule_test;Username=USUARIO;Password=CONTRASENA" --project TimeCapsule.csproj
```

Equivalentes de entorno:

```text
ConnectionStrings__DefaultConnection
AccountRecovery__ContinuationLifetimeMinutes
RateLimiting__AuthPermitLimit
RateLimiting__AuthWindowSeconds
```

No agregue claves de SMTP o Meta WhatsApp: la aplicación ya no registra ni utiliza esos proveedores. No sobrescriba User Secrets existentes. Este ejemplo es únicamente para crear configuración local; no justifica aplicar migraciones sin confirmar previamente el destino PostgreSQL.
