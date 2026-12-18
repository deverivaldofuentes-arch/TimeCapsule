# Clase 3 - MVC y acceso a datos

## Separación real

- Entidades: `Models/Entities`.
- DTO/ViewModels: `Models/ViewModels`.
- Controladores: reciben usuario, validan entrada y coordinan servicios.
- Servicios: reglas de dominio y persistencia.
- Datos: `ApplicationDbContext` y configuraciones EF.
- Vistas: Razor y formularios.

Flujo:

```text
Navegador -> Routing -> Middleware -> Controlador -> Servicio -> EF Core/PostgreSQL -> Razor/HTTP
```

ASP.NET Core aplica autenticación, antiforgery, autorización, rate limiting y CSP antes de llegar a las acciones protegidas.

El ORM usa `AsNoTracking` en consultas de lectura, proyecciones, relaciones, migraciones e transacciones explícitas en operaciones que requieren atomicidad. Las búsquedas PostgreSQL usan `ILike`; por eso no deben probarse mediante InMemory como sustituto de PostgreSQL.

## Diagrama UML

```mermaid
flowchart LR
  Browser[Navegador] --> Middleware[Pipeline ASP.NET Core]
  Middleware --> Controller[Controlador MVC]
  Controller --> Service[Servicio de dominio]
  Service --> EF[Entity Framework Core]
  EF --> PG[(PostgreSQL)]
  Service --> ViewModel[ViewModel]
  ViewModel --> Razor[Vistas Razor]
  Razor --> Browser
```
