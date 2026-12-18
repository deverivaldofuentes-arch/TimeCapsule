# Clases 7-10 - Patrones y refactorización

## Creacionales

### Singleton
El registro `AddSingleton` pertenece al contenedor DI, no al patrón GoF manual. No existe instancia única creada por un constructor protegido y método estático. No se implementó un Singleton manual porque no hay recurso que requiera estado único global y el contenedor gestiona correctamente los ciclos de vida.

### Factory/Builder/Prototype/Abstract Factory
No existen implementaciones propias justificadas. EF Core, `UserManager` y ASP.NET Core ya proporcionan fábricas e infraestructura. Crear una fábrica adicional para objetivos o usuarios solo elevaría complejidad.

## Estructurales

### Adapter
No existe actualmente un Adapter de mensajería externa: los emisores SMTP y Meta WhatsApp se retiraron al migrar registro, recuperación e invitaciones a flujos locales. No se conserva una interfaz sin consumidor.

### Facade
Los servicios `GoalService`, `GoalInvitationService` y `TimeCapsuleService` coordinan consultas, reglas y persistencia, actuando como fachadas de dominio sin repositorios genéricos innecesarios.

## Comportamiento

### Strategy
No se implementa Strategy para canales de notificación: el sistema no envía notificaciones externas y agregar canales intercambiables no resolvería una necesidad actual.

### State
El estado se representa con enums para cápsulas, invitaciones y objetivos. Las transiciones tienen reglas en servicios y no se fuerza una máquina de estados GoF.

### Observer
No existe sujeto/observador propio. Los eventos de negocio no tienen múltiples consumidores actuales que justifiquen publicación y suscripción.

### Chain of Responsibility
El pipeline ASP.NET Core es una cadena real de middleware. Dentro de servicios existen validaciones secuenciales, no una jerarquía `Handler` propia.

## Framework y refactorización

MVC separa acciones, servicios y vistas. El repositorio `DbContext` actual proporciona suficiente abstracción; no se agregan repositorios genéricos sobre EF.

Ciclos de vida documentados:

- `Scoped`: DbContext y servicios de dominio, porque dependen del contexto HTTP.
- `Transient`: servicios sin estado compartido donde la infraestructura lo requiera.
- `Singleton`: recursos inmóviles e independientes de servicios Scoped; no se registraron singleton que dependieran de DbContext.

Refactorizaciones realizadas:

- Se corrigió la visibilidad de objetivos aceptados mediante `GoalParticipants`.
- Se eliminaron inserciones de HTML dinámico inseguro en buscadores.
- Se eliminó el activo de perfil reemplazado.
- Se agregó nonce CSP a scripts en línea mediante TagHelper.
