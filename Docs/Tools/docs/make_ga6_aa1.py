#!/usr/bin/env python3
"""GA6-220501088-AA1-EV01 - Informe de requisitos y metodología (planeación SCRUM) de NitroRhythm."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from ga6_docx import (bullets, cover, h, index, new_document, page_break, para, references, table)

OUT = Path(__file__).resolve().parents[2] / "Evidencias" / "GA6"
NAME = "GA6-220501088-AA1-EV01_Informe_Planeacion_JeniferUrbano_3336511"

# Tarifas de referencia (COP) para el presupuesto estimado.
HOURLY = 25000          # hora de la desarrolladora (aprendiz)
PC_WEEK = 25000         # depreciación del computador por semana (equipo de 3.600.000 COP a 36 meses)
SERVICES_WEEK = 30000   # internet y energía por semana

ITERATIONS = [
    {
        "n": 1, "name": "Base del juego y pista generada por la música",
        "dates": "17 al 28 de agosto de 2026 (2 semanas)", "weeks": 2, "hours": 40,
        "goal": "Tener un prototipo jugable de una pista que se genera a partir del análisis de una canción, con un kart controlable y las cuatro escenas del juego.",
        "tasks": [
            "Crear el proyecto en Unity 6 con URP y las 4 escenas: menú, selección, juego y resultados.",
            "Programar el kart arcade: aceleración, giro, salto y gravedad propia.",
            "Analizar el audio: BPM, graves y agudos por pulso.",
            "Generar la pista: los graves crean huecos y saltos; los agudos, obstáculos.",
            "Cargar los datos del juego (personajes y dominios) desde un archivo JSON.",
        ],
        "deliverables": ["Proyecto Unity con 4 escenas", "Pista procedural jugable", "Pruebas automáticas del análisis de audio y del generador"],
        "risks": [
            ("El análisis de audio no detecta bien el tempo.", "Probar con canciones de BPM conocido y ajustar el método (autocorrelación)."),
            ("La pista generada sale imposible de completar.", "Limitar el tamaño de los huecos y dejar un tramo seguro al inicio."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 2, "name": "Héroes, villano y combate",
        "dates": "31 de agosto al 11 de septiembre de 2026 (2 semanas)", "weeks": 2, "hours": 40,
        "goal": "Incorporar a Lyra, Karel y Vox Null con sus modelos 3D, el combate del villano y el multijugador local de 1 a 3 jugadores.",
        "tasks": [
            "Modelar karts y pilotos con Hunyuan3D y ajustarlos en Blender.",
            "Programar a Vox Null: persecución, proyectil parabólico y daño.",
            "Programar la vida de los karts, la ralentización y la reaparición en checkpoints.",
            "Crear los modos 1 jugador, cooperativo y showdown con pantalla dividida.",
        ],
        "deliverables": ["Modelos 3D de 3 karts y 3 pilotos", "Villano con IA y ataques", "Modos de juego con pantalla dividida"],
        "risks": [
            ("Los modelos generados por IA llegan con escalas y orientaciones distintas.", "Normalizar tamaño y orientación al cargarlos (ModelNormalizer)."),
            ("Los FBX traen cámaras o luces que afectan la escena.", "Desactivar automáticamente cámaras y luces de los modelos (ModelSanitizer)."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 3, "name": "HUD, efectos de sonido y compañero bot",
        "dates": "14 al 25 de septiembre de 2026 (2 semanas)", "weeks": 2, "hours": 36,
        "goal": "Dar retroalimentación clara al jugador (HUD, sonidos, impactos) y un compañero controlado por la IA.",
        "tasks": [
            "Diseñar el HUD: tiempo, posición, distancia al villano, vida y potenciadores.",
            "Sintetizar los efectos de sonido por código (salto, turbo, impacto, meta).",
            "Programar el bot que acelera, centra el rumbo y salta los huecos.",
            "Agregar sacudida de cámara y destellos al recibir daño.",
        ],
        "deliverables": ["HUD completo", "Biblioteca de efectos de sonido", "Modo Jugador + Bot"],
        "risks": [
            ("El HUD tapa la acción en pantalla dividida.", "Diseñar con anclajes por esquina y probar en 16:9 y pantalla dividida."),
            ("El bot se cae en los huecos.", "Detectar el hueco por delante con rayos y saltar a tiempo; prueba automática."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 4, "name": "Mundo temático de los 7 dominios",
        "dates": "28 de septiembre al 9 de octubre de 2026 (2 semanas)", "weeks": 2, "hours": 44,
        "goal": "Que cada dominio musical tenga su propia identidad: cielo, luz, decorados, música, ambiente y tarjeta de presentación.",
        "tasks": [
            "Crear los temas de los 7 dominios (colores, cielos HDRI, niebla, partículas, decorados).",
            "Componer por código la música y el ambiente de cada dominio.",
            "Ajustar la cámara, los controles, el K.O. con cuenta regresiva y la guía de controles.",
            "Rediseñar la interfaz con fuentes Orbitron y Rajdhani e iconos Material.",
        ],
        "deliverables": ["7 dominios jugables con identidad propia", "Interfaz renovada", "Build WebGL y Linux v1.3"],
        "risks": [
            ("La build web no dibuja el 3D.", "Probar siempre la build en el navegador antes de entregar; incluir materiales base para que los shaders entren a la build."),
            ("Bajo rendimiento por exceso de decorados.", "Reducir polígonos de los modelos (4 a 5 mil triángulos) y texturas a 512-1024 px."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 5, "name": "Prueba con usuarios y ajustes",
        "dates": "12 al 23 de octubre de 2026 (2 semanas)", "weeks": 2, "hours": 24,
        "goal": "Validar el prototipo con 5 usuarios, analizar los resultados y aplicar las mejoras prioritarias.",
        "tasks": [
            "Diseñar el cuestionario en Google Forms (10 preguntas, escala 1 a 5).",
            "Aplicar la prueba a 5 usuarios y analizar las respuestas.",
            "Elaborar el informe de hallazgos y el registro de cambios.",
            "Corregir los puntos débiles detectados.",
        ],
        "deliverables": ["Cuestionario y analítica (promedio 4,22/5)", "Informe de hallazgos", "Registro de cambios e infografía"],
        "risks": [
            ("Pocos usuarios disponibles para la prueba.", "Publicar la versión web por enlace para que la prueben a distancia."),
            ("Resultados poco concluyentes.", "Preguntas cerradas por aspecto más una pregunta abierta para comentarios."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 6, "name": "Tu canción: pistas a partir del audio del jugador",
        "dates": "26 de octubre al 6 de noviembre de 2026 (2 semanas)", "weeks": 2, "hours": 40,
        "goal": "Permitir que el jugador cargue una canción de su equipo y que toda la campaña se construya a partir de ella.",
        "tasks": [
            "Selector de archivos en la web (navegador) y explorador de archivos propio en escritorio.",
            "Decodificar y analizar la canción; dividirla en 7 tramos, uno por dominio.",
            "Animación procedural de karts y pilotos; ecualizador y luces que laten con la música.",
            "Corregir la interfaz (velocímetro de P2, selección resaltada).",
        ],
        "deliverables": ["Función TU CANCIÓN en web y escritorio", "Animación y ambiente reactivos", "Build web v1.4"],
        "risks": [
            ("El navegador no puede leer ciertos formatos de audio.", "Usar la decodificación del navegador (Web Audio) e informar el error al jugador."),
            ("Canciones muy largas consumen mucha memoria en la web.", "Reproducir en mono a 32 kHz y limitar a 8 minutos."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 7, "name": "Pista al compás, animaciones con huesos y ejecutables",
        "dates": "9 al 20 de noviembre de 2026 (2 semanas)", "weeks": 2, "hours": 44,
        "goal": "Que cada salto llegue justo en un pulso, que los pilotos tengan animaciones esqueléticas y entregar ejecutables para Windows, Linux, macOS y web.",
        "tasks": [
            "Ajustar la pista a la rejilla de pulsos de la música.",
            "Crear en Blender los clips de los pilotos (volante, turbo, golpe, K.O., celebración).",
            "Crear los huesos de las ruedas y la transición 2D entre dominios.",
            "Instalar los módulos de compilación y publicar el Release v1.5.",
        ],
        "deliverables": ["Release v1.5 con 4 plataformas", "75 pruebas automáticas (0 fallos)", "Guía de publicación"],
        "risks": [
            ("Las animaciones deforman la ropa de los modelos.", "Reducir la amplitud de los movimientos y revisar vistas previas antes de exportar."),
            ("La licencia de Unity caduca y bloquea las compilaciones.", "Renovar la sesión en Unity Hub y compilar desde línea de comandos con registro."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 8, "name": "Carrera al ritmo, narrativa y publicación web",
        "dates": "23 de noviembre al 12 de diciembre de 2026 (3 semanas)", "weeks": 3, "hours": 62,
        "goal": "Que el jugador tenga que sincronizarse con la música (no solo esquivar al villano), contar la historia completa de la Guía 2 y publicar el juego en un enlace público.",
        "tasks": [
            "Secciones de ritmo por dominio: baldosas flotantes que se saltan en cada pulso, vuelo por anillos, pinchos, muros de sonido, tambores y plataformas que caen al compás.",
            "Doble salto, planeo y juez de ritmo (¡PERFECTO!, BIEN, FUERA DE RITMO) con combo y turbo; jefe final que se debilita con los perfectos.",
            "Historia animada 2D (profecía, Encrucijada con elección, final), diálogos por dominio, cuenta regresiva, efectos y tráiler.",
            "Publicar el juego web en GitHub Pages y el Release v1.8 para Windows, Linux, macOS y web.",
        ],
        "deliverables": ["Release v1.8 con 4 plataformas", "Juego web público (GitHub Pages)", "93 pruebas automáticas (0 fallos) y tráiler"],
        "risks": [
            ("Las nuevas secciones hacen el juego demasiado difícil.", "Primer dominio con menos secciones, tramo inicial seguro y una prueba que verifica que el bot cruza las baldosas."),
            ("La build web pública no carga en el servidor (compresión).", "Compresión Brotli con descompresión en el navegador y prueba automática sobre la URL pública."),
        ],
        "extra_cost": 0,
    },
    {
        "n": 9, "name": "Versión móvil y retroalimentación de jugadores (planeada)",
        "dates": "11 al 29 de enero de 2027 (3 semanas)", "weeks": 3, "hours": 50,
        "goal": "Llevar el juego a Android con controles táctiles, publicarlo también en itch.io y recoger la opinión de jugadores reales sobre la versión final.",
        "tasks": [
            "Crear la página del juego en itch.io (web y descargas).",
            "Instalar el módulo de Android y adaptar los controles a pantalla táctil (deslizar para cambiar de carril, tocar para saltar).",
            "Probar el rendimiento en un teléfono de gama media.",
            "Aplicar una nueva prueba con usuarios sobre la v1.8 y planear ajustes.",
        ],
        "deliverables": ["Página en itch.io", "APK de prueba para Android", "Informe de retroalimentación"],
        "risks": [
            ("El juego no rinde en teléfonos de gama media.", "Reducir partículas, sombras y resolución en la calidad móvil."),
            ("El multijugador en un solo teclado no se adapta a pantalla táctil.", "Ofrecer en móvil solo los modos de 1 jugador y Jugador + Bot."),
        ],
        "extra_cost": 120000,   # dispositivo de pruebas prestado o gastos de envío/ datos móviles
    },
]


def budget(it):
    labor = it["hours"] * HOURLY
    pc = it["weeks"] * PC_WEEK
    services = it["weeks"] * SERVICES_WEEK
    subtotal = labor + pc + services + it["extra_cost"]
    contingency = round(subtotal * 0.10)
    return labor, pc, services, it["extra_cost"], contingency, subtotal + contingency


def cop(value):
    return "$ " + f"{value:,.0f}".replace(",", ".")


def build():
    doc = new_document()
    cover(doc, "Planeación de la producción del videojuego NitroRhythm",
          "Informe de requisitos y metodología de desarrollo (SCRUM)",
          "GA6-220501088-AA1-EV01", "Diciembre de 2026")

    entries = [(1, "1. Introducción"), (1, "2. Metodología seleccionada: SCRUM"), (2, "2.1 Roles, artefactos y eventos"),
               (2, "2.2 Pila del producto (requisitos)"), (1, "3. Plan de iteraciones")]
    entries += [(2, f"3.{it['n']} Iteración No. {it['n']}: {it['name']}") for it in ITERATIONS]
    entries += [(1, "4. Cronograma general"), (1, "5. Recursos necesarios"), (1, "6. Presupuesto"),
                (1, "7. Riesgos y mitigación"), (1, "8. Conclusiones"), (1, "Referencias bibliográficas")]
    index(doc, entries)

    h(doc, "1. Introducción", 1)
    para(doc, "NitroRhythm es un videojuego de carreras arcade en 3D, desarrollado en Unity 6, en el que la pista se construye a partir de la música: los golpes graves abren huecos y saltos, los agudos colocan obstáculos y el tempo (BPM) marca el ritmo de las plataformas. Los héroes Lyra Pulse y Karel Volt persiguen al villano Vox Null a través de siete dominios musicales para restaurar la armonía del reino.")
    para(doc, "Planificar la producción de un videojuego con un método ágil es importante porque los requisitos cambian durante el desarrollo: una mecánica que parecía divertida en el papel puede no serlo al jugarla, una prueba con usuarios puede revelar problemas de interfaz y una plataforma de destino (por ejemplo, el navegador) puede imponer limitaciones técnicas. Los métodos ágiles dividen el trabajo en iteraciones cortas que terminan con un incremento jugable, lo que permite probar, aprender y ajustar el rumbo sin perder lo ya construido.")
    para(doc, "Este informe presenta la planeación de la producción de NitroRhythm con SCRUM: los requisitos del producto, nueve iteraciones con su objetivo, tareas, recursos, cronograma, entregables, presupuesto y riesgos. Las iteraciones 1 a 8 corresponden a la producción del juego actual (versión 1.8, publicada para Windows, Linux, macOS y web, con enlace público en https://jenifrutica.github.io/NitroRhythm_v1/) y la iteración 9 planea la versión móvil y una nueva prueba con usuarios.")

    h(doc, "2. Metodología seleccionada: SCRUM", 1)
    para(doc, "Se compararon dos metodologías ágiles: **SUM**, propuesta específicamente para videojuegos (fases de concepto, planificación, elaboración, beta y cierre, con gestión de riesgos continua) y **SCRUM**, un marco de trabajo general basado en sprints de duración fija. Se selecciona **SCRUM** porque el proyecto lo desarrolla una sola persona con apoyo de herramientas, se beneficia de iteraciones cortas con un incremento jugable al final de cada una y necesita una pila de requisitos priorizada que pueda cambiar después de cada prueba. De SUM se toma la práctica de registrar y mitigar los riesgos en cada iteración.")
    h(doc, "2.1 Roles, artefactos y eventos", 2)
    table(doc, ["Elemento", "Aplicación en NitroRhythm"], [
        ["Product Owner", "Jenifer Urbano: define la visión del juego y prioriza la pila del producto según la narrativa y las pruebas con usuarios."],
        ["Scrum Master", "Jenifer Urbano: elimina bloqueos (licencias, compilaciones, herramientas) y cuida que cada sprint cierre con un incremento."],
        ["Equipo de desarrollo", "Jenifer Urbano (programación C#, diseño de niveles, modelado y audio) con apoyo de herramientas de IA para generación de modelos y asistencia de código."],
        ["Pila del producto", "Lista priorizada de requisitos (sección 2.2), revisada al final de cada sprint."],
        ["Pila del sprint", "Tareas seleccionadas para la iteración (sección 3)."],
        ["Incremento", "Build jugable al final de cada iteración, verificada con pruebas automáticas."],
        ["Eventos", "Planeación del sprint (día 1), revisión diaria de avance (15 min), revisión del sprint con build jugable y retrospectiva (último día)."],
    ], widths=[4, 12])
    h(doc, "2.2 Pila del producto (requisitos)", 2)
    table(doc, ["ID", "Requisito", "Prioridad", "Iteración"], [
        ["R01", "Pista generada a partir del análisis de la música (BPM, graves y agudos).", "Alta", "1"],
        ["R02", "Kart arcade controlable con salto.", "Alta", "1"],
        ["R03", "Cuatro escenas: menú, selección, juego y resultados.", "Alta", "1"],
        ["R04", "Personajes Lyra, Karel y Vox Null con modelos 3D propios.", "Alta", "2"],
        ["R05", "Villano con IA que ataca a los jugadores.", "Alta", "2"],
        ["R06", "Multijugador local de 1 a 3 jugadores con pantalla dividida.", "Media", "2"],
        ["R07", "HUD con tiempo, posición, vida y potenciadores.", "Alta", "3"],
        ["R08", "Efectos de sonido y compañero bot.", "Media", "3"],
        ["R09", "Siete dominios con identidad visual y musical propia.", "Alta", "4"],
        ["R10", "Prueba de funcionalidad con usuarios.", "Alta", "5"],
        ["R11", "Cargar una canción del jugador para construir la campaña.", "Alta", "6"],
        ["R12", "Animaciones de karts y pilotos; ambiente reactivo a la música.", "Media", "6 y 7"],
        ["R13", "Pista sincronizada con los pulsos de la música.", "Alta", "7"],
        ["R14", "Ejecutables para Windows, Linux, macOS y web.", "Alta", "7"],
        ["R15", "Secciones de ritmo, doble salto, planeo y juez de ritmo con combo.", "Alta", "8"],
        ["R16", "Historia completa de la Guía 2 (profecía, Encrucijada, final) dentro del juego.", "Media", "8"],
        ["R17", "Juego web publicado en un enlace público.", "Alta", "8"],
        ["R18", "Versión móvil y página en itch.io.", "Media", "9"],
    ], widths=[1.4, 10, 2.2, 2.4])

    h(doc, "3. Plan de iteraciones", 1)
    para(doc, "Cada iteración dura dos semanas (la octava y la novena, tres), con una dedicación aproximada de 18 a 22 horas por semana. Para cada una se indica el objetivo, los requisitos o tareas, los recursos, el cronograma, los entregables, el presupuesto y los riesgos.")
    for it in ITERATIONS:
        h(doc, f"3.{it['n']} Iteración No. {it['n']}: {it['name']}", 2)
        para(doc, f"**Objetivo:** {it['goal']}")
        para(doc, "**Requisitos o tareas:**")
        bullets(doc, it["tasks"])
        para(doc, f"**Cronograma:** {it['dates']}; {it['hours']} horas de trabajo. Semana 1: planeación y desarrollo de las primeras tareas. Última semana: cierre de tareas, pruebas, revisión y retrospectiva.")
        para(doc, "**Recursos:** computador de desarrollo, Unity 6 (licencia Personal), Visual Studio Code, Git y GitHub" + (", Blender y Hunyuan3D" if it["n"] in (2, 4, 7) else "") + (", Google Forms y Canva" if it["n"] == 5 else "") + (", navegador Chromium y Playwright para pruebas web" if it["n"] in (4, 6, 7, 8) else "") + (", FFmpeg para el tráiler y GitHub Pages" if it["n"] == 8 else "") + (", teléfono Android de pruebas y cuenta de itch.io" if it["n"] == 9 else "") + "; personal: la desarrolladora.")
        para(doc, "**Entregables:** " + "; ".join(it["deliverables"]) + ".")
        labor, pc, services, extra, cont, total = budget(it)
        para(doc, f"**Presupuesto estimado:** {cop(total)} (detalle en la sección 6).")
        para(doc, "**Riesgos y mitigación:**")
        table(doc, ["Riesgo", "Mitigación"], [list(r) for r in it["risks"]], widths=[7.5, 8.5])

    h(doc, "4. Cronograma general", 1)
    table(doc, ["Iteración", "Nombre", "Fechas", "Horas"],
          [[f"No. {it['n']}", it["name"], it["dates"], str(it["hours"])] for it in ITERATIONS]
          + [["", "**Total**", "17 de agosto de 2026 al 29 de enero de 2027", f"**{sum(i['hours'] for i in ITERATIONS)}**"]],
          widths=[2, 6.5, 5.8, 1.7])

    h(doc, "5. Recursos necesarios", 1)
    table(doc, ["Tipo", "Recurso", "Uso", "Costo"], [
        ["Software", "Unity 6 (licencia Personal)", "Motor del juego y compilación multiplataforma", "Gratuito"],
        ["Software", "Visual Studio Code y .NET", "Programación en C#", "Gratuito"],
        ["Software", "Blender 5", "Ajuste de modelos, huesos y animaciones", "Gratuito"],
        ["Software", "Hunyuan3D", "Generación de modelos 3D a partir de imágenes", "Gratuito"],
        ["Software", "Git y GitHub", "Control de versiones y publicación de versiones", "Gratuito"],
        ["Software", "Google Forms, Canva y Mermaid", "Pruebas con usuarios, infografías y diagramas", "Gratuito (plan básico)"],
        ["Equipo", "Computador con GPU (16 GB de RAM)", "Desarrollo, modelado y compilación", "Depreciación semanal"],
        ["Equipo", "Conexión a internet", "Descargas, repositorio y pruebas web", "Mensual"],
        ["Personal", "Desarrolladora (aprendiz)", "Programación, diseño, arte y pruebas", "Por hora"],
        ["Personal", "5 usuarios de prueba", "Prueba de funcionalidad (iteración 5)", "Voluntarios"],
    ], widths=[2.2, 4.6, 6.2, 3])

    h(doc, "6. Presupuesto", 1)
    para(doc, f"El presupuesto es una estimación en pesos colombianos con estos valores de referencia: hora de trabajo de la desarrolladora {cop(HOURLY)}; depreciación del computador {cop(PC_WEEK)} por semana (equipo de {cop(3600000)} a 36 meses); internet y energía {cop(SERVICES_WEEK)} por semana; y un 10 % de imprevistos. Todo el software usado es gratuito, por lo que no genera costos de licencia.")
    rows, totals = [], [0] * 6
    for it in ITERATIONS:
        values = budget(it)
        totals = [a + b for a, b in zip(totals, values)]
        rows.append([f"No. {it['n']}"] + [cop(v) for v in values])
    rows.append(["**Total**"] + [f"**{cop(v)}**" for v in totals])
    table(doc, ["Iteración", "Personal", "Equipo", "Servicios", "Otros", "Imprevistos (10 %)", "Total"], rows,
          widths=[2, 2.4, 2, 2.2, 2, 2.6, 2.8], size=9)
    para(doc, "La iteración 9 incluye un rubro adicional para el dispositivo de pruebas Android y datos móviles. Si se publicara en Steam, habría que sumar la tarifa de publicación (100 USD); por eso se eligieron GitHub Pages e itch.io, que son gratuitos.")

    h(doc, "7. Riesgos y mitigación", 1)
    para(doc, "Además de los riesgos de cada iteración (sección 3), estos son los riesgos generales del proyecto:")
    table(doc, ["Riesgo", "Probabilidad", "Impacto", "Mitigación"], [
        ["Retrasos por dedicación parcial (estudio y otras actividades).", "Media", "Alto", "Priorizar la pila del producto y dejar fuera del sprint lo de prioridad media si el tiempo no alcanza."],
        ["Pérdida del trabajo por fallas del equipo.", "Baja", "Alto", "Commits frecuentes en GitHub y versiones publicadas (Releases)."],
        ["Diferencias entre plataformas (la web se comporta distinto).", "Alta", "Medio", "Probar la build web en un navegador automatizado antes de cada entrega."],
        ["Dependencia de herramientas externas (licencias, servicios de IA).", "Media", "Medio", "Usar herramientas gratuitas y de código abierto; documentar cada procedimiento para repetirlo."],
        ["Alcance excesivo (agregar más funciones de las planeadas).", "Media", "Medio", "Revisar el alcance en cada planeación de sprint y mover las ideas nuevas a la pila del producto."],
    ], widths=[4.6, 2.7, 1.8, 6.9])

    h(doc, "8. Conclusiones", 1)
    para(doc, "La planeación con SCRUM permitió construir NitroRhythm por incrementos jugables: cada iteración terminó con una build probada que sirvió de base para la siguiente. La pila del producto se ajustó con evidencia real, por ejemplo después de la prueba con usuarios de la iteración 5, y los riesgos identificados se convirtieron en prácticas concretas (pruebas automáticas, verificación de la build web en el navegador y control de versiones). En la iteración 8 la pila cambió otra vez por la retroalimentación: el juego se sentía como una pista sin más, así que se priorizaron las secciones de ritmo y la historia, y el juego quedó publicado en un enlace público. La iteración 9 deja planteada su llegada a dispositivos móviles.")

    references(doc, [
        "Schwaber, K. y Sutherland, J. (2020). *La Guía Scrum*. https://scrumguides.org/",
        "Gemserk. (s. f.). *SUM: metodología ágil para el desarrollo de videojuegos*. http://www.gemserk.com/sum/",
        "Trigas Gallego, M. (2012). *Metodología Scrum: gestión de proyectos informáticos* [Trabajo de fin de carrera, Universitat Oberta de Catalunya]. https://docplayer.es/917979-Tfc-metodologia-scrum-gestion-de-proyectos-informaticos-autor-manuel-trigas-gallego-consultora-ana-cristina-domingo-troncho.html",
        "Unity Technologies. (2026). *Unity 6 Manual*. https://docs.unity3d.com/Manual/",
        "Servicio Nacional de Aprendizaje (SENA). (2026). *Material de formación GA6-220501088: requisitos y metodología de desarrollo de videojuegos*. SENA.",
    ])

    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"{NAME}.docx"
    doc.save(path)
    print("DOCX", path)


if __name__ == "__main__":
    build()
