# Clase 11 - Modelo de calidad ISO/IEC 25010

La edición usada como referencia será **ISO/IEC 25010:2011**, dado que el proyecto no identifica una edición posterior. El modelo no mezcla la edición posterior del sistema de calidad sin declarar.

| Característica | Riesgo | Indicador | Método | Criterio | Resultado |
|---|---|---|---|---|---|
| Adecuación funcional | Flujo incompleto | Casos TC-01 a TC-12 | Unitarias/sistema | 12 diseñados; 61 ejecutadas | Parcial |
| Rendimiento | Consultas lentas | Respuesta y páginas | Medición HTTP futura | Sin criterio demostrado | Pendiente |
| Compatibilidad | Rotura Razor/Bootstrap | Build y ejecución | dotnet build/test | Compila sin errores | Cumplido |
| Interacción/usabilidad | Flujo confuso | Heurística y teclado | Inspección humana | Sin conformidad completa sin usuarios | Pendiente humano |
| Fiabilidad | Pérdida por concurrencia | Concurrencia/rollback | Pruebas PostgreSQL | Sin base aislada | Pendiente |
| Seguridad | Acceso indebido/XSS | Pruebas de aislamiento/CSP | Código y HTTP | Sin vulnerabilidad conocida nueva | Parcial |
| Mantenibilidad | Acoplamiento | Build, pruebas y estructura | Revisión | Sin repositorios artificiales | Cumplido |
| Flexibilidad | Cambios de proveedor | Interfaces de mensajería | Revisión | Canal puede sustituirse por DI | Cumplido |
| Seguridad operacional | Incidente de despliegue | HSTS/cookies/logs | Configuración y prueba | Configuración no equivale prueba | Pendiente |

Datos: exactitud y consistencia se verifican mediante validaciones y pruebas; actualidad requiere ejecución sobre PostgreSQL; privacidad exige DTO público y autorización por recurso.
