using System;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SampleGame.SPuzzle
{
    [DisallowMultipleComponent]
    public sealed class SPuzzleNaturalLanguageUI : MonoBehaviour
    {
        private const float PanelHeight = 190f;
        private const float DefaultFontSize = 23f;
        private const float LabelFontSize = 20f;
        private const float SuccessFontSize = 56f;
        private const int SuccessDisplayMilliseconds = 500;
        private const int FailDisplayMilliseconds = 1000;

        private static readonly Color PanelColor =
            new(0.035f, 0.055f, 0.085f, 0.96f);
        private static readonly Color FieldColor =
            new(0.1f, 0.14f, 0.2f, 1f);
        private static readonly Color ButtonColor =
            new(0.12f, 0.42f, 0.68f, 1f);
        private static readonly Color ResetButtonColor =
            new(0.4f, 0.18f, 0.2f, 1f);
        private static readonly Color PrimaryTextColor =
            new(0.94f, 0.97f, 1f, 1f);
        private static readonly Color SecondaryTextColor =
            new(0.67f, 0.75f, 0.84f, 1f);
        private static readonly Color DeathCounterColor =
            new(1f, 0.3f, 0.3f, 1f);

        private static readonly string[] PreferredKoreanFonts =
        {
            "Malgun Gothic",
            "Apple SD Gothic Neo",
            "Noto Sans CJK KR",
            "Arial Unicode MS",
            "Arial"
        };

        private SPuzzleCommandExecutor commandExecutor;
        private SPuzzleStageController stageController;
        private SPuzzleHazardController hazardController;
        private SPuzzleOnnxCommandParserAdapter parserAdapter;
        private CancellationTokenSource lifetimeCancellation;
        private TMP_FontAsset uiFontAsset;
        private bool ownsUiFontAsset;
        private bool isProcessing;
        private bool isFailing;
        private int deathCount;
        private int operationVersion;
        private TMP_InputField commandInput;
        private Button executeButton;
        private Button resetButton;
        private Button resetAllButton;
        private TextMeshProUGUI recentCommandText;
        private TextMeshProUGUI actionSequenceText;
        private TextMeshProUGUI metricsText;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI deathCounterText;
        private TextMeshProUGUI resultOverlayText;
        private RectTransform successOverlay;

        public void Initialize(
            SPuzzleCommandExecutor executor,
            SPuzzleStageController stages,
            SPuzzleHazardController hazards)
        {
            commandExecutor = executor;
            stageController = stages;
            hazardController = hazards;
            stageController.StageChanged += HandleStageChanged;
            hazardController.PlayerHit += HandlePlayerHit;
            parserAdapter = new SPuzzleOnnxCommandParserAdapter();
            lifetimeCancellation = new CancellationTokenSource();
            CreateRuntimeFont();
            EnsureEventSystem();
            BuildInterface();
            commandExecutor.SetInputBlocked(true);
            SetCommandControls(false);
            resetButton.interactable = false;
            resetAllButton.interactable = false;
            SetStatus("모델 로딩 중");
            BeginModelInitialization();
        }

        private void OnDestroy()
        {
            commandExecutor?.SetInputBlocked(false);

            if (stageController != null)
            {
                stageController.StageChanged -= HandleStageChanged;
            }

            if (hazardController != null)
            {
                hazardController.PlayerHit -= HandlePlayerHit;
            }

            lifetimeCancellation?.Cancel();
            parserAdapter?.Dispose();
            lifetimeCancellation?.Dispose();

            if (ownsUiFontAsset && uiFontAsset != null)
            {
                Destroy(uiFontAsset);
            }

        }

        public bool IsModelReady =>
            parserAdapter != null && parserAdapter.IsReady;

        private async void BeginModelInitialization()
        {
            try
            {
                await parserAdapter.InitializeAsync(
                    Application.streamingAssetsPath,
                    lifetimeCancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                if (this == null)
                {
                    return;
                }

                actionSequenceText.text =
                    $"행동 시퀀스\n모델 로딩 실패: {exception.Message}";
                commandExecutor.SetInputBlocked(false);
                SetStatus("오류");
                return;
            }

            if (this == null ||
                lifetimeCancellation.IsCancellationRequested)
            {
                return;
            }

            metricsText.text =
                "신뢰도: -\n" +
                $"모델 로딩: {parserAdapter.LoadElapsedMilliseconds:F0} ms";
            commandExecutor.SetInputBlocked(false);
            SetCommandControls(true);
            resetButton.interactable = true;
            resetAllButton.interactable = true;
            hazardController.SetRunning(true);
            SetStatus("대기 중");
        }

        private void CreateRuntimeFont()
        {
            foreach (string fontFamily in PreferredKoreanFonts)
            {
                uiFontAsset = TMP_FontAsset.CreateFontAsset(
                    fontFamily,
                    "Regular",
                    90);

                if (uiFontAsset != null)
                {
                    break;
                }
            }

            if (uiFontAsset == null)
            {
                uiFontAsset = TMP_Settings.defaultFontAsset;
                return;
            }

            uiFontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            uiFontAsset.name = "SPuzzle_RuntimeKoreanFont";
            ownsUiFontAsset = true;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("SPuzzle EventSystem");
            eventSystemObject.transform.SetParent(transform, false);
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule =
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void BuildInterface()
        {
            var canvasObject = new GameObject(
                "SPuzzle Command UI",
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

            RectTransform panel = CreateRect(
                "Command Panel",
                canvasObject.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, PanelHeight));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = PanelColor;

            deathCounterText = CreateText(
                "Death Counter",
                canvasObject.transform,
                "사망 횟수: 0",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(-180f, -62f),
                new Vector2(180f, -14f),
                DefaultFontSize,
                TextAlignmentOptions.Center);
            deathCounterText.color = DeathCounterColor;

            recentCommandText = CreateText(
                "Recent Command",
                panel,
                "최근 명령\n-",
                new Vector2(0f, 0.42f),
                new Vector2(0.36f, 1f),
                new Vector2(20f, 8f),
                new Vector2(-10f, -12f),
                LabelFontSize,
                TextAlignmentOptions.TopLeft);
            actionSequenceText = CreateText(
                "Action Sequence",
                panel,
                "행동 시퀀스\n-",
                new Vector2(0.36f, 0.42f),
                new Vector2(0.68f, 1f),
                new Vector2(10f, 8f),
                new Vector2(-10f, -12f),
                LabelFontSize,
                TextAlignmentOptions.TopLeft);
            metricsText = CreateText(
                "Metrics",
                panel,
                "신뢰도: -\n처리 시간: -",
                new Vector2(0.68f, 0.42f),
                new Vector2(0.84f, 1f),
                new Vector2(10f, 8f),
                new Vector2(-8f, -12f),
                LabelFontSize,
                TextAlignmentOptions.TopLeft);
            statusText = CreateText(
                "Status",
                panel,
                "상태\n대기 중",
                new Vector2(0.84f, 0.42f),
                new Vector2(1f, 1f),
                new Vector2(8f, 8f),
                new Vector2(-18f, -12f),
                LabelFontSize,
                TextAlignmentOptions.TopLeft);

            commandInput = CreateInputField(
                panel,
                new Vector2(0f, 0f),
                new Vector2(0.58f, 0.4f),
                new Vector2(20f, 14f),
                new Vector2(-8f, -4f));
            executeButton = CreateButton(
                "Execute Button",
                panel,
                "명령 실행",
                ButtonColor,
                new Vector2(0.58f, 0f),
                new Vector2(0.72f, 0.4f),
                new Vector2(8f, 14f),
                new Vector2(-8f, -4f));
            resetButton = CreateButton(
                "Reset Button",
                panel,
                "Reset",
                ResetButtonColor,
                new Vector2(0.72f, 0f),
                new Vector2(0.84f, 0.4f),
                new Vector2(8f, 14f),
                new Vector2(-8f, -4f));
            resetAllButton = CreateButton(
                "Reset All Button",
                panel,
                "Reset All",
                ResetButtonColor,
                new Vector2(0.84f, 0f),
                new Vector2(1f, 0.4f),
                new Vector2(8f, 14f),
                new Vector2(-20f, -4f));

            successOverlay = CreateRect(
                "Success Overlay",
                canvasObject.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-220f, -70f),
                new Vector2(220f, 70f));
            Image successBackground =
                successOverlay.gameObject.AddComponent<Image>();
            successBackground.color = PanelColor;
            resultOverlayText = CreateText(
                "Success Text",
                successOverlay,
                "Success",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                SuccessFontSize,
                TextAlignmentOptions.Center);
            successOverlay.gameObject.SetActive(false);

            executeButton.onClick.AddListener(SubmitCurrentCommand);
            resetButton.onClick.AddListener(ResetPuzzle);
            resetAllButton.onClick.AddListener(ResetAll);
            commandInput.onSubmit.AddListener(SubmitFromEnter);
        }

        private TMP_InputField CreateInputField(
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            RectTransform fieldRect = CreateRect(
                "Natural Language Input",
                parent,
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax);
            Image background = fieldRect.gameObject.AddComponent<Image>();
            background.color = FieldColor;
            TMP_InputField inputField =
                fieldRect.gameObject.AddComponent<TMP_InputField>();

            RectTransform textArea = CreateRect(
                "Text Area",
                fieldRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(14f, 7f),
                new Vector2(-14f, -7f));
            textArea.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholder = CreateText(
                "Placeholder",
                textArea,
                "예: 오른쪽 오른쪽 위  또는  R R U",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                DefaultFontSize,
                TextAlignmentOptions.MidlineLeft);
            placeholder.color = SecondaryTextColor;
            placeholder.fontStyle = FontStyles.Italic;

            TextMeshProUGUI inputText = CreateText(
                "Input Text",
                textArea,
                string.Empty,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                DefaultFontSize,
                TextAlignmentOptions.MidlineLeft);

            inputField.textViewport = textArea;
            inputField.textComponent = inputText;
            inputField.placeholder = placeholder;
            inputField.lineType = TMP_InputField.LineType.SingleLine;
            inputField.contentType = TMP_InputField.ContentType.Standard;
            inputField.caretColor = PrimaryTextColor;
            inputField.selectionColor = new Color(0.2f, 0.5f, 0.8f, 0.45f);
            return inputField;
        }

        private Button CreateButton(
            string objectName,
            Transform parent,
            string label,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            RectTransform buttonRect = CreateRect(
                objectName,
                parent,
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax);
            Image image = buttonRect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            CreateText(
                "Label",
                buttonRect,
                label,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                DefaultFontSize,
                TextAlignmentOptions.Center);
            return button;
        }

        private TextMeshProUGUI CreateText(
            string objectName,
            Transform parent,
            string content,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            RectTransform textRect = CreateRect(
                objectName,
                parent,
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax);
            TextMeshProUGUI text =
                textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = uiFontAsset;
            text.fontSize = fontSize;
            text.color = PrimaryTextColor;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreateRect(
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            var child = new GameObject(objectName, typeof(RectTransform));
            RectTransform rectTransform =
                child.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = offsetMin;
            rectTransform.offsetMax = offsetMax;
            return rectTransform;
        }

        private void SubmitCurrentCommand()
        {
            SubmitCommand(commandInput.text);
        }

        private void SubmitFromEnter(string submittedText)
        {
            SubmitCommand(submittedText);
        }

        private async void SubmitCommand(string naturalLanguageCommand)
        {
            if (!parserAdapter.IsReady)
            {
                SetStatus("모델 준비 중");
                return;
            }

            if (isFailing)
            {
                SetStatus("Fail");
                return;
            }

            if (isProcessing)
            {
                SetStatus("처리 중");
                return;
            }

            if (commandExecutor.IsExecuting)
            {
                SetStatus("이동 중");
                return;
            }

            int currentOperation = ++operationVersion;
            isProcessing = true;
            commandExecutor.SetInputBlocked(true);
            SetCommandControls(false);
            resetButton.interactable = false;
            recentCommandText.text =
                $"최근 명령\n{naturalLanguageCommand}";
            SetStatus("분석 중");

            SPuzzleOnnxParseResponse result;

            try
            {
                result = await parserAdapter.ParseAsync(
                    naturalLanguageCommand,
                    lifetimeCancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                if (this == null ||
                    currentOperation != operationVersion)
                {
                    return;
                }

                actionSequenceText.text =
                    $"행동 시퀀스\n추론 실패: {exception.Message}";
                SetStatus("오류");
                FinishOperation();
                return;
            }

            if (this == null ||
                currentOperation != operationVersion)
            {
                return;
            }

            metricsText.text =
                $"신뢰도: {result.Confidence:P0}\n" +
                $"처리 시간: {result.ElapsedMilliseconds:F2} ms";

            if (!string.IsNullOrEmpty(result.Error))
            {
                actionSequenceText.text = $"행동 시퀀스\n{result.Error}";
                SetStatus("오류");
                FinishOperation();
                return;
            }

            actionSequenceText.text =
                result.Actions == null || result.Actions.Length == 0
                    ? "행동 시퀀스\n-"
                    : $"행동 시퀀스\n{string.Join(" → ", result.Actions)}";

            if (result.LowConfidence)
            {
                SetStatus("신뢰도 낮음 · 다시 입력");
                FinishOperation();
                return;
            }

            if (result.Actions == null || result.Actions.Length == 0)
            {
                SetStatus("오류 · 행동 없음");
                FinishOperation();
                return;
            }

            commandInput.SetTextWithoutNotify(string.Empty);
            resetButton.interactable = true;
            resetAllButton.interactable = true;
            SetStatus("이동 중");

            await commandExecutor.ExecuteActionsAsync(result.Actions);

            if (this == null ||
                currentOperation != operationVersion)
            {
                return;
            }

            if (commandExecutor.IsSolved)
            {
                hazardController.SetRunning(false);
                SetStatus("스테이지 성공");
                bool advanced = await ShowSuccessAndAdvanceStageAsync(
                    currentOperation);

                if (this == null ||
                    currentOperation != operationVersion)
                {
                    return;
                }

                if (!advanced)
                {
                    isProcessing = false;
                    commandExecutor.SetInputBlocked(true);
                    SetCommandControls(false);
                    resetButton.interactable = true;
                    resetAllButton.interactable = true;
                    SetStatus("전체 스테이지 완료");
                    return;
                }

                FinishOperation();
                hazardController.SetRunning(true);
                SetStatus("대기 중");
                commandInput.ActivateInputField();
                return;
            }

            FinishOperation();
            SetStatus("완료");
            commandInput.ActivateInputField();
        }

        private async Task<bool> ShowSuccessAndAdvanceStageAsync(
            int currentOperation)
        {
            successOverlay.gameObject.SetActive(true);
            resultOverlayText.text = "Success";
            resetButton.interactable = false;
            resetAllButton.interactable = false;

            try
            {
                await Task.Delay(
                    SuccessDisplayMilliseconds,
                    lifetimeCancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return false;
            }

            if (this == null ||
                currentOperation != operationVersion)
            {
                return false;
            }

            successOverlay.gameObject.SetActive(false);
            actionSequenceText.text = "행동 시퀀스\n-";
            return stageController.TryAdvanceStage();
        }

        private void ResetPuzzle()
        {
            operationVersion++;
            successOverlay.gameObject.SetActive(false);
            commandExecutor.ResetPuzzle();
            isProcessing = false;
            isFailing = false;
            commandExecutor.SetInputBlocked(false);
            SetCommandControls(parserAdapter.IsReady);
            resetButton.interactable = parserAdapter.IsReady;
            resetAllButton.interactable = parserAdapter.IsReady;
            hazardController.ResetHazards();
            hazardController.SetRunning(parserAdapter.IsReady);
            SetStatus("대기 중");
        }

        private void ResetAll()
        {
            operationVersion++;
            successOverlay.gameObject.SetActive(false);
            commandExecutor.ResetPuzzle();
            stageController.ResetAll();
            deathCount = 0;
            UpdateDeathCounter();
            isProcessing = false;
            isFailing = false;
            commandExecutor.SetInputBlocked(false);
            SetCommandControls(parserAdapter.IsReady);
            resetButton.interactable = parserAdapter.IsReady;
            resetAllButton.interactable = parserAdapter.IsReady;
            hazardController.ResetHazards();
            hazardController.SetRunning(parserAdapter.IsReady);
            SetStatus("대기 중");
        }

        private async void HandlePlayerHit()
        {
            if (isFailing)
            {
                return;
            }

            isFailing = true;
            int failOperation = ++operationVersion;
            isProcessing = false;
            commandExecutor.SetInputBlocked(true);
            SetCommandControls(false);
            resetButton.interactable = false;
            resetAllButton.interactable = false;
            commandExecutor.ResetPuzzle();
            deathCount++;
            UpdateDeathCounter();
            resultOverlayText.text = "Fail";
            successOverlay.gameObject.SetActive(true);
            SetStatus("Fail");

            try
            {
                await Task.Delay(
                    FailDisplayMilliseconds,
                    lifetimeCancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (this == null ||
                failOperation != operationVersion)
            {
                return;
            }

            successOverlay.gameObject.SetActive(false);
            hazardController.ResetHazards();
            hazardController.SetRunning(parserAdapter.IsReady);
            isFailing = false;
            FinishOperation();
            SetStatus("대기 중");
        }

        private void UpdateDeathCounter()
        {
            deathCounterText.text = $"사망 횟수: {deathCount}";
        }

        private void HandleStageChanged()
        {
            recentCommandText.text = "최근 명령\n-";
            actionSequenceText.text = "행동 시퀀스\n-";
            metricsText.text = "신뢰도: -\n처리 시간: -";
        }

        private void FinishOperation()
        {
            isProcessing = false;
            commandExecutor.SetInputBlocked(false);
            SetCommandControls(parserAdapter.IsReady);
            resetButton.interactable = parserAdapter.IsReady;
            resetAllButton.interactable = parserAdapter.IsReady;
        }

        private void SetCommandControls(bool interactable)
        {
            commandInput.interactable = interactable;
            executeButton.interactable = interactable;
        }

        private void SetStatus(string status)
        {
            statusText.text =
                $"Stage {stageController.CurrentStageNumber} / " +
                $"{stageController.StageCount}\n{status}";
        }
    }
}
