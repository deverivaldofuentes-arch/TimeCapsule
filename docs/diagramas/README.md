# TimeCapsule — UML de negocio y actores

Archivos:
- `06_casos_de_uso.puml`: actores y funcionalidades observadas en el inventario.
- `07_actividad_negocio_invitacion_objetivo.puml`: flujo de invitación a objetivo.
- `08_actividad_negocio_recuperacion.puml`: recuperación asistida.
- `09_actividad_negocio_capsula_temporal.puml`: proceso de cápsula temporal.
- `10_despliegue_logico.puml`: nodos y componentes lógicos; no supone infraestructura física no documentada.
- `11_herencia_actores_y_clases.puml`: herencia real `ApplicationUser` → `IdentityUser<Guid>`.

## Sobre la herencia
La herencia de clases se representa con `ApplicationUser` derivando de `IdentityUser<Guid>`.
En el diagrama de casos de uso, `Administrador (Admin)` especializa a `Usuario autenticado` como actor.

## Precauciones
Los diagramas representan responsabilidades y flujos descritos por el inventario técnico. No se han añadido estados de enumeraciones ni roles de negocio no confirmados. Los procesos son modelos de alto nivel y deben contrastarse con los métodos concretos antes de presentarlos como especificación exhaustiva.

## Visualización
Usa PlantUML: https://www.plantuml.com/plantuml/ o una extensión PlantUML en VS Code. Los archivos `.puml` son editables.
