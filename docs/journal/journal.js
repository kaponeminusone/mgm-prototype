window.__journal({
  updated: "2026-12-02 · Interfaz de papel: portal, libro pop-up, nubes · táctil en el HP",
  milestones: [
    { id: "C1", title: "Entorno Unity y cámara", items: [
      { t: "Repositorio git + LFS", s: "d" },
      { t: "Journal en docs/journal", s: "d" },
      { t: "Proyecto Unity 6.3 creado (URP 17.3, Input System 1.20)", s: "d" },
      { t: "MCP for Unity 10.3 instalado en el proyecto", s: "d" },
      { t: "MCP conectado (uso el editor abierto por HTTP)", s: "d" },
      { t: "Escena vertical 1080×1920 con cámara espejada", s: "d" },
      { t: "Perfil de pantalla 75″ + franja de alcance (F3)", s: "d" },
      { t: "Build Windows", s: "d" },
      { t: "Build Linux (para el HP) · 90 MB", s: "d" },
      { t: "Probar con la webcam real (1280×720, 15 res/s)", s: "d" }
    ]},
    { id: "C2", title: "Visión conectada (base N3)", items: [
      { t: "vision-node: recibe JPEG por UDP y devuelve pose", s: "d" },
      { t: "Cliente Unity: envío de cuadros y recepción", s: "d" },
      { t: "Descubrimiento automático del nodo", s: "d" },
      { t: "Esqueleto y manos dibujados sobre la cámara", s: "d" },
      { t: "Presencia y zonas de distancia", s: "d" },
      { t: "HUD: fps, latencia, estado de la visión", s: "d" },
      { t: "Bajar latencia (hoy ~120 ms de captura a resultado)", s: "" }
    ]},
    { id: "C3", title: "Esqueleto de la sesión (P1)", items: [
      { t: "Máquina de estados S0–S10 con pantallas UI Toolkit", s: "d" },
      { t: "Entradas: toque, teclado (N/B), operador y visión", s: "d" },
      { t: "Panel “Mago de Oz” web (puerto 8090, o el siguiente libre)", s: "d" },
      { t: "Escalador gráfico v0 (perillas + presets)", s: "" }
    ]},
    { id: "C4", title: "Diferenciadores I", items: [
      { t: "Marco animado de Cartagena (arte propio en SVG)", s: "d" },
      { t: "Iguana 3D low-poly entra caminando y se para junto a ti", s: "d" },
      { t: "Caricia: mano sobre su cabeza → corazones y saltitos", s: "d" },
      { t: "Se para y saluda durante la foto", s: "d" }
    ]},
    { id: "C5", title: "Diferenciadores II", items: [
      { t: "Vestimenta 2D anclada y deformada con los puntos del cuerpo", s: "d" },
      { t: "Storytelling: subtítulos completos en panel lateral + voz", s: "d" },
      { t: "Entorno que avanza hacia la cámara y se abre a los lados", s: "d" },
      { t: "Las tres experiencias elegibles en la sesión", s: "d" },
      { t: "Voz natural (Piper) en lugar de la voz de Windows", s: "" },
      { t: "Historia más lenta: cada elemento llega, casi se detiene ~1 s mientras se narra lo suyo y luego sigue", s: "" },
      { t: "Texto como subtítulo de película (abajo, centrado, 1–2 líneas)", s: "d" },
      { t: "Futuro: historia interactiva tipo Just Dance (la mano en una zona en el momento justo hace aparecer la escena; si no, sigue sola)", s: "" }
    ]},
    { id: "C6", title: "Ambiente y diseño (P2)", items: [
      { t: "Tema visual a partir de tus bocetos", s: "" },
      { t: "Audio ambiente, voz, transiciones", s: "" },
      { t: "Acceso SSH al HP y escritorio sin bloqueo ni suspensión", s: "d" },
      { t: "Prueba táctil en el HP: 10 dedos detectados", s: "d" },
      { t: "Sesión de kiosco sin GNOME: vertical, táctil mapeado, kiosco en bucle", s: "d" },
      { t: "Build Linux en el HP: 30 fps estables en las tres experiencias", s: "d" },
      { t: "Visión conectada al HP aunque el nodo esté detrás de NAT", s: "d" },
      { t: "Confirmado en persona: orientación correcta; cámara girada 180°; el táctil funciona", s: "d" },
      { t: "Barrido de rendimiento en el HP con las perillas de calidad", s: "" }
    ]},
    { id: "C7", title: "Interfaz de papel (papercut / pop-up)", items: [
      { t: "Galería de 35 ideas de interfaz en el journal para elegir (A1…H3)", s: "d" },
      { t: "Arte de papel generado por código: capas con sombra, bisel y grano horneados", s: "d" },
      { t: "Atracción: portal de 5 capas de papel con paralaje según la cabeza", s: "d" },
      { t: "Elegir: libro pop-up 3D, páginas curvas, hoja que se curva al pasar, figuras con bisagra", s: "d" },
      { t: "Nubes de papel a todo lo ancho, siempre en movimiento, con fuente Fredoka", s: "d" },
      { t: "Diseño de espejo: centro libre para la persona, controles en rieles laterales", s: "d" },
      { t: "Shader de papel: sombreado por ángulo, reverso y balanceo de marioneta", s: "d" },
      { t: "Aplicar las ideas elegidas de la galería al resto de pantallas", s: "" },
      { t: "Gestos con la mano desde la visión (mantener la mano sobre un botón para elegir)", s: "" }
    ]}
  ],
  entries: [
    { date: "2026-12-02", title: "Interfaz de papel: portal, libro pop-up y nubes", tags: ["C7", "diseño"],
      body: "<p><b>Atracción</b>: un portal de 5 capas de papel recortado (pasteles del Caribe) con sombra, bisel y grano horneados en el PNG. Entra como escenografía, respira, y las capas se mueven con <b>paralaje según dónde está la cabeza</b> de la persona. Abajo hay olas de papel y mariposas. Para empezar basta tocar cualquier parte; un anillo de vidrio late como invitación, casi sin texto.</p><p><b>Elegir experiencia</b>: un <b>libro pop-up 3D</b> abajo, con cámara en perspectiva superpuesta. Tiene páginas curvas que se hunden en el lomo, grosor y sombra. Las figuras de papel se levantan con bisagra y rebote, y se mecen como marionetas (shader de vértices). Al deslizar o tocar las flechas, las figuras se pliegan y <b>la hoja gira curvándose como papel</b>. Tocar el libro elige. Arriba, <b>nubes de papel a todo lo ancho</b> en movimiento constante, con el título y la descripción en Fredoka (fuente OFL redondeada).</p><p><b>Diseño de espejo</b>: según guías de kioscos (alcance de 38–122 cm del piso) y estudios de espejos de prueba (controles alrededor del cuerpo, no encima), el centro queda libre para la persona. La información va arriba, en la nube, y los controles son pequeños, de vidrio pastel, en <b>rieles laterales</b> a la altura de la mano. La historia ahora usa subtítulos de película abajo.</p><p><b>Táctil en el HP</b>: en X11 los toques llegan a Unity por la entrada clásica, pero no a UI Toolkit. Si un toque no produce un evento de interfaz, el kiosco busca el botón bajo el dedo y lo activa. Probado en persona.</p><p>En el HP: 30 fps en el libro, incluso al pasar página. Panel Mago de Oz: botones nuevos ‹ Página / Elegir / Página ›.</p><p><a href=\"galeria.html\"><b>→ Galería de ideas de interfaz</b></a>: 35 maquetas animadas con su técnica en Unity y su costo. Responde por ID (A2 sí, C1 cambiar…).</p>",
      shots: ["shots/c7-papel.png"] },
    { date: "2026-12-02", title: "El HP corre el kiosco: 30 fps con visión", tags: ["C6", "HP"],
      body: "<p>La build de Linux corre en el HP (Intel HD 400, OpenGL) a <b>30 fps estables</b> en Fiesta, Viaje a 1741 y Traje de época: percentil 95 de 34 ms y ~90 MB de memoria. El nodo en el Pavilion procesa ~15 cuadros/s (modelo ~14 ms) con ~160 ms de ida y vuelta. Para medir por SSH, el kiosco acepta <code>-mmStats N</code>, que escribe una línea de rendimiento en el log.</p><p><b>Sesión de kiosco</b>: ya no se usa GNOME. Hay una sesión X11 propia, “Magic Mirror (kiosco)”, que rota la pantalla a vertical, mapea el táctil, oculta el cursor, deja la pantalla siempre encendida y reabre el kiosco si se cierra. Se cambia con <code>sudo kiosk-on</code> / <code>sudo kiosk-off</code> (ver <code>tools/kiosk-linux/README.md</code>). Sin escritorio, el sistema usa ~900 MB de RAM.</p><p>Problemas resueltos en el camino:</p><ul><li>La webcam del HP solo llega a <b>640×480</b>. Si se le piden 1280×720, entrega cuadros negros. Ahora el kiosco detecta la imagen totalmente negra y baja a 640×480 solo.</li><li>El Pavilion sale a la red por un módem 4G USB que hace NAT, así que las difusiones no llegaban al HP. Ahora el nodo saluda directo al kiosco (<code>--kiosk 192.168.40.46</code>) y el kiosco responde desde el mismo puerto, de modo que el NAT deja pasar los cuadros.</li><li>Con varios adaptadores de red en Windows, el saludo ahora sale por todas las redes.</li></ul><p>Captura: el kiosco en el HP con la cámara real (el cuarto estaba a oscuras y la cámara apuntaba al techo).</p>",
      shots: ["shots/c6-hp-kiosco.png"] },
    { date: "2026-12-02", title: "El HP listo como kiosco y prueba táctil", tags: ["C6", "HP"],
      body: "<p>Conexión por SSH al HP (Debian 13, GNOME en Wayland). Configurado para kiosco: la pantalla no se apaga, no hay bloqueo ni contraseña al volver, no suspende ni reacciona a la tapa, entra solo al encender (inicio automático de <code>mgm</code>) y usa la zona horaria de Bogotá.</p><p>Táctil: <b>ILITEK ILITEK-TP</b> por USB, reporta <b>10 puntos</b> simultáneos (resolución 16384×16384). Con la página de prueba (<code>tools/touch-test.html</code>, acceso “Prueba tactil”) se vieron los 10 dedos quietos, pero solo 2 trazos moviéndose: con 3 dedos o más, GNOME toma el gesto del sistema. Para el kiosco habrá que usar una sesión mínima sin GNOME Shell (por ejemplo <code>cage</code>), que además consume menos RAM.</p>",
      shots: [] },
    { date: "2026-12-02", title: "Viaje a 1741 y Traje de época", tags: ["C5"],
      body: "<p>Las tres tarjetas de “Elige tu experiencia” ya funcionan.</p><p><b>Viaje a 1741</b>: velo oscuro sobre la cámara, galeones, nubes, castillo, cañones y pergamino (arte propio) que nacen al fondo y avanzan creciendo hacia la cámara, abriéndose a los lados para no tapar a la persona. Narración en 5 fragmentos con voz (provisional, voces de Windows con <code>tools/make_voice.ps1</code>) y el texto completo en un panel lateral: el fragmento actual grande y los anteriores en pequeño.</p><p><b>Traje de época</b>: pañuelo, blusa, mangas y falda en mallas 6×6 que se estiran con hombros, codos, caderas, tobillos y orejas. Se mantiene puesto en la cuenta regresiva y en la foto. La iguana solo entra en “Fiesta del Caribe”.</p><p>Corregido: en Unity 6 el color del <code>SpriteRenderer</code> no llegaba al shader de sprites, así que el velo salía blanco y el confeti sin color. Ahora el shader usa el include de sprites de Unity, y el traje tiene su propio shader.</p>",
      shots: ["shots/c5-secuencia.png"] },
    { date: "2026-12-02", title: "Pantallazo azul: SessionFlow.cs recuperado", tags: ["bug"],
      body: "<p>Un pantallazo azul dejó <code>SessionFlow.cs</code> lleno de bytes nulos (y se subió así al commit C3), y Unity entró en modo seguro. Se reconstruyó desde el registro de la sesión de trabajo y se verificó contra la build de Windows de esa misma versión: mismos métodos, campos y textos. Las builds ahora van a <code>D:\\MGM-Builds</code>, porque el disco C tiene poco espacio.</p><p>El nodo de visión también se caía al arrancar porque otra app de Windows (Wondershare) ocupa el puerto 8090. El panel Mago de Oz ahora prueba el siguiente puerto libre (8091…) y, si no hay ninguno, la visión sigue sin panel.</p>",
      shots: [] },
    { date: "2026-12-02", title: "Recorrido completo de la sesión (S0–S10)", tags: ["C3"],
      body: "<p>Pantallas en UI Toolkit, construidas en código con la paleta del marco: atracción, idioma ES/EN, elegir experiencia (las otras dos aparecen como “próximamente”), consentimiento, “da 3 pasos atrás” con medidor de distancia, en vivo, cuenta regresiva, revisión con la foto real, QR de prueba, encuesta y despedida. Los botones quedan dentro de la franja de alcance del TV de 75″. Se vuelve a la atracción tras 30 s sin nadie.</p><p>El panel <b>Mago de Oz</b> corre en el nodo: <code>http://localhost:8090</code> (o la IP del Pavilion desde el celular). Tiene botones para la sesión, el compañero y visión simulada (persona entra/sale, zona pose).</p>",
      shots: ["shots/c3-sesion.png"] },
    { date: "2026-12-02", title: "Marco animado de Cartagena + iguana 3D interactiva", tags: ["C4", "arte"],
      body: "<p>Todo el arte es propio: 13 ilustraciones planas escritas como SVG (sombrero vueltiao, arepa de huevo, tambor alegre, gaita, maracas, buganvilla, ponchera de palenquera, banderines, palma, mariposa amarilla, corazón…) y exportadas a PNG con <code>art/render_art.py</code>. El marco entra con rebote, flota y se mece, tiene mariposas y lanza confeti cuando levantas la mano.</p><p>La iguana (como las del Parque del Centenario) está hecha y animada 100 % por código con mallas low-poly: camina con patas alternadas, mueve la cola, parpadea, cabecea como las iguanas reales, mira a la persona, responde a la caricia con corazones y se para a saludar en la foto. Usa el piso y la escala de la persona (tobillos y hombros). Secuencia: entra → junto a ti → caricia → cuenta → pose.</p>",
      shots: ["shots/c4-secuencia.png", "shots/c4-e-pose.png"] },
    { date: "2026-12-02", title: "Prueba con la webcam real", tags: ["C1"],
      body: "<p>La HP Wide Vision HD funciona a 1280×720 en vivo, ~15 resultados/s, modelo ~13 ms. No había nadie frente a la cámara, por eso no hay presencia en la captura.</p>", shots: ["shots/c1-webcam.png"] },
    { date: "2026-12-02", title: "Kiosco y nodo de visión hablando por la red", tags: ["C1", "C2"],
      body: "<p>El kiosco Unity toma la imagen, la reduce a 320×568 en la GPU, la comprime a JPEG en otro hilo (~4 ms) y la envía por UDP. El nodo responde con 33 puntos de pose, distancia y zona. El kiosco encontró el nodo solo por difusión y recibió los eventos <code>presence.enter</code> y <code>zone.pose</code>.</p><p>Medido en el Pavilion: 30 fps del kiosco, ~15 resultados/s, modelo ~28 ms, 1,2 KB por resultado. La latencia de captura a resultado es ~120 ms, sobre todo por la lectura asíncrona de la GPU (2–3 cuadros); queda como tarea para bajarla.</p><p>Captura: imagen de prueba usada como cámara, con la franja de alcance del TV de 75″ (F3) y el esqueleto encima.</p>",
      shots: ["shots/c1-kiosco-pose.png", "shots/c1-cuadro-enviado.jpg"] },
    { date: "2026-12-02", title: "Corrección: imagen enviada al nodo de cabeza", tags: ["C2", "bug"],
      body: "<p>El primer cuadro enviado llegaba volteado verticalmente, y el esqueleto quedaba mal ubicado. Causa: en Direct3D la lectura de la GPU ya viene de arriba hacia abajo y en OpenGL no. Ahora el volteo depende de <code>SystemInfo.graphicsUVStartsAtTop</code>. En el HP (OpenGL) se verificará con <code>-mmDump</code>.</p>", shots: [] },
    { date: "2026-12-02", title: "Proyecto Unity y paquetes", tags: ["C1"],
      body: "<p>Unity 6.3 LTS (6000.3.29f1). Paquetes: URP 17.3, Input System 1.20.1, uGUI 2.0, glTFast 6.21, Newtonsoft JSON, Test Framework y MCP for Unity 10.3.0. URP recortado (sin HDR, MSAA ni sombras). Linux con OpenGL Core y Vulkan.</p>", shots: [] },
    { date: "2026-12-02", title: "Arranque: repositorio y journal", tags: ["C1"],
      body: "<p>Repositorio git local con LFS para binarios. Este journal se recarga solo cada 10 s.</p>", shots: [] }
  ],
  changes: [
    { date: "2026-12-02", text: "Regla de diseño de espejo: <b>el centro es de la persona</b>. Información arriba y controles en los costados, a la altura de la mano." },
    { date: "2026-12-02", text: "La pantalla de elegir pasa de tarjetas a un <b>libro pop-up</b>; la atracción, a un <b>portal de papel</b>." },
    { date: "2026-12-02", text: "El HP arranca en la sesión <b>Magic Mirror (kiosco)</b> (X11 sin GNOME). <code>sudo kiosk-off</code> vuelve al escritorio." },
    { date: "2026-12-02", text: "Webcam del HP a <b>640×480</b> (su máximo) en <code>~/mgm/kiosk/kiosk.json</code>." },
    { date: "2026-12-02", text: "Builds fuera del disco C: <b>D:\\MGM-Builds</b> (o la variable <code>MM_BUILD_ROOT</code>)." },
    { date: "2026-12-02", text: "Kiosco HP: para producción, sesión mínima sin GNOME por los gestos multitáctiles del sistema." },
    { date: "2026-12-02", text: "Perfil de TV por defecto: <b>75″</b> (según el presupuesto de la propuesta)." },
    { date: "2026-12-02", text: "N2 cambia de “espejo enmarcado” a <b>marco animado de Cartagena</b>." },
    { date: "2026-12-02", text: "Nuevos diferenciadores: compañero 3D interactivo, vestimenta anclada al cuerpo, storytelling con subtítulos laterales y entorno que viaja hacia la cámara (plan v0.4)." },
    { date: "2026-12-02", text: "Panel “Mago de Oz” pasa al puerto <b>8090</b> (MCP for Unity usa el 8080)." },
    { date: "2026-12-02", text: "Prototipo sin asmdefs por ahora (todo en Assembly-CSharp) para no complicar." }
  ]
});
