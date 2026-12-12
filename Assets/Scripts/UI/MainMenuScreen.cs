using NitroRhythm.Audio;
using NitroRhythm.Core;
using NitroRhythm.Data;
using TMPro;
using UnityEngine;

namespace NitroRhythm.UI
{
    /// <summary>
    /// Start screen: live 3D stage (the hero kart on a neon grid) behind a neon menu with an animated
    /// title, drifting particles, a music-reactive equalizer and a looping synthesized menu track.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        private Canvas _canvas;
        private OptionsPanel _options;
        private AudioSource _music;
        private RectTransform _titleRoot;
        private CreditsPanel _credits;
        private readonly System.Collections.Generic.List<RectTransform> _buttons = new System.Collections.Generic.List<RectTransform>();
        private readonly float[] _spectrum = new float[64];
        private float _pulse;
        private float _openedAt;

        /// <summary>The boot splash plays once per session (not every time the menu is reopened).</summary>
        private static bool _splashShown;
        public const string Version = "v1.7";

        private void Start()
        {
            GameSession.EnsureExists();
            NeonPostFx.Ensure();
            BuildStage();
            BuildMusic();
            BuildUI();
            _openedAt = Time.unscaledTime;
            if (!_splashShown)
            {
                _splashShown = true;
                BootSplash.Play(_canvas.transform);
            }
        }

        private void BuildMusic()
        {
            _music = gameObject.AddComponent<AudioSource>();
            _music.clip = MusicGenerator.CreateDemoLoop(112f, 8);
            _music.loop = true;
            _music.spatialBlend = 0f;
            _music.volume = 0.45f * GameSession.EnsureExists().MusicVolume;
            _music.Play();
        }

        private void BuildStage()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.position = new Vector3(0f, 2.5f, -10.5f);
            camera.transform.LookAt(new Vector3(0f, 1.2f, 0f));
            camera.fieldOfView = 42f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.01f, 0.06f);

            StageFactory.CreateFloor(new Color(0.35f, 0.15f, 0.75f), new Color(0.03f, 0.01f, 0.08f), 70f);
            StageFactory.AddRimLight(transform, new Vector3(-6f, 6f, -6f), new Color(0.2f, 0.6f, 1f), 1.4f, 28f);
            StageFactory.AddRimLight(transform, new Vector3(6f, 6f, -6f), new Color(1f, 0.3f, 0.7f), 1.4f, 28f);
            StageFactory.AddKeyLight(transform);

            CharacterDefinition hero = PrototypeData.Instance.GetCharacter("lyra");
            GameObject showcase = new GameObject("MenuShowcase");
            CharacterDisplay display = showcase.AddComponent<CharacterDisplay>();
            display.Build(hero, new Vector3(3.9f, 0.4f, 0f), false, false);
            display.SetSelected(true);
        }

        private void BuildUI()
        {
            _canvas = UIFactory.CreateCanvas("MainMenuCanvas", 0);
            _canvas.transform.SetParent(transform, false);

            UIAmbient.Create(_canvas.transform, UIFactory.NeonCyan, UIFactory.NeonPink);

            // Title block.
            GameObject titleObject = new GameObject("TitleRoot", typeof(RectTransform));
            titleObject.transform.SetParent(_canvas.transform, false);
            _titleRoot = titleObject.GetComponent<RectTransform>();
            Anchor(_titleRoot, new Vector2(0f, 0.5f), new Vector2(90f, 270f), new Vector2(900f, 300f));

            TextMeshProUGUI nitro = UIFactory.CreateTitle(_titleRoot, "Nitro", "NITRO", 124f, UIFactory.NeonCyan, UIFactory.NeonCyan, TextAlignmentOptions.Left);
            nitro.characterSpacing = 10f;
            Anchor(nitro.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(900f, 140f));

            TextMeshProUGUI rhythm = UIFactory.CreateTitle(_titleRoot, "Rhythm", "RHYTHM", 124f, UIFactory.NeonPink, UIFactory.NeonPink, TextAlignmentOptions.Left);
            rhythm.characterSpacing = 10f;
            Anchor(rhythm.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -122f), new Vector2(900f, 140f));

            TextMeshProUGUI tagline = UIFactory.CreateLabel(_canvas.transform, "Tagline",
                "Velocidad sintética  ·  frecuencia neón  ·  vectores letales", 28f, UIFactory.TextSoft, TextAlignmentOptions.Left);
            Anchor(tagline.rectTransform, new Vector2(0f, 0.5f), new Vector2(94f, 95f), new Vector2(900f, 38f));

            MenuButton("JUGAR", UIIcons.Play, UIFactory.NeonCyan, 20f, OnPlay);
            MenuButton("OPCIONES", UIIcons.Settings, UIFactory.NeonGold, -78f, OnOptions);
            MenuButton("CRÉDITOS", UIIcons.Star, UIFactory.NeonPink, -176f, OnCredits);
            MenuButton("SALIR", UIIcons.Close, UIFactory.NeonRed, -274f, OnExit);

            UIEqualizer.Create(_canvas.transform, _music, UIFactory.NeonCyan, 36, new Vector2(720f, 70f), new Vector2(94f, 40f), new Vector2(0f, 0f));

            TextMeshProUGUI credit = UIFactory.CreateLabel(_canvas.transform, "Credit",
                $"SENA  ·  Desarrollo de Videojuegos y Entornos Interactivos  ·  {Version}", 22f, new Color(0.65f, 0.7f, 0.85f), TextAlignmentOptions.Right);
            Anchor(credit.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(900f, 30f));

            _options = gameObject.AddComponent<OptionsPanel>();
            _options.Build(_canvas.transform);
            _options.Hide();

            _credits = gameObject.AddComponent<CreditsPanel>();
            _credits.Build(_canvas.transform);
        }

        private void MenuButton(string label, string icon, Color accent, float y, UnityEngine.Events.UnityAction action)
        {
            UnityEngine.UI.Button button = UIFactory.CreateButton(_canvas.transform, label, Vector2.zero, new Vector2(470f, 84f), accent, action, icon);
            RectTransform rect = button.GetComponent<RectTransform>();
            Anchor(rect, new Vector2(0f, 0.5f), new Vector2(94f, y - 30f), new Vector2(470f, 84f));
            _buttons.Add(rect);
        }

        private void Update()
        {
            // The logo breathes and kicks with the bass of the menu music.
            if (_music != null && _music.isPlaying)
            {
                _music.GetSpectrumData(_spectrum, 0, FFTWindow.Blackman);
                float bass = 0f;
                for (int i = 0; i < 6; i++) bass += _spectrum[i];
                _pulse = Mathf.Max(Mathf.Clamp01(bass * 6f), _pulse - NitroRhythm.Core.UiTime.Delta * 2.5f);
            }
            if (_titleRoot != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.01f + _pulse * 0.035f;
                _titleRoot.localScale = new Vector3(s, s, 1f);
            }

            // Buttons slide in one after another when the menu opens (after the splash on first boot).
            float since = Time.unscaledTime - _openedAt - (BootSplash.IsPlaying ? 99f : 0f);
            for (int i = 0; i < _buttons.Count; i++)
            {
                float k = Mathf.Clamp01((since - 0.15f - i * 0.09f) / 0.45f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                Vector2 p = _buttons[i].anchoredPosition;
                _buttons[i].anchoredPosition = new Vector2(Mathf.Lerp(-560f, 94f, e), p.y);
            }
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void OnPlay() => SceneFlow.LoadCharacterSelect();
        private void OnOptions() => _options.Show();
        private void OnCredits() => _credits.Show();

        private void OnExit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
