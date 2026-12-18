# Clase 12 - Plan de calidad

| Etapa | Control |
|---|---|
| Requisitos | Criterios TC-01 a TC-12 |
| Diseño | Revisión de prototipos y estilos |
| Código | Build, revisión de diffs y registro de defectos |
| Pruebas | xUnit unitarias y futuras integraciones/aceptación |
| Despliegue | HSTS, HTTPS, cookies, CSP, logging y health checks |
| Mantenimiento | Revisión periódica de vulnerabilidades y defectos |

Pruebas se ejecutarán contra InMemory solo en lógica compatible. PostgreSQL real requiere `timecapsule_test`, comprobación del servidor y exclusión de `timecapsule_v2`.
