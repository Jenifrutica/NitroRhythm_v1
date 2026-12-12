using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NitroRhythm.UI
{
    /// <summary>
    /// "3 · 2 · 1 · ¡YA!" before every domain, ticking at the tempo of the music that is about to play
    /// (so the player feels the beat before the first jump). The game stays frozen during the count;
    /// on "¡YA!" it resumes and the music starts from beat 0, in sync with the track's beat grid.
    /// </summary>
    public class RaceCountdown : MonoBehaviour
    {
        public static bool IsRunning { get; private set; }

        private static readonly Color[] Colors =
        {
            new Color(0.2f, 0.8f, 1f), new Color(1f, 0.78f, 0.15f), new Color(1f, 0.3f, 0.75f), new Color(0.25f, 1f, 0.55f),
        };

        /// <summary>Runs the count; <paramref name="onGo"/> is called on "¡YA!" (start the music there).</summary>
        public static void Play(float secondsPerBeat, Action onGo)
        {
            if (IsRunning) return;
            GameObject go = new GameObject("RaceCountdown");
            RaceCountdown countdown = go.AddComponent<RaceCountdown>();
            countdown.StartCoroutine(countdown.Run(Mathf.Clamp(secondsPerBeat, 0.42f, 0.8f), onGo));
        }

        private IEnumerator Run(float beat, Action onGo)
        {
            IsRunning = true;
            float previous = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            Canvas canvas = UIFactory.CreateCanvas("CountdownCanvas", 120);
            canvas.transform.SetParent(transform, false);
            RectTransform root = canvas.GetComponent<RectTransform>();

            string[] labels = { "3", "2", "1", "¡YA!" };
            for (int i = 0; i < labels.Length; i++)
            {
                bool go = i == labels.Length - 1;
                Color c = Colors[i];
                if (go)
                {
                    // Release the race exactly on "¡YA!": the music starts on beat 0 now.
                    Time.timeScale = previous;
                    IsRunning = false;
                    onGo?.Invoke();
                    NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.Boost, 0.9f, 1.1f);
                }
                else
                {
                    NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.Checkpoint, 0.7f, 0.8f + i * 0.08f);
                }

                Image ring = UIFactory.CreatePanel(root, "Ring", c, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                ring.sprite = UIFactory.RingSprite;
                ring.raycastTarget = false;
                Place(ring.rectTransform, new Vector2(0f, 60f), new Vector2(160f, 160f));
                TextMeshProUGUI number = UIFactory.CreateNumber(root, "Count", labels[i], go ? 190f : 230f, Color.white, c);
                Place(number.rectTransform, new Vector2(0f, 60f), new Vector2(900f, 300f));
                number.characterSpacing = go ? 8f : 0f;

                float duration = go ? 0.7f : beat;
                float t = 0f;
                while (t < duration)
                {
                    float k = t / duration;
                    float punch = 1f + 0.6f * Mathf.Pow(1f - Mathf.Clamp01(k * 3f), 2f);
                    number.rectTransform.localScale = Vector3.one * punch;
                    number.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) * 4f;
                    ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(160f, go ? 1400f : 520f, 1f - Mathf.Pow(1f - k, 3f));
                    ring.color = new Color(c.r, c.g, c.b, (1f - k) * 0.9f);
                    yield return null;
                    t += NitroRhythm.Core.UiTime.Delta;
                }
                Destroy(number.gameObject);
                Destroy(ring.gameObject);
            }

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (IsRunning)
            {
                IsRunning = false;
                if (Time.timeScale == 0f) Time.timeScale = 1f;
            }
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
