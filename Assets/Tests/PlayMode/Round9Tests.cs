using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using NitroRhythm.Audio;
using NitroRhythm.Core;
using NitroRhythm.Data;
using NitroRhythm.Player;
using NitroRhythm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace NitroRhythm.Tests
{
    /// <summary>Rhythm sections (tiles on the beat, flights, beat traps), double jump, glide and the timing judge.</summary>
    public class Round9Tests
    {
        [SetUp]
        public void Unpause()
        {
            Time.timeScale = 1f;
            RhythmJudge.ResetRace();
        }

        private static PlayerKartController MakeKart(Vector3 position)
        {
            GameObject kartObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kartObject.transform.localScale = new Vector3(2.2f, 1.2f, 3.8f);
            kartObject.transform.position = position;
            kartObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            PlayerKartController kart = kartObject.AddComponent<PlayerKartController>();
            kart.SetInputScheme(PlayerKartController.InputScheme.Bot);
            return kart;
        }

        [Test]
        public void Judge_GradesByDistanceToTheBeat()
        {
            Assert.AreEqual(RhythmGrade.Perfect, RhythmJudge.GradeOffset(0.02f, 0.5f));
            Assert.AreEqual(RhythmGrade.Good, RhythmJudge.GradeOffset(0.11f, 0.5f));
            Assert.AreEqual(RhythmGrade.Miss, RhythmJudge.GradeOffset(0.22f, 0.5f));
            Assert.AreEqual(1, RhythmJudge.Multiplier(3));
            Assert.AreEqual(4, RhythmJudge.Multiplier(60), "El multiplicador de combo tiene tope x4.");
        }

        [Test]
        public void Track_EveryDomainHasItsOwnRhythmSectionsOnTheBeatGrid()
        {
            AudioAnalysisResult analysis = AudioAnalysisResult.CreateFlat(128f, 96);
            foreach (LevelDefinition level in PrototypeData.Instance.PlayableLevels)
            {
                ProceduralTrackPlan plan = ProceduralTrackBuilder.Build(analysis, level, 0f);
                float beat = plan.cruiseSpeed * analysis.SecondsPerBeat;
                HashSet<TrackFeature> found = new HashSet<TrackFeature>();
                foreach (TrackSegment s in plan.segments)
                {
                    if (s.feature != TrackFeature.None) found.Add(s.feature);
                    float a = s.startX / beat, b = (s.startX + s.length + s.gap) / beat;
                    Assert.That(a - Mathf.Round(a), Is.EqualTo(0f).Within(0.01f), $"{level.id}: plataforma fuera del pulso.");
                    Assert.That(b - Mathf.Round(b), Is.EqualTo(0f).Within(0.01f), $"{level.id}: hueco fuera del pulso.");
                    if (s.feature == TrackFeature.HopRun || s.feature == TrackFeature.Flight)
                    {
                        Assert.AreEqual(Mathf.RoundToInt(s.gap / beat), s.lanes.Length, "Una baldosa / anillo por pulso de la sección.");
                    }
                }
                Assert.That(plan.segments[0].feature, Is.EqualTo(TrackFeature.None), $"{level.id}: el arranque es tranquilo.");
                Assert.GreaterOrEqual(found.Count, 2, $"{level.id}: al menos dos tipos de sección de ritmo.");
                foreach (TrackFeature f in found)
                    Assert.Contains(f, ProceduralTrackBuilder.Palette(level.id), $"{level.id}: {f} pertenece a la paleta del dominio.");
                Assert.IsTrue(found.Contains(TrackFeature.HopRun) || found.Contains(TrackFeature.Flight), $"{level.id}: tiene baldosas o vuelo.");
                Assert.IsNotEmpty(RhythmDirector.DomainLines(level.id), $"{level.id}: tiene diálogos de historia en carrera.");
            }
        }

        [UnityTest]
        public IEnumerator Kart_CanDoubleJumpOnceInTheAir()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            PlayerKartController kart = MakeKart(new Vector3(0f, 0.7f, 0f));
            Rigidbody rb = kart.GetComponent<Rigidbody>();
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(kart.IsGrounded);

            int jumps = 0;
            kart.Jumped += air => { if (air) jumps++; };
            kart.RequestJump();
            for (int i = 0; i < 18; i++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(kart.IsGrounded, "Primer salto en el aire.");
            float before = rb.linearVelocity.y;
            kart.RequestJump();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(rb.linearVelocity.y, before + 4f, "El doble salto vuelve a impulsar hacia arriba.");
            Assert.AreEqual(1, jumps);

            float after = rb.linearVelocity.y;
            kart.RequestJump();   // no third jump
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(rb.linearVelocity.y, after, "Sin triple salto.");
            Assert.AreEqual(1, jumps);

            Object.Destroy(kart.gameObject);
            Object.Destroy(ground);
        }

        [UnityTest]
        public IEnumerator Kart_GlidesWhileHoldingJump()
        {
            PlayerKartController kart = MakeKart(new Vector3(0f, 200f, 0f));
            Rigidbody rb = kart.GetComponent<Rigidbody>();
            kart.SetJumpHeld(true);
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(kart.IsGliding);
            Assert.GreaterOrEqual(rb.linearVelocity.y, -4f, "Planeando la caída es lenta.");
            kart.SetJumpHeld(false);
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
            Assert.Less(rb.linearVelocity.y, -10f, "Sin planear cae rápido.");
            Object.Destroy(kart.gameObject);
        }

        [UnityTest]
        public IEnumerator HopRun_BotHopsAcrossTheTilesOnTheBeat()
        {
            // Other tests leave tracks behind at the same coordinates: clear them first.
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t != null && t.parent == null && (t.name == "ProceduralTrack" || t.GetComponent<LevelManager>() != null)) Object.Destroy(t.gameObject);
            yield return null;

            GameObject go = new GameObject("TestLevelManager");
            LevelManager levelManager = go.AddComponent<LevelManager>();
            levelManager.SetAutoBuild(false);
            levelManager.GenerateFromAudio(AudioAnalysisResult.CreateFlat(120f, 96), 1, 0f);
            yield return new WaitForFixedUpdate();

            HopStart start = Object.FindFirstObjectByType<HopStart>();
            Assert.IsNotNull(start, "Percusalia tiene un tramo de baldosas.");
            int tiles = 0;
            float lastTileX = 0f;
            for (HopTile t = start.First; t != null; t = t.Next) { tiles++; lastTileX = t.transform.position.x; }
            Assert.GreaterOrEqual(tiles, 4);

            PlayerKartController kart = MakeKart(new Vector3(start.transform.position.x - 20f, 1.4f, 0f));
            kart.gameObject.AddComponent<BotKartAI>();
            int landings = 0;
            RhythmJudge.Judged += Count;
            void Count(PlayerKartController k, RhythmGrade g, int c, int p) { if (k == kart && g != RhythmGrade.Miss) landings++; }

            float maxX = float.MinValue, elapsed = 0f;
            while (elapsed < 14f && !(maxX > lastTileX + 4f && kart.Mode == PlayerKartController.MoveMode.Drive))
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                maxX = Mathf.Max(maxX, kart.transform.position.x);
            }
            RhythmJudge.Judged -= Count;

            Assert.Greater(maxX, lastTileX + 4f, $"El bot cruza las {tiles} baldosas (llegó a x={maxX:F0}, última baldosa {lastTileX:F0}).");
            Assert.GreaterOrEqual(landings, tiles - 1, "Cada baldosa cuenta como un aterrizaje en el pulso.");
            Assert.AreEqual(PlayerKartController.MoveMode.Drive, kart.Mode, "Al salir vuelve a conducir.");

            Object.Destroy(kart.gameObject);
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BeatSpikes_RiseAndFallWithTheBeat()
        {
            GameObject host = new GameObject("Spikes");
            BeatSpikes spikes = host.AddComponent<BeatSpikes>();
            spikes.Build(5f, RhythmFeatures.Glow(Color.red));
            RhythmHazard hazard = host.GetComponent<RhythmHazard>();
            bool sawArmed = false, sawSafe = false;
            float t = 0f;
            while (t < 2.5f)
            {
                yield return null;
                t += Time.deltaTime;
                if (hazard.Armed) sawArmed = true; else sawSafe = true;
            }
            Assert.IsTrue(sawArmed && sawSafe, "Los pinchos alternan entre peligrosos y seguros al compás.");
            Object.Destroy(host);
        }
    }
}
