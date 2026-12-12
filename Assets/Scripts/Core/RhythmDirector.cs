using System.Collections.Generic;
using NitroRhythm.Audio;
using NitroRhythm.Combat;
using NitroRhythm.Player;
using NitroRhythm.UI;
using NitroRhythm.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NitroRhythm.Core
{
    /// <summary>
    /// Runs the rhythm layer of a race: timing feedback (PERFECTO / BIEN / FUERA DE RITMO + combo) in each
    /// player's view, the domain's story lines during the race (heroes explain the domain's mechanic, Vox
    /// Null taunts), Echoris' echoes of off-beat actions and Void Crescendo's boss fight, where chaining
    /// perfects breaks Vox Null's dissonance until the "Acorde Eterno" silences him.
    /// </summary>
    public class RhythmDirector : MonoBehaviour
    {
        public static RhythmDirector Instance { get; private set; }

        /// <summary>Void Crescendo: Vox Null's dissonance (100 → 0). At 0 he is silenced for the rest of the race.</summary>
        public float BossDissonance { get; private set; } = 100f;
        public bool BossActive { get; private set; }
        public const float DissonancePerPerfect = 5f;
        public const float DissonancePerGood = 2f;

        private class Feedback
        {
            public PlayerKartController Kart;
            public RectTransform Root;
            public TextMeshProUGUI Grade, Combo;
            public float Timer;
        }

        private readonly List<Feedback> _feedback = new List<Feedback>();
        private Canvas _canvas;
        private string _domainId = "default";

        // Story chatter.
        private RectTransform _chatRoot;
        private Image _chatPortrait;
        private TextMeshProUGUI _chatName, _chatText;
        private CanvasGroup _chatGroup;
        private readonly Queue<(string speaker, string text)> _chatQueue = new Queue<(string, string)>();
        private float _chatTimer;
        private bool _saidStart, _saidMid, _saidEnd;

        // Boss meter.
        private RectTransform _bossRoot;
        private RectTransform _bossFill;
        private TextMeshProUGUI _bossLabel;
        private float _bossFlash;

        private void Awake()
        {
            Instance = this;
            RhythmJudge.ResetRace();
            BossDissonance = 100f;
            VillainBoss.Silenced = false;
        }

        private void OnEnable() { RhythmJudge.Judged += OnJudged; }
        private void OnDisable() { RhythmJudge.Judged -= OnJudged; }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            VillainBoss.Silenced = false;
        }

        private void Start()
        {
            GameSession session = GameSession.EnsureExists();
            Data.LevelDefinition[] playable = Data.PrototypeData.Instance.PlayableLevels;
            int index = Mathf.Clamp(session.CurrentLevelIndex - 1, 0, Mathf.Max(0, playable.Length - 1));
            if (playable.Length > 0) _domainId = playable[index].id;
            BossActive = _domainId == "void_crescendo";

            _canvas = UIFactory.CreateCanvas("RhythmCanvas", 40);
            _canvas.transform.SetParent(transform, false);
            BuildChat();
            if (BossActive) BuildBossMeter();
        }

        // ------------------------------------------------------------------ judged actions

        private void OnJudged(PlayerKartController kart, RhythmGrade grade, int combo, int points)
        {
            if (kart == null || kart.Scheme == PlayerKartController.InputScheme.Bot) return;
            if (_canvas == null) return;

            Feedback f = FeedbackFor(kart);
            if (f != null)
            {
                f.Timer = 0.9f;
                switch (grade)
                {
                    case RhythmGrade.Perfect:
                        f.Grade.text = "¡PERFECTO!";
                        f.Grade.color = UIFactory.NeonGold;
                        break;
                    case RhythmGrade.Good:
                        f.Grade.text = "BIEN";
                        f.Grade.color = UIFactory.NeonCyan;
                        break;
                    default:
                        f.Grade.text = combo == 0 && points == 0 ? "FUERA DE RITMO" : "";
                        f.Grade.color = new Color(1f, 0.4f, 0.45f);
                        break;
                }
                f.Combo.text = combo >= 2 ? $"COMBO {combo}  ·  x{RhythmJudge.Multiplier(combo)}" : "";
                f.Root.localScale = Vector3.one * 1.35f;
            }

            if (grade == RhythmGrade.Miss && _domainId == "echoris")
            {
                // Echoris: the mirrors replicate the mistake as a hostile echo of the kart.
                EchoGhost.Spawn(kart, new Color(0.45f, 0.75f, 1f));
            }

            if (BossActive && BossDissonance > 0f && grade != RhythmGrade.Miss)
            {
                BossDissonance = Mathf.Max(0f, BossDissonance - (grade == RhythmGrade.Perfect ? DissonancePerPerfect : DissonancePerGood));
                _bossFlash = 1f;
                if (BossDissonance <= 0f) EternalChord();
            }
        }

        private void EternalChord()
        {
            VillainBoss.Silenced = true;
            SfxPlayer.Play(SfxLibrary.Goal, 1f, 0.8f);
            Say("lyra", "¡EL ACORDE ETERNO! Vox Null ya no puede atacar: ¡a la meta!");
            if (_bossLabel != null) _bossLabel.text = "¡ACORDE ETERNO!  ·  VOX NULL SILENCIADO";
        }

        private Feedback FeedbackFor(PlayerKartController kart)
        {
            foreach (Feedback f in _feedback) if (f.Kart == kart) return f;

            Rect view = new Rect(0f, 0f, 1f, 1f);
            foreach (CameraFollow follow in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
            {
                if (follow.Target == kart.transform) { Camera cam = follow.GetComponent<Camera>(); if (cam != null) view = cam.rect; }
            }

            GameObject root = new GameObject($"Feedback_{kart.name}", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            RectTransform rt = (RectTransform)root.transform;
            Vector2 anchor = new Vector2(view.x + view.width * 0.74f, view.y + view.height * 0.52f);   // beside the kart, clear of the HUD toasts
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(700f, 140f);
            rt.anchoredPosition = Vector2.zero;

            TextMeshProUGUI grade = UIFactory.CreateTitle(root.transform, "Grade", "", view.width < 0.6f ? 50f : 64f, Color.white, UIFactory.NeonGold);
            grade.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            grade.rectTransform.sizeDelta = new Vector2(700f, 80f);
            TextMeshProUGUI combo = UIFactory.CreateLabel(root.transform, "Combo", "", view.width < 0.6f ? 26f : 30f, Color.white);
            combo.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            combo.rectTransform.sizeDelta = new Vector2(700f, 40f);

            Feedback fb = new Feedback { Kart = kart, Root = rt, Grade = grade, Combo = combo };
            _feedback.Add(fb);
            return fb;
        }

        // ------------------------------------------------------------------ story chatter

        private void BuildChat()
        {
            GameObject root = new GameObject("StoryChatter", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(_canvas.transform, false);
            _chatRoot = (RectTransform)root.transform;
            _chatRoot.anchorMin = _chatRoot.anchorMax = new Vector2(0.5f, 0f);
            _chatRoot.pivot = new Vector2(0.5f, 0f);
            _chatRoot.anchoredPosition = new Vector2(0f, 120f);
            _chatRoot.sizeDelta = new Vector2(900f, 120f);
            _chatGroup = root.GetComponent<CanvasGroup>();
            _chatGroup.alpha = 0f;
            _chatGroup.blocksRaycasts = false;

            Image card = UIFactory.CreatePanel(_chatRoot, "Card", new Color(0.03f, 0.03f, 0.09f, 0.88f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            card.sprite = UIFactory.RoundedSprite;
            card.type = Image.Type.Sliced;
            card.raycastTarget = false;

            _chatPortrait = UIFactory.CreatePanel(_chatRoot, "Portrait", Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _chatPortrait.rectTransform.pivot = new Vector2(0f, 0.5f);
            _chatPortrait.rectTransform.sizeDelta = new Vector2(90f, 104f);
            _chatPortrait.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            _chatPortrait.preserveAspect = true;
            _chatPortrait.raycastTarget = false;

            _chatName = UIFactory.CreateLabel(_chatRoot, "Name", "", 24f, UIFactory.NeonGold, TextAlignmentOptions.Left);
            RectTransform nr = _chatName.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0f, 1f);
            nr.pivot = new Vector2(0f, 1f);
            nr.anchoredPosition = new Vector2(118f, -10f);
            nr.sizeDelta = new Vector2(760f, 30f);

            _chatText = UIFactory.CreateText(_chatRoot, "Text", "", 27f, Color.white, TextAlignmentOptions.TopLeft);
            _chatText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform tr = _chatText.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 1f);
            tr.pivot = new Vector2(0f, 1f);
            tr.anchoredPosition = new Vector2(118f, -42f);
            tr.sizeDelta = new Vector2(760f, 72f);
        }

        /// <summary>Queues a line of dialogue at the bottom of the screen (it does not pause the race).</summary>
        public void Say(string speaker, string text)
        {
            _chatQueue.Enqueue((speaker, text));
        }

        private void ShowNextLine()
        {
            (string speaker, string text) = _chatQueue.Dequeue();
            Data.CharacterDefinition def = Data.PrototypeData.Instance.GetCharacter(speaker);
            _chatName.text = def != null ? def.displayName.ToUpperInvariant() : speaker.ToUpperInvariant();
            _chatName.color = speaker == "vox" ? UIFactory.NeonRed : (speaker == "karel" ? new Color(0.5f, 0.65f, 1f) : UIFactory.NeonCyan);
            Sprite portrait = UIArt.RoundedPortrait(speaker);
            _chatPortrait.sprite = portrait;
            _chatPortrait.enabled = portrait != null;
            _chatText.text = text;
            _chatTimer = Mathf.Clamp(text.Length * 0.06f, 3.2f, 6f);
            SfxPlayer.Play(SfxLibrary.UiHover, 0.35f, speaker == "vox" ? 0.7f : 1.2f);
        }

        private void UpdateChatter()
        {
            AudioReactiveMusicController music = AudioReactiveMusicController.Instance;
            bool racing = music != null && music.RaceStarted && Time.timeScale > 0f && !StoryScreen.IsPlaying;
            if (racing)
            {
                float progress = RaceProgress();
                (string, string)[] lines = DomainLines(_domainId);
                if (!_saidStart && lines.Length >= 2) { _saidStart = true; Say(lines[0].Item1, lines[0].Item2); Say(lines[1].Item1, lines[1].Item2); }
                if (!_saidMid && progress > 0.45f && lines.Length >= 3) { _saidMid = true; Say(lines[2].Item1, lines[2].Item2); }
                if (!_saidEnd && progress > 0.85f && lines.Length >= 4) { _saidEnd = true; Say(lines[3].Item1, lines[3].Item2); }
            }

            if (_chatTimer > 0f)
            {
                _chatTimer -= Time.unscaledDeltaTime;
                _chatGroup.alpha = Mathf.MoveTowards(_chatGroup.alpha, _chatTimer > 0.3f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            }
            else
            {
                _chatGroup.alpha = Mathf.MoveTowards(_chatGroup.alpha, 0f, Time.unscaledDeltaTime * 4f);
                if (_chatGroup.alpha <= 0.01f && _chatQueue.Count > 0 && racing) ShowNextLine();
            }
        }

        private static float RaceProgress()
        {
            LevelManager lm = LevelManager.Instance;
            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            if (lm == null || boot == null || boot.Player1 == null) return 0f;
            int level = lm.CurrentLevel;
            float start = lm.GetLevelStartX(level), end = lm.GetLevelEndX(level);
            return Mathf.InverseLerp(start, end, boot.Player1.transform.position.x);
        }

        /// <summary>
        /// The story inside each domain (Guía 2): start = mechanic of the domain + Vox Null's taunt,
        /// then a mid-race line and a closing line.
        /// </summary>
        public static (string, string)[] DomainLines(string domainId)
        {
            switch (domainId)
            {
                case "percusalia": return new[] {
                    ("lyra", "Los tambores vivientes laten con el bombo. ¡Salta sus ondas justo en el golpe!"),
                    ("vox", "El ritmo primitivo ya no los sostiene. Su arena se hundirá con cada fallo."),
                    ("karel", "Los pinchos suben al compás. Cruza cuando bajen... o salta en el pulso."),
                    ("lyra", "¡Siento el pulso de Percusalia volviendo! Sigamos.") };
                case "echoris": return new[] {
                    ("karel", "Ciudad espejo: cada salto fuera de ritmo crea un eco nuestro que nos persigue."),
                    ("vox", "En Echoris tus errores no desaparecen... se multiplican."),
                    ("lyra", "Los muros de sonido abren un carril en cada pulso. ¡Sigue la flecha!"),
                    ("karel", "Ni un eco más. La ciudad vuelve a brillar.") };
                case "bassline_abyss": return new[] {
                    ("lyra", "Aquí el suelo depende de los graves: si te quedas, la plataforma cae."),
                    ("vox", "Caer sin fondo... el silencio del abismo es mi hogar."),
                    ("karel", "Las baldosas se desmoronan tras pisarlas. Un salto por pulso, sin dudar."),
                    ("lyra", "El bajo vuelve a sostenernos.") };
                case "arpeggion": return new[] {
                    ("karel", "Los caminos de cristal solo aparecen si aterrizas al ritmo. Confía en el pulso."),
                    ("vox", "Los árboles-arpa cantan desafinados por mí. Escucha su disonancia."),
                    ("lyra", "¡Mira! El sendero se ilumina con cada salto."),
                    ("karel", "La selva responde otra vez a la armonía.") };
                case "treble_spire": return new[] {
                    ("lyra", "¡Las notas agudas nos impulsan! Usa el trampolín y vuela por los anillos al compás."),
                    ("vox", "Cuanto más alto suban, más dura será la caída."),
                    ("karel", "Las nubes se disuelven tras pisarlas. No te detengas."),
                    ("lyra", "¡La cima canta de nuevo!") };
                case "noctua_chord": return new[] {
                    ("karel", "El jazz no tiene compás rígido: las disonancias se mueven a contratiempo. Siente el swing."),
                    ("vox", "Improvisen si pueden... yo soy el silencio entre las notas."),
                    ("lyra", "Saltan de carril en las corcheas. ¡Lee el groove!"),
                    ("karel", "Solo queda el vacío. Y Vox Null.") };
                case "void_crescendo": return new[] {
                    ("lyra", "Aquí solo queda el latido. ¡Cada PERFECTO debilita a Vox Null!"),
                    ("vox", "¡Frecuencia cero! Ni un latido escapará de mí."),
                    ("karel", "¡Su disonancia se quiebra! Encadena el ritmo."),
                    ("lyra", "Un último esfuerzo: ¡Harmonya vuelve a sonar!") };
                default: return new (string, string)[0];
            }
        }

        // ------------------------------------------------------------------ boss meter

        private void BuildBossMeter()
        {
            GameObject root = new GameObject("BossMeter", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _bossRoot = (RectTransform)root.transform;
            _bossRoot.anchorMin = _bossRoot.anchorMax = new Vector2(0.5f, 1f);
            _bossRoot.pivot = new Vector2(0.5f, 1f);
            _bossRoot.anchoredPosition = new Vector2(0f, -150f);
            _bossRoot.sizeDelta = new Vector2(640f, 60f);

            _bossLabel = UIFactory.CreateLabel(_bossRoot, "Label", "VOX NULL  ·  DISONANCIA", 24f, UIFactory.NeonRed);
            _bossLabel.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            _bossLabel.rectTransform.sizeDelta = new Vector2(640f, 30f);

            Image track = UIFactory.CreatePanel(_bossRoot, "Track", new Color(1f, 1f, 1f, 0.14f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            track.sprite = UIFactory.BarSprite;
            track.type = Image.Type.Sliced;
            track.rectTransform.anchorMin = track.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(600f, 14f);
            track.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            Image fill = UIFactory.CreatePanel(track.transform, "Fill", UIFactory.NeonRed, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.sprite = UIFactory.BarSprite;
            fill.type = Image.Type.Sliced;
            _bossFill = fill.rectTransform;
            _bossFill.pivot = new Vector2(0f, 0.5f);
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            foreach (Feedback f in _feedback)
            {
                f.Timer -= Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(f.Timer / 0.3f);
                f.Grade.alpha = a;
                f.Combo.alpha = Mathf.Max(a, RhythmJudge.Combo(f.Kart) >= 2 ? 0.55f : 0f);
                if (RhythmJudge.Combo(f.Kart) < 2) f.Combo.text = "";
                f.Root.localScale = Vector3.Lerp(f.Root.localScale, Vector3.one, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            }

            if (_chatRoot != null) UpdateChatter();

            if (_bossFill != null)
            {
                _bossFill.anchorMax = new Vector2(BossDissonance / 100f, 1f);
                _bossFlash = Mathf.MoveTowards(_bossFlash, 0f, Time.unscaledDeltaTime * 3f);
                _bossFill.GetComponent<Image>().color = Color.Lerp(UIFactory.NeonRed, Color.white, _bossFlash * 0.6f);
                bool show = AudioReactiveMusicController.Instance != null && AudioReactiveMusicController.Instance.RaceStarted;
                _bossRoot.gameObject.SetActive(show);
            }
        }
    }
}
