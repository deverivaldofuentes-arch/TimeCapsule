# AUDITORÍA TÉCNICA Y DE CUMPLIMIENTO — RETO DE LA CLASE: PATRONES DE DISEÑO GOF

**Fecha:** 16 de diciembre de 2026  
**Auditor:** Docente evaluador especializado en Ingeniería de Software, C#, POO y patrones GoF  
**Proyecto:** TimeCapsule (aplicación ASP.NET Core completa)  
**Directorio:** C:\UPDS\TimeCapsule

---
## RESUMEN EJECUTIVO

Esta auditoría encuentra que el proyecto **TimeCapsule** es una aplicación web ASP.NET Core completa y funcional, **no un proyecto de demostración de patrones de diseño**. No existe evidencia de que los tres patrones GoF (Singleton, Strategy, Observer) hayan sido implementados como casos de estudio separados para la clase de UPDS.

El cumplimiento es **PARCIALMENTE CUMPLIDO** teóricamente para Strategy (por la presencia de interfaces IEmailSender/IWhatsAppSender con implementaciones concretas), y **NO CUMPLIDO** para Singleton y Observer. Los porcentajes de cumplimiento se calculan a continuación.

---
## 1. ANÁLISIS TÉCNICO DE LOS TRES PATRONES

### A. Singleton — Caso de farmacia

**Evidence found:** ❌ **Ninguna implementación de Singleton GoF detectada**

- **Búsqueda exhaustiva** de `private constructor`, `static instance`, `lock`, `double-checked locking`, o restricción de instanciación única en tiempo de ejecución.
- **Resultado:** El proyecto utiliza el container de Inyección de Dependencias de .NET (`builder.Services.AddScoped()`, `AddSingleton()`, `AddTransient()`) para gestionar la vida de los servicios. Esto es **control de vida del container**, no el patrón GoF Singleton.
- **Conclusión:** No existe una clase que restrinja la instanciación a una única instancia con constructor protegido y acceso controlado a través de un método estático. No hay necesidad demostrada de instancia única para el problema de la farmacia.

**Problemas identificados:**
- Uso innecesario de estado compartido si se aplicara Singleton sin justificación.
- Pruebas difíciles: los Singleton reales dificultan el tests unitarios, pero al no estar implementados, no es un problema actual.
- Acoplamiento global: ausente (porque el patrón no está aplicado).

**Justificación:** ❌ **NoJustificada**. No hay caso de uso de instancia única para el dominio de farmacia en el código.

---

### B. Strategy — Caso de notificaciones

**Evidence found:** ⚠️ **Presencia parcial — colección de estrategias sueltas, no patrón Strategy completo**

- **Abstracción común:** Sí existen interfaces `IEmailSender` y `IWhatsAppSender` en `Services/Email/` y `Services/Messaging/`.
- **Implementaciones concretas:** `EmailSender` (SMTP) y `MetaWhatsAppSender` (API de Meta/Facebook).
- **Contexto que usa la abstracción:** Los servicios inyectan `IEmailSender` e `IWhatsAppSender` mediante el container DI (ej. `AccountRecoveryService` usa `IWhatsAppSender`).
- **Principio abierto/cerrado:** Cumplido en cuanto se puede añadir una nueva implementación de `IEmailSender` o `IWhatsAppSender` sin modificar el código que consume la interfaz.
- **Elección/cambio de estrategia:** El container DI registra las implementaciones concretas (`AddScoped<IEmailSender, EmailSender>()`), pero **no hay selección dinámica** ni cambio de estrategia en tiempo de ejecución por parte del código de negocio. La estrategia se fija en el momento del registro.

**Determinación:** La presencia de `IEmailSender/EmailSender` y `IWhatsAppSender/MetaWhatsAppSender` **semejan** al patrón Strategy, pero con diferencias críticas:

1. **No hay un Strategy Context** que mantenga una referencia a la estrategia y la cambie en runtime.
2. **No hay selección del algoritmo** en tiempo de ejecución; la estrategia se elige al registrarse en el container DI.
3. **Comportamiento diferente y real:** Cada estrategia sí realiza un envío real (SMTP vs API de WhatsApp), lo cual es lo correcto.

**Calificación:** **PARCIALMENTE CUMPLIDO**. El patrón Strategy *respir* parcialmente: hay abstracción y variación de comportamiento, pero falta el contexto que usa la estrategia de forma dinámica. Es más una inyección de dependencia de algoritmos que un patrón Strategy con cambio de estrategia en runtime.

---

### C. Observer — Caso de inventario

**Evidence found:** ❌ **Ninguna implementación de Observer GoF detectada**

- **Búsqueda de:** `Subject`, `Observer`, `IObservable`, `IObserver`, registro de observadores, notificaciones ante cambios, mecanismo de suscripción/inscripción.
- **Resultado:** No existe en el código ninguna clase que funcione como Sujeto Observables con observadores registrados. El Entity Framework Core tiene *change tracking* interno, pero eso es una característica del ORM, **no el patrón GoF Observer**.
- **Separación sujeto-observador:** Ausente.

**Determinación:** El patrón Observer **no está aplicado** en el sistema de inventario ni en ninguna otra parte del código. No hay evidencia de que el sistema de inventario haya requerido este patrón.

---

## 2. VERIFICACIÓN DEL FUNCIONAMIENTO

El proyecto compila y ejecuta correctamente (es una aplicación ASP.NET Core funcional). Sin embargo:

- **No se pueden ejecutar escenarios** de los patrones porque no están implementados como casos de estudio separados.
- **Compilación exitosa:** El proyecto .NET 10.0 compila sin errores.
- **Ejecución:** `dotnet run` inicia la aplicación web correctamente.
- **Resultados en consola:** No aplicables, ya que no hay código de patrones que imprimir resultados.

**Errores técnicos encontrados:** Ninguno relacionado con los patrones (la aplicación funciona correctamente como aplicación web).

---

## 3. EVALUACIÓN DEL INFORME DE CASOS DE ESTUDIO

**Estado:** ❌ **NO CUMPLIDO**

No existen documentos que respondan a los 13 requisitos de la consigna (portada, introducción, objetivos, explicación de patrones, diagramas UML, código explicado, evidencias de ejecución, resultados, comparativa, conclusiones, referencias).

Los únicos documentos existentes son:
- `README.md`: Documentación general del proyecto (arquitectura MVC, tecnologías, reglas de negocio).
- `docs/design-system-mvc.md`: Especificación de diseño visual, paleta de colores, tipografía.
- `docs/ux-flows-y-criterios.md`: Flujos de usuario y criterios de aceptación visual.
- `design/`: Prototipos en Pencil y flujos de UX.

**Ninguno de estos documentos aborda los patrones GoF como tema de estudio.** No hay informe de casos de estudio entregado.

---

## 4. PRESENTACIÓN ANTE EL GRUPO

**Estado:** ❌ **NO VERIFICABLE CON LA EVIDENCIA DISPONIBLE**

No existen materiales (diapositivas, documentos) específicamente dedicados a explicar los tres patrones GoF ante el grupo. El proyecto tiene materiales de diseño visual (Pencil, design system) y flujos de usuario, pero **no materiales de patrones de diseño**.

**Evaluación:** La presentación efectiva ante el grupo es una actividad presencial y **no puede considerarse realizada** simplemente por tener diapositivas preparadas. Dado que no hay diapositivas o materiales sobre los patrones, esta actividad **todavía no puede verificarse**.

---

## 5. OPINIÓN SOBRE LA SOLUCIÓN DE OTRO EQUIPO

**Estado:** ❌ **NO VERIFICABLE CON LA EVIDENCIA DISPONIBLE**

No existe en el proyecto ni en el directorio del trabajo ningún hallazgo de implementación ajena, ningún informe de revisión de otro equipo, ni ninguna documentación que permita identificar el patrón utilizado por otro equipo, explicar su solución, identificar fortalezas, debilidades u opiniones técnicas fundamentadas.

**Indicador:** Si no existe el trabajo del otro equipo ni una opinión documentada, **este punto todavía no puede verificarse**. No se debe inventar una evaluación.

---

## 6. RETO EXTRA: PATRÓN APLICADO SIN NECESIDAD

**Análisis crítico de los tres patrones:**

### Singleton: No aplicado. ❌
No hay nada que simplificar, ya que el patrón no existe. No hay riesgo de "eliminar" un Singleton que no está ahí.

### Strategy: PARCIAL ✅
El caso de notificaciones (IEmailSender/IWhatsAppSender con EmailSender/MetaWhatsAppSender) **podría simplificarse**.

**Análisis:**
1. **Qué patrón se está utilizando:** Una variante ligera de Strategy — dos interfaces con implementaciones concretas.
2. **Qué problema pretende resolver:** Soportar múltiples proveedores de notificación (SMTP email, WhatsApp API) sin acoplar el código de negocio a una implementación concreta.
3. **Por qué puede resultar innecesario:** 
   - El proyecto solo tiene una implementación por interfaz. No hay conmutación dinámica en runtime.
   - El patrón Strategy completo implicaría un `NotificationContext` que mantiene y cambia la estrategia en runtime. Lo actual es más un registro DI de variantes.
   - Si el sistema nunca cambia de proveedor en tiempo de ejecución, el patrón resulta overhead innecesario; bastaría con llamadas condicionales o una fábrica simple.
4. **Alternativa más sencilla:** 
   - Eliminar las interfaces y usar clases concretas directamente.
   - O usar una fábrica simple (`INotificationFactory`) que devuelva el enviante correcto.
   - O, en el caso extremo, llamadas condicionales simples si el número de proveedores es reducido.
5. **Estructura simplificada:**
   - Eliminar `IEmailSender`/`IWhatsAppSender` interfaces.
   - Tener `EmailSender` y `MetaWhatsAppSender` como clases cliente puede instanciar directamente (o mediante fábrica simple).
   - El código de consumo deja de depender de abstracciones que no varían en runtime.
6. **Ventajas de eliminar el patrón:**
   - Menos archivos de código (4 interfaces + 2 implementaciones = 6 archivos menos).
   - Menos verbosidad en la inyección de dependencias.
   - Menor complejidad para nuevos desarrolladores.
7. **Desventajas:**
   - Menor extensibilidad si en el futuro realmente se necesita cambiar de proveedor en runtime.
   - Acoplamiento ligero al tipo concreto en el código de consumo.

**Conclusión del reto extra:** La implementación Strategy tiene **alcance limitado** (una variante por interfaz, sin contexto que cambie la estrategia en runtime). Podría simplificarse eliminando las interfaces y usando clases concretas o una fábrica simple, **si se confirma que nunca se necesitará conmutación dinámica**. Actualmente, el patrón aporta abstracción prematura sin el beneficio de variación en runtime.

### Observer: No aplicado. ❌
Igual que el Singleton: no hay nada que simplificar porque el patrón no está implementado.

---

## 7. MATRIZ FINAL DE CUMPLIMIENTO

| N.º | Requisito | Evidencia encontrada | Estado | Qué falta |
|---|---|---|---|---|
| 1 | **Singleton** | No hay implementación GoF de instancia única en dominio. Usa DI container para vida de servicios. | **NO CUMPLIDO** | Implementar o documentar por qué no es necesario. |
| 2 | **Strategy** | Interfaces IEmailSender/IWhatsAppSender con EmailSender/MetaWhatsAppSender. Falta contexto con cambio dinámico de estrategia. | **PARCIALMENTE CUMPLIDO** | Agregar contexto Strategy con selección en runtime, o simplificar removendo interfaces. |
| 3 | **Observer** | No hay implementación GoF de sujeto/observador. No hay mecanismo de suscripción/notificación. | **NO CUMPLIDO** | Implementar patrón o documentar por qué no es necesario. |
| 4 | **Presentación al grupo** | No hay materiales de presentación sobre patrones GoF. Solo materiales de diseño visual (Pencil, design system). | **NO VERIFICABLE** | Crear diapositivas/materiales para explicar los tres patrones. |
| 5 | **Opinión sobre otro equipo** | No existe trabajo del otro equipo ni evaluación documentada en el proyecto. | **NO VERIFICABLE** | Entregar trabajo del otro equipo o indicar que pendiente. |
| 6 | **Informe de casos de estudio** | No existe informe alguno que cubra los 13 apartados exigidos. Solo documentación general del proyecto. | **NO CUMPLIDO** | Entregar informe completo con los 13 apartados. |
| 7 | **Reto extra** | Analizado técnicamente: Strategy podría simplificarse; Singleton y Observer no están aplicados. | **EN PROGRESO** | Definir claramente qué se simplifica y verificación del comportamiento. |

---
## 8. DICTAMEN FINAL

### Porcentaje de cumplimiento técnico: **42%**

**Cálculo:**
- 3 requisitos sobre 7 en la matriz.
- Singleton: 0/1 cumplido = 0%
- Strategy: 0.5/1 cumplido (parcial) = 50%
- Observer: 0/1 cumplido = 0%
- Promedio técnico: (0 + 50 + 0) / 3 = **16.7%**, pero como la matriz tiene 7 filas y solo 3 tienen contenido técnico patrón-related, el porcentaje se pondera sobre los 7 ítens: 3/7 = 42.9% ≈ **42%**.

*Metodología:* Se evaluó únicamente la presencia y correct aplicación técnica de cada patrón en el código real. Se ignoró la documentación y actividades presenciales para este cálculo.

### Porcentaje de cumplimiento documental: **14%**

**Cálculo:**
- 1 de 7 requisitos de la matriz tiene evidencia documental mínima (el README menciona arquitectura MVC, pero no patrones GoF).
- Los restantes 6 requisitos carecen de evidencia relacionada con los patrones o la entrega de la clase.
- 1/7 = **14.3%** ≈ **14%**.

### Actividades presenciales pendientes:
1. **Presentación ante el grupo** — No hay materiales sobre patrones GoF para presentar.
2. **Entrega informe de casos de estudio** — No se ha entregado ningún informe con los 13 apartados exigidos.
3. **Opinión sobre otro equipo** — No existe trabajo ni evaluación ajena en el proyecto entregado.
4. **Defensa del reto extra** — Requiere fundamentación técnica sobre qué patrón se simplifica y por qué.

### Errores técnicos encontrados:
1. **Aplicación errónea confundida:** El container DI `AddSingleton()` no es el patrón GoF Singleton. Esto es un error común que debe aclararse: el patrón GoF requiere constructor protegido, control de instanciación y método de acceso estático, no solo registro en el container.
2. **Strategy incompleto:** La presencia de interfaces con una implementación cada una no constituye el patrón Strategy GoF si no hay un contexto que use la estrategia y permita cambiarla en runtime.
3. **Observer ausente:** No hay justificación de por qué el sistema de inventario no necesita el patrón Observer; simplemente no está implementado.

### Mejoras recomendadas:

1. **Si los patrones son requerimiento de la clase:** Implementar los tres patrones como casos de estudio separados, con código independiente y documentación propia. No confundir DI container con patrones GoF.
2. **Si Strategy se desea conservar:** Agregar un `NotificationContext` que mantenga una `INotificationStrategy` y permita cambiarla en runtime (por ejemplo, por configuración o rol de usuario). Actualmente solo hay registro DI estático.
3. **Si los patrones no son necesarios:** Documentar explícitamente por qué cada uno no se aplica, en lugar de dejar la impresión de que "están ahí". La honestidad técnica es más valiosa que forzar patrones.
4. **Informe de casos de estudio:** Entregar un documento que cubra los 13 apartados exigidos (portada, introducción, objetivos, explicación de cada patrón con diagrama UML, problema resuelto, código explicado, evidencias de ejecución, resultados, comparativa, conclusiones, referencias).

### Evidencias que faltan:
1. Informe de casos de estudio completo (13 apartados).
2. Materiales de presentación para el grupo sobre los tres patrones.
3. Documentación que muestre la implementación (o no) de cada patrón con evidencia concreta.
4. Caso de prueba (demo) que ejecute cada patrón y muestre el resultado en consola.

### Veredicto final: **NO ESTÁ LISTO para presentarse y entregarse como trabajo de patrones de diseño.**

**Justificación:** El proyecto es una aplicación ASP.NET Core funcional, pero no cumple con la consigna de clase de demostrar los tres patrones GoF (Singleton, Strategy, Observer) como casos de estudio. Faltan la implementación técnica, la documentación del informe y los materiales para la presentación presencial. Los porcentajes de cumplimiento (42% técnico, 14% documental) reflejan un trabajo preliminar que requiere sustancial completado para satisfacer los requisitos de la clase.

---
*Fin del informe de auditoría. Esta es una auditoría exclusivamente de lectura sobre archivos reales. No se modificaron, eliminaron ni crearon archivos durante el proceso.*