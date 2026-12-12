using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NitroRhythm.UI
{
    /// <summary>
    /// Boot splash (≈3.6 s, once per session, any key or click skips it): "SENA presenta", then the
    /// NITRO / RHYTHM logo slams in letter by letter with a flash, a shock ring and a bass hit, and the
    /// splash fades into the main menu.
    /// </summary>
    public class BootSplash : MonoBehaviour
    {
        public static bool IsPlaying { get; private set; }

        private RectTransform _root;
        private CanvasGroup _group;
        private bool _skip;

        public static void Play(Transform canvas)
        {
            GameObject go = new GameObject("BootSplash", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            go.transform.SetAsLastSibling();
            BootSplash splash = go.AddComponent<BootSplash>();
            splash.StartCoroutine(splash.Run());
        }

        private IEnumerator Run()
        {
            IsPlaying = true;
            _root = (RectTransform)transform;
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
            _group = gameObject.AddComponent<CanvasGroup>();

            Image black = UIFactory.CreatePanel(_root, "Black", new Color(0.005f, 0.004f, 0.02f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            black.raycastTarget = true;

            // 1. "SENA presenta"
            TextMeshProUGUI presents = UIFactory.CreateLabel(_root, "Presents", "SENA  ·  REGIONAL NARIÑO  PRESENTA", 30f, UIFactory.TextSoft);
            Center(presents.rectTransform, new Vector2(0f, 0f), new Vector2(1400f, 50f));
            presents.characterSpacing = 14f;
            yield return Animate(0.5f, k => presents.alpha = k);
            yield return Wait(0.7f);
            yield return Animate(0.35f, k => presents.alpha = 1f - k);
            if (_skip) { yield return Finish(); yield break; }

            // 2. Logo: letters drop in, then a flash and a shock ring on the "beat".
            RectTransform logo = new GameObject("Logo", typeof(RectTransform)).GetComponent<RectTransform>();
            logo.SetParent(_root, false);
            Center(logo, new Vector2(0f, 30f), new Vector2(1600f, 320f));
            TextMeshProUGUI nitro = UIFactory.CreateTitle(logo, "Nitro", "NITRO", 170f, UIFactory.NeonCyan, UIFactory.NeonCyan);
            Center(nitro.rectTransform, new Vector2(0f, 80f), new Vector2(1600f, 190f));
            nitro.characterSpacing = 18f;
            TextMeshProUGUI rhythm = UIFactory.CreateTitle(logo, "Rhythm", "RHYTHM", 170f, UIFactory.NeonPink, UIFactory.NeonPink);
            Center(rhythm.rectTransform, new Vector2(0f, -90f), new Vector2(1600f, 190f));
            rhythm.characterSpacing = 18f;
            nitro.maxVisibleCharacters = 0;
            rhythm.maxVisibleCharacters = 0;

            for (int i = 1; i <= 6 && !_skip; i++)
            {
                nitro.maxVisibleCharacters = Mathf.Min(5, i);
                rhythm.maxVisibleCharacters = i;
                NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.UiHover, 0.8f, 0.8f + i * 0.08f);
                yield return Wait(0.07f);
            }
            nitro.maxVisibleCharacters = 99;
            rhythm.maxVisibleCharacters = 99;

            Image flash = UIFactory.CreatePanel(_root, "Flash", new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            flash.raycastTarget = false;
            Image ring = UIFactory.CreatePanel(_root, "Ring", UIFactory.NeonCyan, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            ring.sprite = UIFactory.RingSprite;
            ring.raycastTarget = false;
            Center(ring.rectTransform, new Vector2(0f, 30f), new Vector2(200f, 200f));
            TextMeshProUGUI tagline = UIFactory.CreateLabel(_root, "Tagline", "CARRERAS AL RITMO DE TU MÚSICA", 32f, Color.white);
            Center(tagline.rectTransform, new Vector2(0f, -250f), new Vector2(1400f, 50f));
            tagline.characterSpacing = 16f;
            tagline.alpha = 0f;
            NitroRhythm.Audio.SfxPlayer.Play(NitroRhythm.Audio.SfxLibrary.Goal, 1f, 0.9f);

            yield return Animate(0.7f, k =>
            {
                float e = 1f - Mathf.Pow(1f - k, 3f);
                logo.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, e);
                flash.color = new Color(1f, 1f, 1f, k < 0.12f ? k / 0.12f * 0.35f : Mathf.Lerp(0.35f, 0f, (k - 0.12f) / 0.6f));
                ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(200f, 2400f, e);
                ring.color = new Color(UIFactory.NeonCyan.r, UIFactory.NeonCyan.g, UIFactory.NeonCyan.b, 1f - k);
                tagline.alpha = Mathf.Clamp01((k - 0.4f) * 2f);
                tagline.characterSpacing = Mathf.Lerp(40f, 16f, e);
            });
            yield return Wait(0.9f);
            yield return Finish();
        }

        private IEnumerator Finish()
        {
            float start = _group.alpha;
            yield return Animate(0.5f, k => _group.alpha = Mathf.Lerp(start, 0f, k), ignoreSkip: true);
            IsPlaying = false;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (!_skip && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) _skip = true;
        }

        private void OnDestroy() => IsPlaying = false;

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds && !_skip) { t += NitroRhythm.Core.UiTime.Delta; yield return null; }
        }

        private IEnumerator Animate(float duration, System.Action<float> step, bool ignoreSkip = false)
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

        private static void Center(RectTransform r, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = position;
            r.sizeDelta = size;
        }
    }
}
