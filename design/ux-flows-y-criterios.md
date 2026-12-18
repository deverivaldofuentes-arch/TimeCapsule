# Arquitectura de Información, Flujos, Estados y Criterios de Aceptación

## 1. Mapa de Navegación

```text
/Account/Login ──┬──> /Account/Register ──> /Dashboard
                 └──> /Account/ForgotPassword ──> /Account/ResetPassword ──> /Account/Login

/Dashboard (Inicio)
 ├── /Journal (Diario)
 │    ├── /Journal (Línea temporal / Tarjetas + filtros)
 │    ├── /Journal/Create y /Journal/Edit/{id}
 │    └── /Journal/Details/{id} (Lectura ~65ch + álbum)
 ├── /Goals (Objetivos)
 │    ├── /Goals (Listado + filtros Activos/Completados/Compartidos)
 │    ├── /Goals/Create y /Goals/Edit/{id}
 │    └── /Goals/Details/{id} (Progreso + Hitos + Reflexiones vinculadas)
 ├── /SharedJourneys (Espacios compartidos)
 │    ├── /SharedJourneys (Invitaciones pendientes + Espacios)
 │    ├── /SharedJourneys/Create
 │    ├── /SharedJourneys/Details/{id} (Bitácora + Metas compartidas)
 │    └── /SharedJourneys/Members/{id} (Participantes, roles e invitaciones)
 ├── /TimeCapsules (Cápsulas del tiempo)
 │    ├── /TimeCapsules (Filtros: Todas / Listas / Selladas / Desbloqueadas)
 │    ├── /TimeCapsules/Create (Carta + álbum + selector de fecha + sello)
 │    └── /TimeCapsules/Details/{id}
 │         ├── Estado Sealed -> Portada archival + medallón + cuenta regresiva
 │         ├── Estado ReadyToOpen -> Invitación ceremonial + CTA "Romper sello"
 │         └── Estado Unlocked -> Carta revelada + galería + "Responder en Journal"
 └── /Profile (Perfil y configuración)
      ├── /Profile (Perfil y edición)
      ├── /Profile/Preferences (Tema Claro/Oscuro, idioma, zona horaria, cuenta)
      └── /Profile/Privacy (2FA, exportación de archivo, eliminar cuenta)
```

---

## 2. Inventario Completo de Pantallas en `TimeCapsule.pen`

El documento `design/TimeCapsule.pen` contiene **48 frames** organizados en 8 filas:

- **Fundamentos (3 frames):** `Cover`, `01_DesignSystem_Tokens`, `02_DesignSystem_Components` (con 8 componentes `reusable: true` y matrices de estados).
- **Autenticación (8 frames):** `Login / Desktop`, `Register / Desktop`, `ForgotPassword / Desktop`, `ResetPassword / Desktop`, `Login / ValidationError / Desktop`, `Login / Tablet`, `Login / Mobile`, `Register / Mobile`.
- **Dashboard (6 frames):** `Home / Desktop`, `Home / DarkMode / Desktop`, `Home / Tablet`, `Home / Mobile`, `Home / EmptyFirstUse / Desktop`, `Home / LoadingSkeleton / Desktop`.
- **Goals (5 frames):** `List / Desktop`, `CreateEdit / Desktop`, `Detail / Desktop`, `List / Tablet`, `Detail / Mobile`.
- **Journal (6 frames):** `ListAndTimeline / Desktop`, `Editor / Desktop`, `Reader / Desktop`, `Timeline / Tablet`, `Reader / Mobile`, `Editor / Mobile`.
- **Shared Journeys (6 frames):** `List / Desktop`, `CreateSpace / Desktop`, `Detail / Desktop`, `MembersAndPermissions / Desktop`, `Detail / Tablet`, `Detail / Mobile`.
- **Time Capsules (8 frames):** `List / Desktop`, `CreateAndEditor / Desktop`, `SealedView / Desktop`, `ReadyToOpenView / Desktop`, `UnlockedView / Desktop`, `SealedView / Tablet`, `SealedView / Mobile`, `UnlockedView / Mobile`.
- **Perfil y Estados de Sistema (6 frames):** `OverviewAndEdit / Desktop`, `PreferencesAndAccount / Desktop`, `PrivacyAndSecurity / Desktop`, `Settings / Tablet`, `Settings / Mobile`, `SystemStates / Error404_403_Offline / Desktop`.

---

## 3. Matriz de Estados Obligatorios

| Estado | Tratamiento visual diseñado | Dónde se verifica |
|---|---|---|
| **Normal (Light & Dark)** | Variables temáticas `mode: light` y `mode: dark` | `Dashboard / 01` y `Dashboard / 02` |
| **Cargando (Skeleton)** | Bloques cálidos `#E9E2D6` con geometría idéntica al contenido final | `Dashboard / 06 / LoadingSkeleton` |
| **Cargando (Botón)** | Reemplaza etiqueta por icono + texto `"Guardando..."` conservando ancho fijo | `02_DesignSystem_Components` |
| **Vacío (Primer uso)** | Ilustración de icono + título editorial + descripción breve + máximo 2 CTAs | `Dashboard / 05 / EmptyFirstUse` |
| **Error / Validación** | Alerta superior de tarjeta + borde `$danger` 2px + icono `circle-alert` + copy accionable | `Auth / 05 / ValidationError` y `InputsStatesMatrix` |
| **Éxito** | Banner / Toast con icono `circle-check` y texto en `#495B44` sobre `#E9EFE6` | `Auth / 03` y `ToastNotification` |
| **Contenido sellado** | Sobre archival `#EFE5D5`, lacre `#8E473F`, candado y cuenta regresiva; contenido oculto | `TimeCapsules / 03 / SealedView` |
| **Disponible para abrir** | Superficie cálida `#FBF4E7`, borde dorado `#C29B61`, CTA `"Romper sello y abrir cápsula"` | `TimeCapsules / 04 / ReadyToOpenView` |
| **Contenido desbloqueado** | Hoja editorial `#FFFCF7`, rango de fechas escrito -> abierto, carta + fotos | `TimeCapsules / 05 / UnlockedView` |
| **Sin permisos (403)** | Tarjeta dedicada explicando privacidad del espacio y botón de salida/solicitud | `SystemStates / 01` |
| **No encontrado (404)** | Tarjeta serena con retorno directo al Dashboard | `SystemStates / 01` |
| **Sin conexión (Offline)** | Aviso claro indicando preservación local del borrador + reintento | `SystemStates / 01` |

---

## 4. Guía Responsive (Desktop · Tablet · Móvil)

| Breakpoint | Ancho de referencia | Clase Bootstrap 5 | Navegación | Disposición de columnas |
|---|---|---|---|---|
| **Desktop** | `1440 × 900` | `>= xl` (`>= 1200px`) | Sidebar fija izquierda `248px` | Grid de 2–3 columnas; formularios con panel lateral de contexto |
| **Tablet** | `768 × 1024` | `md`–`lg` (`768px–1199px`) | Barra superior `64px` + botón `Offcanvas` | 1–2 columnas; tarjetas apiladas con respiro `24px–28px` |
| **Móvil** | `390 × 844` | `< md` (`< 768px`) | Barra superior `56px` + barra inferior fija `64px` | Columna única `100%`, márgenes laterales `16px`, CTAs ancho completo |

---

## 5. Criterios de Aceptación Visual para QA y Desarrollo

1. **Fidelidad de marca:** Toda vista mantiene `#F6F2EA` de fondo, `#FFFCF7` en tarjetas, `#E7E0D5` en bordes y combinación `Lora` (títulos/cartas) + `Inter` (controles/metadatos).
2. **Contraste WCAG AA:** Todo texto de lectura normal alcanza `>= 4.5:1`; ningún texto pequeño usa `#8B857B` directamente sobre `#FFFCF7` (usar `#6B655C`).
3. **Objetivos táctiles:** Botones, ítems de navegación e iconos interactivos cumplen altura/área mínima `44 × 44 px`.
4. **Cápsulas protegidas:** En vistas `Sealed`, el HTML servido por el controlador MVC **no** debe incluir el texto ni URLs de fotografías de la cápsula antes de `UnlockAtUtc`.
5. **Cero desbordamientos:** En `390px`, `768px` y `1440px` no debe existir scroll horizontal ni texto truncado sin control.
