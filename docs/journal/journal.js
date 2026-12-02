window.__journal({
  updated: "2026-12-02 · C3: sesión completa S0–S10",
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
      { t: "Panel “Mago de Oz” web (puerto 8090)", s: "d" },
      { t: "Escalador gráfico v0 (perillas + presets)", s: "" }
    ]},
    { id: "C4", title: "Diferenciadores I", items: [
      { t: "Marco animado de Cartagena (arte propio en SVG)", s: "d" },
      { t: "Iguana 3D low-poly entra caminando y se para junto a ti", s: "d" },
      { t: "Caricia: mano sobre su cabeza → corazones y saltitos", s: "d" },
      { t: "Se para y saluda durante la foto", s: "d" }
    ]},
    { id: "C5", title: "Diferenciadores II", items: [
      { t: "Vestimenta 2D anclada y deformada con los puntos del cuerpo", s: "" },
      { t: "Storytelling: subtítulos completos en panel lateral + voz", s: "" },
      { t: "Entorno que avanza hacia la cámara y se abre a los lados", s: "" }
    ]},
    { id: "C6", title: "Ambiente y diseño (P2)", items: [
      { t: "Tema visual a partir de tus bocetos", s: "" },
      { t: "Audio ambiente, voz, transiciones", s: "" },
      { t: "Barrido de rendimiento en el HP (por SSH)", s: "" }
    ]}
  ],
  entries: [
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
    { date: "2026-12-02", text: "Perfil de TV por defecto: <b>75″</b> (según el presupuesto de la propuesta)." },
    { date: "2026-12-02", text: "N2 cambia de “espejo enmarcado” a <b>marco animado de Cartagena</b>." },
    { date: "2026-12-02", text: "Nuevos diferenciadores: compañero 3D interactivo, vestimenta anclada al cuerpo, storytelling con subtítulos laterales y entorno que viaja hacia la cámara (plan v0.4)." },
    { date: "2026-12-02", text: "Panel “Mago de Oz” pasa al puerto <b>8090</b> (MCP for Unity usa el 8080)." },
    { date: "2026-12-02", text: "Prototipo sin asmdefs por ahora (todo en Assembly-CSharp) para no complicar." }
  ]
});
