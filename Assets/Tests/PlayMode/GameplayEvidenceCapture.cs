using System.Collections;
using System.IO;
using NUnit.Framework;
using NitroRhythm.Controls;
using NitroRhythm.Core;
using NitroRhythm.Player;
using NitroRhythm.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NitroRhythm.Tests
{
    /// <summary>
    /// Evidence generator (AA3/AA4). Only runs when NITRO_SHOT_DIR is set: plays the
    /// real gameplay scene, forces the HUD events and saves full-screen captures.
    /// </summary>
    public class GameplayEvidenceCapture
    {
        /// <summary>
        /// Renders every gameplay camera (split-screen viewports preserved) and then the
        /// UI canvases into one texture. Works in batch mode, unlike ScreenCapture.
        /// </summary>
        private static IEnumerator Shot(string dir, string file, int width = 1280, int height = 720)
        {
            yield return null;

            RenderTexture rt = new RenderTexture(width, height, 24);

            Camera[] cameras = Camera.allCameras;
            System.Array.Sort(cameras, (x, y) => x.depth.CompareTo(y.depth));
            for (int i = 0; i < cameras.Length; i++)
            {
                RenderTexture previous = cameras[i].targetTexture;
                cameras[i].targetTexture = rt;
                cameras[i].Render();
                cameras[i].targetTexture = previous;
            }

            // Scene pixels first.
            RenderTexture.active = rt;
            Texture2D scene = new Texture2D(width, height, TextureFormat.RGBA32, false);
            scene.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;

            // UI rendered separately over transparent black, then composited.
            RenderTexture uiRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            GameObject uiCamObject = new GameObject("CaptureUiCam");
            Camera uiCam = uiCamObject.AddComponent<Camera>();
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCam.cullingMask = 1 << 31;
            uiCam.orthographic = true;
            uiCam.targetTexture = uiRt;

            // Move the UI hierarchy to a private layer so only it is drawn by the UI camera.
            System.Collections.Generic.List<(Transform t, int layer)> moved = new System.Collections.Generic.List<(Transform, int)>();
            foreach (Canvas canvas in canvases)
            {
                foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                {
                    moved.Add((t, t.gameObject.layer));
                    t.gameObject.layer = 31;
                }
            }

            RenderMode[] modes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = uiCam;
                canvases[i].planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();
            uiCam.Render();
            for (int i = 0; i < canvases.Length; i++) canvases[i].renderMode = modes[i];
            foreach ((Transform t, int layer) in moved) if (t != null) t.gameObject.layer = layer;

            RenderTexture.active = uiRt;
            Texture2D ui = new Texture2D(width, height, TextureFormat.RGBA32, false);
            ui.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;

            Color32[] basePixels = scene.GetPixels32();
            Color32[] uiPixels = ui.GetPixels32();
            for (int i = 0; i < basePixels.Length; i++)
            {
                float a = uiPixels[i].a / 255f;
                basePixels[i] = new Color32(
                    (byte)Mathf.Min(255, uiPixels[i].r + basePixels[i].r * (1f - a)),
                    (byte)Mathf.Min(255, uiPixels[i].g + basePixels[i].g * (1f - a)),
                    (byte)Mathf.Min(255, uiPixels[i].b + basePixels[i].b * (1f - a)),
                    255);
            }
            scene.SetPixels32(basePixels);
            scene.Apply();
            File.WriteAllBytes(Path.Combine(dir, file), scene.EncodeToPNG());

            Object.Destroy(scene);
            Object.Destroy(ui);
            Object.Destroy(uiCamObject);
            rt.Release();
            uiRt.Release();
            Object.Destroy(rt);
            Object.Destroy(uiRt);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CaptureGameplayHud()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);
            Time.captureDeltaTime = 1f / 30f; // deterministic frame time for batch captures

            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.SinglePlayerAndBot;

            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return new WaitForSeconds(3f);

            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            Assert.IsNotNull(boot);
            PlayerKartController kart = boot.Player1.GetComponent<PlayerKartController>();
            ScriptedInputProvider input = new ScriptedInputProvider();
            kart.SetInputProvider(input);
            input.SetDrive(1f, 0f);

            yield return new WaitForSeconds(4f);
            yield return Shot(dir, "gameplay_conduciendo.png");

            kart.ApplySpeedBoost(1.6f, 3f);
            LevelManager.Instance.ActivateCheckpoint(boot.Player1.transform.position + Vector3.right * 5f);
            boot.Player1.GetComponent<KartHealthSpeed>().ApplyVillainHit(15f);
            yield return Shot(dir, "gameplay_impacto_checkpoint_turbo.png");

            // K.O.: the kart waits 5 s with an on-screen countdown before it revives.
            boot.Player1.GetComponent<KartHealthSpeed>().ApplyVillainHit(500f);
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "gameplay_ko_cuenta_regresiva.png");
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CaptureCooperativeSplitScreen()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);
            Time.captureDeltaTime = 1f / 30f;

            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.TwoPlayerCoop;
            session.P1CharacterId = "lyra";
            session.P2CharacterId = "karel";
            session.BeginRun();

            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Shot(dir, "coop_pantalla_dividida.png");
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CaptureLevelIntroCards()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);
            foreach (int level in new[] { 1, 3, 7 })
            {
                GameSession session = GameSession.EnsureExists();
                session.Mode = GameMode.SinglePlayer;
                session.BeginRun();
                session.CurrentLevelIndex = level;
                SceneManager.LoadScene(SceneFlow.Gameplay);
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Shot(dir, $"tarjeta_nivel_{level}.png");
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CaptureControlsGuides()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }
            Directory.CreateDirectory(dir);

            // Start of the first level: card, then the guide waits for the player.
            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.TwoPlayerCoop;
            session.BeginRun();
            SceneManager.LoadScene(SceneFlow.Gameplay);
            float guard = 0f;
            while (!ControlsOverlay.IsOpen && guard < 25f) { yield return null; guard += Time.unscaledDeltaTime; }
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(ControlsOverlay.IsOpen, "En el primer nivel debe salir la guía de controles al inicio.");
            Assert.AreEqual(0f, Time.timeScale, "El juego espera mientras se lee la guía.");
            yield return Shot(dir, "guia_inicio_cooperativo.png");

            foreach (GameMode mode in new[] { GameMode.SinglePlayer, GameMode.ThreePlayerShowdown })
            {
                ControlsOverlay old = Object.FindFirstObjectByType<ControlsOverlay>();
                if (old != null) old.Close();
                ControlsOverlay.Show(mode, false);
                yield return null;
                yield return Shot(dir, $"guia_{mode}.png");
            }
            foreach (ControlsOverlay open in Object.FindObjectsByType<ControlsOverlay>(FindObjectsSortMode.None)) open.Close();
            yield return null;
            Time.timeScale = 1f;

            // Pause screen with the guide of the current mode.
            PauseMenu pause = Object.FindFirstObjectByType<PauseMenu>();
            typeof(PauseMenu).GetMethod("Toggle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(pause, null);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(dir, "pausa_con_controles.png");
            typeof(PauseMenu).GetMethod("Toggle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(pause, null);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CaptureCharacterSelectAndResults()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Time.captureDeltaTime = 1f / 30f;

            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.TwoPlayerCoop;
            session.LastScore = 18450;
            session.LastTime = 187.42f;

            SceneManager.LoadScene(SceneFlow.CharacterSelect);
            yield return new WaitForSeconds(2f);
            yield return Shot(dir, "seleccion_personajes.png");

            // The same screen at other window shapes (browser canvas 16:10, 4:3, ultra-wide).
            CharacterSelectScreen select = Object.FindFirstObjectByType<CharacterSelectScreen>();
            var layout = typeof(CharacterSelectScreen).GetMethod("LayoutStage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var size in new[] { (960, 600), (1024, 768), (1680, 720) })
            {
                Camera.main.aspect = (float)size.Item1 / size.Item2;
                layout.Invoke(select, null);
                yield return null;
                yield return Shot(dir, $"seleccion_{size.Item1}x{size.Item2}.png", size.Item1, size.Item2);
            }
            Camera.main.ResetAspect();
            layout.Invoke(select, null);

            SceneManager.LoadScene(SceneFlow.Results);
            yield return new WaitForSeconds(2f);
            yield return Shot(dir, "resultados_con_tiempo.png");

            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator CaptureEveryDomain()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Time.captureDeltaTime = 1f / 30f;
            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.SinglePlayer;

            int total = NitroRhythm.Data.PrototypeData.Instance.PlayableCount;
            for (int level = 1; level <= total; level++)
            {
                session.BeginRun();
                session.CurrentLevelIndex = level;
                SceneManager.LoadScene(SceneFlow.Gameplay);
                yield return new WaitForSecondsRealtime(1.2f);

                if (level == 3) yield return Shot(dir, "intro_dominio3.png");

                yield return new WaitForSecondsRealtime(3.2f);

                TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
                if (boot == null || boot.Player1 == null) continue;

                // Fixed fly-over camera behind the start of the track (independent of the kart).
                Camera[] gameplayCameras = Camera.allCameras;
                foreach (Camera c in gameplayCameras) c.enabled = false;
                GameObject camObject = new GameObject("OverviewCam");
                Camera overview = camObject.AddComponent<Camera>();
                overview.fieldOfView = 62f;
                overview.clearFlags = CameraClearFlags.Skybox;
                overview.farClipPlane = 800f;
                overview.transform.position = new Vector3(-13f, 5.2f, 0f);
                overview.transform.LookAt(new Vector3(34f, 2f, 0f));
                yield return Shot(dir, $"dominio_{level}.png");
                Object.Destroy(camObject);
                foreach (Camera c in gameplayCameras) if (c != null) c.enabled = true;
            }

            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureInterfaceScreens()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Time.captureDeltaTime = 1f / 30f;
            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.TwoPlayerCoop;
            session.BeginRun();
            session.LastScore = 9240;
            session.LastTime = 412.37f;

            SceneManager.LoadScene(SceneFlow.MainMenu);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot(dir, "ui_menu_principal.png");

            SceneManager.LoadScene(SceneFlow.CharacterSelect);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot(dir, "ui_seleccion.png");

            SceneManager.LoadScene(SceneFlow.Results);
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Shot(dir, "ui_resultados.png");

            session.Mode = GameMode.SinglePlayerAndBot;
            session.CurrentLevelIndex = 5;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot(dir, "ui_intro_dominio5.png");
            yield return new WaitForSecondsRealtime(3.5f);

            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            if (boot != null && boot.Player1 != null)
            {
                PlayerKartController kart = boot.Player1.GetComponent<PlayerKartController>();
                kart.SetInputScheme(PlayerKartController.InputScheme.Bot);
                boot.Player1.AddComponent<BotKartAI>();
                yield return new WaitForSeconds(1.1f);
            }
            yield return Shot(dir, "ui_hud_dominio5.png");

            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureVillainAttacks()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }

            Directory.CreateDirectory(dir);
            Time.captureDeltaTime = 1f / 30f;
            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.SinglePlayer;
            session.BeginRun();
            session.CurrentLevelIndex = 7;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return new WaitForSecondsRealtime(3.8f);

            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            Assert.IsNotNull(boot);
            NitroRhythm.Combat.VillainBoss villain = boot.Villain.GetComponent<NitroRhythm.Combat.VillainBoss>();
            // The player stays at the start so the camera frames the kart, the marker and the incoming shot.
            System.Collections.Generic.List<NitroRhythm.Combat.VillainBoss.AttackKind> kinds = new System.Collections.Generic.List<NitroRhythm.Combat.VillainBoss.AttackKind>();
            villain.Attacked += k => kinds.Add(k);

            float waited = 0f;
            while (kinds.Count < 1 && waited < 25f)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            yield return new WaitForSeconds(0.55f);
            yield return Shot(dir, "villano_ataque.png");        // projectile in flight + impact marker
            yield return new WaitForSeconds(0.75f);
            yield return Shot(dir, "villano_impacto.png");       // after the explosion

            // Let it play a while and report how the villain behaved.
            yield return new WaitForSeconds(12f);
            Debug.Log($"[VillainReport] attacks in ~{waited + 13.5f:F0}s of play: {kinds.Count} -> {string.Join(",", kinds)}; gap to player {villain.transform.position.x - boot.Player1.transform.position.x:F0} m");

            Time.captureDeltaTime = 0f;
            Assert.GreaterOrEqual(kinds.Count, 3, "El villano debe atacar varias veces.");
        }


        /// <summary>Renders one camera alone to a PNG (close-ups that the split-screen Shot cannot frame).</summary>
        private static void RenderCamera(Camera cam, string path, int width = 960, int height = 640)
        {
            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }

        /// <summary>Round 6 evidence: animated pilots/wheels in a race, beat lines and the 2D transition.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureRound6AnimationAndTransition()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }
            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);

            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.SinglePlayer;
            session.P1CharacterId = "lyra";
            session.BeginRun();
            session.ControlsGuideShown = true;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return new WaitForSecondsRealtime(0.5f);
            float guard = 0f;
            while (Time.timeScale == 0f && guard < 10f) { yield return null; guard += Time.unscaledDeltaTime; }

            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            ScriptedInputProvider drive = new ScriptedInputProvider();
            boot.Player1.GetComponent<NitroRhythm.Player.PlayerKartController>().SetInputProvider(drive);
            drive.SetDrive(1f, 0f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot(dir, "r6_carrera_recta.png");
            drive.SetDrive(1f, -0.8f);   // turning left: pilot steers, leans and looks into the turn
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Shot(dir, "r6_carrera_curva.png");

            // Close-ups from the side and from the front-left with a temporary camera.
            Transform kart = boot.Player1.transform;
            Camera close = new GameObject("CloseUp").AddComponent<Camera>();
            close.clearFlags = CameraClearFlags.Skybox;
            close.fieldOfView = 40f;
            close.transform.position = kart.position + kart.right * -7f + Vector3.up * 2.2f + kart.forward * 1f;
            close.transform.LookAt(kart.position + Vector3.up * 1.4f);
            RenderCamera(close, Path.Combine(dir, "r6_kart_lado_curva.png"));
            close.transform.position = kart.position + kart.forward * 6.5f + kart.right * -3f + Vector3.up * 2.6f;
            close.transform.LookAt(kart.position + Vector3.up * 1.6f);
            RenderCamera(close, Path.Combine(dir, "r6_piloto_frente_curva.png"));
            NitroRhythm.Player.KartAnimator animator = boot.Player1.GetComponent<NitroRhythm.Player.KartAnimator>();
            if (animator != null && animator.Pilot != null) animator.Pilot.Celebrate(5f);
            drive.SetDrive(0f, 0f);
            yield return new WaitForSecondsRealtime(0.8f);
            close.transform.position = kart.position + kart.forward * 6.5f + kart.right * -3f + Vector3.up * 2.6f;
            close.transform.LookAt(kart.position + Vector3.up * 1.6f);
            RenderCamera(close, Path.Combine(dir, "r6_piloto_celebra.png"));
            Object.Destroy(close.gameObject);

            // 2D level transition frames.
            NitroRhythm.UI.LevelTransition.Play(1, () => { });
            float[] at = { 0.35f, 0.9f, 1.9f, 3.2f, 4.0f };
            float elapsed = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                yield return new WaitForSecondsRealtime(at[i] - elapsed);
                elapsed = at[i];
                yield return Shot(dir, $"r6_transicion_{i + 1}.png");
            }
            yield return new WaitForSecondsRealtime(2f);
            Time.timeScale = 1f;
        }


        /// <summary>
        /// Showcase renders of the 7 domains (no HUD, cinematic camera) used by the domain intro cards,
        /// the level transition and the story screens. Runs only with NITRO_DOMAIN_SHOTS set to the
        /// output folder (Assets/Resources/NitroRhythm/UI/DomainShots).
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator CaptureDomainShowcase()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_DOMAIN_SHOTS");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_DOMAIN_SHOTS no definido: vistas de dominios omitidas.");
            }
            Directory.CreateDirectory(dir);

            NitroRhythm.Data.LevelDefinition[] levels = NitroRhythm.Data.PrototypeData.Instance.PlayableLevels;
            GameSession session = GameSession.EnsureExists();
            for (int i = 0; i < levels.Length; i++)
            {
                Time.timeScale = 1f;
                session.Mode = GameMode.SinglePlayer;
                session.P1CharacterId = i % 2 == 0 ? "lyra" : "karel";
                session.BeginRun();
                session.ControlsGuideShown = true;
                session.CurrentLevelIndex = i + 1;
                SceneManager.LoadScene(SceneFlow.Gameplay);
                yield return new WaitForSecondsRealtime(0.6f);
                float guard = 0f;
                while (Time.timeScale == 0f && guard < 12f) { yield return null; guard += Time.unscaledDeltaTime; }
                Time.timeScale = 1f;

                TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
                ScriptedInputProvider drive = new ScriptedInputProvider();
                boot.Player1.GetComponent<PlayerKartController>().SetInputProvider(drive);
                KartHealthSpeed health = boot.Player1.GetComponent<KartHealthSpeed>();
                drive.SetDrive(1f, 0f);
                yield return new WaitForSecondsRealtime(1.4f);
                drive.SetDrive(1f, 0.35f);
                yield return new WaitForSecondsRealtime(0.35f);

                foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
                Transform kart = boot.Player1.transform;
                Camera cam = new GameObject("ShowcaseCam").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.fieldOfView = 50f;
                cam.farClipPlane = 900f;
                NeonPostFx.Ensure();   // turns post-processing on for every camera, this one included
                cam.transform.position = kart.position + new Vector3(-11f, 6.5f, -9f);
                cam.transform.LookAt(kart.position + new Vector3(14f, 1.2f, 0f));
                yield return null;
                RenderCameraJpg(cam, Path.Combine(dir, levels[i].id + ".jpg"));
                Object.Destroy(cam.gameObject);
            }
            Time.timeScale = 1f;
        }

        private static void RenderCameraJpg(Camera cam, string path, int width = 1600, int height = 900)
        {
            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToJPG(88));
            Object.Destroy(tex);
            rt.Release();
        }


        /// <summary>Round 7 evidence: boot splash, menu, credits, story intro/ending and pause.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator CaptureRound7Screens()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }
            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);
            Time.timeScale = 1f;

            SceneManager.LoadScene(SceneFlow.MainMenu);
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir, "r7_splash_1.png");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot(dir, "r7_splash_2.png");
            yield return new WaitForSecondsRealtime(2.8f);
            yield return Shot(dir, "r7_menu.png");
            Object.FindFirstObjectByType<CreditsPanel>().Show();
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot(dir, "r7_creditos.png");

            StoryScreen.Play(StoryScreen.Story.Intro, () => { });
            float[] at = { 1.2f, 6.5f, 13f, 19.5f };
            float elapsed = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                yield return new WaitForSecondsRealtime(at[i] - elapsed);
                elapsed = at[i];
                yield return Shot(dir, $"r7_historia_{i + 1}.png");
            }
            float guard = 0f;
            while (StoryScreen.IsPlaying && guard < 30f) { yield return null; guard += Time.unscaledDeltaTime; }

            StoryScreen.Play(StoryScreen.Story.Ending, () => { });
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Shot(dir, "r7_final_1.png");
            yield return new WaitForSecondsRealtime(11f);
            yield return Shot(dir, "r7_final_3.png");
            guard = 0f;
            while (StoryScreen.IsPlaying && guard < 30f) { yield return null; guard += Time.unscaledDeltaTime; }

            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.TwoPlayerCoop;
            session.BeginRun();
            session.ControlsGuideShown = true;
            session.CurrentLevelIndex = 2;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(dir, "r7_tarjeta_dominio.png");
            guard = 0f;
            while (Time.timeScale == 0f && guard < 12f) { yield return null; guard += Time.unscaledDeltaTime; }
            yield return new WaitForSecondsRealtime(1f);
            Object.FindFirstObjectByType<PauseMenu>().SendMessage("Toggle");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot(dir, "r7_pausa.png");
            Time.timeScale = 1f;
        }


        /// <summary>Round 8 evidence: 3-2-1 countdown, boost trails, hit sparks, goal confetti, equalizer peaks.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureRound8Juice()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }
            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);
            Time.timeScale = 1f;
            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.SinglePlayer;
            session.P1CharacterId = "lyra";
            session.BeginRun();
            session.ControlsGuideShown = true;
            session.CurrentLevelIndex = 1;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            float guard = 0f;
            while (!NitroRhythm.UI.RaceCountdown.IsRunning && guard < 15f) { yield return null; guard += Time.unscaledDeltaTime; }
            yield return new WaitForSecondsRealtime(0.15f);
            yield return Shot(dir, "r8_cuenta_regresiva.png");
            guard = 0f;
            while (Time.timeScale == 0f && guard < 8f) { yield return null; guard += Time.unscaledDeltaTime; }

            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            PlayerKartController kart = boot.Player1.GetComponent<PlayerKartController>();
            ScriptedInputProvider drive = new ScriptedInputProvider();
            kart.SetInputProvider(drive);
            KartHealthSpeed.Invulnerable = true;
            drive.SetDrive(1f, 0f);
            yield return new WaitForSeconds(1.2f);
            kart.ApplySpeedBoost(1.6f, 3f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "r8_turbo_estela.png");

            Transform t = boot.Player1.transform;
            Camera close = new GameObject("CloseUp").AddComponent<Camera>();
            close.clearFlags = CameraClearFlags.Skybox;
            close.fieldOfView = 45f;
            NeonPostFx.Ensure();
            close.transform.position = t.position - t.forward * 7f + t.right * 3.5f + Vector3.up * 2.4f;
            close.transform.LookAt(t.position + Vector3.up * 0.8f);
            RenderCamera(close, Path.Combine(dir, "r8_turbo_cerca.png"));

            KartHealthSpeed.Invulnerable = false;
            boot.Player1.GetComponent<KartHealthSpeed>().ApplyVillainHit(5f);
            yield return new WaitForSeconds(0.08f);
            close.transform.position = t.position - t.forward * 6f + t.right * 3f + Vector3.up * 2.2f;
            close.transform.LookAt(t.position + Vector3.up * 0.8f);
            RenderCamera(close, Path.Combine(dir, "r8_chispas_golpe.png"));

            NitroRhythm.Player.KartFx.Confetti(t.position);
            yield return new WaitForSeconds(0.35f);
            close.transform.position = t.position + t.forward * 7f + t.right * 4f + Vector3.up * 3f;
            close.transform.LookAt(t.position + Vector3.up * 1.6f);
            RenderCamera(close, Path.Combine(dir, "r8_confeti_meta.png"));
            Object.Destroy(close.gameObject);
            Time.timeScale = 1f;
        }


        /// <summary>Round 9 evidence: fixed UI screens, new story panels and every domain's rhythm sections.</summary>
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator CaptureRound9()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_SHOT_DIR no definido: captura de evidencias omitida.");
            }
            Directory.CreateDirectory(dir);
            Screen.SetResolution(1280, 720, false);
            Time.timeScale = 1f;

            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.SinglePlayerAndBot;
            SceneManager.LoadScene(SceneFlow.CharacterSelect);
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot(dir, "r9_seleccion.png");

            StoryScreen.Play(StoryScreen.Story.Intro, () => { });
            float[] at = { 7f, 14f };
            float elapsed = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                yield return new WaitForSecondsRealtime(at[i] - elapsed);
                elapsed = at[i];
                yield return Shot(dir, $"r9_historia_{i + 1}.png");
            }
            float guard = 0f;
            while (StoryScreen.IsPlaying && guard < 40f) { yield return null; guard += Time.unscaledDeltaTime; }

            bool done = false;
            StoryScreen.Play(StoryScreen.Story.Crossroads, () => done = true);
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot(dir, "r9_encrucijada_1.png");
            yield return new WaitForSecondsRealtime(8f);
            yield return Shot(dir, "r9_encrucijada_eleccion.png");
            Object.FindFirstObjectByType<StoryScreen>().SendMessage("Update");
            foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
                if (b.name.ToUpperInvariant().Contains("CONTINUAR")) b.onClick.Invoke();
            guard = 0f;
            while (!done && guard < 10f) { yield return null; guard += Time.unscaledDeltaTime; }

            string[] features = { "HopTile0", "SoundWall", "BeatSpikes", "LivingDrum", "FlightRing0", "Dissonance" };
            for (int level = 1; level <= 7; level++)
            {
                session.Mode = GameMode.SinglePlayer;
                session.P1CharacterId = level % 2 == 0 ? "karel" : "lyra";
                session.BeginRun();
                session.ControlsGuideShown = true;
                session.CurrentLevelIndex = level;
                SceneManager.LoadScene(SceneFlow.Gameplay);
                yield return new WaitForSecondsRealtime(0.5f);
                if (level == 2 || level == 5) yield return Shot(dir, $"r9_tarjeta_{level}.png");
                guard = 0f;
                while (Time.timeScale == 0f && guard < 15f) { yield return null; guard += Time.unscaledDeltaTime; }
                yield return new WaitForSeconds(4.5f);
                if (level == 1 || level == 7) yield return Shot(dir, $"r9_carrera_{level}.png");

                // Rhythm feedback popup + race chatter in the real HUD.
                PlayerKartController p1 = TestSceneBootstrapper.Instance.Player1.GetComponent<PlayerKartController>();
                if (level == 1)
                {
                    for (int i = 0; i < 5; i++) RhythmJudge.Report(p1, RhythmGrade.Perfect);
                    yield return new WaitForSecondsRealtime(0.15f);
                    yield return Shot(dir, "r9_perfecto_combo.png");
                }

                // Overview of the first section of each kind in this domain.
                Camera cam = new GameObject("FeatureCam").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.fieldOfView = 55f;
                foreach (string name in features)
                {
                    GameObject target = null;
                    float best = float.MaxValue;
                    foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    {
                        if (t.name != name) continue;
                        if (t.position.x < best) { best = t.position.x; target = t.gameObject; }
                    }
                    if (target == null) continue;
                    Vector3 p = target.transform.position;
                    bool run = name == "HopTile0" || name == "FlightRing0";
                    cam.transform.position = p + new Vector3(run ? -16f : -14f, run ? 9f : 6f, run ? 10f : 9f);
                    cam.transform.LookAt(p + new Vector3(run ? 22f : 2f, run ? 0f : 1f, 0f));
                    yield return null;
                    RenderCamera(cam, Path.Combine(dir, $"r9_d{level}_{name.ToLowerInvariant().TrimEnd('0')}.png"), 960, 540);
                }
                Object.Destroy(cam.gameObject);
            }

            // The level-change dialogue (Vox's taunt card).
            NitroRhythm.Narrative.DialogueSystem.Instance.Play(NitroRhythm.Data.PrototypeData.Instance.GetCutscene("outro_echoris"), () => { });
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot(dir, "r9_dialogo_vox.png");
            Time.timeScale = 1f;
        }


        /// <summary>
        /// Key art for the cover/poster: both heroes side by side, low front camera, the villain behind.
        /// Writes keyart_wide.jpg (3840x2160) and keyart_tall.jpg (2160x3840) to NITRO_KEYART_DIR.
        /// </summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureKeyArt()
        {
            string dir = System.Environment.GetEnvironmentVariable("NITRO_KEYART_DIR");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("NITRO_KEYART_DIR no definido: arte de portada omitido.");
            }
            Directory.CreateDirectory(dir);
            int[] domains = { 5 };   // Treble Spire: the chosen cover
            foreach (int level in domains)
            {
                yield return KeyArtShot(dir, level);
            }
        }

        private IEnumerator KeyArtShot(string dir, int level)
        {
            Time.timeScale = 1f;
            GameSession session = GameSession.EnsureExists();
            session.Mode = GameMode.TwoPlayerCoop;
            session.P1CharacterId = "lyra";
            session.P2CharacterId = "karel";
            session.BeginRun();
            session.ControlsGuideShown = true;
            session.CurrentLevelIndex = level;
            SceneManager.LoadScene(SceneFlow.Gameplay);
            yield return null;
            float guard = 0f;
            while ((Time.timeScale == 0f || NitroRhythm.UI.RaceCountdown.IsRunning) && guard < 20f) { yield return null; guard += Time.unscaledDeltaTime; }
            yield return new WaitForSeconds(0.3f);

            TestSceneBootstrapper boot = TestSceneBootstrapper.Instance;
            KartHealthSpeed.Invulnerable = true;
            PlayerKartController k1 = boot.Player1.GetComponent<PlayerKartController>();
            PlayerKartController k2 = boot.Player2.GetComponent<PlayerKartController>();
            ScriptedInputProvider d1 = new ScriptedInputProvider(), d2 = new ScriptedInputProvider();
            k1.SetInputProvider(d1);
            k2.SetInputProvider(d2);
            d1.SetDrive(1f, 0f);
            d2.SetDrive(1f, 0f);
            k1.ApplySpeedBoost(1.3f, 6f);
            k2.ApplySpeedBoost(1.3f, 6f);
            yield return new WaitForSeconds(0.8f);
            // Freeze on a frame where both karts are on the ground and still on the track.
            guard = 0f;
            while (guard < 4f && !(k1.IsGrounded && k2.IsGrounded && boot.Player1.transform.position.y > -1f && boot.Player2.transform.position.y > -1f))
            {
                yield return null;
                guard += Time.deltaTime;
            }
            Time.timeScale = 0f;

            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            Vector3 a = boot.Player1.transform.position, b = boot.Player2.transform.position;
            Vector3 mid = (a + b) * 0.5f;
            Vector3 fwd = Vector3.right, right = Vector3.back;
            Camera cam = new GameObject("KeyArtCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 1200f;
            NeonPostFx.Ensure();

            // Front three-quarter, low: karts big, the domain's scenery behind them.
            cam.fieldOfView = 34f;
            cam.transform.position = mid + fwd * 9.5f + right * 4.5f + Vector3.up * 0.9f;
            cam.transform.LookAt(mid + Vector3.up * 1.6f - fwd * 1.5f);
            RenderCameraJpg(cam, Path.Combine(dir, $"keyart_{level}_wide.jpg"), 3840, 2160);

            cam.fieldOfView = 64f;
            cam.transform.position = mid + fwd * 12.5f + right * 2f + Vector3.up * 0.9f;
            cam.transform.LookAt(mid + Vector3.up * 3.4f - fwd * 2f);
            RenderCameraJpg(cam, Path.Combine(dir, $"keyart_{level}_tall.jpg"), 2160, 3840);

            Object.Destroy(cam.gameObject);
            KartHealthSpeed.Invulnerable = false;
            Time.timeScale = 1f;
        }
    }
}
