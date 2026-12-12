# PRESENTACION.md - Guion para presentar NitroRhythm

Duración sugerida: **7 a 9 minutos** de demostración en vivo.

## Antes de empezar (5 minutos antes)

- [ ] Usar la **versión de escritorio** si hay computador propio (más fluida): `Builds/Linux` o
      `Builds/Windows`; o la **web** servida en local (`python3 -m http.server` en `Builds/WebGL`).
- [ ] Sin instalar nada: jugar en https://jenifrutica.github.io/NitroRhythm_v1/ (Chrome/Edge/Firefox de escritorio).
- [ ] Probar el sonido (la música es parte de la mecánica).
- [ ] Tener a mano una canción corta en MP3 (1 a 3 minutos) para mostrar **TU CANCIÓN**.
- [ ] Pantalla en 16:9 (1920x1080 o 1280x720).
- [ ] Plan B: el tráiler `Docs/Marketing/NitroRhythm_trailer_720p.mp4` (1080p en el Release v1.7)
      o las capturas de `Docs/Capturas/Despues/ronda7`, `ronda8` y `ronda9`.
- [ ] Opcional: abrir con el tráiler (47 s) antes de la demo en vivo.

## Atajos para la demo (no aparecen en el juego)

| Tecla | Qué hace |
| :-- | :-- |
| **F5** | Termina el dominio actual: huida del villano y animación "¡DOMINIO SUPERADO!". Sirve para mostrar los 7 mundos en poco tiempo. |
| **F6** | Invulnerable (los ataques del villano no hacen daño). Se vuelve a pulsar para quitarlo. |
| **Esc** | Pausa en carrera; en la historia, la salta. |
| **Espacio** | Avanza la historia y empieza cada dominio. |

## Guion

1. **Inicio (30 s).** Abrir el juego: logo animado "SENA presenta / NITRO RHYTHM". Presentar la idea:
   *"Un juego de carreras donde la pista se construye a partir de la música."*
2. **Menú y créditos (30 s).** Mostrar que el logo late con la música; abrir **CRÉDITOS** y volver.
3. **Selección (1 min).** Presentar a Lyra (ágil), Karel (salto potente) y Vox Null (villano).
   Elegir **COOPERATIVO** o **1 JUGADOR**. Abrir **TU CANCIÓN** y cargar el MP3: explicar que la
   canción se reparte en 7 tramos, uno por mundo.
4. **Historia (20 s).** Dejar correr un panel de la historia (la profecía del Conservatorio) y saltar con Esc.
5. **Primer dominio (2 min).** Tarjeta del dominio con su tramo de canción y "qué hacer aquí".
   Conducir y saltar al ritmo (tras la cuenta 3, 2, 1, ¡YA!): los huecos llegan en los golpes de la
   música. Mostrar las **secciones de ritmo**: tambores que lanzan ondas, pinchos que suben al
   compás y el **tramo de baldosas** (el kart rebota en cada pulso y uno elige el carril).
   Señalar el **¡PERFECTO!** con combo, el **doble salto** y **planear** (mantener Espacio), los
   diálogos de Lyra, Karel y Vox abajo, y el villano que ataca al compás.
6. **Cambio de dominio (1 min).** Pulsar **F5**: huida del villano y animación 2D con el mapa de
   dominios. Mostrar Echoris (muros de sonido y ecos) o Treble Spire (vuelo por anillos) con F5.
7. **Encrucijada y final (1,5 min).** Antes del dominio 7 aparece la **Encrucijada**: Vox Null
   ofrece rendirse (CONTINUAR / RENDIRSE; si se elige rendirse, Lyra se niega). En Void Crescendo
   los perfectos bajan la barra de disonancia de Vox Null hasta el **Acorde Eterno**. F5: historia
   final "Harmonya renace" y resultados con el rango.
8. **Cierre (30 s).** Mencionar: Unity 6, C#, más de 90 pruebas automáticas, versiones para Windows,
   Linux, macOS y web, y la planeación con SCRUM (evidencias GA6).

## Preguntas frecuentes

- **¿Cómo se genera la pista?** Se analiza la música: el tempo (BPM) fija el largo de cada
  plataforma, los graves crean huecos y saltos y los agudos colocan obstáculos.
- **¿Funciona con cualquier canción?** Sí: MP3, WAV, OGG (y M4A/FLAC en la web), de 15 s a 8 min.
- **¿Los modelos son propios?** Sí: generados con Hunyuan3D a partir de los diseños de personajes
  y ajustados en Blender, donde también se hicieron los esqueletos y animaciones de los pilotos.
