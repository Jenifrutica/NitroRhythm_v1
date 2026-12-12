using System.Collections;
using System.IO;
using NUnit.Framework;
using NitroRhythm.Audio;
using NitroRhythm.Core;
using NitroRhythm.Narrative;
using NitroRhythm.Player;
using NitroRhythm.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NitroRhythm.Tests
{
    /// <summary>
    /// Records the trailer footage frame by frame (fixed 30 fps game time, 1920x1080, cameras + UI
    /// composited) and exports the game's music as WAV. Runs only with NITRO_TRAILER_DIR set and a
    /// graphics device. Docs/Tools/trailer/make_trailer.py edits the result into the final MP4.
    /// </summary>
    public class TrailerRecorder
    {
        private const int Fps = 30;
        private const int W = 1920, H = 1080;

        private string _root;
        private RenderTexture _sceneRt, _uiRt;
        private Texture2D _scene, _ui;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator RecordTrailerFootage()
        {
            _root = System.Environment.GetEnvironmentVariable("NITRO_TRAILER_DIR");
            if (string.IsNullOrEmpty(_root) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_TRAILER_DIR no definido: grabación del tráiler omitida.");
            }
            Directory.CreateDirectory(_root);
            ExportMusic();

            _sceneRt = new RenderTexture(W, H, 24);
            _uiRt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            _scene = new Texture2D(W, H, TextureFormat.RGBA32, false);
            _ui = new Texture2D(W, H, TextureFormat.RGBA32, false);
            Time.captureDeltaTime = 1f / Fps;
            KartHealthSpeed.Invulnerable = true;

            // 1. Boot splash and menu.
            SceneManager.LoadScene(SceneFlow.MainMenu);
            yield return null;
            yield return Record("01_splash", 4.2f);
            yield return Record("02_menu", 2.6f);

            // 2. Garage (with a song loaded, the song panel open briefly).
            SongLoader loader = SongLoader.Instance;
            string mp3 = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Tools", "test_data", "cancion_prueba_128bpm.mp3"));
            if (File.Exists(mp3))
            {
                Time.captureDeltaTime = 0f;
                loader.LoadFile(mp3);
                float t = 0f;
                while ((loader.Busy || loader.State == SongLoader.LoadState.Idle) && t < 20f) { yield return null; t += Time.unscaledDeltaTime; }
                if (loader.Result != null) GameSession.EnsureExists().UserSong = loader.Result;
                Time.captureDeltaTime = 1f / Fps;
            }
            SceneManager.LoadScene(SceneFlow.CharacterSelect);
            yield return null;
            yield return Record("03_seleccion", 2.8f);
            SongPickerPanel songPanel = Object.FindFirstObjectByType<SongPickerPanel>();
            if (songPanel != null)
            {
                songPanel.Show();
                yield return Record("04_cancion", 2.6f);
                songPanel.Hide();
            }
            GameSession.EnsureExists().UserSong = null;   // the race footage uses the domains' own music

            // 3. Story intro (Vox Null and the heroes).
            StoryScreen.Play(StoryScreen.Story.Intro, () => { });
            yield return Record("05_historia", 20f);
            while (StoryScreen.IsPlaying) yield return null;

            // 4. First domain: card, countdown and race driven by the bot.
            yield return LoadDomain(1, "lyra", GameMode.SinglePlayer, recordIntro: true);
            yield return Record("07_carrera_percusalia", 9f);

            // 5. Cinematic chase shots in other domains.
            int[] domains = { 2, 5, 6, 3, 7 };
            string[] names = { "echoris", "treble_spire", "noctua_chord", "bassline_abyss", "void_crescendo" };
            for (int i = 0; i < domains.Length; i++)
            {
                yield return LoadDomain(domains[i], i % 2 == 0 ? "karel" : "lyra", GameMode.SinglePlayer, recordIntro: false);
                yield return Record($"08_{i}_{names[i]}", 1.2f);   // follow camera first
                yield return RecordChase($"09_{i}_{names[i]}_chase", 3.6f, i);
            }

            // 6. Villain escape + "dominio superado" transition (from the last domain loaded).
            CutsceneController cutscene = CutsceneController.Instance;
            if (cutscene != null)
            {
                cutscene.BeginLevelEscape(GameSession.EnsureExists().CurrentLevelIndex);
                yield return Record("10_escape_transicion", 11f);
            }

            // 7. Ending story and results.
            Time.timeScale = 1f;
            StoryScreen.Play(StoryScreen.Story.Ending, () => { });
            yield return Record("11_final", 17f);
            while (StoryScreen.IsPlaying) yield return null;
            GameSession.EnsureExists().LastScore = 18420;
            GameSession.EnsureExists().LastTime = 263.5f;
            SceneManager.LoadScene(SceneFlow.Results);
            yield return null;
            yield return Record("12_resultados", 4f);

            Time.captureDeltaTime = 0f;
            KartHealthSpeed.Invulnerable = false;
            Time.timeScale = 1f;
        }

        private IEnumerator LoadDomain(int level, string pilot, GameMode mode, bool recordIntro)
        {
            Time.timeScale = 1f;
            GameSession session = GameSession.EnsureExists();
            session.Mode = mode;
            session.P1CharacterId = pilot;
            session.BeginRun();
            session.ControlsGuideShown = true;
            session.CurrentLevelIndex = level;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return null;
            yield return null;
            if (recordIntro)
            {
                yield return Record("06_tarjeta_cuenta", 5.6f);
            }
            int guard = 0;
            while ((Time.timeScale == 0f || RaceCountdown.IsRunning) && guard++ < Fps * 15) yield return null;
            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            if (boot != null && boot.Player1 != null && boot.Player1.GetComponent<BotKartAI>() == null)
            {
                boot.Player1.GetComponent<PlayerKartController>().SetInputScheme(PlayerKartController.InputScheme.Bot);
                boot.Player1.AddComponent<TrailerDriver>();   // drives and jumps every gap on its own
                BridgeGaps();
            }
            if (!recordIntro)
            {
                for (int i = 0; i < Fps; i++) yield return null;   // get up to speed off-camera
            }
        }

        /// <summary>
        /// Invisible floors (layer 2, which TrailerDriver's probes ignore) across the gaps between
        /// platforms: the kart still jumps every gap, but a short landing never ruins a take.
        /// </summary>
        private static void BridgeGaps()
        {
            System.Collections.Generic.List<Bounds> platforms = new System.Collections.Generic.List<Bounds>();
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c.name.Contains("_Platform")) platforms.Add(c.bounds);
            }
            platforms.Sort((a, b) => a.min.x.CompareTo(b.min.x));
            for (int i = 1; i < platforms.Count; i++)
            {
                float from = platforms[i - 1].max.x, to = platforms[i].min.x;
                if (to - from < 0.05f) continue;
                GameObject bridge = new GameObject("TrailerBridge") { layer = 2 };
                BoxCollider box = bridge.AddComponent<BoxCollider>();
                bridge.transform.position = new Vector3((from + to) * 0.5f, platforms[i].center.y, 0f);
                box.size = new Vector3(to - from + 0.2f, platforms[i].size.y, platforms[i].size.z);
            }
        }

        private IEnumerator Record(string segment, float seconds)
        {
            string dir = Path.Combine(_root, segment);
            Directory.CreateDirectory(dir);
            int frames = Mathf.RoundToInt(seconds * Fps);
            for (int f = 0; f < frames; f++)
            {
                yield return null;
                CaptureFrame(Path.Combine(dir, $"f{f:00000}.jpg"));
            }
        }

        /// <summary>A camera that tracks the kart from the side/front, sweeping around it.</summary>
        private IEnumerator RecordChase(string segment, float seconds, int variant)
        {
            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            if (boot == null || boot.Player1 == null) yield break;
            Transform kart = boot.Player1.transform;
            Camera[] gameplay = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera c in gameplay) c.enabled = false;
            Camera cam = new GameObject("ChaseCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 900f;
            cam.fieldOfView = 52f;
            NeonPostFx.Ensure();

            string dir = Path.Combine(_root, segment);
            Directory.CreateDirectory(dir);
            int frames = Mathf.RoundToInt(seconds * Fps);
            float side = variant % 2 == 0 ? 1f : -1f;
            for (int f = 0; f < frames; f++)
            {
                yield return null;
                float k = f / (float)frames;
                // Sweep from behind-side to front-side while staying with the kart.
                float angle = Mathf.Lerp(-35f, 70f, k) * side;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, -7.5f);
                Vector3 target = kart.position + kart.forward * 2f + Vector3.up * 1.1f;
                cam.transform.position = kart.position + kart.rotation * offset + Vector3.up * (2.2f + 0.8f * Mathf.Sin(k * Mathf.PI));
                cam.transform.LookAt(target);
                CaptureFrame(Path.Combine(dir, $"f{f:00000}.jpg"), cam);
            }
            Object.Destroy(cam.gameObject);
            foreach (Camera c in gameplay) if (c != null) c.enabled = true;
        }

        /// <summary>Renders the enabled cameras (or one camera without UI) and the UI into one JPG.</summary>
        private void CaptureFrame(string path, Camera only = null)
        {
            RenderTexture.active = _sceneRt;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = null;
            if (only != null)
            {
                only.targetTexture = _sceneRt;
                only.Render();
                only.targetTexture = null;
            }
            else
            {
                Camera[] cameras = Camera.allCameras;
                System.Array.Sort(cameras, (x, y) => x.depth.CompareTo(y.depth));
                foreach (Camera c in cameras)
                {
                    RenderTexture previous = c.targetTexture;
                    c.targetTexture = _sceneRt;
                    c.Render();
                    c.targetTexture = previous;
                }
            }
            RenderTexture.active = _sceneRt;
            _scene.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;

            Color32[] basePixels = _scene.GetPixels32();
            if (only == null)
            {
                RenderUi();
                Color32[] uiPixels = _ui.GetPixels32();
                for (int i = 0; i < basePixels.Length; i++)
                {
                    float a = uiPixels[i].a / 255f;
                    if (a <= 0f) continue;
                    basePixels[i] = new Color32(
                        (byte)Mathf.Min(255, uiPixels[i].r + basePixels[i].r * (1f - a)),
                        (byte)Mathf.Min(255, uiPixels[i].g + basePixels[i].g * (1f - a)),
                        (byte)Mathf.Min(255, uiPixels[i].b + basePixels[i].b * (1f - a)), 255);
                }
                _scene.SetPixels32(basePixels);
                _scene.Apply(false);
            }
            File.WriteAllBytes(path, _scene.EncodeToJPG(90));
        }

        private void RenderUi()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            GameObject uiCamObject = new GameObject("CaptureUiCam");
            Camera uiCam = uiCamObject.AddComponent<Camera>();
            uiCam.enabled = false;
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCam.cullingMask = 1 << 31;
            uiCam.orthographic = true;
            uiCam.targetTexture = _uiRt;

            System.Collections.Generic.List<(Transform t, int layer)> moved = new System.Collections.Generic.List<(Transform, int)>();
            RenderMode[] modes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                foreach (Transform t in canvases[i].GetComponentsInChildren<Transform>(true))
                {
                    moved.Add((t, t.gameObject.layer));
                    t.gameObject.layer = 31;
                }
                modes[i] = canvases[i].renderMode;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = uiCam;
                canvases[i].planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();
            uiCam.Render();
            for (int i = 0; i < canvases.Length; i++) canvases[i].renderMode = modes[i];
            foreach ((Transform t, int layer) in moved) if (t != null) t.gameObject.layer = layer;
            RenderTexture.active = _uiRt;
            _ui.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            Object.Destroy(uiCamObject);
        }

        /// <summary>Writes the synthesized music of every domain and the menu as WAV for the soundtrack.</summary>
        private void ExportMusic()
        {
            string dir = Path.Combine(_root, "audio");
            Directory.CreateDirectory(dir);
            foreach (NitroRhythm.Data.LevelDefinition level in NitroRhythm.Data.PrototypeData.Instance.PlayableLevels)
            {
                WriteWav(Path.Combine(dir, level.id + ".wav"), DomainMusic.Create(level.id));
            }
            WriteWav(Path.Combine(dir, "menu.wav"), MusicGenerator.CreateDemoLoop(112f, 8));
            WriteWav(Path.Combine(dir, "sfx_goal.wav"), SfxLibrary.Goal);
            WriteWav(Path.Combine(dir, "sfx_boost.wav"), SfxLibrary.Boost);
            WriteWav(Path.Combine(dir, "sfx_impact.wav"), SfxLibrary.Impact);
        }

        private static void WriteWav(string path, AudioClip clip)
        {
            if (clip == null) return;
            float[] data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                int bytes = data.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)clip.channels); w.Write(clip.frequency);
                w.Write(clip.frequency * clip.channels * 2); w.Write((short)(clip.channels * 2)); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float s in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            }
        }
    }

    /// <summary>Trailer autopilot: full throttle down the middle, jumping just before every edge.</summary>
    public class TrailerDriver : MonoBehaviour
    {
        private PlayerKartController _kart;
        private float _lastJump;
        private const int Mask = ~(1 << 2);

        private void Update()
        {
            if (_kart == null) { _kart = GetComponent<PlayerKartController>(); return; }
            // Aim at a point on the centre line ahead (corrects heading as well as drift).
            Vector3 aim = new Vector3(transform.position.x + 12f, transform.position.y, 0f) - transform.position;
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            float steer = Mathf.Clamp(Vector3.SignedAngle(flatForward, aim, Vector3.up) / 20f, -1f, 1f);
            _kart.SetDriveInput(1f, steer);
            if (!_kart.IsGrounded || Time.time - _lastJump < 0.45f) return;
            Vector3 origin = transform.position + Vector3.up * 0.3f;
            float ahead = Mathf.Clamp(Mathf.Abs(_kart.CurrentSpeed) * 0.12f, 2f, 7f);
            bool gap = !Physics.Raycast(origin + Vector3.right * ahead, Vector3.down, 4f, Mask, QueryTriggerInteraction.Ignore);
            bool wall = Physics.Raycast(origin, Vector3.right, 5f, Mask, QueryTriggerInteraction.Ignore);
            if (gap || wall)
            {
                _kart.RequestJump();
                _lastJump = Time.time;
            }
        }
    }
}
