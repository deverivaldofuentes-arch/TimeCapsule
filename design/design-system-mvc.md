# Identidad Visual, Design System y Guía Bootstrap 5 / Razor

## 1. Identidad Visual y los Cuatro Pilares

TimeCapsule adopta una estética **Editorial Contemporánea + Diario Moderno + Vintage Cálido**, inspirada en papel de lino, cartas selladas con lacre y álbumes de recuerdos. Evita la apariencia fría de un panel administrativo genérico mediante bordes sutiles (`1px solid`), tipografía serif literaria para el contenido humano (`Lora`) y tipografía sans-serif limpia para controles (`Inter`).

| Pilar | Personalidad visual | Color distintivo | Fondo suave (`-soft`) | Uso principal |
|---|---|---|---|---|
| **Journal** | Personal, íntimo, cronológico | `#A67C52` (Latón) / `#8C643C` (CTA) | `#F3E8DA` | Línea temporal, tarjetas de álbum, etiquetas, lectura a ~65ch |
| **Goals** | Crecimiento sereno y orgánico | `#71866B` (Salvia) / `#495B44` (Texto AA) | `#E9EFE6` | Barras de avance, anillo porcentual, lista de hitos |
| **Shared Journeys** | Colaborativo y epistolar | `#5F788A` (Pizarra) | `#E8EEF2` | Avatares apilados, tarjetas de invitación, matriz de roles |
| **Time Capsules** | Nostalgia, misterio y anticipación | `#8E473F` (Lacre) + `#C29B61` (Dorado) | `#EFE5D5` (Sobre) / `#FBF4E7` (Lista) | Medallón de lacre, candado, cuenta regresiva, revelación de carta |

---

## 2. Paleta de Colores y Verificación WCAG AA

La paleta base solicitada se complementó con variantes accesibles para textos pequeños y botones sólidos (manteniendo intactos todos los códigos originales):

| Token | Light Mode | Dark Mode | Contraste verificado | Uso |
|---|---|---|---|---|
| `--tc-bg-canvas` | `#F6F2EA` | `#1A1816` | Base | Fondo principal de la aplicación |
| `--tc-surface-card` | `#FFFCF7` | `#24211E` | Base | Superficies, tarjetas, hojas de lectura |
| `--tc-surface-subtle` | `#EFE9DD` | `#2E2A25` | — | Bloques secundarios, skeletons |
| `--tc-text-primary` | `#35332F` | `#F2ECE1` | `12.32:1` sobre card / `11.29:1` sobre bg | Títulos, prosa, etiquetas de formulario |
| `--tc-text-secondary` | `#8B857B` | `#ABA396` | `3.58:1` sobre card | Iconos, placeholders, metadatos grandes |
| `--tc-text-muted-aa` | `#6B655C` | `#BEB6A8` | `5.64:1` sobre card / `5.17:1` sobre bg | Subtítulos y descripciones pequeñas (`< 18px`) |
| `--tc-accent` | `#A67C52` | `#C89B6E` | `3.65:1` | Acento de marca, iconos, indicadores activos |
| `--tc-accent-interactive` | `#8C643C` | `#B08254` | `5.13:1` con `#FFFCF7` | Fondo de botones primarios (`btn-primary`) |
| `--tc-success` | `#71866B` | `#8DA686` | `3.85:1` / `6.27:1` (`#495B44` sobre `#E9EFE6`) | Barras de progreso, badges completados |
| `--tc-border` | `#E7E0D5` | `#3B352E` | — | Bordes hairline de tarjetas y divisores |
| `--tc-wax-seal` | `#8E473F` | `#A6564D` | `6.57:1` con `#FFFCF7` | Medallones de lacre y CTAs de cápsulas |

---

## 3. Tipografía (`Inter` + `Lora`)

En `Views/Shared/_Layout.cshtml` incluir Google Fonts (o descarga local en `wwwroot/lib/fonts/` para entornos offline):

- **Editorial (`Lora`, 400/500/600/700 + italic):** Títulos de página (`26px–34px`), títulos de recuerdos, citas, cartas de cápsulas y cuerpo de lectura (`16px`, `line-height: 1.75`, `max-width: 65ch`).
- **Interfaz (`Inter`, 400/500/600/700):** Navegación, botones (`14px`, `font-weight: 600`), campos de formulario (`14px`–`16px` en móvil para evitar auto-zoom en iOS), badges (`12px`) y cifras con `font-variant-numeric: tabular-nums`.

---

## 4. Handoff CSS para Bootstrap 5 (`wwwroot/css/timecapsule-theme.css`)

```css
:root,
[data-bs-theme="light"] {
  --tc-bg-canvas: #F6F2EA;
  --tc-surface-card: #FFFCF7;
  --tc-surface-subtle: #EFE9DD;
  --tc-surface-inset: #FAF6EE;
  --tc-capsule-envelope: #EFE5D5;
  --tc-capsule-ready: #FBF4E7;
  --tc-text-primary: #35332F;
  --tc-text-secondary: #8B857B;
  --tc-text-muted-aa: #6B655C;
  --tc-accent: #A67C52;
  --tc-accent-interactive: #8C643C;
  --tc-accent-hover: #74512F;
  --tc-accent-soft: #F3E8DA;
  --tc-success: #71866B;
  --tc-success-soft: #E9EFE6;
  --tc-success-text: #495B44;
  --tc-wax-seal: #8E473F;
  --tc-danger: #A64B3E;
  --tc-border: #E7E0D5;
  --tc-border-strong: #D4C9B8;

  /* Overrides nativos de Bootstrap 5 */
  --bs-body-bg: var(--tc-bg-canvas);
  --bs-body-color: var(--tc-text-primary);
  --bs-body-font-family: 'Inter', system-ui, -apple-system, sans-serif;
  --bs-secondary-color: var(--tc-text-muted-aa);
  --bs-border-color: var(--tc-border);
  --bs-card-bg: var(--tc-surface-card);
  --bs-card-border-color: var(--tc-border);
  --bs-primary: var(--tc-accent-interactive);
  --bs-primary-rgb: 140, 100, 60;
  --bs-success: var(--tc-success);
  --bs-danger: var(--tc-danger);
  --bs-link-color: var(--tc-accent-interactive);
  --bs-link-hover-color: var(--tc-accent-hover);
  --bs-focus-ring-color: rgba(140, 100, 60, 0.35);
}

[data-bs-theme="dark"] {
  --tc-bg-canvas: #1A1816;
  --tc-surface-card: #24211E;
  --tc-surface-subtle: #2E2A25;
  --tc-surface-inset: #1F1D1A;
  --tc-capsule-envelope: #2B251F;
  --tc-capsule-ready: #312920;
  --tc-text-primary: #F2ECE1;
  --tc-text-secondary: #ABA396;
  --tc-text-muted-aa: #BEB6A8;
  --tc-accent: #C89B6E;
  --tc-accent-interactive: #B08254;
  --tc-accent-hover: #9E7144;
  --tc-accent-soft: #382D22;
  --tc-success: #8DA686;
  --tc-success-soft: #232F20;
  --tc-success-text: #B6CEAF;
  --tc-wax-seal: #A6564D;
  --tc-danger: #D67163;
  --tc-border: #3B352E;
  --tc-border-strong: #4E463D;
}

.font-editorial { font-family: 'Lora', Georgia, serif; }
.tc-reading-measure { max-width: 65ch; line-height: 1.75; }
.tc-touch-target { min-width: 44px; min-height: 44px; }
.tc-tabular { font-variant-numeric: tabular-nums; }

.tc-card {
  background-color: var(--tc-surface-card);
  border: 1px solid var(--tc-border);
  border-radius: 14px;
  box-shadow: 0 2px 8px rgba(53, 51, 47, 0.06);
}

.tc-capsule-sealed {
  background-color: var(--tc-capsule-envelope);
  border: 2px solid var(--tc-border-strong);
  border-radius: 18px;
}

.tc-capsule-ready {
  background-color: var(--tc-capsule-ready);
  border: 2px solid #C29B61;
  border-radius: 18px;
}

.tc-wax-medallion {
  background-color: var(--tc-wax-seal);
  border: 3px solid #72362F;
  color: #FFFCF7;
  border-radius: 999px;
}
```

---

## 5. Arquitectura Sugerida de Vistas Razor (`Views/`)

| Archivo Razor | Rol en el sistema visual |
|---|---|
| `Views/Shared/_AuthLayout.cshtml` | Contenedor dividido Desktop (`580px` panel editorial + formulario) y centrado en Tablet/Móvil |
| `Views/Shared/_Layout.cshtml` | Shell principal: Sidebar persistente (`>= 1200px`), Topbar + Offcanvas (`768–1199px`) y Bottom Nav (`< 768px`) |
| `Views/Shared/_SidebarNav.cshtml` | Enlaces a Inicio, Diario, Objetivos, Compartidos, Cápsulas y bloque inferior de Perfil |
| `Views/Shared/_MobileBottomNav.cshtml` | Barra inferior fija de 5 pestañas con altura táctil `>= 44px` |
| `Views/Shared/_GoalCardPartial.cshtml` | Tarjeta reutilizable de objetivo con barra botánica e hitos |
| `Views/Shared/_JournalCardPartial.cshtml` | Tarjeta reutilizable de recuerdo con fecha, etiqueta y miniatura de álbum |
| `Views/Shared/_CapsuleCardPartial.cshtml` | Tarjeta polimórfica según estado: `Sealed`, `ReadyToOpen` o `Unlocked` |
| `Views/Shared/_ToastPartial.cshtml` | Notificaciones no bloqueantes conectadas a `TempData["ToastSuccess"]` / `TempData["ToastError"]` |
| `Views/Shared/_EmptyStatePartial.cshtml` | Componente reutilizable para estados vacíos de primer uso, sin resultados y sin permisos |

---

## 6. Especificación de Interacciones JavaScript (Vanilla JS + Bootstrap 5)

1. **Cuenta regresiva en Cápsulas Selladas (`capsule-countdown.js`):** Lee `data-unlock-utc` desde el atributo HTML del contenedor; actualiza días/horas/minutos cada 60 segundos (y segundos en la última hora) usando `tc-tabular`. Cuando el reloj alcanza `0`, recarga el fragmento o habilita el banner `"Lista para abrir"`.
2. **Ceremonia de apertura (`capsule-unlock.js`):** Al pulsar `"Romper sello y abrir cápsula"`, envía `POST` con `@Html.AntiForgeryToken()`, muestra spinner conservando el ancho del botón, aplica transición de `420ms` respetando `prefers-reduced-motion: reduce`, y renderiza la carta revelada.
3. **Autoguardado de borrador en Journal (`journal-autosave.js`):** Serializa título y contenido cada `10s` en `localStorage` clave `tc_draft_{entryId}` como respaldo ante pérdida de red (conectado al estado Offline).
4. **Hitos interactivos en Goals (`goal-milestones.js`):** El checkbox de cada hito envía `POST /Goals/ToggleMilestone` con token antifalsificación y actualiza barra de progreso y porcentaje sin recargar toda la página.
5. **Validación MVC:** Integrar `jquery-validation-unobtrusive` con clases Bootstrap (`is-invalid`, `invalid-feedback`) acompañadas siempre de icono `circle-alert` y descripción textual.
