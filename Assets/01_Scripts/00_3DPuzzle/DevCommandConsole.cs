using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class DevCommandConsole : MonoBehaviour
    {
        const float PanelHeight = 150f;
        const float FontSize = 22f;

        static readonly Color PanelColor = new Color(0.04f, 0.06f, 0.09f, 0.94f);
        static readonly Color FieldColor = new Color(0.1f, 0.14f, 0.2f, 1f);
        static readonly Color ButtonColor = new Color(0.12f, 0.42f, 0.68f, 1f);
        static readonly Color ResetButtonColor = new Color(0.55f, 0.24f, 0.16f, 1f);
        static readonly Color SpeedButtonColor = new Color(0.16f, 0.2f, 0.28f, 1f);
        static readonly Color SpeedSelectedColor = new Color(0.18f, 0.55f, 0.38f, 1f);
        static readonly Color TextColor = new Color(0.94f, 0.97f, 1f, 1f);
        static readonly float[] SpeedOptions = { 1f, 2f, 4f, 8f };
        static readonly string[] KoreanFontFamilies =
        {
            "Malgun Gothic",
            "Apple SD Gothic Neo",
            "Noto Sans CJK KR",
            "Arial Unicode MS",
            "Arial"
        };

        [SerializeField] PuzzleSession _session;
        [SerializeField] NaturalLanguageInput _language;

        static readonly Color VoiceListeningColor = new Color(0.18f, 0.55f, 0.38f, 1f);

        TMP_FontAsset _font;
        bool _ownsFont;
        TMP_InputField _input;
        TextMeshProUGUI _statusText;
        TextMeshProUGUI _voiceLabel;
        Image _voiceImage;
        TextMeshProUGUI _endpointLabel;
        Image _endpointImage;
        WhisperSpeechInput _speech;
        TextMeshProUGUI _countText;
        TextMeshProUGUI _failureText;
        TextMeshProUGUI _noticeText;
        Image[] _speedImages = System.Array.Empty<Image>();
        string _appliedStatus;
        string _appliedNotice;

        public bool SuppressOverlay { get; set; }

        void Awake()
        {
            if (_session == null)
            {
                _session = GetComponent<PuzzleSession>();
            }

            if (_language == null)
            {
                _language = GetComponent<NaturalLanguageInput>();
            }

            if (_speech == null)
            {
                _speech = GetComponent<WhisperSpeechInput>();
            }

            CreateFont();
            EnsureEventSystem();
            BuildInterface();
        }

        void Update()
        {
            if (_session == null || _countText == null || _failureText == null || _noticeText == null)
            {
                return;
            }

            _countText.text = $"명령 {_session.CommandCount}\n{_session.ElapsedSeconds:0.0}초";
            _failureText.text = $"실패 {_session.FailureCount}\n{_session.Status}";
            if (_session.Status != _appliedStatus)
            {
                _appliedStatus = _session.Status;
                _statusText.text = _session.Status;
            }

            if (_speech != null && _voiceLabel != null)
            {
                _voiceLabel.text = _speech.PhaseLabel;
                if (_voiceImage != null)
                {
                    _voiceImage.color = _speech.CurrentPhase == WhisperSpeechInput.Phase.Listening
                        ? VoiceListeningColor
                        : _speech.CurrentPhase == WhisperSpeechInput.Phase.Failed
                            ? ResetButtonColor
                            : ButtonColor;
                }
            }

            if (_speech != null && _endpointLabel != null)
            {
                _endpointLabel.text = _speech.EndpointModeLabel;
                if (_endpointImage != null)
                {
                    _endpointImage.color = _speech.CurrentEndpointMode == WhisperSpeechInput.EndpointMode.Over
                        ? VoiceListeningColor
                        : SpeedButtonColor;
                }
            }

            if (SuppressOverlay)
            {
                if (_noticeText != null)
                {
                    _noticeText.gameObject.SetActive(false);
                }

                return;
            }

            if (_session.Notice != _appliedNotice)
            {
                _appliedNotice = _session.Notice;
                _noticeText.text = _session.Notice;
                int lines = string.IsNullOrEmpty(_session.Notice) ? 0 : _session.Notice.Split('\n').Length;
                _noticeText.fontSize = lines > 4 ? 20f : 32f;
                _noticeText.gameObject.SetActive(lines > 0);
            }
        }

        void OnDestroy()
        {
            if (_ownsFont && _font != null)
            {
                Destroy(_font);
            }
        }

        public void SubmitText(string text)
        {
            if (_session == null)
            {
                return;
            }

            if (GameCommandText.TryParse(text, out _))
            {
                _session.SubmitText(text);
                ClearAndKeepFocus();
                return;
            }

            if (_language != null && !IsStructuredAttempt(text))
            {
                if (_language.Submit(text))
                {
                    ClearAndKeepFocus();
                }

                return;
            }

            _session.SubmitText(text);
            ClearAndKeepFocus();
        }

        void ClearAndKeepFocus()
        {
            if (_input == null)
            {
                return;
            }

            _input.SetTextWithoutNotify(string.Empty);
            FocusInput();
            StartCoroutine(FocusNextFrame());
        }

        IEnumerator FocusNextFrame()
        {
            yield return null;
            FocusInput();
        }

        void FocusInput()
        {
            if (_input == null)
            {
                return;
            }

            EventSystem.current?.SetSelectedGameObject(_input.gameObject);
            _input.ActivateInputField();
            _input.caretPosition = _input.text.Length;
        }

        static bool IsStructuredAttempt(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return true;
            }

            int open = text.IndexOf('(');
            if (open <= 0)
            {
                return false;
            }

            string name = text.Substring(0, open).Trim();
            return name == "Select" || name == "Move" || name == "Rotate" || name == "Interact" || name == "ResetGame" || name == "ExitGame";
        }

        void CreateFont()
        {
            for (int i = 0; i < KoreanFontFamilies.Length; i++)
            {
                _font = TMP_FontAsset.CreateFontAsset(KoreanFontFamilies[i], "Regular", 90);
                if (_font != null)
                {
                    break;
                }
            }

            if (_font == null)
            {
                _font = TMP_Settings.defaultFontAsset;
                return;
            }

            _font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            _font.name = "Puzzle3D_DevCommandFont";
            _ownsFont = true;
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("Dev Command EventSystem");
            eventSystemObject.transform.SetParent(transform, false);
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        void BuildInterface()
        {
            var canvasObject = new GameObject(
                "Dev Command Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            _failureText = CreateText(
                canvasObject.transform,
                "실패 0",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(16f, -96f),
                new Vector2(320f, -12f),
                TextAlignmentOptions.TopLeft);
            _noticeText = CreateText(
                canvasObject.transform,
                string.Empty,
                new Vector2(0.16f, 0.24f),
                new Vector2(0.84f, 0.92f),
                Vector2.zero,
                Vector2.zero,
                TextAlignmentOptions.Center);
            _noticeText.fontSize = 32f;
            _noticeText.gameObject.SetActive(false);
            _countText = CreateText(
                canvasObject.transform,
                "명령 0",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-280f, -80f),
                new Vector2(-16f, -12f),
                TextAlignmentOptions.TopRight);

            RectTransform panel = CreateRect(
                "Panel",
                canvasObject.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, PanelHeight));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = PanelColor;
            _statusText = CreateText(
                panel,
                "대기",
                new Vector2(0.72f, 0.52f),
                new Vector2(1f, 1f),
                new Vector2(8f, 4f),
                new Vector2(-12f, -6f),
                TextAlignmentOptions.MidlineLeft);
            CreateSpeedControls(panel);

            _input = CreateInput(panel);
            _input.onSubmit.AddListener(SubmitText);
            Button executeButton = CreateButton(
                panel,
                "Execute Button",
                "실행",
                new Vector2(0.46f, 0f),
                new Vector2(0.59f, 1f),
                ButtonColor);
            executeButton.onClick.AddListener(() => SubmitText(_input.text));
            Button resetButton = CreateButton(
                panel,
                "Reset Button",
                "재시작",
                new Vector2(0.59f, 0f),
                new Vector2(0.72f, 1f),
                ResetButtonColor);
            resetButton.onClick.AddListener(() => SubmitText("ResetGame()"));
            CreateVoiceStatus(canvasObject.transform);
        }

        void CreateVoiceStatus(Transform parent)
        {
            RectTransform rect = CreateRect(
                "Voice Status",
                parent,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(-78f, -58f),
                new Vector2(78f, -12f));
            _voiceImage = rect.gameObject.AddComponent<Image>();
            _voiceImage.color = ButtonColor;
            _voiceImage.raycastTarget = false;
            _voiceLabel = CreateText(rect, "음성", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            RectTransform modeRect = CreateRect(
                "Endpoint Mode",
                parent,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(86f, -58f),
                new Vector2(250f, -12f));
            _endpointImage = modeRect.gameObject.AddComponent<Image>();
            _endpointImage.color = SpeedButtonColor;
            Button modeButton = modeRect.gameObject.AddComponent<Button>();
            modeButton.targetGraphic = _endpointImage;
            _endpointLabel = CreateText(modeRect, "종료:무음", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            modeButton.onClick.AddListener(ToggleEndpointMode);
        }

        void ToggleEndpointMode()
        {
            if (_speech == null)
            {
                _speech = GetComponent<WhisperSpeechInput>();
            }

            if (_speech == null)
            {
                Debug.LogError("WhisperSpeechInput이 없습니다.");
                return;
            }

            _speech.ToggleEndpointMode();
        }

        void CreateSpeedControls(Transform panel)
        {
            _speedImages = new Image[SpeedOptions.Length];
            float width = 0.28f / SpeedOptions.Length;
            for (int i = 0; i < SpeedOptions.Length; i++)
            {
                float speed = SpeedOptions[i];
                Button button = CreateButton(
                    panel,
                    "Speed " + speed.ToString("0"),
                    speed.ToString("0") + "x",
                    new Vector2(0.72f + width * i, 0f),
                    new Vector2(0.72f + width * (i + 1f), 0.52f),
                    SpeedButtonColor);
                _speedImages[i] = button.targetGraphic as Image;
                button.onClick.AddListener(() => SetSpeed(speed));
            }

            SetSpeed(ClosestSpeed(Time.timeScale));
        }

        public void SetSpeed(float speed)
        {
            Time.timeScale = speed;
            for (int i = 0; i < _speedImages.Length; i++)
            {
                if (_speedImages[i] == null)
                {
                    continue;
                }

                _speedImages[i].color = Mathf.Approximately(SpeedOptions[i], speed)
                    ? SpeedSelectedColor
                    : SpeedButtonColor;
            }
        }

        static float ClosestSpeed(float speed)
        {
            float closest = SpeedOptions[0];
            float bestDistance = Mathf.Abs(speed - closest);
            for (int i = 1; i < SpeedOptions.Length; i++)
            {
                float distance = Mathf.Abs(speed - SpeedOptions[i]);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    closest = SpeedOptions[i];
                }
            }

            return closest;
        }

        TMP_InputField CreateInput(Transform parent)
        {
            RectTransform fieldRect = CreateRect(
                "Command Input",
                parent,
                new Vector2(0f, 0f),
                new Vector2(0.46f, 1f),
                new Vector2(16f, 16f),
                new Vector2(-8f, -16f));
            Image background = fieldRect.gameObject.AddComponent<Image>();
            background.color = FieldColor;
            TMP_InputField inputField = fieldRect.gameObject.AddComponent<TMP_InputField>();
            RectTransform textArea = CreateRect(
                "Text Area",
                fieldRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(12f, 8f),
                new Vector2(-12f, -8f));
            textArea.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = CreateText(
                textArea,
                "Select(red) Move(Front) Rotate(Left,45)",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                TextAlignmentOptions.MidlineLeft);
            placeholder.color = new Color(0.67f, 0.75f, 0.84f, 1f);
            placeholder.fontStyle = FontStyles.Italic;
            TextMeshProUGUI inputText = CreateText(
                textArea,
                string.Empty,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                TextAlignmentOptions.MidlineLeft);
            inputField.textViewport = textArea;
            inputField.textComponent = inputText;
            inputField.placeholder = placeholder;
            inputField.lineType = TMP_InputField.LineType.SingleLine;
            inputField.caretColor = TextColor;
            return inputField;
        }

        Button CreateButton(
            Transform parent,
            string objectName,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color)
        {
            RectTransform buttonRect = CreateRect(
                objectName,
                parent,
                anchorMin,
                anchorMax,
                new Vector2(8f, 16f),
                new Vector2(-8f, -16f));
            Image image = buttonRect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            CreateText(buttonRect, label, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            return button;
        }

        TextMeshProUGUI CreateText(
            Transform parent,
            string content,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect("Text", parent, anchorMin, anchorMax, offsetMin, offsetMax);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = FontSize;
            text.color = TextColor;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            return text;
        }

        static RectTransform CreateRect(
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            var child = new GameObject(objectName, typeof(RectTransform));
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }
    }
}
