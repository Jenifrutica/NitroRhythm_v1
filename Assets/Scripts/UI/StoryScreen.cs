using System;
using System.Collections;
using System.Collections.Generic;
using NitroRhythm.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NitroRhythm.UI
{
    /// <summary>
    /// 2D animated story told in cinematic panels: letterbox bars, slow pan-and-zoom backgrounds (in-game
    /// renders of the domains), portraits that slide in, typewriter text and crossfades. Space or click
    /// goes to the next panel, Esc skips the whole story. The intro opens a new run; the ending plays
    /// after the seventh domain, before the results.
    /// </summary>
    public class StoryScreen : MonoBehaviour
    {
        public enum Story { Intro, Ending, Crossroads }

        private class Panel
        {
            public string Background;          // domain id of the background render ("*" = all domains)
            public string Title;
            public string Text;
            public string Quote;               // optional line in the villain's colour
            public string[] PortraitsLeft = new string[0];
            public string[] PortraitsRight = new string[0];
            public Color Accent = UIFactory.NeonCyan;
            public bool FadeVillain;           // ending: the villain portrait fades away
            public bool Choice;                // crossroads: CONTINUAR / RENDIRSE buttons
        }

        private int _choice;                   // 1 = continue, 2 = give up

        /// <summary>The story on screen (one at a time); a finishing story must not clear a newer one.</summary>
        private static StoryScreen _active;
        public static bool IsPlaying => _active != null;

        private RectTransform _root;
        private Action _onDone;
        private bool _next, _skip;
        private float _previousTimeScale = 1f;

        public static void Play(Story story, Action onDone)
        {
            GameObject go = new GameObject("StoryScreen");
            DontDestroyOnLoad(go);
            StoryScreen screen = go.AddComponent<StoryScreen>();
            screen._onDone = onDone;
            screen.StartCoroutine(screen.Run(story == Story.Intro ? IntroPanels() : (story == Story.Ending ? EndingPanels() : CrossroadsPanels())));
        }

        private static List<Panel> IntroPanels()
        {
            CutsceneDefinition intro = PrototypeData.Instance.GetCutscene("intro");
            string taunt = intro != null && !string.IsNullOrEmpty(intro.taunt) ? intro.taunt : "El silencio se acerca...";
            return new List<Panel>
            {
                new Panel { Background = "percusalia", Title = "HARMONYA", Accent = UIFactory.NeonGold,
                    Text = "Siete dominios musicales mantenían el universo en armonía. Cada mundo latía con su propio ritmo." },
                new Panel { Background = "void_crescendo", Title = "VOX NULL", Accent = UIFactory.NeonRed, PortraitsRight = new[] { "vox" },
                    Text = "Hasta que Vox Null, la anti-armonía, empezó a absorber la música de cada dominio.",
                    Quote = "«" + taunt + "»" },
                new Panel { Background = "percusalia", Title = "EL CONSERVATORIO", Accent = UIFactory.NeonGold,
                    Text = "Entre las ruinas grises del Conservatorio Armónico, un panel antiguo despierta y proyecta un mensaje profético.",
                    Quote = "«Cuando el silencio devore los siete dominios, dos pilotos encenderán los circuitos antiguos al ritmo del primer latido.»" },
                new Panel { Background = "echoris", Title = "LOS HÉROES", Accent = UIFactory.NeonCyan, PortraitsLeft = new[] { "lyra", "karel" },
                    Text = "Lyra Pulse, luz y melodía, y Karel Volt, sombra y precisión, despiertan sus karts: solo juntos pueden seguir el pulso." },
                new Panel { Background = "*", Title = "LA PERSECUCIÓN", Accent = UIFactory.NeonPink,
                    Text = "Persigan a Vox Null a través de los siete dominios. La música dibuja el camino: cada salto, cada baldosa y cada anillo cae en un pulso." },
            };
        }

        /// <summary>Before the final domain (Guía 2, "Encrucijada"): Vox Null offers to end it all in silence.</summary>
        private static List<Panel> CrossroadsPanels()
        {
            return new List<Panel>
            {
                new Panel { Background = "noctua_chord", Title = "LA ENCRUCIJADA", Accent = UIFactory.NeonRed, PortraitsRight = new[] { "vox" },
                    Text = "Seis dominios vuelven a sonar. Ante el vacío final, Vox Null se materializa y les ofrece una salida.",
                    Quote = "«Ríndanse. El silencio será eterno... y sin dolor.»" },
                new Panel { Background = "void_crescendo", Title = "¿QUÉ HARÁN?", Accent = UIFactory.NeonGold, PortraitsLeft = new[] { "lyra", "karel" }, Choice = true,
                    Text = "Rendirse apagaría la última nota de Harmonya. Continuar significa entrar al vacío donde solo late el corazón." },
            };
        }

        private static Panel SurrenderReply()
        {
            return new Panel { Background = "void_crescendo", Title = "¡NO!", Accent = UIFactory.NeonCyan, PortraitsLeft = new[] { "lyra" },
                Text = "Lyra aprieta el volante: «La música no se rinde. Mientras haya un latido, hay ritmo.»" };
        }

        private static List<Panel> EndingPanels()
        {
            return new List<Panel>
            {
                new Panel { Background = "void_crescendo", Title = "LA ÚLTIMA NOTA", Accent = UIFactory.NeonRed, PortraitsRight = new[] { "vox" }, FadeVillain = true,
                    Text = "En el corazón de Void Crescendo, Vox Null pierde su última nota y se disuelve en el silencio." },
                new Panel { Background = "*", Title = "LOS SIETE DOMINIOS", Accent = UIFactory.NeonGold,
                    Text = "Percusalia, Echoris, Bassline Abyss, Arpeggion, Treble Spire, Noctua Chord y Void Crescendo vuelven a sonar." },
                new Panel { Background = "treble_spire", Title = "HARMONYA RENACE", Accent = UIFactory.NeonCyan, PortraitsLeft = new[] { "lyra", "karel" },
                    Text = "Luz y sombra en sincronía. Gracias a Lyra y Karel, el universo vuelve a tener ritmo." },
            };
        }

        private IEnumerator Run(List<Panel> panels)
        {
            _active = this;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            Canvas canvas = UIFactory.CreateCanvas("StoryCanvas", 250);
            canvas.transform.SetParent(transform, false);
            UIFactory.EnsureEventSystem();
            _root = canvas.GetComponent<RectTransform>();
            Image black = UIFactory.CreatePanel(_root, "Black", Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            black.raycastTarget = true;
            CanvasGroup rootGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            rootGroup.alpha = 0f;
            yield return Animate(0.35f, k => rootGroup.alpha = k);

            // Letterbox bars and the hint stay over every panel.
            RectTransform top = Bar(true), bottom = Bar(false);
            TextMeshProUGUI hint = UIFactory.CreateLabel(_root, "Hint", "ESPACIO: siguiente   ·   ESC: saltar historia", 22f, new Color(0.7f, 0.74f, 0.85f));
            Place(hint.rectTransform, new Vector2(0f, -505f), new Vector2(1200f, 30f));
            List<Image> dots = new List<Image>();
            for (int i = 0; i < panels.Count; i++)
            {
                Image dot = UIFactory.CreatePanel(_root, "Dot", new Color(1f, 1f, 1f, 0.25f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                dot.sprite = UIFactory.CircleSprite;
                Place(dot.rectTransform, new Vector2((i - (panels.Count - 1) * 0.5f) * 28f, -470f), new Vector2(12f, 12f));
                dots.Add(dot);
            }

            for (int p = 0; p < panels.Count && !_skip; p++)
            {
                for (int i = 0; i < dots.Count; i++) dots[i].color = i == p ? panels[p].Accent : new Color(1f, 1f, 1f, i < p ? 0.6f : 0.25f);
                top.SetAsLastSibling(); bottom.SetAsLastSibling(); hint.transform.SetAsLastSibling();
                foreach (Image d in dots) d.transform.SetAsLastSibling();
                yield return ShowPanel(panels[p], p == panels.Count - 1 && !panels[p].Choice);
                if (panels[p].Choice && _choice == 2 && !_skip)
                {
                    // Giving up is not an option for the heroes: they answer, and the choice comes back.
                    yield return ShowPanel(SurrenderReply(), false);
                    p--;
                }
            }

            yield return Animate(0.45f, k => rootGroup.alpha = 1f - k, ignoreSkip: true);
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            if (_active == this) _active = null;
            Action done = _onDone;
            _onDone = null;
            done?.Invoke();
            Destroy(gameObject);
        }

        private IEnumerator ShowPanel(Panel panel, bool last)
        {
            _next = false;
            GameObject layer = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            layer.transform.SetParent(_root, false);
            layer.transform.SetSiblingIndex(1);
            RectTransform layerRect = (RectTransform)layer.transform;
            layerRect.anchorMin = Vector2.zero; layerRect.anchorMax = Vector2.one;
            layerRect.offsetMin = layerRect.offsetMax = Vector2.zero;
            CanvasGroup group = layer.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            // Background: one domain render, or a strip with all seven drifting sideways.
            List<RectTransform> backgrounds = new List<RectTransform>();
            if (panel.Background == "*")
            {
                LevelDefinition[] levels = PrototypeData.Instance.PlayableLevels;
                for (int i = 0; i < levels.Length; i++)
                {
                    Image img = Picture(layerRect, UIArt.DomainShot(levels[i].id), new Vector2(720f, 405f));
                    img.rectTransform.anchoredPosition = new Vector2(-1500f + i * 760f, (i % 2 == 0 ? 120f : -60f));
                    img.color = new Color(0.45f, 0.45f, 0.52f, 1f);
                    backgrounds.Add(img.rectTransform);
                }
            }
            else
            {
                Image img = Picture(layerRect, UIArt.DomainShot(panel.Background), new Vector2(1920f, 1080f));
                img.color = new Color(0.55f, 0.55f, 0.62f, 1f);
                backgrounds.Add(img.rectTransform);
            }
            Image shade = UIFactory.CreatePanel(layerRect, "Shade", Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.raycastTarget = false;
            shade.sprite = UIFactory.GlowSprite;
            shade.color = new Color(0f, 0f, 0f, 0.45f);

            // Portraits.
            List<(RectTransform rect, float fromX, float toX)> portraits = new List<(RectTransform, float, float)>();
            Image villain = null;
            for (int i = 0; i < panel.PortraitsLeft.Length; i++)
                portraits.Add(Portrait(layerRect, panel.PortraitsLeft[i], -650f + i * 320f, -1400f, out _));
            for (int i = 0; i < panel.PortraitsRight.Length; i++)
            {
                portraits.Add(Portrait(layerRect, panel.PortraitsRight[i], 620f - i * 320f, 1400f, out Image img));
                villain = img;
            }

            // Text block.
            bool textRight = panel.PortraitsLeft.Length > 0;
            float textX = textRight ? 330f : (panel.PortraitsRight.Length > 0 ? -280f : 0f);
            TextMeshProUGUI title = UIFactory.CreateTitle(layerRect, "Title", panel.Title, 74f, Color.white, panel.Accent);
            Place(title.rectTransform, new Vector2(textX, 170f), new Vector2(1100f, 100f));
            title.characterSpacing = 10f;
            Image rule = UIFactory.CreatePanel(layerRect, "Rule", panel.Accent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            rule.sprite = UIFactory.BarSprite;
            Place(rule.rectTransform, new Vector2(textX, 105f), new Vector2(0f, 6f));
            TextMeshProUGUI body = UIFactory.CreateText(layerRect, "Body", panel.Text, 40f, Color.white);
            Place(body.rectTransform, new Vector2(textX, -20f), new Vector2(1000f, 220f));
            body.textWrappingMode = TextWrappingModes.Normal;
            body.maxVisibleCharacters = 0;
            TextMeshProUGUI quote = null;
            if (!string.IsNullOrEmpty(panel.Quote))
            {
                quote = UIFactory.CreateLabel(layerRect, "Quote", panel.Quote, 36f, new Color(1f, 0.45f, 0.5f));
                quote.fontStyle = FontStyles.Italic;
                Place(quote.rectTransform, new Vector2(textX, -190f), new Vector2(1000f, 120f));
                quote.textWrappingMode = TextWrappingModes.Normal;
                quote.alpha = 0f;
            }

            // Enter: fade in, portraits slide, title spreads, rule grows.
            float panelTime = 0f;
            yield return Animate(0.6f, k =>
            {
                float e = 1f - Mathf.Pow(1f - k, 3f);
                group.alpha = k;
                foreach (var (rect, fromX, toX) in portraits) rect.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, e), rect.anchoredPosition.y);
                title.characterSpacing = Mathf.Lerp(40f, 10f, e);
                rule.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0f, 360f, e), 6f);
            }, ignoreSkip: true);

            // Typewriter, then the quote; the background keeps drifting the whole time.
            int total = panel.Text.Length;
            float typed = 0f;
            float hold = 0f;
            _choice = 0;
            GameObject choiceButtons = null;
            const float CharsPerSecond = 42f;
            const float HoldSeconds = 2.4f;
            while (!_skip)
            {
                float dt = NitroRhythm.Core.UiTime.Delta;
                panelTime += dt;
                Drift(backgrounds, panelTime, panel.Background == "*");
                foreach (var (rect, _, toX) in portraits) rect.anchoredPosition = new Vector2(toX, -40f + Mathf.Sin(panelTime * 1.6f + toX) * 8f);
                if (panel.FadeVillain && villain != null)
                {
                    float f = Mathf.Clamp01((panelTime - 1.2f) / 2.2f);
                    villain.color = new Color(1f, 1f - f * 0.5f, 1f - f * 0.5f, 1f - f);
                }

                if (body.maxVisibleCharacters < total)
                {
                    int before = body.maxVisibleCharacters;
                    typed += dt * CharsPerSecond;
                    body.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(typed));
                    if (body.maxVisibleCharacters / 3 != before / 3) NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.UiHover, 0.25f, 1.4f);
                    if (_next) { body.maxVisibleCharacters = total; _next = false; }
                }
                else
                {
                    if (quote != null) quote.alpha = Mathf.Min(1f, quote.alpha + dt * 2f);
                    hold += dt;
                    if (panel.Choice)
                    {
                        if (choiceButtons == null) choiceButtons = BuildChoice(layerRect, textX);
                        if (_choice != 0) break;
                        if (_skip) { _choice = 1; break; }
                        _next = false;
                    }
                    else if (_next || hold > HoldSeconds + (quote != null ? 1.2f : 0f)) break;
                }
                yield return null;
            }
            _next = false;

            // Exit: crossfade with a slight zoom (the next panel fades in over it).
            if (!last && !_skip)
            {
                yield return Animate(0.4f, k =>
                {
                    group.alpha = 1f - k;
                    layerRect.localScale = Vector3.one * (1f + 0.04f * k);
                }, ignoreSkip: true);
            }
            if (last || _skip) yield return Animate(0.2f, k => group.alpha = 1f - k, ignoreSkip: true);
            Destroy(layer);
        }

        private GameObject BuildChoice(RectTransform parent, float x)
        {
            GameObject row = new GameObject("Choice", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            UIFactory.CreateButton(row.transform, "CONTINUAR", new Vector2(x - 210f, -230f), new Vector2(380f, 76f), UIFactory.NeonGold, () => _choice = 1, UIIcons.Rocket);
            UIFactory.CreateButton(row.transform, "RENDIRSE", new Vector2(x + 210f, -230f), new Vector2(380f, 76f), UIFactory.NeonRed, () => _choice = 2, UIIcons.Close);
            return row;
        }

        private static void Drift(List<RectTransform> backgrounds, float t, bool strip)
        {
            if (strip)
            {
                for (int i = 0; i < backgrounds.Count; i++)
                {
                    Vector2 p = backgrounds[i].anchoredPosition;
                    p.x -= 70f * NitroRhythm.Core.UiTime.Delta;
                    if (p.x < -1700f) p.x += 760f * backgrounds.Count;
                    backgrounds[i].anchoredPosition = p;
                }
            }
            else if (backgrounds.Count > 0)
            {
                // Ken Burns: slow zoom in with a gentle pan.
                backgrounds[0].localScale = Vector3.one * (1.12f - Mathf.Min(t, 8f) * 0.01f);
                backgrounds[0].anchoredPosition = new Vector2(Mathf.Sin(t * 0.25f) * 40f, Mathf.Cos(t * 0.2f) * 15f);
            }
        }

        private (RectTransform, float, float) Portrait(RectTransform parent, string id, float toX, float fromX, out Image image)
        {
            Image frame = UIFactory.CreateCard(parent, "Portrait", new Color(0.03f, 0.03f, 0.08f, 0.9f), id == "vox" ? UIFactory.NeonRed : UIFactory.NeonCyan, new Vector2(300f, 400f), new Vector2(fromX, -40f));
            image = Picture(frame.rectTransform, UIArt.RoundedPortrait(id) ?? UIArt.Portrait(id), new Vector2(276f, 376f));
            image.rectTransform.anchoredPosition = Vector2.zero;
            image.preserveAspect = true;
            return (frame.rectTransform, fromX, toX);
        }

        private static Image Picture(RectTransform parent, Sprite sprite, Vector2 size)
        {
            Image img = UIFactory.CreatePanel(parent, "Picture", Color.white, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            img.sprite = sprite;
            img.raycastTarget = false;
            if (sprite == null) img.color = new Color(0.05f, 0.04f, 0.1f, 1f);
            Place(img.rectTransform, Vector2.zero, size);
            return img;
        }

        private RectTransform Bar(bool top)
        {
            Image bar = UIFactory.CreatePanel(_root, top ? "BarTop" : "BarBottom", Color.black, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            RectTransform r = bar.rectTransform;
            r.anchorMin = new Vector2(0f, top ? 1f : 0f);
            r.anchorMax = new Vector2(1f, top ? 1f : 0f);
            r.pivot = new Vector2(0.5f, top ? 1f : 0f);
            r.sizeDelta = new Vector2(0f, 110f);
            r.anchoredPosition = Vector2.zero;
            return r;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) _skip = true;
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)) _next = true;
        }

        private void OnDestroy()
        {
            if (_active == this) _active = null;
        }

        private IEnumerator Animate(float duration, Action<float> step, bool ignoreSkip = false)
        {
            float t = 0f;
            while (t < duration && (ignoreSkip || !_skip))
            {
                step(Mathf.Clamp01(t / duration));
                yield return null;
                t += NitroRhythm.Core.UiTime.Delta;
            }
            step(1f);
        }

        private static void Place(RectTransform r, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = position;
            r.sizeDelta = size;
        }
    }
}
