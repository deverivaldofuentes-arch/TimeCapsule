# Clase 5 - Directrices y estándares

Se evaluaron las cuatro reglas solicitadas:

1. Consistencia: nomenclatura de vistas, botones y alertas.
2. Informar: mensajes TempData y validación Razor.
3. Prevenir errores: validaciones de servidor, antigüedad, tamaños y estados.
4. Deshacer: confirmar eliminación cuando existe; las operaciones inmutables no deben permitir deshacer.

Ampliación Shneiderman: reducir carga de memoria, fomentar exploración segura, ofrecer feedback y accesos directos son conceptos adicionales utilizados como criterio, no sustituyen las pruebas humanas.

## Formularios y accesibilidad

- Validación de servidor y jQuery unobtrusive existente.
- Navegación por teclado y foco dependen de Bootstrap y HTML semántico.
- Los botones dinámicos usan `textContent` para evitar interpretación de HTML.
- El CSP por nonce protege scripts en línea.
- No se declara conformidad WCAG completa; se requiere una auditoría asistida y manual.

## Guía visual

Ver `docs/design-system-mvc.md` y `docs/ux-flows-y-criterios.md`. El sistema conserva colores neutros, tipografía jerarquizada, espaciado, estados vacíos, alertas y componentes reutilizables.
