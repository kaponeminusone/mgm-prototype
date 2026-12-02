using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace MM
{
    /// <summary>
    /// Máquina de estados de la sesión (S0–S10) con pantallas UI Toolkit construidas en código (grey-box con la paleta).
    /// Los controles quedan dentro de la franja de alcance del perfil de pantalla activo.
    /// Entradas: toque/ratón (botones), teclado, eventos de visión y del panel de operador.
    /// </summary>
    public class SessionFlow : MonoBehaviour
    {
        public enum S { Attract, Language, Choose, Consent, Position, Live, Countdown, Review, Deliver, Survey, Goodbye }

        public enum Exp { Party, Story, Outfit, Iguana }

        public S State { get; private set; } = S.Attract;
        public Exp Experience { get; private set; } = Exp.Party;
        public event Action<S> OnState;

        static readonly Color Mag = new Color(0.84f, 0.14f, 0.43f), Yel = new Color(0.96f, 0.76f, 0.26f),
            Tur = new Color(0.12f, 0.65f, 0.63f), Ink = new Color(0.09f, 0.11f, 0.13f), Cream = new Color(1f, 0.96f, 0.86f),
            Coral = new Color(0.97f, 0.60f, 0.55f), Aqua = new Color(0.45f, 0.78f, 0.82f), Ink2 = new Color(0.23f, 0.25f, 0.35f);

        KioskConfig _cfg;
        VisionClient _vis;
        Companion _companion;
        PhotoBooth _photo;
        CartagenaFrame _frame;
        StoryDirector _story;
        Garment _garment;
        PaperPortal _portal;
        PopupBook _book;
        VueltiaoHat _hat;
        AttractScene[] _scenes;
        int _sceneIdx = -1;
        AttractScene Scene => _sceneIdx >= 0 ? _scenes[_sceneIdx] : null;
        float _hatPhaseT = -1;
        VisualElement _audioIcon;
        LanguagePennants _pennants;
        GuideSilhouette _ghost;
        AccordionCard _acc;
        PetalShutter _shutter;
        readonly List<HoldButton> _holds = new List<HoldButton>();
        VisualElement _pola, _tray;
        readonly List<Button> _chips = new List<Button>();
        float _flipT = -1, _pickT = -1, _ghostDoneT = -1;
        int _pickIdx = -1;
        Vector3 _lastNose;
        /// <summary>Esqueleto (para convertir puntos del cuerpo a mundo): lo asigna KioskApp.</summary>
        public SkeletonOverlay Skeleton { get; set; }
        VisualElement _handRing, _photoHint;
        float _raiseT;
        VisualElement _cloud;
        Label _cloudTitle, _cloudSub;
        VisualElement _root, _screen, _controls, _top, _side;
        int _sideIdx = -2;
        bool _frameWanted = true;
        string _lang = "es";
        bool _consent;
        int _retakes;
        float _stateT, _idleT, _fade;
        Texture2D _photoTex;
        readonly List<float> _survey = new List<float>();

        public void Init(KioskConfig cfg, VisionClient vis, Companion companion, PhotoBooth photo, CartagenaFrame frame,
            StoryDirector story, Garment garment, PaperPortal portal, PopupBook book, VueltiaoHat hat, AttractScene[] scenes)
        {
            _hat = hat; _scenes = scenes;
            _pennants = new GameObject("Banderines").AddComponent<LanguagePennants>(); _pennants.Init(KioskApp.Feed);
            _pennants.OnPick += l => { if (State == S.Language) { _lang = l; Next(); } };
            _ghost = new GameObject("Silueta").AddComponent<GuideSilhouette>(); _ghost.Init(KioskApp.Feed);
            _acc = new GameObject("Acordeon").AddComponent<AccordionCard>(); _acc.Init(KioskApp.Feed);
            _shutter = new GameObject("Obturador").AddComponent<PetalShutter>(); _shutter.Init(KioskApp.Feed);
            photo.Shutter = _shutter;
            story.Finished += () => { if (Experience == Exp.Iguana && State == S.Live) { _hatPhaseT = 0; Build(); } };
            _cfg = cfg; _vis = vis; _companion = companion; _photo = photo; _frame = frame; _story = story; _garment = garment;
            _portal = portal; _book = book;
            _book.OnChanged += i => UpdateCloud(i);
            _book.OnChoose += i => { if (State == S.Choose) Choose((Exp)i); };
            // Entrada de UI: en Linux/X11 (HP, sin escritorio) el táctil solo llega por la entrada clásica de Unity
            // (Input.touches / Input.mousePosition); el Input System no recibe nada. Por eso el EventSystem usa el
            // módulo clásico, que funciona igual con ratón en Windows.
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_LEGACY_INPUT_MANAGER
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#else
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#endif
            }
            var go = new GameObject("UI");
            go.SetActive(false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = Resources.Load<PanelSettings>("UI/MMPanel");
            go.SetActive(true);
            _root = doc.rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1;
            _root.style.unityFontDefinition = Medium;
            // ¿llegan los punteros a UI Toolkit? (si no, TouchFallback hace el clic a mano)
            _root.RegisterCallback<PointerDownEvent>(e =>
            {
                _uiDownFrame = Time.frameCount;
                if (InputDebug) Debug.Log($"[MM][ui] pointerdown {e.position} → {(e.target as VisualElement)?.GetType().Name}");
            }, TrickleDown.TrickleDown);
            _photo.OnPhoto += path => { LoadPhoto(path); Go(S.Review); };
            _vis.OnEvent += OnVisionEvent;
            Go(S.Attract);
        }

        // ---------------- textos ----------------
        string T(string es, string en) => _lang == "en" ? en : es;

        // ---------------- transiciones ----------------
        public void Go(S s)
        {
            State = s;
            _stateT = 0;
            _advanceAt = -1;
            _idleT = 0;
            _fade = 0;
            Build();
            switch (s)
            {
                case S.Attract: _consent = true; _retakes = 0; _lang = "es"; Experience = Exp.Party; break;
                case S.Live: if (Experience == Exp.Party && !_companion.Visible) _companion.Summon(); break;
                case S.Countdown: _photo.StartCountdown(); break;
                case S.Goodbye: _companion.Dismiss(); break;
            }
            ApplyExperience(s);
            OnState?.Invoke(s);
            Debug.Log($"[MM] estado: {s} · {Experience}");
        }

        /// <summary>Enciende o apaga lo propio de cada experiencia según el estado.</summary>
        void ApplyExperience(S s)
        {
            bool live = s == S.Live || s == S.Countdown || s == S.Review;
            _photo.WithCompanion = Experience == Exp.Party || Experience == Exp.Iguana;
            bool party = Experience == Exp.Party && live;
            _companion.AutoSummon = party;
            _companion.FloorY = Experience == Exp.Iguana && live ? -6.2f : -8.2f;
            if (!party && !(Experience == Exp.Iguana && live)) _companion.Dismiss();

            // historias: "Viaje a 1741" e "Iguanas y vueltiao" corren en vivo (y la de 1741 sigue en la cuenta)
            bool storyExp = Experience == Exp.Story || Experience == Exp.Iguana;
            bool story = storyExp && (s == S.Live || s == S.Countdown);
            if (story && !_story.Playing && _story.Index < 0 && s == S.Live && _hatPhaseT < 0)
                _story.Play(Experience == Exp.Iguana ? StoryDirector.Iguanas : StoryDirector.Siege, _lang);
            else if (!story && _story.Index >= 0) _story.Stop();
            if (!(Experience == Exp.Iguana && live)) { if (_hat.State != VueltiaoHat.St.Hidden) _hat.Hide(); }
            if (s != S.Live && s != S.Countdown) _hatPhaseT = -1;

            // portal de papel al recibir y al despedir; libro pop-up para elegir; marco de fiesta solo en la experiencia
            // escena de bienvenida (C1–C4): rota en cada atracción y vuelve en la despedida; al avanzar se dispersa
            _portal.Hide();
            if (s == S.Attract)
            {
                Scene?.HideNow();
                _sceneIdx = _cfg.attractScene >= 0 ? _cfg.attractScene % _scenes.Length : (_sceneIdx + 1) % _scenes.Length;
                Scene.Show();
                Debug.Log($"[MM] escena de bienvenida: {Scene.Name}");
            }
            else if (s == S.Goodbye) { if (Scene != null && !Scene.Visible) Scene.Show(); }
            else if (Scene != null && Scene.Visible) Scene.Disperse();
            if (s == S.Choose) { if (!_book.Visible) _book.Show((int)Experience); } else if (_book.Visible) _book.Hide();
            if (s == S.Language) _pennants.Show(); else _pennants.Hide();
            if (s == S.Position) { _ghost.Show(); _ghostDoneT = -1; } else _ghost.Hide();
            bool frame = _frameWanted && !storyExp && live;
            if (frame != _frame.Visible) _frame.SetVisible(frame);

            // Traje de época: puesto desde que empieza en vivo hasta revisar la foto
            bool outfit = Experience == Exp.Outfit && (s == S.Live || s == S.Countdown || s == S.Review);
            if (outfit != _garment.Active) _garment.SetActive(outfit);
        }

        void Choose(Exp e)
        {
            if (_acc.gameObject.activeSelf) return;
            Experience = e;
            _book.Hide();
            _root.style.display = DisplayStyle.None;   // la tarjeta del acordeón ocupa la pantalla
            string key = e == Exp.Party ? "party" : e == Exp.Story ? "story" : e == Exp.Outfit ? "outfit" : "iguana";
            _acc.Play(key, _lang, () => { _root.style.display = DisplayStyle.Flex; Next(); });
            return;
        }

        public void Next()
        {
            switch (State)
            {
                case S.Attract: Go(S.Language); break;
                case S.Language: Go(S.Choose); break;
                case S.Choose: Go(S.Position); break;
                case S.Consent: Go(S.Position); break;
                case S.Position: Go(S.Live); break;
                case S.Live: Go(_consent ? S.Countdown : S.Goodbye); break;
                case S.Review: Go(S.Deliver); break;
                case S.Deliver: Go(S.Survey); break;
                case S.Survey: Go(S.Goodbye); break;
                case S.Goodbye: Go(S.Attract); break;
            }
        }

        public void Back()
        {
            switch (State)
            {
                case S.Choose: Go(S.Language); break;
                case S.Consent: Go(S.Choose); break;
                case S.Position: Go(S.Choose); break;
                case S.Live: Go(S.Position); break;
                default: Go(S.Attract); break;
            }
        }

        void OnVisionEvent(string e)
        {
            if (e == "presence.enter" && State == S.Attract) Build(); // cambia la invitación
            if (State == S.Position && e == "zone.pose" && _stateT > 1.5f) Go(S.Live);
            if (e.StartsWith("op.")) Operator(e.Substring(3));
        }

        /// <summary>Órdenes del panel “Mago de Oz”.</summary>
        public void Operator(string cmd)
        {
            switch (cmd)
            {
                case "next": Next(); break;
                case "back": Back(); break;
                case "reset": Go(S.Attract); break;
                case "photo": if (State == S.Live || State == S.Position) Go(S.Countdown); break;
                case "summon": _companion.Summon(); break;
                case "dismiss": _companion.Dismiss(); break;
                case "pet": _companion.Pet(); break;
                case "book.next": _book.Turn(1); break;
                case "hat.toggle": _hat.Toggle(); break;
                case "lang.es": _pennants.Pick(0); break;
                case "lang.en": _pennants.Pick(1); break;
                case "photo.ok": if (State == S.Review && _flipT < 0) _flipT = 0; break;
                case "survey.1": case "survey.2": case "survey.3": case "survey.4":
                    if (State == S.Survey && _pickIdx < 0 && _chips.Count == 4) { _pickIdx = cmd[7] - '1'; _pickT = 0; _survey.Add(_pickIdx + 1); } break;
                case "scene.next": if (State == S.Attract) { _cfg.attractScene = -1; Go(S.Attract); } break;
                case "book.prev": _book.Turn(-1); break;
                case "book.choose": if (State == S.Choose) Choose((Exp)_book.Index); break;
                default:
                    if (cmd.StartsWith("go.") && Enum.TryParse(cmd.Substring(3), true, out S s)) Go(s);
                    else if (cmd.StartsWith("exp.") && Enum.TryParse(cmd.Substring(4), true, out Exp e))
                    {
                        // el operador salta directo a la experiencia (reinicia lo que estuviera corriendo)
                        if (State == S.Live) { Experience = Exp.Party; ApplyExperience(S.Attract); }
                        Experience = e;
                        Go(S.Live);
                    }
                    break;
            }
        }

        public static bool InputDebug;
        float _advanceAt = -1;
        static FontDefinition _semi, _medium;
        static FontDefinition SemiBold => _semi.font != null ? _semi : (_semi = FontDefinition.FromFont(Resources.Load<Font>("Fonts/Fredoka-SemiBold")));
        static FontDefinition Medium => _medium.font != null ? _medium : (_medium = FontDefinition.FromFont(Resources.Load<Font>("Fonts/Fredoka-Medium")));
        public void SetFrameAllowed(bool on) { _frameWanted = on; ApplyExperience(State); }
        int _uiDownFrame = -10, _pressFrame = -10;
        Vector2 _pressPos;

        /// <summary>
        /// Respaldo de entrada: en Linux/X11 los toques llegan a Unity (Input.touches) pero no siempre a UI Toolkit.
        /// Si hubo un toque y UI Toolkit no vio el puntero en ese mismo cuadro o el siguiente, se busca el botón bajo
        /// el dedo (panel.Pick) y se activa con un evento de "enviar", que es lo que hace un clic.
        /// </summary>
        void TouchFallback()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            bool began = Input.GetMouseButtonDown(0);
            Vector2 pos = Input.mousePosition;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began) { began = true; pos = t.position; break; }
            }
            if (began) { _pressFrame = Time.frameCount; _pressPos = pos; }
            if (_pressFrame == Time.frameCount - 2 && _uiDownFrame < _pressFrame && _root?.panel != null)
            {
                var pp = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(_pressPos.x, Screen.height - _pressPos.y));
                var ve = _root.panel.Pick(pp);
                while (ve != null && !(ve is Button)) ve = ve.parent;
                if (InputDebug) Debug.Log($"[MM][ui] respaldo: toque {_pressPos} → panel {pp} → {(ve != null ? ((Button)ve).text : "nada")}");
                if (ve is Button b && b.enabledInHierarchy && b.userData is Action act) act();
            }
#endif
        }

        void Update()
        {
            TouchFallback();
            float dt = Time.unscaledDeltaTime;
            _stateT += dt;
            _fade = Mathf.MoveTowards(_fade, 1f, dt * 4f);
            if (_screen != null) _screen.style.opacity = _fade;

            bool present = _vis.Connected && _vis.Latest != null && _vis.Latest.presence;
            _idleT = present || Pointer() ? 0 : _idleT + dt;
            if (State != S.Attract && State != S.Countdown && _idleT > 30f) Go(S.Attract);
            if (State == S.Goodbye && _stateT > 5f) Go(S.Attract);
            if (State == S.Deliver && _stateT > 30f) Go(S.Survey);

            if (State == S.Position) UpdatePosition(dt);
            UpdateHolds(dt);
            UpdateReviewAndSurvey(dt);
            if (State == S.Live) UpdateHandPhoto(dt);
            if (State == S.Live && (Experience == Exp.Story || Experience == Exp.Iguana)) UpdateStoryPanel();
            UpdateAudioIcon();
            if (State == S.Live && Experience == Exp.Iguana) UpdateHatPhase(dt);
            // en la atracción, cualquier toque: si la escena aún no se abrió, primero se abre (se ve su animación) y luego avanza
            if (State == S.Attract && PressBegan() && _stateT > 0.8f && _advanceAt < 0)
            {
                if (Scene != null && !Scene.Opened) { Scene.Engage(); _advanceAt = Time.unscaledTime + 1.8f; }
                else _advanceAt = Time.unscaledTime + 0.25f;
            }
            if (_advanceAt > 0 && Time.unscaledTime >= _advanceAt) { _advanceAt = -1; if (State == S.Attract) Next(); }
            if (_cloudFront != null && _cloudFront.panel != null)
            {
                float t = Time.unscaledTime;
                _cloudBack.style.translate = new Translate(-((t * 22f) % 2160f), Mathf.Sin(t * 0.7f) * 6f);
                _cloudFront.style.translate = new Translate(-((t * 40f + 700f) % 2160f), Mathf.Sin(t * 0.9f + 1f) * 4f);
            }
            var ring = _screen?.Q("ring");
            if (ring != null)
            {
                float k = (_stateT * 0.8f) % 1f;
                ring.style.scale = new Scale(Vector3.one * (0.7f + k * 0.6f));
                ring.style.opacity = 1f - k;
            }

            if (DebugHud.Pressed("n")) Next();
            if (DebugHud.Pressed("b")) Back();
        }

        static bool PressBegan()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0)) return true;
            for (int i = 0; i < Input.touchCount; i++) if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
#endif
            return false;
        }

        static bool Pointer()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0 || Input.GetMouseButton(0)) return true;
#endif
#if ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Pointer.current;
            if (p != null && p.press.isPressed) return true;
#endif
            return false;
        }

        // ---------------- construcción de pantallas ----------------
        void Build()
        {
            _root.Clear();
            _cloud = null; _cloudTitle = _cloudSub = null; _cloudBack = _cloudFront = null; _audioIcon = null;
            _holds.Clear(); _pola = null; _tray = null;
            _root.style.display = DisplayStyle.Flex;
            _screen = new VisualElement { pickingMode = PickingMode.Ignore };
            _screen.style.position = Position.Absolute;
            _screen.style.left = 0; _screen.style.right = 0; _screen.style.top = 0; _screen.style.bottom = 0;
            _screen.style.opacity = 0;
            _root.Add(_screen);

            // zona superior (solo lectura) y zona de controles (franja de alcance)
            var p = _cfg.Profile;
            float H = p.HeightCm;
            float bandTop = Mathf.Clamp((H - (p.reachMaxCm - p.bottomEdgeCm)) / H * 1920f, 300, 1500);
            float bandBot = Mathf.Clamp((H - (p.reachMinCm - p.bottomEdgeCm)) / H * 1920f, bandTop + 300, 1880);
            _bandTop = bandTop; _bandBot = bandBot;
            _top = Box(Position.Absolute);
            _top.style.top = 250; _top.style.left = 60; _top.style.right = 60;
            _top.style.alignItems = Align.Center;
            _top.pickingMode = PickingMode.Ignore;
            _screen.Add(_top);
            _controls = Box(Position.Absolute);
            _controls.style.top = bandTop; _controls.style.height = bandBot - bandTop;
            _controls.style.left = 70; _controls.style.right = 70;
            _controls.style.justifyContent = Justify.Center;
            _controls.style.alignItems = Align.Stretch;
            _controls.pickingMode = PickingMode.Ignore;
            _screen.Add(_controls);

            bool present = _vis.Connected && _vis.Latest != null && _vis.Latest.presence;
            switch (State)
            {
                case S.Attract:
                    Cloud("Espejo Mágico", present ? "¡Hola! Toca para empezar" : "Acércate · Come closer");
                    break;
                case S.Language:
                    break;   // H1: banderines de papel colgados (LanguagePennants); tocar uno y el otro cae
                case S.Choose:
                    Cloud("", "");
                    UpdateCloud(_book.Index);
                    // flechas de vidrio a los lados del libro y una pista mínima
                    for (int d = -1; d <= 1; d += 2)
                    {
                        int dir = d;
                        var arrow = Button(dir < 0 ? "‹" : "›", Color.white, () => _book.Turn(dir));
                        arrow.style.position = Position.Absolute;
                        arrow.style.width = 120; arrow.style.height = 120; arrow.style.fontSize = 80;
                        arrow.style.top = 1330;
                        if (dir < 0) arrow.style.left = 24; else arrow.style.right = 24;
                        Round(arrow, 60);
                        _screen.Add(arrow);
                    }
                    var hint = new Label(T("desliza para ver · toca el libro para elegir", "swipe to browse · tap the book to choose"));
                    hint.style.position = Position.Absolute;
                    hint.style.bottom = 14; hint.style.left = 0; hint.style.right = 0;
                    hint.style.unityTextAlign = TextAnchor.MiddleCenter;
                    hint.style.fontSize = 36; hint.style.color = Color.white;
                    hint.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 6, color = new Color(0, 0, 0, 0.6f) };
                    hint.pickingMode = PickingMode.Ignore;
                    _screen.Add(hint);
                    var back = BackButton();
                    back.style.position = Position.Absolute;
                    back.style.top = 40; back.style.left = 30; back.style.width = 120;
                    back.text = "‹";
                    _screen.Add(back);
                    break;
                case S.Consent:
                    Cloud(T("¿Una foto?", "A photo?"), T("Es solo para ti: te la llevas con un QR y se borra en 24 h", "Only for you: take it with a QR; deleted in 24 h"));
                    Rail(T("Solo jugar", "Just play"), Aqua, () => { _consent = false; Next(); }, right: false, slot: 1);
                    Rail(T("Sí, foto", "Yes, photo"), Coral, () => { _consent = true; Next(); }, right: true, slot: 1);
                    CornerBack();
                    break;
                case S.Position:
                    // E3/H3: silueta guía sutil que se colorea desde el contorno al quedarse quieto en el sitio
                    Cloud(T("3 pasos atrás", "3 steps back"), T("Párate dentro de la silueta", "Stand inside the silhouette"));
                    Rail(T("Listo", "Ready"), Coral, Next, right: true, slot: 1);
                    CornerBack();
                    break;
                case S.Live:
                    switch (Experience)
                    {
                        case Exp.Party: Chip(T("acaricia a la iguana", "pet the iguana")); break;
                        case Exp.Story: BuildStoryPanel(); break;
                        case Exp.Iguana:
                            if (_hatPhaseT < 0) BuildStoryPanel();
                            else Chip(_hatPhaseT >= 1000f ? T("¡Posa con tu sombrero!", "Pose with your hat!")
                                                           : T("quítatelo con la mano · súbelo para ponértelo", "take it off with your hand · raise it to put it on"));
                            break;
                        case Exp.Outfit: Chip(T("muévete: el traje te sigue", "move: the outfit follows you")); break;
                    }
                    // foto con una seña: levantar la mano 1 s (anillo que sigue a la mano); respaldo: mantener la cámara
                    _photoHint = new Label(T("levanta la mano para la foto", "raise your hand for a photo")) { pickingMode = PickingMode.Ignore };
                    _photoHint.style.position = Position.Absolute; _photoHint.style.left = 0; _photoHint.style.right = 0; _photoHint.style.top = 1450;
                    _photoHint.style.unityTextAlign = TextAnchor.MiddleCenter; _photoHint.style.fontSize = 36; _photoHint.style.color = Color.white;
                    _photoHint.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 8, color = new Color(0, 0, 0, 0.6f) };
                    _screen.Add(_photoHint);
                    _handRing = new VisualElement { pickingMode = PickingMode.Ignore };
                    _handRing.style.position = Position.Absolute; _handRing.style.width = 170; _handRing.style.height = 170;
                    _handRing.generateVisualContent += DrawHandRing;
                    _screen.Add(_handRing);
                    var cam = Hold("camera", new Color(1, 1, 1, 0.5f), 140, 0.8f, () => Go(S.Countdown));
                    cam.style.right = 40; cam.style.top = _bandBot - 140;
                    _raiseT = 0;
                    // E2: salir manteniendo presionada la ✕ (pequeña, arriba a la derecha)
                    var exit = Hold("x", new Color(1, 1, 1, 0.5f), 116, 1f, () => Go(S.Goodbye));
                    exit.style.top = 40; exit.style.right = 40;
                    break;
                case S.Countdown:
                    break;
                case S.Review:
                    BuildPolaroid(back: false);
                    // fichas: repetir (tocar) y ¡me gusta! (mantener presionado, B1)
                    if (_retakes < 2)
                    {
                        var redo = new Button(() => { _retakes++; Go(S.Countdown); }) { text = "" };
                        redo.userData = (Action)(() => { _retakes++; Go(S.Countdown); });
                        Token(redo, new Color(0.96f, 0.84f, 0.88f), 210);
                        redo.Add(new IconElement("redo", 96, Ink2));
                        redo.style.left = 220; redo.style.top = 1480;
                        _screen.Add(redo);
                    }
                    var yes = Hold("check", new Color(0.80f, 0.93f, 0.85f), 210, 1.1f, () =>
                    {
                        if (Camera.main != null) _frame.Burst(Camera.main.ScreenToWorldPoint(new Vector3(Screen.width * 0.64f, Screen.height * 0.18f, 5)), 40);
                        _flipT = 0;   // la polaroid se voltea y pasa a la tarjeta para compartir
                    });
                    yes.style.left = 600; yes.style.top = 1480;
                    break;
                case S.Deliver:
                    BuildPolaroid(back: true);
                    var done = Rail(T("Listo", "Done"), Coral, Next, right: false, slot: 2);
                    done.style.top = 1500; done.style.left = 60;
                    break;
                case S.Survey:
                    BuildSurvey();
                    break;
                case S.Goodbye:
                    Cloud(T("¡Gracias!", "Thank you!"), T("Busca la iguana en el Parque del Centenario", "Find the iguanas at Centenario Park"));
                    break;
            }
        }

        /// <summary>Icono de audio sonando (E2): cuatro barritas coral que bailan, pequeño, arriba a la derecha.</summary>
        void UpdateAudioIcon()
        {
            bool on = _story != null && _story.Speaking && State == S.Live;
            if (on && (_audioIcon == null || _audioIcon.panel == null))
            {
                _audioIcon = new VisualElement { pickingMode = PickingMode.Ignore };
                _audioIcon.style.position = Position.Absolute;
                _audioIcon.style.top = 76; _audioIcon.style.right = 190; _audioIcon.style.height = 44;
                _audioIcon.style.flexDirection = FlexDirection.Row; _audioIcon.style.alignItems = Align.FlexEnd;
                for (int i = 0; i < 4; i++)
                {
                    var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                    bar.style.width = 9; bar.style.marginLeft = 5; bar.style.height = 20;
                    bar.style.backgroundColor = Coral;
                    Round(bar, 4);
                    _audioIcon.Add(bar);
                }
                _screen.Add(_audioIcon);
            }
            if (_audioIcon == null || _audioIcon.panel == null) return;
            _audioIcon.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < 4; i++)
                _audioIcon[i].style.height = 12 + 30 * Mathf.Abs(Mathf.Sin(t * (5.3f + i * 1.7f) + i));
        }

        /// <summary>
        /// Después de la historia de las iguanas: la persona juega con el sombrero (quitar/poner con la mano o tocándolo).
        /// Al volver a ponérselo (o a los 15 s) se pide posar y, si aceptó la foto, empieza la cuenta.
        /// </summary>
        void UpdateHatPhase(float dt)
        {
            if (PressBegan() && Camera.main != null)
            {
#if ENABLE_LEGACY_INPUT_MANAGER
                var w = Camera.main.ScreenToWorldPoint(Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition);
                _hat.TryTap(w);
#endif
            }
            if (_hatPhaseT < 0) return;
            float before = _hatPhaseT;
            _hatPhaseT += dt;
            bool rewore = _hat.TimesPutOn >= 2;
            if (rewore && before < 900f) { _hatPhaseT = 1000f; Build(); return; }   // pasa a "¡Posa!"
            if (!rewore && _hatPhaseT > 15f && before <= 15f) { _hatPhaseT = 1000f; Build(); return; }
            if (_hatPhaseT >= 1002.5f && before < 1002.5f && _consent) Go(S.Countdown);
        }

        // ---------------- piezas de la galería (B1, E2, E3/H3, F3, F4, G1) ----------------
        HoldButton Hold(string icon, Color bg, float size, float duration, Action done)
        {
            var h = new HoldButton(icon, bg, size, duration, done);
            _holds.Add(h);
            _screen.Add(h);
            return h;
        }

        static void Token(VisualElement b, Color bg, float size)
        {
            b.style.position = Position.Absolute;
            b.style.width = size; b.style.height = size;
            b.style.backgroundColor = bg;
            b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = size / 2;
            b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
        }

        Vector2 PointerPanel(out bool down)
        {
            down = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector2 sp = Input.mousePosition;
            if (Input.touchCount > 0) { sp = Input.GetTouch(0).position; down = true; }
            else down = Input.GetMouseButton(0);
            if (_root?.panel == null) return Vector2.zero;
            return RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(sp.x, Screen.height - sp.y));
#else
            return Vector2.zero;
#endif
        }

        void UpdateHolds(float dt)
        {
            if (_holds.Count == 0) return;
            var pp = PointerPanel(out bool down);
            var picked = down && _root.panel != null ? _root.panel.Pick(pp) : null;
            foreach (var h in _holds)
            {
                if (h.panel == null) continue;
                bool over = false;
                for (var e = picked; e != null; e = e.parent) if (e == h) { over = true; break; }
                if (!over && down && h.worldBound.Contains(pp)) over = true;
                h.Tick(over, dt);
            }
        }

        void DrawHandRing(MeshGenerationContext ctx)
        {
            if (_raiseT <= 0) return;
            float s = _handRing.contentRect.width;
            var p = ctx.painter2D;
            p.lineWidth = 12; p.lineCap = LineCap.Round;
            p.strokeColor = new Color(1, 1, 1, 0.35f);
            p.BeginPath(); p.Arc(new Vector2(s / 2, s / 2), s * 0.42f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            p.strokeColor = Color.white;
            p.BeginPath(); p.Arc(new Vector2(s / 2, s / 2), s * 0.42f, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * Mathf.Clamp01(_raiseT))); p.Stroke();
        }

        /// <summary>
        /// Foto con una seña: una mano por encima de la cabeza durante 1 s. No interrumpe una historia que se está
        /// narrando; en la de las iguanas la cuenta la inicia el "¡Posa!".
        /// </summary>
        void UpdateHandPhoto(float dt)
        {
            bool storyRunning = (Experience == Exp.Story || Experience == Exp.Iguana) && _story.Playing;
            bool allowed = !storyRunning && !(Experience == Exp.Iguana && _hatPhaseT >= 0 && _hatPhaseT < 1000f);
            if (_photoHint != null) _photoHint.style.display = allowed ? DisplayStyle.Flex : DisplayStyle.None;
            var r = _vis.Latest;
            int hand = -1;
            if (allowed && _vis.Connected && r != null && r.HasPose && Skeleton != null)
            {
                float shoulder = Mathf.Abs(r.P(11).x - r.P(12).x);
                foreach (int w in new[] { 15, 16 })
                    if (r.Vis(w) > 0.5f && r.P(w).y < r.P(0).y - shoulder * 0.25f) { hand = w; break; }
            }
            _raiseT = hand >= 0 ? _raiseT + dt : Mathf.Max(0, _raiseT - dt * 2f);
            if (_handRing != null && _handRing.panel != null)
            {
                if (hand >= 0 && Camera.main != null)
                {
                    var wp = Skeleton.ToWorld(r.P(hand));
                    var sp = Camera.main.WorldToScreenPoint(wp);
                    var pp = RuntimePanelUtils.ScreenToPanel(_handRing.panel, new Vector2(sp.x, Screen.height - sp.y));
                    _handRing.style.left = pp.x - 85; _handRing.style.top = pp.y - 85;
                }
                _handRing.MarkDirtyRepaint();
            }
            if (_raiseT >= 1f) { _raiseT = 0; Go(S.Countdown); }
        }

        /// <summary>E3/H3: en el sitio (distancia correcta) y quieto → la silueta se colorea; completa → empieza.</summary>
        void UpdatePosition(float dt)
        {
            var r = _vis.Latest;
            bool inPlace = false;
            if (_vis.Connected && r != null && r.presence && r.HasPose)
            {
                var nose = new Vector3(r.P(0).x, r.P(0).y, 0);
                bool still = Vector3.Distance(nose, _lastNose) < 0.025f;
                _lastNose = Vector3.Lerp(_lastNose, nose, 0.5f);
                bool far = r.dist_m <= 0 || (r.dist_m > 1.2f && r.dist_m < 2.6f);
                inPlace = still && far;
            }
            _ghost.Feed01(inPlace, dt);
            if (_ghost.Complete && _ghostDoneT < 0) _ghostDoneT = 0;
            if (_ghostDoneT >= 0) { _ghostDoneT += dt; if (_ghostDoneT > 0.6f) { _ghostDoneT = -1; Next(); } }
        }

        /// <summary>F3: polaroid grande colgada de un cordel con pinza; F4: al voltearse es una tarjeta para compartir.</summary>
        void BuildPolaroid(bool back)
        {
            _screen.Add(new CordElement());
            _pola = new VisualElement { pickingMode = PickingMode.Ignore };
            _pola.style.position = Position.Absolute;
            _pola.style.left = 150; _pola.style.top = 200; _pola.style.width = 780; _pola.style.height = 1080;
            var cardTex = Resources.Load<Texture2D>("Paper/ui_card");
            _pola.style.backgroundImage = new StyleBackground(cardTex);
            _pola.style.unitySliceLeft = _pola.style.unitySliceRight = 70;
            _pola.style.unitySliceTop = 70; _pola.style.unitySliceBottom = 90;
            _pola.style.paddingLeft = _pola.style.paddingRight = 70; _pola.style.paddingTop = 72;
            _pola.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0);
            if (!back)
            {
                var img = new Image { image = _photoTex, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
                img.style.height = 820;
                _pola.Add(img);
                var cap = new Label("Cartagena · 2026") { pickingMode = PickingMode.Ignore };
                cap.style.unityTextAlign = TextAnchor.MiddleCenter; cap.style.fontSize = 46; cap.style.marginTop = 30;
                cap.style.color = new Color(0.42f, 0.35f, 0.40f);
                _pola.Add(cap);
                _pola.style.translate = new Translate(0, -1400);
            }
            else
            {
                // tarjeta tipo Instagram con el toque de cartón: todo cabe dentro (ancho útil 640) y el QR real va en el marco
                _pola.style.paddingTop = 64;
                var head = new VisualElement { pickingMode = PickingMode.Ignore };
                head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; head.style.height = 76; head.style.marginBottom = 14;
                var av = new VisualElement { pickingMode = PickingMode.Ignore };
                av.style.width = 64; av.style.height = 64; av.style.backgroundColor = Coral; Round(av, 32);
                av.style.borderTopWidth = av.style.borderBottomWidth = av.style.borderLeftWidth = av.style.borderRightWidth = 4;
                av.style.borderTopColor = av.style.borderBottomColor = av.style.borderLeftColor = av.style.borderRightColor = Color.white;
                head.Add(av);
                var names = new VisualElement { pickingMode = PickingMode.Ignore }; names.style.marginLeft = 16; names.style.width = 540;
                var n1 = new Label("espejomagico") { pickingMode = PickingMode.Ignore }; n1.style.fontSize = 32; n1.style.unityFontDefinition = SemiBold; n1.style.color = Ink2;
                var n2 = new Label("Cartagena de Indias") { pickingMode = PickingMode.Ignore }; n2.style.fontSize = 24; n2.style.color = new Color(Ink2.r, Ink2.g, Ink2.b, 0.7f);
                names.Add(n1); names.Add(n2); head.Add(names);
                _pola.Add(head);
                var img = new Image { image = _photoTex, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
                img.style.width = 640; img.style.height = 640; Round(img, 10);
                _pola.Add(img);
                var foot = new VisualElement { pickingMode = PickingMode.Ignore };
                foot.style.flexDirection = FlexDirection.Row; foot.style.marginTop = 16; foot.style.width = 640; foot.style.height = 190;
                var left = new VisualElement { pickingMode = PickingMode.Ignore }; left.style.width = 440;
                var acts = new VisualElement { pickingMode = PickingMode.Ignore };
                acts.style.flexDirection = FlexDirection.Row;
                acts.Add(new IconElement("heart", 58, Coral));
                var c2 = new IconElement("comment", 58, Ink2); c2.style.marginLeft = 18; acts.Add(c2);
                var c3 = new IconElement("share", 58, Ink2); c3.style.marginLeft = 18; acts.Add(c3);
                left.Add(acts);
                var tag = new Label("#EspejoMágico  #Cartagena") { pickingMode = PickingMode.Ignore };
                tag.style.fontSize = 28; tag.style.color = Ink2; tag.style.marginTop = 12; tag.style.whiteSpace = WhiteSpace.Normal; tag.style.width = 430;
                left.Add(tag);
                var note = new Label(T("escanea para descargarla\nse borra en 24 horas", "scan to download\ndeleted in 24 hours")) { pickingMode = PickingMode.Ignore };
                note.style.fontSize = 22; note.style.color = new Color(Ink2.r, Ink2.g, Ink2.b, 0.65f); note.style.marginTop = 8;
                note.style.whiteSpace = WhiteSpace.Normal; note.style.width = 430;
                left.Add(note);
                foot.Add(left);
                string url = PhotoServer.Instance != null && PhotoBooth.LastPhoto != null ? PhotoServer.Instance.UrlFor(PhotoBooth.LastPhoto) : "https://espejomagico.local";
                var qr = new QrElement(url, 190);
                qr.style.marginLeft = 10;
                foot.Add(qr);
                _pola.Add(foot);
                Debug.Log($"[MM] QR de descarga: {url}");
                _pola.style.scale = new Scale(new Vector3(0, 1, 1));
            }
            var clip = new VisualElement { pickingMode = PickingMode.Ignore };
            clip.style.position = Position.Absolute; clip.style.left = 390 - 54; clip.style.top = -70;
            clip.style.width = 108; clip.style.height = 135;
            clip.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Paper/ui_clip"));
            _pola.Add(clip);
            _screen.Add(_pola);
            _flipT = -1;
        }

        /// <summary>G1: bandeja de vidrio con cuatro fichas de caras; la elegida salta y suelta corazones. Sin nube.</summary>
        void BuildSurvey()
        {
            _chips.Clear(); _pickIdx = -1; _pickT = -1;
            var q = new Label(T("¿Qué tal te pareció?", "How did you like it?")) { pickingMode = PickingMode.Ignore };
            q.style.position = Position.Absolute; q.style.left = 0; q.style.right = 0; q.style.bottom = 440;
            q.style.unityTextAlign = TextAnchor.MiddleCenter; q.style.fontSize = 44; q.style.color = Color.white;
            q.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 8, color = new Color(0, 0, 0, 0.55f) };
            _screen.Add(q);
            _tray = new VisualElement();
            _tray.style.position = Position.Absolute;
            _tray.style.left = 56; _tray.style.right = 56; _tray.style.bottom = 112; _tray.style.height = 290;
            _tray.style.backgroundColor = new Color(1, 1, 1, 0.42f);
            Round(_tray, 120);
            _tray.style.borderTopWidth = 3; _tray.style.borderTopColor = new Color(1, 1, 1, 0.95f);
            _tray.style.borderLeftWidth = _tray.style.borderRightWidth = _tray.style.borderBottomWidth = 2;
            _tray.style.borderLeftColor = _tray.style.borderRightColor = _tray.style.borderBottomColor = new Color(1, 1, 1, 0.5f);
            _tray.style.flexDirection = FlexDirection.Row; _tray.style.justifyContent = Justify.SpaceAround; _tray.style.alignItems = Align.Center;
            _screen.Add(_tray);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                Action pick = () => { if (_pickIdx < 0) { _pickIdx = k; _pickT = 0; _survey.Add(k + 1); Debug.Log($"[MM] encuesta: {k + 1}"); } };
                var b = new Button(pick) { text = "", userData = pick };
                b.style.width = 200; b.style.height = 220;
                b.style.backgroundColor = Color.clear;
                b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
                b.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>($"Paper/ui_face_{i}"));
                _tray.Add(b);
                _chips.Add(b);
            }
        }

        void UpdateReviewAndSurvey(float dt)
        {
            float t = Time.unscaledTime;
            if (_pola != null && _pola.panel != null)
            {
                if (State == S.Review)
                {
                    // cae desde arriba (drop 1.7 s) y luego se mece colgada (sway 3.4 s)
                    float k = Mathf.Clamp01(_stateT / 1.7f);
                    float e = 1 - Mathf.Pow(1 - k, 3);
                    _pola.style.translate = new Translate(0, -1400 * (1 - e));
                    float rot = Mathf.Lerp(-8f, 0, e) + Mathf.Sin(t / 3.4f * Mathf.PI) * 2f * e;
                    _pola.style.rotate = new Rotate(rot);
                    if (_flipT >= 0)
                    {
                        _flipT += dt;
                        _pola.style.scale = new Scale(new Vector3(Mathf.Max(0, 1 - _flipT / 0.3f), 1, 1));
                        if (_flipT >= 0.3f) { _flipT = -1; Next(); }
                    }
                }
                else if (State == S.Deliver)
                {
                    float k = Mathf.Clamp01(_stateT / 0.35f);
                    _pola.style.scale = new Scale(new Vector3(k, 1, 1));
                    _pola.style.rotate = new Rotate(Mathf.Sin(t / 3.4f * Mathf.PI) * 1.5f);
                }
            }
            if (State == S.Survey && _pickIdx >= 0)
            {
                _pickT += dt;
                float e = Mathf.Clamp01(_pickT / 0.45f);
                for (int i = 0; i < _chips.Count; i++)
                {
                    var c = _chips[i];
                    if (i == _pickIdx) { c.style.translate = new Translate(0, -120 * e); c.style.scale = new Scale(Vector3.one * (1 + 0.3f * e)); c.style.rotate = new Rotate(360 * Mathf.Clamp01(_pickT / 0.7f)); }
                    else { c.style.scale = new Scale(Vector3.one * (1 - 0.18f * e)); c.style.opacity = 1 - 0.55f * e; }
                }
                if (_pickT < 0.6f && Mathf.FloorToInt(_pickT / 0.14f) != Mathf.FloorToInt((_pickT - dt) / 0.14f) && Camera.main != null)
                {
                    var wp = _chips[_pickIdx].worldBound.center;
                    var w = Camera.main.ScreenToWorldPoint(new Vector3(wp.x / 1080f * Screen.width, Screen.height - wp.y / 1920f * Screen.height, 5));
                    _frame.Hearts(w + new Vector3(0, 1.2f, 0), 1);
                }
                if (_pickT > 1.6f) { _pickIdx = -1; Next(); }
            }
        }

        // ---------------- piezas de diseño de espejo ----------------
        float _bandTop = 640, _bandBot = 1220;

        /// <summary>
        /// Botón en un riel lateral: pegado al borde, dentro de la franja de alcance (alto de mano), sin tapar el cuerpo.
        /// slot 0/1/2 = arriba/medio/abajo de la franja.
        /// </summary>
        Button Rail(string text, Color c, Action onClick, bool right, int slot, float width = 230, bool enabled = true)
        {
            var b = Button(text, c, onClick);
            b.style.position = Position.Absolute;
            b.style.width = width; b.style.height = 120; b.style.fontSize = 40;
            b.style.marginTop = b.style.marginBottom = 0;
            float y = Mathf.Lerp(_bandTop, _bandBot - 120, slot / 2f);
            b.style.top = y;
            if (right) b.style.right = 28; else b.style.left = 28;
            b.SetEnabled(enabled);
            if (!enabled) b.style.opacity = 0.35f;
            _screen.Add(b);
            return b;
        }

        void CornerBack()
        {
            var back = BackButton();
            back.style.position = Position.Absolute;
            back.style.top = 40; back.style.left = 30; back.style.width = 120;
            back.text = "‹";
            _screen.Add(back);
        }

        /// <summary>Chip de vidrio arriba con una pista corta (en vivo no hay nube para no distraer).</summary>
        void Chip(string text)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.position = Position.Absolute;
            l.style.top = 50; l.style.left = 160; l.style.right = 160;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.fontSize = 32; l.style.color = Ink2;
            l.style.backgroundColor = new Color(1, 1, 1, 0.6f);
            l.style.paddingTop = l.style.paddingBottom = 12; l.style.paddingLeft = l.style.paddingRight = 24;
            l.style.borderTopWidth = l.style.borderBottomWidth = l.style.borderLeftWidth = l.style.borderRightWidth = 2;
            l.style.borderTopColor = l.style.borderBottomColor = l.style.borderLeftColor = l.style.borderRightColor = new Color(1, 1, 1, 0.9f);
            Round(l, 40);
            _screen.Add(l);
        }

        // ---------------- Viaje a 1741: subtítulos completos en panel lateral ----------------
        void BuildStoryPanel()
        {
            // subtítulo de película: abajo, centrado, 1–2 líneas sobre una banda translúcida
            _side = new Label { pickingMode = PickingMode.Ignore };
            _side.style.position = Position.Absolute;
            _side.style.bottom = 36; _side.style.left = 80; _side.style.right = 80;
            _screen.Add(_side);
            _sideIdx = -2;
            UpdateStoryPanel();
        }

        void UpdateStoryPanel()
        {
            if (_side == null || _side.parent == null) return;
            int idx = _story.Playing ? _story.Index : -1;
            if (idx == _sideIdx) return;
            _sideIdx = idx;
            var l = (Label)_side;
            l.text = idx >= 0 ? _story.Text : "";
            l.style.fontSize = 44;
            l.style.color = Color.white;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.unityFontDefinition = SemiBold;
            l.style.backgroundColor = idx >= 0 ? new Color(0, 0, 0, 0.45f) : Color.clear;
            l.style.paddingTop = l.style.paddingBottom = 10; l.style.paddingLeft = l.style.paddingRight = 22;
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 4, color = new Color(0, 0, 0, 0.8f) };
            Round(l, 12);
        }

        void UpdateMeter()
        {
            var fill = _top?.Q("fill");
            if (fill == null) return;
            var r = _vis.Latest;
            float v = 0;
            if (_vis.Connected && r != null && r.presence && r.dist_m > 0) v = Mathf.InverseLerp(0.6f, 1.9f, r.dist_m);
            fill.style.width = Length.Percent(v * 100f);
            fill.style.backgroundColor = v >= 1f ? Tur : Yel;
        }

        void LoadPhoto(string path)
        {
            if (!File.Exists(path)) return;
            _photoTex ??= new Texture2D(2, 2);
            _photoTex.LoadImage(File.ReadAllBytes(path));
        }

        // ---------------- componentes ----------------
        static VisualElement Box(Position pos)
        {
            var v = new VisualElement();
            v.style.position = pos;
            return v;
        }

        static void Round(VisualElement v, float r)
        {
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;
        }

        void Title(string text, int size, Color c)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = c;
            l.style.unityFontDefinition = SemiBold;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 4), blurRadius = 8, color = new Color(0, 0, 0, 0.6f) };
            _top.Add(l);
        }

        void Sub(string text, int size, Color? c = null)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = c ?? Color.white;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginTop = 18;
            l.style.paddingLeft = l.style.paddingRight = 24;
            l.style.paddingTop = l.style.paddingBottom = 10;
            l.style.backgroundColor = new Color(0, 0, 0, 0.45f);
            Round(l, 18);
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 4, color = new Color(0, 0, 0, 0.5f) };
            _top.Add(l);
        }

        Button Button(string text, Color c, Action onClick)
        {
            // vidrio pastel: color aclarado y semitransparente, borde claro arriba y algo más oscuro abajo
            var b = new Button(() => onClick?.Invoke()) { text = text, userData = onClick };
            var glass = Color.Lerp(c, Color.white, 0.45f); glass.a = 0.78f;
            b.style.height = 140;
            b.style.marginTop = b.style.marginBottom = 14;
            b.style.fontSize = 50;
            b.style.unityFontDefinition = SemiBold;
            b.style.color = Ink2;
            b.style.backgroundColor = glass;
            b.style.borderTopWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 3;
            b.style.borderBottomWidth = 6;
            b.style.borderTopColor = b.style.borderLeftColor = b.style.borderRightColor = new Color(1, 1, 1, 0.9f);
            b.style.borderBottomColor = new Color(c.r * 0.75f, c.g * 0.75f, c.b * 0.75f, 0.6f);
            Round(b, 70);
            b.RegisterCallback<PointerDownEvent>(_ => b.style.scale = new Scale(Vector3.one * 0.96f), TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => b.style.scale = new Scale(Vector3.one));
            return b;
        }

        VisualElement _cloudBack, _cloudFront;

        /// <summary>
        /// Nubes de papel a todo lo ancho arriba: dos franjas que se desplazan sin parar (la de atrás más lenta, paralaje)
        /// y el texto encima, sobre la franja crema para que contraste.
        /// </summary>
        void Cloud(string title, string sub)
        {
            _cloud = new VisualElement { pickingMode = PickingMode.Ignore };
            _cloud.style.position = Position.Absolute;
            _cloud.style.top = 0; _cloud.style.left = 0; _cloud.style.right = 0; _cloud.style.height = 500;
            _cloud.style.overflow = Overflow.Hidden;
            _cloudBack = Strip("Paper/cloud_band_back", 46);
            _cloudFront = Strip("Paper/cloud_band_front", 0);
            _cloud.Add(_cloudBack); _cloud.Add(_cloudFront);
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.style.position = Position.Absolute;
            text.style.top = 30; text.style.left = 60; text.style.right = 60; text.style.height = 230;
            text.style.justifyContent = Justify.Center; text.style.alignItems = Align.Center;
            _cloudTitle = new Label(title) { pickingMode = PickingMode.Ignore };
            _cloudTitle.style.fontSize = 76; _cloudTitle.style.unityFontDefinition = SemiBold; _cloudTitle.style.color = Ink2;
            _cloudSub = new Label(sub) { pickingMode = PickingMode.Ignore };
            _cloudSub.style.fontSize = 40; _cloudSub.style.color = new Color(Ink2.r, Ink2.g, Ink2.b, 0.78f);
            _cloudSub.style.marginTop = 4; _cloudSub.style.whiteSpace = WhiteSpace.Normal; _cloudSub.style.unityTextAlign = TextAnchor.MiddleCenter;
            text.Add(_cloudTitle); text.Add(_cloudSub);
            _cloud.Add(text);
            _screen.Add(_cloud);
        }

        VisualElement Strip(string tex, float top)
        {
            var t = Resources.Load<Texture2D>(tex);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute;
            row.style.top = top; row.style.left = 0; row.style.width = 4320; row.style.height = 460;
            row.style.flexDirection = FlexDirection.Row;
            for (int i = 0; i < 2; i++)
            {
                var c = new VisualElement { pickingMode = PickingMode.Ignore };
                c.style.width = 2160; c.style.height = 460;
                c.style.backgroundImage = new StyleBackground(t);
                row.Add(c);
            }
            return row;
        }

        static readonly string[,] ExpText =
        {
            { "Fiesta del Caribe", "Baila con la iguana y el confeti", "Caribbean Party", "Dance with the iguana and confetti" },
            { "Viaje a 1741", "La historia de Cartagena vuela hacia ti", "Journey to 1741", "Cartagena's history flies towards you" },
            { "Traje de época", "Vístete como en la Cartagena antigua", "Period outfit", "Dress like old Cartagena" },
            { "Iguanas y vueltiao", "Una sorpresa cae del árbol… y un sombrero para ti", "Iguanas & vueltiao", "A surprise falls from a tree… and a hat for you" },
        };

        void UpdateCloud(int i)
        {
            if (State != S.Choose || _cloudTitle == null) return;
            int o = _lang == "en" ? 2 : 0;
            _cloudTitle.text = ExpText[i, o];
            _cloudSub.text = ExpText[i, o + 1];
        }

        /// <summary>Anillo de vidrio que late abajo: invitación gestual a tocar, casi sin texto.</summary>
        void TapHint(string text)
        {
            var holder = new VisualElement { pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = 390; holder.style.top = 1380; holder.style.width = 300; holder.style.height = 300;
            holder.style.alignItems = Align.Center; holder.style.justifyContent = Justify.Center;
            var ring = new VisualElement { name = "ring", pickingMode = PickingMode.Ignore };
            ring.style.position = Position.Absolute;
            ring.style.width = 260; ring.style.height = 260;
            ring.style.borderTopWidth = ring.style.borderBottomWidth = ring.style.borderLeftWidth = ring.style.borderRightWidth = 6;
            ring.style.borderTopColor = ring.style.borderBottomColor = ring.style.borderLeftColor = ring.style.borderRightColor = new Color(1, 1, 1, 0.9f);
            Round(ring, 130);
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.style.width = 130; dot.style.height = 130;
            dot.style.backgroundColor = new Color(1, 1, 1, 0.55f);
            dot.style.borderTopWidth = dot.style.borderBottomWidth = dot.style.borderLeftWidth = dot.style.borderRightWidth = 3;
            dot.style.borderTopColor = dot.style.borderBottomColor = dot.style.borderLeftColor = dot.style.borderRightColor = Color.white;
            Round(dot, 65);
            holder.Add(ring); holder.Add(dot);
            if (text.Length > 0)
            {
                var l = new Label(text) { pickingMode = PickingMode.Ignore };
                l.style.position = Position.Absolute; l.style.bottom = -30;
                l.style.fontSize = 34; l.style.color = Color.white;
                l.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 6, color = new Color(0, 0, 0, 0.6f) };
                holder.Add(l);
            }
            _screen.Add(holder);
        }

        Button BackButton()
        {
            var b = Button("‹ " + T("Volver", "Back"), Color.white, Back);
            b.style.height = 110; b.style.fontSize = 44;
            return b;
        }

        VisualElement Card(string title, string sub, Color c, bool enabled, Action onClick)
        {
            var b = Button("", enabled ? c : new Color(0.25f, 0.28f, 0.31f, 0.85f), enabled ? onClick : null);
            b.style.height = 190;
            b.style.flexDirection = FlexDirection.Column;
            b.style.justifyContent = Justify.Center;
            var t = new Label(title); t.style.fontSize = 56; t.style.unityFontDefinition = SemiBold; t.style.color = Ink2;
            var s = new Label(sub); s.style.fontSize = 34; s.style.color = new Color(Ink2.r, Ink2.g, Ink2.b, 0.8f);
            b.Add(t); b.Add(s);
            b.SetEnabled(enabled);
            return b;
        }

        static VisualElement FakeQr()
        {
            var qr = new VisualElement();
            qr.style.width = 420; qr.style.height = 420; qr.style.marginTop = 30;
            qr.style.backgroundColor = Color.white;
            qr.style.flexDirection = FlexDirection.Row; qr.style.flexWrap = Wrap.Wrap;
            qr.style.paddingLeft = qr.style.paddingTop = 20;
            var rnd = new System.Random(1741);
            for (int i = 0; i < 19 * 19; i++)
            {
                var px = new VisualElement();
                px.style.width = 20; px.style.height = 20;
                int x = i % 19, y = i / 19;
                bool finder = (x < 7 && y < 7) || (x > 11 && y < 7) || (x < 7 && y > 11);
                bool on = finder ? (x % 6 == 0 || y % 6 == 0 || (x % 6 >= 2 && x % 6 <= 4 && y % 6 >= 2 && y % 6 <= 4) || x == 12 || x == 18 || y == 12 || y == 18) : rnd.Next(2) == 0;
                px.style.backgroundColor = on ? Ink : Color.white;
                qr.Add(px);
            }
            return qr;
        }
    }
}
