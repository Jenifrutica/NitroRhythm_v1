using System;
using NitroRhythm.Data;
using NitroRhythm.UI;
using TMPro;
using UnityEngine;

namespace NitroRhythm.Narrative
{
    /// <summary>
    /// Data-driven comic card player. Consumes a <see cref="CutsceneDefinition"/>
    /// (loaded from prototype_data.json) and shows a portrait panel, title and
    /// one dialogue line at a time. Advances automatically or on player input.
    /// </summary>
    public class DialogueSystem : MonoBehaviour
    {
        public static DialogueSystem Instance { get; private set; }

        [SerializeField] private float _lineDuration = 3.2f;

        private Canvas _canvas;
        private CanvasGroup _group;
        private UnityEngine.UI.Image _portrait;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _speaker;
        private TextMeshProUGUI _body;
        private TextMeshProUGUI _hint;

        private CutsceneDefinition _definition;
        private Action _onComplete;
        private int _lineIndex;
        private float _timer;
        private bool _playing;

        public bool IsPlaying => _playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildUI();
            SetVisible(false);
        }

        private void BuildUI()
        {
            _canvas = UIFactory.CreateCanvas("DialogueCanvas", 50);
            _canvas.transform.SetParent(transform, false);

            _group = _canvas.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Dimmed backdrop.
            UIFactory.CreatePanel(_canvas.transform, "Dim", new Color(0f, 0f, 0f, 0.55f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Card: portrait column on the left, text column on the right, hint along the bottom.
            UnityEngine.UI.Image card = UIFactory.CreateCard(_canvas.transform, "Card", new Color(0.05f, 0.05f, 0.11f, 0.96f),
                new Vector2(1040f, 440f), new Vector2(0f, -40f));
            Transform c = card.transform;

            _portrait = UIFactory.CreatePanel(c, "Portrait", new Color(1f, 0.15f, 0.1f, 0.9f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform portraitRect = _portrait.rectTransform;
            portraitRect.pivot = new Vector2(0f, 0.5f);
            portraitRect.sizeDelta = new Vector2(240f, 320f);
            portraitRect.anchoredPosition = new Vector2(44f, 22f);
            _portrait.preserveAspect = true;

            _speaker = UIFactory.CreateLabel(c, "Speaker", "VOX NULL", 30f, Color.white, TMPro.TextAlignmentOptions.Center);
            TopLeft(_speaker.rectTransform, new Vector2(44f, -398f), new Vector2(240f, 40f));

            _title = UIFactory.CreateLabel(c, "Title", "", 34f, UIFactory.NeonGold, TMPro.TextAlignmentOptions.Left);
            _title.characterSpacing = 4f;
            TopLeft(_title.rectTransform, new Vector2(330f, -48f), new Vector2(660f, 48f));

            UnityEngine.UI.Image rule = UIFactory.CreatePanel(c, "Rule", UIFactory.NeonGold, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            rule.sprite = UIFactory.BarSprite;
            rule.type = UnityEngine.UI.Image.Type.Sliced;
            TopLeft(rule.rectTransform, new Vector2(330f, -104f), new Vector2(180f, 6f));

            _body = UIFactory.CreateText(c, "Body", "", 34f, Color.white, TMPro.TextAlignmentOptions.TopLeft);
            _body.enableWordWrapping = true;
            TopLeft(_body.rectTransform, new Vector2(330f, -136f), new Vector2(660f, 210f));

            _hint = UIFactory.CreateLabel(c, "Hint", "ESPACIO / CLIC PARA CONTINUAR", 20f, new Color(0.7f, 0.72f, 0.85f), TMPro.TextAlignmentOptions.Right);
            TopLeft(_hint.rectTransform, new Vector2(330f, -388f), new Vector2(660f, 30f));
        }

        private static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public void Play(CutsceneDefinition definition, Action onComplete)
        {
            if (definition == null)
            {
                onComplete?.Invoke();
                return;
            }

            _definition = definition;
            _onComplete = onComplete;
            _lineIndex = 0;
            _timer = 0f;
            _playing = true;

            _title.text = definition.title;
            _speaker.text = ResolveSpeakerName(definition.speaker);
            Sprite art = NitroRhythm.UI.UIArt.RoundedPortrait(definition.speaker);
            _portrait.sprite = art;
            _portrait.color = art != null ? Color.white : CharacterDefinition.ParseHex(definition.backgroundHex, new Color(0.6f, 0.1f, 0.1f));

            SetVisible(true);
            ShowLine();
        }

        private string ResolveSpeakerName(string id)
        {
            CharacterDefinition def = PrototypeData.Instance.GetCharacter(id);
            return def != null ? def.displayName.ToUpperInvariant() : "???";
        }

        private void ShowLine()
        {
            if (_definition.lines == null || _definition.lines.Length == 0)
            {
                _body.text = _definition.taunt;
                return;
            }

            if (_lineIndex < _definition.lines.Length)
            {
                _body.text = _definition.lines[_lineIndex];
            }
            else
            {
                _body.text = _definition.taunt;
            }
        }

        private void Update()
        {
            if (!_playing) return;

            _timer += NitroRhythm.Core.UiTime.Delta;

            bool advance = _timer >= _lineDuration
                || Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetMouseButtonDown(0);

            if (advance)
            {
                Advance();
            }
        }

        private void Advance()
        {
            _timer = 0f;
            _lineIndex++;

            int total = _definition.lines != null ? _definition.lines.Length : 0;
            if (_lineIndex > total)
            {
                Finish();
                return;
            }

            ShowLine();
        }

        public void Skip()
        {
            if (!_playing) return;
            Finish();
        }

        private void Finish()
        {
            _playing = false;
            SetVisible(false);

            Action callback = _onComplete;
            _onComplete = null;
            callback?.Invoke();
        }

        private void SetVisible(bool visible)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(visible);
        }
    }
}
