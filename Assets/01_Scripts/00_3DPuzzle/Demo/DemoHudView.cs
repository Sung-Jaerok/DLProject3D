using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class DemoHudView : MonoBehaviour
    {
        const float RevealSeconds = 0.55f;

        PuzzleSession _session;
        CanvasGroup _gameplay;
        CanvasGroup _listenGroup;
        CanvasGroup _clearGroup;
        CanvasGroup _failGroup;
        CanvasGroup _endGroup;
        TextMeshProUGUI _failure;
        TextMeshProUGUI _commands;
        TextMeshProUGUI _time;
        TextMeshProUGUI _clearRecord;
        TextMeshProUGUI _failRecord;
        RectTransform _stats;
        Vector2 _statsHome;
        bool _gameplayVisible;
        bool _failurePresented;
        Coroutine _failureWatch;

        public bool FailurePresented => _failurePresented;

        public void Build(PuzzleSession session, DevCommandConsole console)
        {
            _session = session;
            TMP_FontAsset font = DemoUi.CreateFont(out bool ownsFont);
            Canvas canvas = DemoUi.CreateCanvas("Voice Link Hud", 280, transform);
            if (ownsFont)
            {
                canvas.gameObject.AddComponent<DemoFontOwner>().Font = font;
            }

            _gameplay = CreateGroup(canvas.transform, "Gameplay");
            AdoptSpeedButtons(console, _gameplay.transform);
            HideDeveloperChrome(console);
            if (console != null)
            {
                console.SuppressOverlay = true;
            }
            _listenGroup = CreateListen(_gameplay.transform, font);
            _stats = CreateStats(_gameplay.transform, font);
            _statsHome = _stats.anchoredPosition;
            _clearGroup = CreateClear(canvas.transform, font);
            _failGroup = CreateFailed(canvas.transform, font);
            _endGroup = CreateEnd(canvas.transform, font);
            _gameplay.alpha = 0f;
            _gameplay.blocksRaycasts = false;
            _listenGroup.alpha = 0f;
            _listenGroup.gameObject.SetActive(false);
        }

        public void Tick()
        {
            if (_session == null || _failure == null)
            {
                return;
            }

            _failure.text = "실패 " + _session.FailureCount;
            _commands.text = "명령 " + _session.CommandCount;
            _time.text = _session.ElapsedSeconds.ToString("0.0") + "초";
        }

        public void SetListening(bool listening)
        {
            if (_listenGroup == null || !_gameplayVisible)
            {
                if (_listenGroup != null && !listening)
                {
                    _listenGroup.gameObject.SetActive(false);
                }

                return;
            }

            _listenGroup.gameObject.SetActive(listening);
            _listenGroup.alpha = listening ? 1f : 0f;
        }

        public IEnumerator Reveal()
        {
            _gameplayVisible = true;
            _gameplay.blocksRaycasts = true;
            _stats.anchoredPosition = _statsHome + new Vector2(28f, 0f);
            float elapsed = 0f;
            while (elapsed < RevealSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / RevealSeconds);
                _gameplay.alpha = t;
                _stats.anchoredPosition = Vector2.Lerp(_statsHome + new Vector2(28f, 0f), _statsHome, t);
                yield return null;
            }

            _gameplay.alpha = 1f;
            _stats.anchoredPosition = _statsHome;
        }

        public IEnumerator ShowClear()
        {
            _clearRecord.text = "실패 " + _session.FailureCount + "    명령 " + _session.CommandCount + "    " + _session.ElapsedSeconds.ToString("0.0") + "초";
            yield return Present(_clearGroup);
        }

        public void ArmFailureWatch(System.Func<bool> hasFallen)
        {
            if (_failureWatch != null)
            {
                StopCoroutine(_failureWatch);
            }

            _failurePresented = false;
            _failureWatch = StartCoroutine(WatchFailure(hasFallen));
        }

        IEnumerator WatchFailure(System.Func<bool> hasFallen)
        {
            while (hasFallen == null || !hasFallen())
            {
                yield return null;
            }

            Debug.Log("[VoiceLinkDemo] 낙하 시점 배속 " + Time.timeScale.ToString("0.#"));
            yield return ShowFailed();
            _failurePresented = true;
            _failureWatch = null;
        }

        public IEnumerator ShowFailed()
        {
            _failRecord.text = "실패 " + _session.FailureCount;
            yield return Present(_failGroup);
        }

        public IEnumerator DismissFailed()
        {
            if (_failGroup == null || !_failGroup.gameObject.activeSelf)
            {
                yield break;
            }

            yield return Dismiss(_failGroup);
            _failurePresented = false;
        }

        public IEnumerator ShowEnded()
        {
            yield return Dismiss(_clearGroup);
            yield return Present(_endGroup);
        }

        static IEnumerator Present(CanvasGroup group)
        {
            group.gameObject.SetActive(true);
            group.alpha = 0f;
            RectTransform rect = group.transform as RectTransform;
            Vector3 home = Vector3.one;
            rect.localScale = home * 0.96f;
            float elapsed = 0f;
            const float duration = 0.55f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                group.alpha = t;
                rect.localScale = Vector3.Lerp(home * 0.96f, home, t);
                yield return null;
            }

            group.alpha = 1f;
            rect.localScale = home;
        }

        static IEnumerator Dismiss(CanvasGroup group)
        {
            float elapsed = 0f;
            const float duration = 0.35f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            group.alpha = 0f;
            group.gameObject.SetActive(false);
        }

        RectTransform CreateStats(Transform parent, TMP_FontAsset font)
        {
            var column = new GameObject("Stats", typeof(RectTransform));
            column.transform.SetParent(parent, false);
            RectTransform rect = column.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(220f, 108f);
            rect.anchoredPosition = new Vector2(-28f, -22f);
            _failure = Line(rect, font, "실패 0", 0f);
            _commands = Line(rect, font, "명령 0", -34f);
            _time = Line(rect, font, "0.0초", -68f);
            return rect;
        }

        static TextMeshProUGUI Line(RectTransform parent, TMP_FontAsset font, string value, float y)
        {
            TextMeshProUGUI text = DemoUi.CreateText(parent, "Stat", font, 24f, DemoUi.Paper, FontStyles.Normal);
            text.alignment = TextAlignmentOptions.MidlineRight;
            text.text = value;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(0f, 32f);
            rect.anchoredPosition = new Vector2(0f, y);
            return text;
        }

        CanvasGroup CreateListen(Transform parent, TMP_FontAsset font)
        {
            var badge = new GameObject("Listen", typeof(RectTransform), typeof(CanvasGroup));
            badge.transform.SetParent(parent, false);
            RectTransform rect = badge.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(168f, 40f);
            rect.anchoredPosition = new Vector2(0f, -20f);
            Image image = badge.AddComponent<Image>();
            image.color = new Color(0.08f, 0.14f, 0.16f, 0.78f);
            image.raycastTarget = false;
            TextMeshProUGUI text = DemoUi.CreateText(badge.transform, "Label", font, 22f, DemoUi.Listen, FontStyles.Normal);
            text.alignment = TextAlignmentOptions.Center;
            text.text = "듣는 중";
            rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return badge.GetComponent<CanvasGroup>();
        }

        CanvasGroup CreateClear(Transform parent, TMP_FontAsset font)
        {
            CanvasGroup group = CreateOverlay(parent, "Clear", font, "STAGE 08 CLEAR", "MISSION COMPLETE", out _clearRecord, DemoUi.Paper);
            group.gameObject.SetActive(false);
            return group;
        }

        CanvasGroup CreateFailed(Transform parent, TMP_FontAsset font)
        {
            CanvasGroup group = CreateOverlay(parent, "Fail", font, "STAGE FAILED", "MISSION FAILED", out _failRecord, DemoUi.Red);
            group.gameObject.SetActive(false);
            return group;
        }

        CanvasGroup CreateEnd(Transform parent, TMP_FontAsset font)
        {
            CanvasGroup group = CreateOverlay(parent, "End", font, "SESSION ENDED", "VOICE LINK", out TextMeshProUGUI thanks, DemoUi.Paper);
            thanks.text = "THANK YOU FOR PLAYING";
            group.gameObject.SetActive(false);
            return group;
        }

        static CanvasGroup CreateOverlay(Transform parent, string name, TMP_FontAsset font, string title, string subtitle, out TextMeshProUGUI record, Color headingColor)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(640f, 280f);
            Image panel = root.AddComponent<Image>();
            panel.color = new Color(0.04f, 0.06f, 0.09f, 0.72f);
            panel.raycastTarget = false;
            TextMeshProUGUI heading = DemoUi.CreateText(root.transform, "Title", font, 54f, headingColor, FontStyles.Bold);
            heading.alignment = TextAlignmentOptions.Center;
            heading.characterSpacing = 8f;
            heading.text = title;
            Place(heading.rectTransform, 78f);
            TextMeshProUGUI sub = DemoUi.CreateText(root.transform, "Sub", font, 28f, DemoUi.Paper, FontStyles.Normal);
            sub.alignment = TextAlignmentOptions.Center;
            sub.characterSpacing = 6f;
            sub.text = subtitle;
            Place(sub.rectTransform, 18f);
            record = DemoUi.CreateText(root.transform, "Record", font, 22f, DemoUi.Paper, FontStyles.Normal);
            record.alignment = TextAlignmentOptions.Center;
            record.text = string.Empty;
            Place(record.rectTransform, -48f);
            return root.GetComponent<CanvasGroup>();
        }

        static void Place(RectTransform rect, float y)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(600f, 64f);
            rect.anchoredPosition = new Vector2(0f, y);
        }

        static CanvasGroup CreateGroup(Transform parent, string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return root.GetComponent<CanvasGroup>();
        }

        static void AdoptSpeedButtons(DevCommandConsole console, Transform hud)
        {
            if (console == null)
            {
                return;
            }

            Transform canvas = console.transform.Find("Dev Command Canvas");
            if (canvas == null)
            {
                return;
            }

            float width = 72f;
            float gap = 8f;
            for (int i = 0; i < 4; i++)
            {
                float speed = Mathf.Pow(2f, i);
                Transform button = FindDeep(canvas, "Speed " + speed.ToString("0"));
                if (button == null)
                {
                    continue;
                }

                RectTransform rect = button as RectTransform;
                rect.SetParent(hud, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(1f, 0f);
                int fromRight = 3 - i;
                rect.anchoredPosition = new Vector2(-(28f + (fromRight * (width + gap))), 26f);
                rect.sizeDelta = new Vector2(width, 42f);
            }
        }

        static void HideDeveloperChrome(DevCommandConsole console)
        {
            if (console == null)
            {
                return;
            }

            Transform canvas = console.transform.Find("Dev Command Canvas");
            if (canvas == null)
            {
                return;
            }

            for (int i = 0; i < canvas.childCount; i++)
            {
                Transform child = canvas.GetChild(i);
                if (child.name == "Text" || child.name == "Panel" || child.name == "Voice Status" || child.name == "Endpoint Mode")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }

    static class DemoUi
    {
        public static readonly Color Paper = new Color(0.93f, 0.96f, 1f, 1f);
        public static readonly Color Muted = new Color(0.68f, 0.78f, 0.88f, 1f);
        public static readonly Color Listen = new Color(0.55f, 0.9f, 0.78f, 1f);
        public static readonly Color BarDim = new Color(0.1f, 0.16f, 0.22f, 0.72f);
        public static readonly Color BarHot = new Color(0.18f, 0.42f, 0.48f, 0.92f);
        public static readonly Color Red = new Color(0.86f, 0.34f, 0.3f, 1f);
        public static readonly Color Green = new Color(0.36f, 0.78f, 0.48f, 1f);
        public static readonly Color Blue = new Color(0.34f, 0.56f, 0.92f, 1f);

        static readonly string[] FontFamilies =
        {
            "Malgun Gothic",
            "Apple SD Gothic Neo",
            "Noto Sans CJK KR",
            "Arial Unicode MS",
            "Arial"
        };

        public static TMP_FontAsset CreateFont(out bool owns)
        {
            for (int i = 0; i < FontFamilies.Length; i++)
            {
                TMP_FontAsset font;
                try
                {
                    font = TMP_FontAsset.CreateFontAsset(FontFamilies[i], "Regular", 90);
                }
                catch (System.Exception)
                {
                    continue;
                }

                if (font == null)
                {
                    continue;
                }

                font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                font.name = "VoiceLinkFont";
                owns = true;
                return font;
            }

            owns = false;
            return TMP_Settings.defaultFontAsset;
        }

        public static Canvas CreateCanvas(string name, int sortOrder, Transform parent)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            TextMeshProUGUI text = child.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }
    }

    sealed class DemoFontOwner : MonoBehaviour
    {
        public TMP_FontAsset Font;

        void OnDestroy()
        {
            if (Font != null)
            {
                Destroy(Font);
            }
        }
    }
}
