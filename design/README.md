# TimeCapsule — Diseño Visual Integral

Este directorio contiene el proyecto de diseño visual editable de **TimeCapsule** unificado en un único documento Pencil y su documentación técnica de traspaso (*handoff*) para **ASP.NET Core MVC (.NET 10 LTS) + Razor Views + Bootstrap 5**.

## Entregables en `design/`

1. [`TimeCapsule.pen`](TimeCapsule.pen) — Documento único editable en Pencil (`schema 2.14`, **2,840 nodos**, **48 frames de primer nivel**, **52 design tokens** con soporte Light/Dark y **9 notas de contrato**).
2. [`design-system-mvc.md`](design-system-mvc.md) — Identidad visual, paleta verificada WCAG AA, variables CSS para Bootstrap 5, estructura de `_Layout` y `_Partials` Razor, e interacciones JS.
3. [`ux-flows-y-criterios.md`](ux-flows-y-criterios.md) — Arquitectura de información, flujos por módulo, inventario completo de pantallas y estados, reglas responsive y criterios de aceptación visual.

## Mapa de secciones dentro de `TimeCapsule.pen`

| Fila (Y) | Sección | Contenido principal |
|---|---|---|
| `y = 0` | `Cover`, `01_DesignSystem_Tokens`, `02_DesignSystem_Components` | Portada operativa, paleta, 4 pilares, tipografía, componentes `reusable: true` y matriz de estados |
| `y = 1180` | **Autenticación** | Login, Registro, Recuperar contraseña, Restablecer contraseña, Error de validación + Tablet + Mobile |
| `y = 2300` | **Dashboard** | Home Light, Home Dark Mode, Tablet, Mobile, Empty First-Use, Loading Skeleton |
| `y = 3420` | **Goals** | Listado, Crear/Editar con constructor de hitos, Detalle con seguimiento + Tablet + Mobile |
| `y = 4540` | **Journal** | Listado + Línea temporal, Editor editorial, Lectura individual (`~65ch`) + Tablet + Mobile (Reader & Editor) |
| `y = 5660` | **Shared Journeys** | Listado + invitaciones pendientes, Crear espacio, Detalle colaborativo, Miembros y permisos + Tablet + Mobile |
| `y = 6780` | **Time Capsules** *(Insignia)* | Listado por estado, Crear/Editor + Selector de fecha, Vista Sellada, Vista Lista para abrir, Vista Desbloqueada + Tablet + Mobile |
| `y = 7900` | **Perfil, Configuración y Sistema** | Perfil/Edición, Preferencias/Cuenta, Privacidad/Seguridad + Tablet + Mobile + Estados 404 / 403 / Offline |

## Limitaciones de entorno y decisiones funcionales pendientes

### Limitación de herramienta en esta sesión
- El servidor MCP interactivo de Pencil (`pencil:get_editor_state`, `batch_design`, `get_screenshot`) no estuvo conectado ni expuesto en esta sesión de herramientas, por lo que `design/TimeCapsule.pen` se generó directamente siguiendo la especificación oficial del formato `.pen` (`v2.14`) y se validó mediante script de auditoría estructural (`0` errores de esquema, `0` IDs duplicados, `0` solapamientos de frames, `0` hexadecimales sin token y `0` rutas de instancia inválidas). **No se generaron capturas renderizadas en vivo (`get_screenshot`) desde la app de escritorio de Pencil.** Se recomienda abrir `design/TimeCapsule.pen` en Pencil Desktop o la extensión oficial para previsualización visual final.

### Decisiones funcionales documentadas para alinear con Ingeniería y Producto
1. **Edición de cápsulas selladas:** El diseño asume inmutabilidad estricta tras el sellado (`TimeCapsules / 03 / SealedView`) para preservar la promesa emocional; confirmar si el usuario puede eliminar o cancelar una cápsula antes de su fecha de apertura.
2. **Zona horaria de desbloqueo:** Se muestra selector de zona horaria en `Profile / 02 / PreferencesAndAccount`; confirmar si `UnlockAtUtc` se evalúa en la zona horaria del autor al sellar o del destinatario en cápsulas compartidas.
3. **Compartición de cápsulas en Shared Journeys:** El flujo asume que una cápsula puede dirigirse a un espacio compartido (`Destinatario`); confirmar si los miembros que se unan después del sellado heredan acceso al desbloqueo.
4. **Almacenamiento de fotografías:** El diseño contempla álbumes en Journal y cápsulas (`photo_placeholder`); definir límite máximo de tamaño/cantidad por entrada y almacenamiento en disco/objeto antes de construir los `IFormFile` uploaders.
5. **Borrador offline en Journal:** La pantalla `SystemStates` contempla preservación local del borrador ante pérdida de conexión; definir si se implementará persistencia temporal en `localStorage` en el cliente MVC.
