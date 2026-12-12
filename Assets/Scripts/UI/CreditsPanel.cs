using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NitroRhythm.UI
{
    /// <summary>
    /// Credits overlay from the main menu: a slow, film-style roll of the credits over a dimmed stage
    /// (any key, click or the button closes it).
    /// </summary>
    public class CreditsPanel : MonoBehaviour
    {
        private const float RollSpeed = 70f;   // canvas units per second

        private GameObject _root;
        private CanvasGroup _group;
        private RectTransform _roll;
        private float _rollHeight;
        private bool _open;
        private float _openedAt;

        public static bool IsOpen { get; private set; }

        private static readonly (string kind, string text)[] Lines =
        {
            ("title", "NITRO RHYTHM"),
            ("sub", "Carreras al ritmo de tu música"),
            ("gap", ""),
            ("head", "DISEÑO, PROGRAMACIÓN Y DIRECCIÓN"),
            ("name", "Jenifer Daniela Urbano Córdoba"),
            ("gap", ""),
            ("head", "HISTORIA Y PERSONAJES"),
            ("name", "Lyra Pulse  ·  Karel Volt  ·  Vox Null"),
            ("gap", ""),
            ("head", "MODELOS 3D Y ANIMACIÓN"),
            ("body", "Modelos generados con Hunyuan3D y ajustados en Blender"),
            ("body", "Esqueletos y animaciones de los pilotos hechos en Blender"),
            ("gap", ""),
            ("head", "MÚSICA Y SONIDO"),
            ("body", "Música de los 7 dominios y efectos sintetizados por código"),
            ("body", "Pistas generadas a partir de la música (o de tu propia canción)"),
            ("gap", ""),
            ("head", "TECNOLOGÍA"),
            ("body", "Unity 6 (Universal Render Pipeline)  ·  C#"),
            ("body", "Blender  ·  Git y GitHub  ·  Mermaid  ·  Playwright"),
            ("body", "Herramientas de IA para modelado 3D y asistencia de programación"),
            ("gap", ""),
            ("head", "RECURSOS DE TERCEROS"),
            ("body", "Fuentes Orbitron y Rajdhani (SIL Open Font License)"),
            ("body", "Material Icons de Google (Apache 2.0)"),
            ("body", "Cielos HDRI de Poly Haven (CC0)"),
            ("gap", ""),
            ("head", "FORMACIÓN"),
            ("body", "Tecnología en Desarrollo de Videojuegos y Entornos Interactivos"),
            ("body", "Servicio Nacional de Aprendizaje (SENA)  ·  Regional Nariño  ·  Ficha 3336511"),
            ("gap", ""),
            ("head", "AGRADECIMIENTOS"),
            ("body", "A los instructores y compañeros del SENA"),
            ("body", "y a los jugadores que probaron el prototipo"),
            ("gap", ""),
            ("gap", ""),
            ("sub", "¡Gracias por jugar!"),
        };

        public void Build(Transform parent)
        {
            Image dim = UIFactory.CreatePanel(parent, "CreditsDim", new Color(0.01f, 0.01f, 0.04f, 0.985f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _root = dim.gameObject;
            _group = _root.AddComponent<CanvasGroup>();

            // Masked viewport so the roll fades in and out of view.
            GameObject view = new GameObject("CreditsView", typeof(RectTransform), typeof(RectMask2D));
            view.transform.SetParent(dim.transform, false);
            RectTransform viewRect = (RectTransform)view.transform;
            viewRect.anchorMin = viewRect.anchorMax = new Vector2(0.5f, 0.5f);
            viewRect.sizeDelta = new Vector2(1500f, 820f);
            viewRect.anchoredPosition = new Vector2(0f, 30f);
            view.GetComponent<RectMask2D>().softness = new Vector2Int(0, 140);

            GameObject roll = new GameObject("Roll", typeof(RectTransform));
            roll.transform.SetParent(view.transform, false);
            _roll = (RectTransform)roll.transform;
            _roll.anchorMin = _roll.anchorMax = new Vector2(0.5f, 1f);
            _roll.pivot = new Vector2(0.5f, 1f);
            _roll.sizeDelta = new Vector2(1500f, 10f);

            float y = 0f;
            foreach ((string kind, string text) in Lines)
            {
                float height;
                TextMeshProUGUI label = null;
                switch (kind)
                {
                    case "title":
                        label = UIFactory.CreateTitle(_roll, "Title", text, 96f, Color.white, UIFactory.NeonPink);
                        label.characterSpacing = 12f;
                        height = 130f;
                        break;
                    case "sub":
                        label = UIFactory.CreateLabel(_roll, "Sub", text, 36f, UIFactory.NeonCyan);
                        height = 60f;
                        break;
                    case "head":
                        label = UIFactory.CreateLabel(_roll, "Head", text, 26f, UIFactory.NeonGold);
                        label.characterSpacing = 8f;
                        height = 46f;
                        break;
                    case "name":
                        label = UIFactory.CreateTitle(_roll, "Name", text, 40f, Color.white, UIFactory.NeonCyan);
                        height = 58f;
                        break;
                    case "body":
                        label = UIFactory.CreateText(_roll, "Body", text, 28f, UIFactory.TextSoft);
                        height = 42f;
                        break;
                    default:
                        height = 44f;
                        break;
                }
                if (label != null)
                {
                    RectTransform r = label.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                    r.pivot = new Vector2(0.5f, 1f);
                    r.sizeDelta = new Vector2(1500f, height);
                    r.anchoredPosition = new Vector2(0f, -y);
                    label.enableWordWrapping = false;
                }
                y += height;
            }
            _rollHeight = y;

            UIFactory.CreateButton(dim.transform, "VOLVER", new Vector2(0f, -470f), new Vector2(340f, 70f), UIFactory.NeonCyan, Hide, UIIcons.Arrow);
            _root.SetActive(false);
            _group.alpha = 0f;
        }

        public void Show()
        {
            _open = true;
            IsOpen = true;
            _openedAt = Time.unscaledTime;
            _root.SetActive(true);
            _roll.anchoredPosition = new Vector2(0f, -820f);   // start below the view
            StopAllCoroutines();
            StartCoroutine(Fade(1f));
        }

        public void Hide()
        {
            if (!_open) return;
            _open = false;
            IsOpen = false;
            StopAllCoroutines();
            StartCoroutine(Fade(0f));
        }

        private void Update()
        {
            if (!_open) return;
            Vector2 p = _roll.anchoredPosition;
            p.y += RollSpeed * NitroRhythm.Core.UiTime.Delta;
            if (p.y > _rollHeight + 60f) p.y = -820f;   // loop the roll
            _roll.anchoredPosition = p;
            if (Time.unscaledTime - _openedAt > 0.4f && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))) Hide();
        }

        private void OnDestroy() => IsOpen = false;

        private IEnumerator Fade(float target)
        {
            float start = _group.alpha, t = 0f;
            while (t < 0.25f)
            {
                t += NitroRhythm.Core.UiTime.Delta;
                _group.alpha = Mathf.Lerp(start, target, t / 0.25f);
                yield return null;
            }
            _group.alpha = target;
            if (target <= 0f) _root.SetActive(false);
        }
    }
}
