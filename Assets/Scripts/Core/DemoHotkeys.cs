using System.Collections;
using NitroRhythm.Narrative;
using NitroRhythm.Player;
using NitroRhythm.UI;
using TMPro;
using UnityEngine;

namespace NitroRhythm.Core
{
    /// <summary>
    /// Presentation shortcuts for live demos (not shown in the game's UI):
    /// F5 finishes the current domain (villain escape + "dominio superado" transition), so all seven
    /// worlds can be shown quickly; F6 toggles invulnerability against the villain's attacks.
    /// </summary>
    public class DemoHotkeys : MonoBehaviour
    {
        private TextMeshProUGUI _toast;
        private Coroutine _toastRoutine;

        private void Update()
        {
            if (Time.timeScale == 0f || StoryScreen.IsPlaying || LevelTransition.IsPlaying) return;

            if (Input.GetKeyDown(KeyCode.F5))
            {
                CutsceneController cutscene = CutsceneController.Instance;
                GameSession session = GameSession.Instance;
                if (cutscene != null && !cutscene.IsPlaying && session != null)
                {
                    Toast("DEMO · SIGUIENTE DOMINIO");
                    cutscene.BeginLevelEscape(session.CurrentLevelIndex);
                }
            }

            if (Input.GetKeyDown(KeyCode.F6))
            {
                KartHealthSpeed.Invulnerable = !KartHealthSpeed.Invulnerable;
                Toast(KartHealthSpeed.Invulnerable ? "DEMO · INVULNERABLE" : "DEMO · DAÑO NORMAL");
            }
        }

        private void Toast(string text)
        {
            if (_toast == null)
            {
                Canvas canvas = UIFactory.CreateCanvas("DemoCanvas", 150);
                canvas.transform.SetParent(transform, false);
                _toast = UIFactory.CreateLabel(canvas.transform, "DemoToast", "", 30f, UIFactory.NeonGold);
                RectTransform r = _toast.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
                r.anchoredPosition = new Vector2(0f, 150f);
                r.sizeDelta = new Vector2(900f, 44f);
                _toast.characterSpacing = 6f;
            }
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToast(text));
        }

        private IEnumerator ShowToast(string text)
        {
            _toast.text = text;
            float t = 0f;
            while (t < 2f)
            {
                t += NitroRhythm.Core.UiTime.Delta;
                _toast.alpha = t < 1.5f ? 1f : 1f - (t - 1.5f) * 2f;
                yield return null;
            }
            _toast.alpha = 0f;
        }
    }
}
