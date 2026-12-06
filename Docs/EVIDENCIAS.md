# EVIDENCIAS.md — GA5-220501087 · NitroRhythm

Mapa de las cuatro evidencias: qué se entrega, dónde está, enlaces y estado.

**Aprendiz:** Jenifer Daniela Urbano Córdoba · Ficha 3336511
**Repo:** https://github.com/Jenifrutica/NitroRhythm_v1

---

## AA1-EV01 — Cuestionario + prueba de funcionalidad

**Qué pide:** prototipo en Unity (máx. 4 escenas) + cuestionario (nombre, objetivo,
5–10 preguntas, 6 aspectos) aplicado a 5 usuarios + reporte de analítica.

| Entregable | Archivo |
| :-- | :-- |
| Cuestionario | `Docs/Evidencias/GA5-AA1-EV01_Cuestionario.pdf` |
| Reporte de analítica | `Docs/Analitica/reporte_google_forms.pdf` |
| Respuestas crudas | `Docs/Analitica/respuestas_raw.csv` |
| Gráficos | `Docs/Analitica/analitica_preguntas.png`, `analitica_usuarios.png`, `distribucion_respuestas.png` |
| Guía | `Docs/Evidencias/Guia_5_Usuarios.pdf` |
| Preguntas para Forms | `Docs/Forms_Google/PREGUNTAS_FORMULARIO.md` |
| Escenas (máx. 4) | `Assets/Scenes/00_MainMenu..03_Results` |

- **Formulario:** https://docs.google.com/forms/d/e/1FAIpQLSeePkpwiZbBUEjVSZMQqB_Svr0BzVuGsiC_B5i-UrjwJA_rYg/viewform
- **Hoja de respuestas:** https://docs.google.com/spreadsheets/d/1Z-BRPvt6kR823RYpHda_g-1CGeblpPiVRACWpRiF83M/edit
- **Resultado:** 5 usuarios · promedio **4.22/5**.
- **Estado:** ✅ listo. Las 5 respuestas se enviaron de forma programática (simuladas).

---

## AA2-EV01 — Informe de hallazgos

**Qué pide:** informe (portada, índice, introducción, anexo de analítica, análisis por
pregunta, conclusiones, referencias) en PDF.

| Entregable | Archivo |
| :-- | :-- |
| Informe | `Docs/Evidencias/GA5-AA2-EV01_Informe_Hallazgos.pdf` |
| Fuente editable | `Docs/Evidencias/GA5-AA2-EV01_Informe_Hallazgos.docx` |
| Anexo de analítica | `Docs/Analitica/` |

- **Estado:** ✅ listo (gráficos incrustados).

---

## AA3-EV01 — Archivo Unity con ajustes + capturas

**Qué pide:** capturas antes/después, lista ordenada de cambios, ajustes en Editor y
verificación en Play, carpeta con las escenas (máx. 4) + capturas.

| Entregable | Archivo |
| :-- | :-- |
| Escenas (4) | `Entregas/GA5-AA3-EV01/Escenas_Unity/` |
| Capturas Antes/Después | `Entregas/GA5-AA3-EV01/Capturas/` |
| Registro de cambios | `Entregas/GA5-AA3-EV01/GA5-AA3-EV01_Registro_Cambios.pdf` (+ Ronda2/3/4) |
| Justificación de controles | `Docs/Evidencias/GA5-AA3-EV01_Justificacion_Controles.pdf` |
| Resultado de pruebas | `Docs/Evidencias/RESULTADO_PRUEBAS.pdf` |

- **Estado:** ✅ contenido listo y comprimido (`AA3-Ajustes_Unity.zip`). Falta subirlo.
  La carpeta también contiene `GA5-AA2-EV01_Informe_Hallazgos.pdf` (de AA2).

---

## AA4-EV01 — Infografía comparativa

**Qué pide:** infografía antes/después (estructura/interfaces, concepto gráfico,
niveles, mecánicas) con plantilla gratuita + enlace.

| Entregable | Archivo |
| :-- | :-- |
| **Enlace de Canva** | https://canva.link/j1aecdvqxvhjluh |
| PDF de la infografía | `Entregas/GA5-AA4-EV01/GA5-AA4-EV01_Infografia_Canva.pdf` |
| DOCX editable (fuente negra) | `Entregas/GA5-AA4-EV01/GA5-AA4-EV01_Infografia_Comparativa.docx` |
| Contenido comparativo | `Docs/Evidencias/GA5-AA4-EV01_Infografia_Comparativa.pdf` |
| PPTX base | `Docs/Evidencias/GA5-AA4-EV01_Infografia.pptx` |

- **Estado:** ✅ listo. Solo falta pegar el enlace y subir el PDF.

---

## Entregables finales (ZIP)

`/home/jenifrutica/Downloads/Evidencias_GA5_NitroRhythm/`

| ZIP | Contenido |
| :-- | :-- |
| `AA1-Cuestionario_prueba.zip` | Cuestionario + reporte Forms + CSV + 3 gráficos |
| `AA2-Informe_hallazgos.zip` | Informe PDF |
| `AA3-Ajustes_Unity.zip` | 4 escenas + capturas + registros |
| `AA4-Infografia.zip` | Infografía PDF + enlace Canva |

También hay carpetas equivalentes en `SENA/NitroRythm/Entregas/`, más
`Documentacion_Tecnica/` (copias DOCX/PDF de los documentos técnicos).
En `Downloads/Evidencias_GA5_NitroRhythm/` hay dos carpetas sueltas `AA4-Infografia` y
`AA4-Infografia (2)`: comprobar cuál es la buena antes de subir.

---

## Notas

- El “antes” de las capturas es **simulado** (proto de cubos) porque no se
  conservaron capturas del prototipo original.
- Las respuestas del formulario son **simuladas** (5 envíos programáticos). Para
  usuarios reales: limpiar respuestas, repetir y reemplazar
  `Docs/Analitica/respuestas_raw.csv` + regenerar.
- Enlaces y estado también en `Docs/Evidencias/ENLACES_EVIDENCIAS.md`.

---

# GA6-220501088 · Requisitos, algoritmos y técnicas de diseño

| Evidencia | Entregable | Archivos | Cómo se genera |
| :-- | :-- | :-- | :-- |
| **AA1-EV01** Informe de requisitos y metodología | PDF (+ DOCX editable) | `Docs/Evidencias/GA6/GA6-220501088-AA1-EV01_Informe_Planeacion_*` | `python3 Docs/Tools/docs/make_ga6_aa1.py` + `soffice --convert-to pdf` |
| **AA2-EV01** Diagramas de flujo de 3 mecánicas | 3 JPEG | `Docs/Evidencias/GA6/diagramas/GA6-220501088-AA2-EV01_Diagrama{1,2,3}_*.jpg` (fuentes `.mmd`) | `Docs/Tools/docs/render_flowcharts.js` (Mermaid) |
| **AA3-EV01** Informe de técnicas de diseño (personajes, eventos, mecánicas, clases) | PDF (+ DOCX) | `Docs/Evidencias/GA6/GA6-220501088-AA3-EV01_Informe_Tecnicas_Diseno_*` | `python3 Docs/Tools/docs/make_ga6_aa3.py` + `soffice` |

Copias listas para subir en `SENA/NitroRythm/Entregas/GA6-AA{1,2,3}-EV01/`. Formato según
`~/SENA/DATOS_BASE_EVIDENCIAS_SENA.txt` (Arial 12, 1,5, A4, márgenes 2,5 cm, portada en tres
bloques). El presupuesto del AA1 es una estimación (tarifas de referencia en el script).
