# Evaluación de cobertura y calidad

**Fecha de ejecución:** 17 de diciembre de 2026  
**Entorno:** Windows, .NET SDK 11.0.101, target/runtime .NET 10.0.16, PostgreSQL local.  
**Alcance:** evidencia local de pruebas y revisión estática; no es certificación de producción.

## 1. Resultado verificable

Se ejecutó `dotnet clean` y después la suite Release completa, habilitando las pruebas que usan el PostgreSQL configurado. La prueba terminó correctamente:

| Métrica | Resultado |
|---|---:|
| Pruebas ejecutadas | 72 |
| Aprobadas | 72 |
| Fallidas | 0 |
| Omitidas | 0 |
| Advertencias de compilación durante clean | 0 |
| Cobertura agregada de líneas | 2.578 / 23.407 (**11,01 %**) |
| Cobertura agregada de ramas | 324 / 4.053 (**7,99 %**) |

La cobertura procede del colector Coverlet/Cobertura (`TestResults/IntegralAudit-20261217`). Estos porcentajes son agregados para los módulos contabilizados por el colector; no significan que cada controlador o flujo esté cubierto. El valor bajo confirma que no se debe describir la suite como exhaustiva.

Las cuatro pruebas PostgreSQL cubren identidad de conexión, estado de migraciones y privilegios, una restricción CHECK y rechazo de una actualización obsoleta de diario. Las otras pruebas ejercitan servicios, aislamiento y procesamiento con EF Core InMemory. Los detalles del proveedor y del estado de datos constan en [Resultados de pruebas integrales PostgreSQL](RESULTADOS_PRUEBAS_INTEGRALES_POSTGRESQL.md).

Después de corregir las etiquetas de Login/Register se repitió la regresión Release con PostgreSQL: **72 aprobadas, 0 fallidas, 0 omitidas**. TRX: `TestResults/IntegralAudit-20261217-PostFix/regresion-final.trx`.

## 2. Seguridad

### Comprobaciones realizadas

- `dotnet list package --vulnerable --include-transitive` para aplicación y proyecto de pruebas: no reportó paquetes vulnerables en los orígenes consultados el 17-12-2026.
- Inspección estática de autenticación, autorización, antiforgery, cookie, rate limit, CSP, acceso a medios y rutas anónimas.
- Pruebas existentes de aislamiento de datos, autorización de objetivos, hash de identificadores, recuperación local y medios privados.
- La base `timecapsule_test` se conectó con `timecapsule_app`: no es superusuario, no tiene `CREATEDB`, `CREATEROLE`, replicación ni `BYPASSRLS`.

### Hallazgo que requiere atención operativa

`timecapsule_app` es propietario de `timecapsule_test` y cuenta con `CREATE` y `TEMP` sobre la base. No tiene privilegios de servidor para crear bases/roles, pero puede modificar el esquema dentro de su base. Es suficiente para el ciclo actual de migraciones, aunque no cumple el patrón más estricto de separar identidad de migración (DDL) e identidad de ejecución de aplicación (DML). No se cambió la propiedad/ACL en esta fase para no romper el procedimiento local de migración configurado.

### No realizado

No se ejecutaron SAST/DAST especializados, fuzzing, pruebas de penetración, revisión independiente, pruebas de abuso concurrente sobre todos los flujos ni validación de configuración de producción. La ausencia de avisos de paquetes no es una certificación de ausencia de vulnerabilidades.

## 3. Accesibilidad

**Estado: comprobación manual parcial; no evaluado formalmente.** La inspección del formulario de login detectó que el `id` personalizado de los inputs de contraseña rompía la asociación con sus etiquetas en Login y Register. Se ajustaron los `for` de esas etiquetas y la verificación Playwright posterior encontró un nombre accesible para contraseña y confirmación, además del token antiforgery en ambos formularios. No se ejecutó axe, Lighthouse, lector de pantalla ni una auditoría WCAG manual completa; no se asigna nivel WCAG ni porcentaje de conformidad.

Pendiente: comprobar teclado y foco en modales/formularios, nombres accesibles, errores y ayudas de formulario, contraste, zoom/reflow, jerarquía de encabezados, idioma, contenido dinámico y páginas autenticadas con herramientas automatizadas y revisión manual.

## 4. Rendimiento

**Estado: no medido.** No se ejecutaron pruebas de carga, estrés, soak ni benchmarks; no hay SLO de latencia, tasa de error, concurrencia o volumen aprobados. No deben inferirse conclusiones de rendimiento a partir de la suite unitaria ni de una petición de smoke test.

Pendiente: acordar carga objetivo y entorno representativo, medir percentiles de latencia/errores y uso de recursos, probar consultas/listados de alto volumen y revisar índices con datos sintéticos aislados.

## 5. Flujos funcionales y navegador

Los smoke tests HTTP/navegador anteriores cubrieron páginas públicas seleccionadas, respuestas de autenticación, cabeceras y acceso de invitado. El plan `TC-01`–`TC-12` del informe funcional anterior no se reejecutó completo en esta fase. El bloqueo histórico por falta de base exclusiva dejó de aplicar al existir `timecapsule_test`, pero **no se transforma en aprobación automática**: cada caso que no fue reejecutado se considera pendiente.

No se afirma CRUD autenticado end-to-end para cada módulo, integración real de mensajería, autorización exhaustiva por rol/propietario/participante, rollback ni rendimiento.

## 6. Decisión

La evidencia permite confirmar que la suite actual pasa en Release contra PostgreSQL y que las dependencias consultadas no reportan avisos de vulnerabilidad. No es suficiente para concluir que se probaron todas las funcionalidades ni para certificar seguridad, accesibilidad, rendimiento o preparación para producción. Prioridades: elevar cobertura de los 15 controladores/26 tablas, separar permisos de migración y ejecución, y completar validación manual/automatizada de accesibilidad y rendimiento con criterios previamente definidos.
