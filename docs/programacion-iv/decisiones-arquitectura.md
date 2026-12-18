# Registro de decisiones de arquitectura

## ADR-01: Mantener ASP.NET Core MVC

Decisión: no migrar a SPA o otro framework.
Razón: implementación existente, rendimiento formativo y coherencia.
Consecuencia: mantener Razor, EF Core e Identity.

## ADR-02: EF Core como acceso principal

Decisión: no crear repositorios genéricos sobre EF.
Razón: DbContext ya proporciona Unit of Work.
Consecuencia: servicios coordinan reglas y consultas.

## ADR-03: Direct participants además de journey membership

Decisión: la visibilidad de objetivo incluye `GoalParticipants`.
Razón: una invitación aceptada debe tener acceso aun cuando no sea miembro del recorrido.

## ADR-04: CSP por nonce

Decisión: nonce dinámico y TagHelper para scripts.
Razón: evita scripts en línea no autorizados sin usar `unsafe-inline`.
