# CHANGELOG.md — NitroRhythm

Historial de rondas de desarrollo. Fechas del entorno de trabajo.

## Ronda 9 — Carrera al ritmo: baldosas, vuelo, trampas al compás y más historia (2026-12-12)

- **Secciones de ritmo en cada dominio** (`RhythmFeatures`, colocadas por `ProceduralTrackBuilder`
  sobre la rejilla de pulsos con la paleta de cada mundo según la Guía 2):
  - **Baldosas flotantes** estilo Tiles Hop: el kart rebota de una a otra en cada pulso y el jugador
    se mueve de carril para caer en la siguiente; la melodía decide el zigzag. Variantes: tambores
    (Percusalia), baldosas que se desmoronan (Bassline Abyss, Treble Spire, Void Crescendo) y camino
    de cristal oculto que aparece al ritmo (Arpeggion).
  - **Vuelo** (Treble Spire, Noctua Chord, Void Crescendo): trampolín y anillos en cada pulso.
  - **Pinchos al compás** que avisan un pulso antes, **muros de sonido** con un carril abierto por
    pulso, **tambores vivientes** que lanzan ondas para saltar, **plataformas que se desploman**,
    **disonancias** que cambian de carril con swing y **ecos** de los saltos fuera de ritmo (Echoris).
- **Doble salto** y **planear** (mantener salto); en vuelo, W/S o mantener salto para subir.
- **Juez de ritmo** (`RhythmJudge`, `BeatClock`): ¡PERFECTO! / BIEN / FUERA DE RITMO con combo y
  multiplicador (hasta x4), turbo corto en cada perfecto, puntos en el marcador.
- **Jefe final**: en Void Crescendo los perfectos bajan la disonancia de Vox Null; al llegar a cero
  suena el **Acorde Eterno** y Vox Null deja de atacar.
- **Más historia**: panel del Conservatorio con la profecía, **Encrucijada** antes del último dominio
  (Vox Null ofrece rendirse: CONTINUAR / RENDIRSE), diálogos en carrera de Lyra, Karel y Vox que
  explican la mecánica de cada mundo, tarjetas de dominio con "qué hacer aquí" y diálogos de cambio
  de nivel reescritos (con tildes y en el orden correcto de la historia).
- **Interfaz**: karts visibles en la selección, retratos y vistas sin estirar (texturas NPOT),
  tarjeta de dominio con márgenes, diálogo de cambio de nivel reorganizado (retrato, título, texto
  y ayuda sin superponerse), guía de controles con doble salto y planear.
- El bot P2 conduce hacia el centro (antes se desviaba), sigue las baldosas y los anillos y salta
  las trampas armadas. Vox Null flota sobre los tramos sin suelo.
- Pruebas: `Round9Tests` (juez, secciones por dominio, doble salto, planeo, recorrido de baldosas,
  pinchos) y generador de capturas `CaptureRound9`. Versión v1.8.

## Ronda 8 — Pulido final, tráiler y portada (2026-12-12)

- **Cuenta regresiva** al empezar cada dominio (`RaceCountdown`): 3, 2, 1, ¡YA! al tempo de la
  canción, con aro y golpe de escala; la música arranca en el pulso 0 justo con el ¡YA!.
- **Efectos del kart** (`KartFx`): estelas de turbo, polvo al aterrizar, chispas al recibir un
  golpe y confeti en la meta. Ecualizador con picos que caen y brillo más contenido.
- **Diálogo del villano** con su retrato real (antes era un bloque de color) y el nombre debajo.
- Destello del logo de inicio más suave.
- `UiTime`: las animaciones de interfaz usan un reloj que respeta la grabación a paso fijo.
- **Tráiler** (47 s, 1080p, música del juego) grabado del juego real con `TrailerRecorder` y
  montado con `Docs/Tools/trailer/make_trailer.py`; **portada** (16:9) y **cartel** (9:16) en 4K
  con `CaptureKeyArt` + `make_cover.py`. Versiones ligeras en `Docs/Marketing/`.
- Pruebas: 86 PlayMode (69 OK, 17 generadores omitidos) + 4 EditMode, 0 fallos. Versión v1.7.

## Ronda 7 — Lista para presentar (2026-12-12)

- **Historia animada 2D** (`StoryScreen`): introducción al iniciar la partida (Harmonya, Vox Null,
  los héroes, la persecución) y final después del dominio 7 (Harmonya renace), con barras de cine,
  fondos en movimiento, retratos y texto que se escribe solo (Espacio avanza, Esc salta).
- **Logo de inicio** (`BootSplash`): "SENA presenta" y el logo NITRO RHYTHM con destello.
- **Menú**: botón CRÉDITOS (`CreditsPanel`, créditos en rodillo), logo que late con la música,
  botones que entran animados, versión v1.6.
- **Vistas reales de los 7 dominios** (`UI/DomainShots`, generador `CaptureDomainShowcase`) en las
  tarjetas de dominio, la transición y la historia, en lugar de las hojas de diseño.
- **Pausa** sin el HUD encima; **resultados** con "¡gracias por jugar!".
- **Atajos de demostración** (`DemoHotkeys`): F5 termina el dominio, F6 invulnerable.
- Corrección: una historia que terminaba marcaba como terminada a la siguiente.
- Pruebas: 82 PlayMode (68 OK, 14 generadores omitidos) + 4 EditMode, 0 fallos. Guion en `Docs/PRESENTACION.md`.

## Ronda 6 — Pista al compás, huesos y animaciones, transición 2D y todas las plataformas (2026-11-14)

- **Pista al compás**: cada pulso mide lo que el kart recorre a velocidad crucero (34 u/s);
  plataformas y huecos encajan en la rejilla de pulsos, así cada salto/obstáculo llega en un
  beat y el nivel dura lo mismo que su tramo de canción. Líneas de pulso en la pista (más
  anchas en el primer tiempo de cada compás) que destellan con el bombo. La música se reinicia
  en el pulso 0 cuando arranca la carrera (tras la tarjeta/guía).
- **Huesos y animaciones**: los pilotos (ya traían esqueleto humanoide) tienen clips Idle,
  SteerLeft/Right, Boost, Celebrate, Hit y KO creados con `Docs/Tools/blender/rig_models.py`;
  se mezclan con Playables (`PilotAnimator`). Los karts reciben huesos de rueda al cargar
  (`KartWheelRig`): ruedas que giran con la velocidad y delanteras que se orientan en la curva.
  El piloto celebra en la meta, en el podio y al elegirlo en el garaje.
- **Transición 2D entre dominios** (`LevelTransition`): barrido de paneles, “¡DOMINIO
  SUPERADO!”, conteo de tiempo y puntos, mapa de los 7 dominios con el kart saltando al
  siguiente y tarjeta del próximo dominio (con su tramo de canción).
- **Ejecutables**: Linux, Windows y macOS además de WebGL (`BuildEverything`); módulos de
  Windows/macOS instalados en el editor. Guía de publicación en `Docs/DEPLOY.md`.
- **WebGL, causa real del “sin 3D”**: instrumentando `drawElements` en el navegador se vio que
  el shader Lit usado traía `sampler2DShadow` (variantes con sombras que sobrevivían por
  `PC_RPAsset`) enlazados a texturas sin comparación. Sombras desactivadas en ambos assets de
  URP; la build web verificada sin un solo error de GL.
- **Pruebas**: 75 PlayMode (63 OK, 12 omitidas) + 4 EditMode, 0 fallos. Nuevo generador de
  capturas `CaptureRound6AnimationAndTransition`.

## Ronda 5 — Tu canción, animación y ambientación (2026-11-13)

- **Canciones locales**: botón “TU CANCIÓN” en la selección. Web: selector del navegador
  (MP3/WAV/OGG/M4A/FLAC, decodificado por WebAudio vía `NitroSongPicker.jslib`); Linux/Editor:
  explorador de archivos propio (MP3/OGG/WAV/AIFF). La canción se reparte en los 7 dominios
  (un tramo consecutivo por pantalla) y cada pista se genera de su tramo; el villano ataca a su BPM.
- Análisis: muestras sin `AudioClip`, mezcla real a mono, BPM con precisión sub-frame,
  rejilla de pulsos sin deriva; el generador usa el tramo completo (agrupa pulsos).
- **Animación procedural** de kart y piloto (`KartAnimator`) y salto con giro en el garaje.
- **Ambientación**: muros-ecualizador reactivos al espectro, luz/bloom que laten con los
  graves, bordes de pista que destellan al compás.
- **Corrección WebGL**: sombras de luz principal y light cookies desactivadas en
  `Mobile_RPAsset` (pipeline de WebGL); eran la causa de que la build web a veces no
  dibujara nada Lit. Build web verificada en navegador con una canción MP3 subida.
- **Corrección**: `UIHoverEffect` repintaba los botones con su color inicial y borraba la
  selección (modo de juego, P1/P2 no se marcaban).
- **Pruebas**: 69 PlayMode (58 OK, 11 omitidas) + 4 EditMode, 0 fallos. Las pruebas de flujo
  saltan la guía del primer nivel (añadida el 2026-10-05), que las dejaba esperando en pausa.
- **Interfaz/cámara**: velocímetro de P2 en cooperativo, “K.O. n” en la barra de vida,
  cámara con mirada adelantada (menos vacío bajo la pista) y FOV dinámico, tramo de la
  canción en la tarjeta del dominio, canción en Resultados.

## Revisión de documentación (2026-11-13)

- Documentos de handoff auditados contra el código: cifras de pruebas unificadas,
  menús de Editor completos (Build Linux, Ensure Base Materials, WebGLDebug), rutas de
  builds aclaradas, `webgl_play.js` con dependencia y argumentos, correa del villano,
  `PremioMalo` como respaldo y restos de plantilla inventariados.
- Licencia de Unity renovada; pruebas re-ejecutadas en la ronda 5.

---

## Ronda 4 — Prueba con usuarios y cierre de evidencias (2026-10-05/06)

- **Prueba de funcionalidad** con 5 usuarios vía Google Forms (10 preguntas 1–5 + 1 abierta).
- Analítica real: **promedio 4.22/5**; gráficos por pregunta, usuario y distribución.
- **AA2** regenerado con gráficos incrustados.
- **AA4**: infografía comparativa (PPTX → Canva → PDF) y documento DOCX con fuente negra.
- Capturas “antes” **simuladas** (proto de cubos) para una comparativa clara.
- Entregas organizadas por evidencia y ZIPs finales.
- Enlaces reales (Forms/Sheets/Canva) documentados.

## Ronda 3 — Cámara, controles y orientación (2026-10-04)

- Cámara: offset (0, 4, −8.5), suavizado 12.
- `PlayerKartController`: rozamiento solo al soltar el acelerador (~41 u/s).
- Modelos: kart orientado al frente; piloto en el asiento; `pilotOffset`/`pilotScale`.
- **K.O. con cuenta regresiva de 5 s** y revive en checkpoint.
- P1 ≠ P2; carriles de spawn distintos.
- **ModelSanitizer**: desactiva cámaras/luces/AudioListener de los FBX (arregla el 3D
  de la build WebGL release).
- Meta con llegadas registradas + 6 s de gracia.
- Selección con insignias de jugador; `LayoutStage` escala los karts con las tarjetas.
- `ControlsGuide`, `ControlsOverlay`, pausa rediseñada; P3 salta con `U`.
- Lyra más grande/centrada; retratos con esquinas redondeadas; botones sin barra.
- Pruebas en verde (última ejecución completa: 51 PlayMode → 42 OK + 9 omitidas,
  4 EditMode); build v1.3 verificada en navegador.

## Ronda 2 — Mundo temático y UI nueva (2026-10-04)

- **Una pantalla por dominio** (`GenerateSingleLevel`) con tarjeta de introducción.
- `World/`: `DomainTheme`, `DomainDecorator`, `DomainMaterials`, `PropFactory`,
  `ProceduralMeshes`, `DomainParticles`, `PropAnimator`, `HazardVisuals`, `PrizePickup`.
- **Música y ambiente por dominio** (`DomainMusic`, `AmbientBed`) y SFX procedurales.
- Villano que ataca al compás: 4 tipos, telegrafía, predicción, daño por área.
- Checkpoints reducidos (~121 → 13) y por posición.
- UI nueva: Orbitron/Rajdhani/Material Icons, tarjetas neón, HUD rediseñado, rangos.
- Props reales (torres, premios, clave de sol, bola de espinas) decimados.
- Cielos HDRI (Poly Haven, CC0) + cielos procedurales.

## Ronda 1 — HUD, SFX, bot y pilotos (2026-10-01)

- HUD ampliado: tiempo, posición, distancia al villano, potenciadores, vida P1/P2.
- Progresión suavizada (huecos −40 % en el primer dominio).
- Checkpoints visibles (arcos ámbar→verde) y aviso.
- Feedback de impacto: sacudida, destello, aviso, sonido.
- SFX procedurales + motor.
- Bot detecta huecos por delante y salta.
- Pilotos alineados/sentados por personaje.
- Tiempo total en Resultados.

## Base — Prototipo (2026-09)

- 4 escenas: menú, selección, gameplay, resultados.
- Pista reactiva al audio (graves/agudos/BPM).
- Multijugador local 1–3 con viewports.
- Combate del villano y proyectil parabólico.
- Narrativa data-driven (10 dominios, 3 personajes, cutscenes).
- UI Canvas + TMP; post-proceso neón.
- Modelos Hunyuan/Blender texturizados.
- Pruebas automatizadas y build WebGL.
