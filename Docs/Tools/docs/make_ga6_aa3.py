#!/usr/bin/env python3
"""GA6-220501088-AA3-EV01 - Informe de técnicas de diseño y desarrollo del videojuego NitroRhythm
(personajes, eventos, mecánicas y clases)."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from ga6_docx import (bullets, cover, h, image, index, new_document, para, references, table)

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Docs" / "Evidencias" / "GA6"
DIAG = OUT / "diagramas"
PORTRAITS = ROOT / "Assets" / "Resources" / "NitroRhythm" / "UI" / "Portraits"
SHOTS = ROOT / "Docs" / "Capturas" / "Despues"
NAME = "GA6-220501088-AA3-EV01_Informe_Tecnicas_Diseno_JeniferUrbano_3336511"

ATTR_HEAD = ["Atributo", "Tipo", "Valor inicial", "Descripción"]
ATTR_W = [3.8, 2.4, 2.4, 7.4]

CLASSES = {
    "personajes": [
        ("CharacterDefinition", "Ficha de datos de cada personaje, leída del archivo prototype_data.json. Define quién es el personaje y con qué kart y piloto se dibuja.", [
            ["id", "string", "\"lyra\"", "Identificador único del personaje."],
            ["displayName", "string", "\"Lyra Pulse\"", "Nombre que se muestra en pantalla."],
            ["role", "string", "\"hero\"", "Rol en la historia: \"hero\" o \"villain\"."],
            ["speed / grip / power", "int", "5", "Estadísticas de 1 a 10: velocidad, agarre y poder."],
            ["kartModel / pilotModel", "string", "\"Kart_Neon_01\"", "Modelos 3D del kart y del piloto."],
            ["texture / colorHex", "string", "\"Lyra\" / \"#33CCFF\"", "Textura y color característico."],
            ["pilotOffset / pilotScale", "Vector3 / float", "(0, 0.45, 0) / 1", "Posición y tamaño del piloto en el asiento."],
        ]),
        ("PlayerKartController", "Controla el kart de un héroe: aceleración, giro, salto, gravedad y turbo. Recibe las órdenes del teclado o del bot mediante la interfaz IInputProvider.", [
            ["moveSpeed", "float", "35", "Velocidad máxima (30 a 44 según la estadística de velocidad)."],
            ["turnSpeed", "float", "160", "Grados por segundo al girar (130 a 200 según el agarre)."],
            ["acceleration", "float", "60", "Rapidez con la que alcanza la velocidad objetivo."],
            ["jumpForce", "float", "12", "Impulso vertical del salto (11 a 15 según poder y agarre)."],
            ["gravity", "float", "-25", "Gravedad propia para caídas rápidas."],
            ["isGrounded", "bool", "false", "Indica si el kart toca el suelo (puede saltar)."],
            ["ControlLocked", "bool", "false", "Bloquea los controles (K.O., meta alcanzada)."],
            ["boostTimer / boostMultiplier", "float", "0 / 1", "Tiempo restante y multiplicador del turbo."],
            ["airJumps", "int", "1", "Saltos extra en el aire (doble salto)."],
            ["glideGravityScale / glideMaxFallSpeed", "float", "0.22 / 3.5", "Gravedad y caída máxima mientras planea (mantener salto)."],
            ["Mode", "MoveMode", "Drive", "Modo de movimiento: Drive (conducir), Hop (saltar baldosas en cada pulso) o Flight (volar)."],
        ]),
        ("KartHealthSpeed", "Vida del kart, ralentización al recibir un ataque y estado de K.O. con reaparición.", [
            ["maxHealth", "float", "100", "Vida máxima."],
            ["hitDamage", "float", "15", "Vida que se pierde por cada impacto del villano."],
            ["slowFactor / slowDuration", "float", "0.6 / 3", "Velocidad al 60 % durante 3 segundos tras un impacto."],
            ["ReviveDelay", "const float", "5", "Segundos de cuenta regresiva antes de revivir."],
            ["health", "float", "100", "Vida actual."],
            ["IsDown", "bool", "false", "Verdadero mientras el kart está en K.O."],
        ]),
        ("VillainBoss", "Vox Null. Con IA corre por delante de los héroes y ataca al ritmo de la música; también puede manejarlo un tercer jugador.", [
            ["playerControlled", "bool", "false", "Si lo maneja el jugador 3 (modo Showdown)."],
            ["gapTarget / leashMax", "float", "26 / 38", "Distancia ideal y máxima delante del líder (metros)."],
            ["maxSpeed", "float", "46", "Velocidad máxima del villano."],
            ["beatsPerShot", "int", "2", "Ataca cada 2 pulsos de la música."],
            ["damage", "float", "15", "Daño de cada proyectil."],
            ["flightTime / arcHeight", "float", "1.1 / 3.5", "Duración y altura del arco del proyectil."],
            ["AttackKind", "enum", "Direct", "Tipo de ataque: Direct, Burst, Mine o Barrier."],
            ["Silenced", "static bool", "false", "Verdadero tras el Acorde Eterno en Void Crescendo: deja de atacar."],
        ]),
        ("BotKartAI", "Compañero controlado por la computadora en el modo Jugador + Bot: acelera, apunta al centro de la pista, salta huecos y trampas armadas, sigue las baldosas y vuela hacia los anillos.", [
            ["centerSteering", "float", "0.4", "Fuerza con la que vuelve al centro de la pista."],
            ["obstacleLookAhead", "float", "8", "Distancia a la que revisa obstáculos por delante."],
            ["gapCheckDepth", "float", "3", "Profundidad del rayo que detecta huecos."],
            ["jumpCooldown", "float", "0.25", "Tiempo mínimo entre saltos."],
        ]),
        ("PilotAnimator", "Animación con huesos del piloto: mezcla los clips Idle, SteerLeft, SteerRight, Boost, Celebrate, Hit y KO.", [
            ["Steer", "float", "0", "Giro del volante de -1 (derecha) a 1 (izquierda)."],
            ["Boosting", "bool", "false", "Postura de turbo."],
            ["Down", "bool", "false", "Postura de K.O."],
            ["celebrateTimer / hitTimer", "float", "0", "Tiempo restante de las animaciones de celebrar y de golpe."],
        ]),
    ],
    "eventos": [
        ("CheckpointComponent", "Punto de control: al cruzarlo queda activado y es el lugar donde el kart reaparece.", [
            ["reached", "bool", "false", "Si el checkpoint ya fue activado."],
            ["CheckpointReached", "evento", "-", "Aviso al HUD (mensaje CHECKPOINT y sonido)."],
        ]),
        ("LevelGoalTrigger", "Meta del dominio. Registra las llegadas; en cooperativo espera al compañero hasta 6 segundos.", [
            ["LevelNumber", "int", "1", "Dominio al que pertenece la meta."],
            ["GraceSeconds", "const float", "6", "Tiempo de espera para el segundo jugador."],
            ["graceTimer", "float", "0", "Tiempo transcurrido desde la primera llegada."],
            ["CurrentWaitingMessage", "string", "\"\"", "Mensaje \"Esperando a...\" del HUD."],
        ]),
        ("PrizePickup", "Premio recogible en la pista que otorga turbo.", [
            ["BoostMultiplier", "float", "1.5", "Multiplicador de velocidad del turbo."],
            ["BoostDuration", "float", "2", "Duración del turbo en segundos."],
            ["Collected", "bool", "false", "Si ya fue recogido."],
        ]),
        ("SpeedPadComponent / BouncingPadComponent", "Plataformas especiales: la de velocidad da un impulso horizontal y la de salto lanza el kart hacia arriba.", [
            ["BoostMultiplier / BoostDuration", "float", "1.6 / 1.2", "Impulso del pad de velocidad."],
            ["BounceForce", "float", "12", "Fuerza vertical del pad de salto."],
            ["bounceCooldown", "float", "0.5", "Tiempo mínimo entre rebotes."],
        ]),
        ("RespawnOnFall", "Detecta la caída al vacío y devuelve el kart al último checkpoint.", [
            ["fallThreshold", "float", "-10", "Altura por debajo de la cual se considera caída."],
            ["respawnCooldown", "float", "0.5", "Tiempo mínimo entre reapariciones."],
        ]),
        ("CutsceneController", "Cinemática al llegar a la meta: diálogo de cómic y huida del villano por un portal.", [
            ["escapeDuration", "float", "1.8", "Duración de la huida del villano."],
            ["pendingLevel", "int", "0", "Dominio que se acaba de superar."],
            ["IsPlaying", "bool", "false", "Si la cinemática está en curso."],
        ]),
        ("HopTile / HopStart", "Baldosa flotante de un tramo de saltos: al aterrizar califica el aterrizaje y lanza el kart a la siguiente para que caiga en el próximo pulso.", [
            ["Next", "HopTile", "null", "Baldosa siguiente (la última envía al kart a la plataforma de salida)."],
            ["HalfWidth", "float", "2", "Medio ancho: aterrizar a menos de 0,9 m del centro es ¡PERFECTO!"],
            ["Kind", "Variant", "Solid", "Solid, Crumble (se desmorona) o Hidden (cristal que aparece al ritmo)."],
        ]),
        ("BeatSpikes / BeatGate / DrumWave", "Trampas al compás: pinchos que suben en ciertos pulsos, muro de sonido con un carril abierto por pulso y tambor que lanza ondas.", [
            ["Pattern", "bool[]", "{true, false, true, false}", "Pulsos del compás en que los pinchos o el tambor se activan."],
            ["OpenLanes", "int[]", "{0, 1, 2, 1}", "Carril abierto del muro en cada pulso."],
            ["Height", "float", "1.6 / 2.6", "Altura de los pinchos y del muro (el doble salto lo supera)."],
        ]),
        ("FlightRing / LaunchPad", "Vuelo: el trampolín lanza el kart y los anillos, colocados en cada pulso, se cruzan para sumar puntos.", [
            ["Seconds / Speed / Ceiling", "float", "4 / 30 / 16", "Duración, velocidad y techo del vuelo."],
            ["Accent", "Color", "blanco", "Color del anillo, que destella en el pulso."],
        ]),
        ("RhythmHazard", "Daño de cualquier trampa de ritmo mientras está armada.", [
            ["Damage", "float", "8", "Daño del contacto."],
            ["Armed", "bool", "true", "Si la trampa está activa en este momento del compás."],
            ["Cooldown", "float", "1", "Tiempo mínimo entre dos daños al mismo kart."],
        ]),
        ("StoryScreen", "Historia animada 2D: introducción, Encrucijada (elección CONTINUAR o RENDIRSE antes del último dominio) y final.", [
            ["Story", "enum", "Intro", "Intro, Crossroads o Ending."],
            ["IsPlaying", "static bool", "false", "Si hay una historia en pantalla."],
        ]),
        ("LevelTransition", "Animación 2D \"¡DOMINIO SUPERADO!\" con tiempo, puntos y mapa de dominios antes de cargar el siguiente.", [
            ["IsPlaying", "static bool", "false", "Si la transición está en pantalla."],
            ["PanelIn", "const float", "0.45", "Duración del barrido de paneles (segundos)."],
            ["onDone", "Action", "null", "Acción al terminar (cargar el siguiente dominio o los resultados)."],
        ]),
    ],
    "mecanicas": [
        ("GameSession", "Estado de la partida que persiste entre escenas: modo, personajes, dominio actual, puntaje y canción del jugador.", [
            ["Mode", "GameMode", "TwoPlayerCoop", "Modo: 1 jugador, Jugador + Bot, Cooperativo o Showdown."],
            ["P1CharacterId / P2CharacterId", "string", "\"lyra\" / \"karel\"", "Personajes elegidos."],
            ["CurrentLevelIndex", "int", "1", "Dominio que se está jugando (1 a 7)."],
            ["LastScore / LastTime", "int / float", "0", "Puntaje y tiempo acumulados."],
            ["MusicVolume / SfxVolume", "float", "0.8", "Volúmenes de música y efectos."],
            ["UserSong", "UserSong", "null", "Canción cargada por el jugador (si existe)."],
        ]),
        ("AudioAnalysisResult", "Resultado del análisis de la música que alimenta al generador de pistas.", [
            ["bpm", "float", "120", "Tempo en pulsos por minuto."],
            ["beatCount", "int", "0", "Número de pulsos analizados."],
            ["duration", "float", "0", "Duración en segundos."],
            ["bassEnergy / trebleEnergy", "float[]", "vacío", "Energía de graves y agudos en cada pulso."],
        ]),
        ("UserSong", "Canción elegida por el jugador: audio en mono y su análisis; la reparte en 7 tramos, uno por dominio.", [
            ["Name", "string", "-", "Nombre de la canción."],
            ["Samples / SampleRate", "float[] / int", "-", "Audio en mono y frecuencia de muestreo."],
            ["MaxSeconds", "const float", "480", "Duración máxima aceptada (8 minutos)."],
            ["MinSectionSeconds", "const float", "24", "Duración mínima del tramo de cada dominio."],
        ]),
        ("ProceduralTrackPlan / TrackSegment", "Plano de la pista generada: plataformas, huecos, pads y obstáculos alineados con los pulsos.", [
            ["cruiseSpeed", "float", "34", "Velocidad con la que se calcula la distancia de cada pulso."],
            ["beatXs", "List<float>", "vacía", "Posición de cada pulso en la pista (líneas de pulso)."],
            ["startX / length / gap", "float", "- / 8 / 4", "Inicio, largo de la plataforma y hueco siguiente."],
            ["hasJumpPad / hasSpeedPad / hasRamp", "bool", "false", "Elementos especiales del segmento."],
            ["obstacleKind / obstacleCount", "ObstacleKind / int", "None / 0", "Obstáculo: barra giratoria, móvil o barrera."],
            ["feature / lanes", "TrackFeature / float[]", "None / vacío", "Sección de ritmo del segmento y carril de cada baldosa o anillo."],
        ]),
        ("BeatClock / RhythmJudge", "Reloj del pulso de la música y juez de ritmo: compara el momento de cada acción con el pulso más cercano.", [
            ["PerfectWindow / GoodWindow", "const float", "0.14 / 0.28", "Ventanas de ¡PERFECTO! y BIEN como fracción del pulso."],
            ["Combo", "int", "0", "Aciertos seguidos de cada jugador (se rompe con un fallo o un golpe)."],
            ["Multiplier(combo)", "int", "1", "Multiplicador de puntos: 1 + combo / 8, hasta x4."],
            ["Judged", "evento", "-", "Aviso a la interfaz y al marcador con la calificación y los puntos."],
        ]),
        ("RhythmDirector", "Capa de ritmo de la carrera: avisos ¡PERFECTO!, diálogos de historia por dominio, ecos de Echoris y jefe final.", [
            ["BossDissonance", "float", "100", "Disonancia de Vox Null en Void Crescendo (baja 5 por perfecto)."],
            ["DissonancePerPerfect / PerGood", "const float", "5 / 2", "Cuánto la baja cada acierto."],
        ]),
        ("BadReward", "Proyectil del villano: vuela en arco hasta la marca y daña a los karts cercanos; puede quedarse como mina.", [
            ["damage", "float", "15", "Daño del impacto."],
            ["flightTime / arcHeight", "float", "1.1 / 3.5", "Duración y altura del vuelo."],
            ["impactRadius", "float", "2.4", "Radio de daño al caer."],
            ["mineDuration", "float", "6", "Tiempo que permanece como mina."],
            ["IsMine", "bool", "false", "Si se comporta como mina."],
        ]),
    ],
}


def build():
    doc = new_document()
    cover(doc, "Técnicas de diseño y desarrollo del videojuego NitroRhythm",
          "Informe de personajes, eventos, mecánicas y clases",
          "GA6-220501088-AA3-EV01", "Diciembre de 2026")

    index(doc, [
        (1, "1. Introducción"),
        (1, "2. Personajes del videojuego"), (2, "2.1 Lyra Pulse"), (2, "2.2 Karel Volt"), (2, "2.3 Vox Null"), (2, "2.4 Compañero bot"),
        (1, "3. Eventos"),
        (1, "4. Mecánicas que modifican el estado del juego"),
        (1, "5. Clases"), (2, "5.1 Clases de personajes"), (2, "5.2 Clases de eventos"), (2, "5.3 Clases de mecánicas"),
        (1, "6. Conclusiones"), (1, "Referencias bibliográficas"),
    ])

    h(doc, "1. Introducción", 1)
    para(doc, "NitroRhythm es un videojuego de carreras arcade en 3D desarrollado en Unity 6 con C#. Su historia ocurre en el reino de Harmonya, cuya armonía fue corrompida por Vox Null. Los héroes Lyra Pulse y Karel Volt despiertan sus karts en el Conservatorio Armónico y persiguen al villano a través de siete dominios musicales (Percusalia, Echoris, Bassline Abyss, Arpeggion, Treble Spire, Noctua Chord y Void Crescendo) hasta restaurar el equilibrio. La particularidad del juego es que cada pista se construye a partir de la música: los golpes graves abren huecos y saltos, los agudos colocan obstáculos y el tempo marca el largo de las plataformas. Además, cada dominio tiene secciones de ritmo propias (baldosas que se saltan en cada pulso, vuelo por anillos y trampas que se mueven al compás), así que el jugador tiene que sincronizarse con la música.")
    para(doc, "En programación orientada a objetos una **clase** es un molde que agrupa los datos (atributos) y los comportamientos (métodos) de un tipo de objeto; cada objeto concreto del juego, por ejemplo el kart de Lyra, es una instancia de esa clase con sus propios valores. Este informe identifica los personajes, los eventos y las mecánicas de NitroRhythm y presenta las clases de C# que los implementan, con la configuración de sus atributos tal como están en el proyecto.")

    h(doc, "2. Personajes del videojuego", 1)
    para(doc, "Las estadísticas van de 1 a 10 y se convierten en valores del kart: la velocidad fija la velocidad máxima (30 a 44 unidades por segundo), el agarre la rapidez de giro (130 a 200 grados por segundo) y el poder, junto con el agarre, la fuerza del salto.")
    chars = [
        ("2.1 Lyra Pulse", "lyra", [
            ["Rol", "Heroína principal (jugador 1)."],
            ["Perfil", "Kart de agua sonora: agilidad y derrapes suaves como curvas melódicas. Color turquesa."],
            ["Estadísticas", "Velocidad 8, agarre 9, poder 6: la más ágil en las curvas."],
            ["Controles", "W/S acelerar y frenar, A/D girar, Espacio saltar (otra vez en el aire: doble salto; mantener: planear)."],
            ["Comportamiento", "Persigue a Vox Null, salta los huecos y las baldosas al ritmo de la música, esquiva los ataques y las trampas y recoge turbos; cada salto en el pulso suma combo. Con 0 de vida queda en K.O. 5 segundos y revive en el último checkpoint. Gira el volante, se agacha con el turbo, se cubre al recibir un golpe y celebra en la meta (animaciones con huesos)."],
        ]),
        ("2.2 Karel Volt", "karel", [
            ["Rol", "Héroe compañero (jugador 2 o bot)."],
            ["Perfil", "Máquina de precisión con un propulsor azul claro como único grito de energía."],
            ["Estadísticas", "Velocidad 7, agarre 7, poder 8: el salto más potente de los héroes."],
            ["Controles", "Flechas para conducir, Shift derecho o Numpad 0 para saltar (doble salto y planear igual que Lyra)."],
            ["Comportamiento", "En cooperativo corre en su propio carril con pantalla dividida; ambos héroes deben cruzar la meta (el segundo tiene 6 segundos de gracia). En el modo Jugador + Bot lo controla la IA."],
        ]),
        ("2.3 Vox Null", "vox", [
            ["Rol", "Villano (IA o jugador 3 en el modo Showdown)."],
            ["Perfil", "Kart gris con un orbe púrpura: la anti-armonía, un poder que absorbe en lugar de emitir."],
            ["Estadísticas", "Velocidad 9, agarre 6, poder 10."],
            ["Controles (jugador 3)", "I/K conducir, J/L girar, U saltar, Enter atacar."],
            ["Comportamiento", "Corre a unos 26 metros por delante del líder (frena si se aleja más de 38 m). Cada 2 pulsos de la música lanza uno de cuatro ataques: directo, ráfaga, mina o barrera; antes marca en rojo el lugar del impacto. Al terminar cada dominio escapa por un portal hacia el siguiente. En la Encrucijada ofrece a los héroes rendirse; en Void Crescendo los ¡PERFECTO! bajan su disonancia hasta el Acorde Eterno, que lo silencia."],
        ]),
        ("2.4 Compañero bot", None, [
            ["Rol", "Personaje de apoyo controlado por la computadora (modo Jugador + Bot)."],
            ["Comportamiento", "Usa el kart de Karel; acelera siempre, apunta a un punto del centro de la pista, lanza rayos para detectar huecos y trampas armadas y saltarlos, se mueve de carril hacia la baldosa siguiente y vuela hacia el próximo anillo."],
        ]),
    ]
    for title, portrait, rows in chars:
        h(doc, title, 2)
        if portrait:
            image(doc, PORTRAITS / f"{portrait}.jpg", 4.2)
        table(doc, ["Aspecto", "Descripción"], rows, widths=[3.6, 12.4])

    h(doc, "3. Eventos", 1)
    para(doc, "Un evento es algo que ocurre durante la partida, por una acción del jugador o por una regla del juego, y que cambia el estado de la partida o de un personaje.")
    table(doc, ["Evento", "Cuándo ocurre", "Efecto en el juego", "Clase"], [
        ["Inicio de dominio", "Al cargar cada dominio.", "Tarjeta con nombre, descripción y tramo de música; el juego espera hasta que el jugador pulsa Espacio y la música arranca en el pulso 0.", "LevelIntroCard"],
        ["Checkpoint alcanzado", "El kart cruza un arco de control.", "Se guarda como punto de reaparición; aviso CHECKPOINT y sonido.", "CheckpointComponent"],
        ["Salto", "El jugador pulsa saltar con el kart en el suelo.", "Impulso vertical; el kart se estira al despegar y se aplasta al aterrizar.", "PlayerKartController"],
        ["Pad de salto o velocidad", "El kart pasa sobre un pad.", "Rebote vertical o turbo de 1,2 s.", "BouncingPadComponent, SpeedPadComponent"],
        ["Recoger premio", "El kart toca un premio de la pista.", "Turbo de 1,5x durante 2 s.", "PrizePickup"],
        ["Ataque del villano", "Cada 2 pulsos de la música.", "Marca roja en el suelo y proyectil en arco.", "VillainBoss, BadReward"],
        ["Impacto", "El proyectil alcanza un kart.", "-15 de vida, velocidad al 60 % por 3 s, sacudida de cámara y destello.", "KartHealthSpeed"],
        ["K.O.", "La vida llega a 0.", "Kart bloqueado 5 s con cuenta regresiva; revive en el checkpoint con la vida completa.", "KartHealthSpeed"],
        ["Caída al vacío", "El kart cae por debajo de la pista.", "Reaparece en el último checkpoint.", "RespawnOnFall"],
        ["Llegada a la meta", "Un héroe cruza la meta.", "Se bloquea su kart, el piloto celebra y se espera al compañero hasta 6 s.", "LevelGoalTrigger"],
        ["Huida del villano", "Todos llegaron o terminó la espera.", "Diálogo de cómic y Vox Null escapa por un portal.", "CutsceneController"],
        ["Dominio superado", "Termina la huida.", "Animación 2D con tiempo, puntos y mapa; se carga el siguiente dominio.", "LevelTransition"],
        ["Fin de la campaña", "Se supera el dominio 7.", "Pantalla de resultados con podio y rango S, A, B o C.", "ResultsScreen"],
        ["Aterrizaje en el pulso", "El kart cae en una baldosa o salta cerca del pulso.", "¡PERFECTO! o BIEN: puntos x combo y turbo corto; la baldosa se ilumina y lanza al kart a la siguiente.", "HopTile, RhythmJudge"],
        ["Fallo de ritmo", "Salta lejos del pulso o lo golpea una trampa.", "FUERA DE RITMO y se rompe el combo; en Echoris aparece un eco que persigue al kart.", "RhythmJudge, EchoGhost"],
        ["Trampa activada", "Llega el pulso del patrón de una trampa.", "Los pinchos suben, el muro cambia de carril abierto o el tambor lanza una onda.", "BeatSpikes, BeatGate, DrumWave"],
        ["Despegue", "El kart pisa el trampolín.", "Vuelo de unos segundos por anillos colocados en cada pulso.", "LaunchPad, FlightRing"],
        ["Encrucijada", "Antes de cargar el dominio 7.", "Vox Null ofrece rendirse; si se elige RENDIRSE, Lyra se niega y la elección vuelve.", "StoryScreen"],
        ["Acorde Eterno", "La disonancia de Vox Null llega a 0 en Void Crescendo.", "Vox Null deja de atacar el resto de la carrera.", "RhythmDirector, VillainBoss"],
        ["Cargar canción", "El jugador elige un audio en TU CANCIÓN.", "Se analiza y se reparte en 7 tramos que generan las pistas.", "SongLoader, UserSong"],
    ], widths=[3, 3.6, 6.4, 3], size=9)

    h(doc, "4. Mecánicas que modifican el estado del juego", 1)
    mechanics = [
        ("Pista generada por la música", "El analizador calcula el tempo (BPM) y la energía de graves y agudos de cada pulso. El generador recorre los pulsos: un grave fuerte crea un hueco con pad o rampa, un agudo fuerte coloca un obstáculo y cada pulso mide lo que el kart recorre en ese tiempo a 34 unidades por segundo, de modo que cada salto llega justo en un beat. Modifica la forma del nivel y su duración."),
        ("Conducción y salto", "El kart acelera hasta su velocidad máxima, gira según el agarre y salta si toca el suelo. Caer en un hueco devuelve al jugador al último checkpoint. Modifica la posición y el progreso del jugador."),
        ("Vida, ralentización y K.O.", "Cada impacto resta 15 de vida y reduce la velocidad al 60 % por 3 segundos. Con 0 de vida el kart queda 5 segundos fuera de juego y revive con la vida completa en el checkpoint. Modifica la vida, la velocidad y la posición."),
        ("Villano al compás", "Vox Null mantiene la distancia con el líder y ataca cada 2 pulsos con uno de cuatro ataques. El jugador debe salir de la marca roja girando o saltando. Modifica la vida y la velocidad de los héroes."),
        ("Turbo", "Los premios y los pads de velocidad multiplican la velocidad durante unos segundos. Modifica la velocidad y la posición en carrera."),
        ("Modos de juego y cooperación", "1 jugador, Jugador + Bot, Cooperativo y Showdown (un tercer jugador maneja al villano). En cooperativo el dominio avanza cuando llegan ambos o cuando pasan 6 segundos desde la primera llegada. Modifica quién controla cada personaje y la regla de la meta."),
        ("Tu canción", "El jugador carga un audio; la canción se reparte en 7 tramos consecutivos y cada dominio se construye y suena con su tramo. Modifica la música, las pistas y la dificultad de toda la campaña."),
        ("Secciones de ritmo por dominio", "El generador reemplaza tramos de la pista por las secciones de cada mundo según la Guía 2: tambores y pinchos en Percusalia, muros de sonido y ecos en Echoris, plataformas que caen en Bassline Abyss, cristal oculto en Arpeggion, vuelo en Treble Spire, disonancias con swing en Noctua Chord y todas juntas en Void Crescendo. En los tramos de baldosas (estilo Tiles Hop) el kart rebota en cada pulso y el jugador elige el carril. Modifica la forma del nivel y obliga a sincronizarse con la música."),
        ("Doble salto, planeo y vuelo", "En el aire se puede saltar una vez más; mantener el botón de salto reduce la gravedad al 22 % para planear, y en el vuelo W/S o mantener salto suben y bajan el kart. Modifica la posición y permite superar los muros de sonido."),
        ("Juez de ritmo y combo", "Cada salto, aterrizaje y anillo se compara con el pulso: ¡PERFECTO! (hasta 14 % del pulso) o BIEN (hasta 28 %). Los aciertos seguidos forman un combo que multiplica los puntos (hasta x4) y cada perfecto da un turbo corto. Modifica el puntaje, el combo y la velocidad."),
        ("Jefe final", "En Void Crescendo cada perfecto baja 5 puntos la disonancia de Vox Null; al llegar a cero suena el Acorde Eterno y el villano deja de atacar. Modifica el estado del villano."),
        ("Progresión y puntaje", "El puntaje aumenta con el tiempo, la velocidad y los aciertos de ritmo; al superar un dominio se pasa al siguiente y, tras el séptimo, se muestran los resultados con el rango. Modifica el dominio actual, el puntaje y el tiempo acumulado."),
    ]
    for name, text in mechanics:
        para(doc, f"**{name}.** {text}")
    image(doc, SHOTS / "ronda6" / "r6_carrera_curva.png", 14, "Figura 1. Carrera en Percusalia: pista generada por la música, villano y HUD.")
    image(doc, SHOTS / "ronda9" / "r9_perfecto_combo.jpg", 14, "Figura 2. Juez de ritmo: ¡PERFECTO! con combo junto al kart y diálogo de Vox Null.")
    image(doc, SHOTS / "ronda9" / "r9_d3_hoptile.jpg", 14, "Figura 3. Tramo de baldosas flotantes en Bassline Abyss (un salto por pulso).")
    image(doc, SHOTS / "ronda9" / "r9_d5_flightring.jpg", 14, "Figura 4. Sección de vuelo en Treble Spire: anillos colocados en cada pulso.")
    image(doc, SHOTS / "ronda9" / "r9_encrucijada_eleccion.jpg", 14, "Figura 5. Evento Encrucijada: elección CONTINUAR o RENDIRSE antes del último dominio.")

    h(doc, "5. Clases", 1)
    para(doc, "Las clases están escritas en C# y la mayoría hereda de MonoBehaviour, la clase base de Unity para los componentes que se agregan a los objetos de la escena. Los atributos con guion bajo en el código son privados y se ajustan desde el Inspector de Unity (SerializeField); los demás son públicos. A continuación se presentan clasificadas por personajes, eventos y mecánicas, con su diagrama de clases.")
    for number, key, title, diagram in ((1, "personajes", "Clases de personajes", "clases_personajes.jpg"),
                                        (2, "eventos", "Clases de eventos", "clases_eventos.jpg"),
                                        (3, "mecanicas", "Clases de mecánicas", "clases_mecanicas.jpg")):
        h(doc, f"5.{number} {title}", 2)
        image(doc, DIAG / diagram, 15.5, f"Figura {number + 5}. Diagrama de {title.lower()}.")
        for name, explanation, attrs in CLASSES[key]:
            para(doc, f"**Clase {name}.** {explanation}")
            table(doc, ATTR_HEAD, attrs, widths=ATTR_W, size=9)

    h(doc, "6. Conclusiones", 1)
    para(doc, "Separar el juego en clases con una responsabilidad clara (controlar el kart, administrar la vida, decidir el ataque del villano, generar la pista o guardar la partida) permite cambiar una parte sin romper las demás: por ejemplo, la función TU CANCIÓN se agregó creando las clases UserSong y SongLoader sin modificar al villano ni al kart, porque todos leen el mismo resultado del análisis de audio; del mismo modo, las secciones de ritmo se agregaron como clases nuevas (HopTile, BeatGate, RhythmJudge) que solo leen el reloj del pulso, sin reescribir el generador de pistas ni el villano. Los atributos configurables desde el Inspector facilitan el ajuste de la dificultad y las pruebas automáticas verifican que los eventos y las mecánicas sigan funcionando después de cada cambio.")

    references(doc, [
        "Código Facilito. (2013). *Clases en C#*. http://csharp-facilito.blogspot.com/2013/07/clases-en-c-sharp.html",
        "Microsoft. (2025). *Clases (Guía de programación de C#)*. https://learn.microsoft.com/es-es/dotnet/csharp/fundamentals/types/classes",
        "Unity Technologies. (2026). *MonoBehaviour - Unity Scripting API*. https://docs.unity3d.com/ScriptReference/MonoBehaviour.html",
        "Unity Technologies. (2026). *Unity 6 Manual*. https://docs.unity3d.com/Manual/",
        "Mermaid. (2026). *Class diagrams*. https://mermaid.js.org/syntax/classDiagram.html",
        "Servicio Nacional de Aprendizaje (SENA). (2026). *Componente formativo: programación orientada a objetos*. SENA.",
    ])

    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"{NAME}.docx"
    doc.save(path)
    print("DOCX", path)


if __name__ == "__main__":
    build()
