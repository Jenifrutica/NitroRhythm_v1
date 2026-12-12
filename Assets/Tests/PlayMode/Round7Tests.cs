using System.Collections;
using NUnit.Framework;
using NitroRhythm.Core;
using NitroRhythm.Player;
using NitroRhythm.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace NitroRhythm.Tests
{
    /// <summary>Presentation polish: story screens, boot splash, credits and demo hotkeys.</summary>
    public class Round7Tests
    {
        [SetUp]
        public void Unpause() => Time.timeScale = 1f;

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds)
        {
            float t = 0f;
            for (int frame = 0; !condition() && t < seconds && frame < 100000; frame++)
            {
                yield return null;
                t += Time.unscaledDeltaTime;
            }
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator StoryIntro_PlaysEveryPanelAndThenContinues()
        {
            bool done = false;
            StoryScreen.Play(StoryScreen.Story.Intro, () => done = true);
            Assert.IsTrue(StoryScreen.IsPlaying);
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "El juego espera mientras se cuenta la historia.");
            yield return WaitUntil(() => done, 60f);
            Assert.IsTrue(done, "La historia debe terminar sola y continuar.");
            Assert.IsFalse(StoryScreen.IsPlaying);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator StoryEnding_StartedRightAfterAnotherStoryStaysPlaying()
        {
            // Regression: the finished story's OnDestroy used to mark the next one as finished.
            bool first = false, second = false;
            StoryScreen.Play(StoryScreen.Story.Ending, () => first = true);
            yield return WaitUntil(() => first, 60f);
            StoryScreen.Play(StoryScreen.Story.Ending, () => second = true);
            yield return null;
            yield return null;
            Assert.IsTrue(StoryScreen.IsPlaying, "La segunda historia sigue en pantalla.");
            yield return WaitUntil(() => second, 60f);
            Assert.IsTrue(second);
        }

        [UnityTest]
        public IEnumerator BootSplash_EndsOnItsOwn()
        {
            Canvas canvas = UIFactory.CreateCanvas("SplashTestCanvas", 0);
            BootSplash.Play(canvas.transform);
            yield return null;
            Assert.IsTrue(BootSplash.IsPlaying);
            yield return WaitUntil(() => !BootSplash.IsPlaying, 10f);
            Assert.IsFalse(BootSplash.IsPlaying, "El logo de inicio dura unos segundos y desaparece.");
            Object.Destroy(canvas.gameObject);
        }

        [UnityTest]
        public IEnumerator Credits_OpenAndClose()
        {
            Canvas canvas = UIFactory.CreateCanvas("CreditsTestCanvas", 0);
            CreditsPanel credits = canvas.gameObject.AddComponent<CreditsPanel>();
            credits.Build(canvas.transform);
            credits.Show();
            yield return null;
            Assert.IsTrue(CreditsPanel.IsOpen);
            credits.Hide();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(CreditsPanel.IsOpen);
            Object.Destroy(canvas.gameObject);
        }

        [UnityTest]
        public IEnumerator RaceCountdown_FreezesThenStartsOnGo()
        {
            bool go = false;
            RaceCountdown.Play(0.45f, () => go = true);
            yield return null;
            Assert.IsTrue(RaceCountdown.IsRunning);
            Assert.AreEqual(0f, Time.timeScale, "Durante el 3-2-1 el juego espera.");
            yield return WaitUntil(() => go, 6f);
            Assert.IsTrue(go, "En ¡YA! arranca la música y la carrera.");
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsNull(GameObject.Find("RaceCountdown"), "La cuenta regresiva se limpia sola.");
        }

        [Test]
        public void DemoInvulnerability_IgnoresTheVillainHits()
        {
            GameObject go = new GameObject("InvulnerableKart");
            KartHealthSpeed health = go.AddComponent<KartHealthSpeed>();
            try
            {
                KartHealthSpeed.Invulnerable = true;
                health.ApplyVillainHit(500f);
                Assert.IsFalse(health.IsDown, "Con F6 el villano no hace daño.");
            }
            finally
            {
                KartHealthSpeed.Invulnerable = false;
                Object.DestroyImmediate(go);
            }
        }
    }
}
