# Clase 12 - Registro de defectos

| ID | Defecto | Estado inicial | Evidencia/corrección |
|---|---|---|---|
| DEF-01 | CSP incompatible con scripts en línea | Persistía: script-src sin nonce | Se agregó nonce por solicitud y TagHelper CSP |
| DEF-02 | Objetivo aceptado no visible | Persistía | Query de objetivos incluye `GoalParticipants` |
| DEF-03 | `innerHTML` dinámico en buscadores | Persistía en Goals/Create/Edit | Reemplazado por nodos DOM y `textContent` |
| DEF-04 | Foto antigua huérfana | Persistía | UploadPhoto elimina la imagen anterior tras actualizar usuario |
| DEF-05 | Proyecto de pruebas y copia recursiva | Parcialmente: prueba excluida del proyecto principal, pero sin `.gitignore` | No se realizó cambio amplio; se mantiene exclusión específica |

DEF-01, DEF-02, DEF-03 y DEF-04 fueron corregidos con cambios pequeños. DEF-05 requiere revisar .gitignore y estructura sin usar Docker/soluciones nuevas.
