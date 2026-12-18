# Clase 1 - Framework y decisión tecnológica

TimeCapsule utiliza ASP.NET Core en `net10.0` como framework de aplicación web MVC. El framework controla routing, middleware, model binding, validación, autorización, Identity, DI, Razor, renderizado HTTP y persistencia mediante EF Core.

La inversión de control se observa en `Program.cs`: el contenedor crea `DbContext`, controladores y servicios según registros `Scoped/Transient`. ASP.NET Core invoca el pipeline y el framework decide cuándo ejecutar acciones e inyectar dependencias.

| Criterio | ASP.NET Core (seleccionado) | Laravel | Spring MVC |
|---|---|---|---|
| Ajuste | Modular, MVC, Identity, EF y PostgreSQL | MVC maduro para PHP | MVC amplio para Java |
| Lenguaje | C# | PHP | Java/Kotlin |
| Arquitectura | MVC, DI integrada | MVC + ecosistema PHP | MVC y DI integrada |
| Ecosistema | .NET y NuGet | Composer/JavaScript | Maven/Gradle |
| Persistencia | EF Core/Npgsql | Eloquent/DBAL | JPA/JDBC |
| Despliegue | Contenedor/IIS/Kestrel | PHP-FPM/servidor web | JVM/contenedores |
| Mantenimiento | Tipado fuerte | Flexible | Tipado fuerte |
| Coste | SDK gratuito; hosting/operación variable | SDK gratuito; hosting variable | JVM y ecosistema variables |

Se seleccionó ASP.NET Core porque el código existente está construido sobre C#, Identity, EF Core y MVC. Migrar a Laravel o Spring perdería funcionalidad y elevaría riesgo sin aportar una necesidad demostrada. Limitación: requiere .NET en el entorno de despliegue y un proceso de actualización de paquetes.
