using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class DemoLobbyView : MonoBehaviour
    {
        const float TitleSize = 118f;
        const float TagSize = 22f;
        const float MenuSize = 30f;
        const float DisperseSeconds = 1.45f;

        readonly List<Glyph> _title = new List<Glyph>();
        readonly List<Glyph> _tagline = new List<Glyph>();
        Canvas _canvas;
        CanvasGroup _listenGroup;
        RectTransform _continue;
        Image _continueBar;
        TextMeshProUGUI _continueLabel;
        CanvasGroup[] _menuGroups;
        bool _hidden;

        public void Build()
        {
            TMP_FontAsset font = DemoUi.CreateFont(out bool ownsFont);
            _canvas = DemoUi.CreateCanvas("Voice Link Lobby", 320, transform);
            if (ownsFont)
            {
                _canvas.gameObject.AddComponent<DemoFontOwner>().Font = font;
            }

            CreateFrame(_canvas.transform);
            CreateStripes(_canvas.transform);
            BuildGlyphs(_canvas.transform, font, "VOICE LINK", TitleSize, 18f, FontStyles.Bold, DemoUi.Paper, new Vector2(0f, 150f), _title);
            BuildGlyphs(_canvas.transform, font, "SPEAK. COMMAND. SOLVE.", 28f, 8f, FontStyles.Normal, DemoUi.Muted, new Vector2(0f, 48f), _tagline);
            _menuGroups = new CanvasGroup[3];
            CreateMenu(_canvas.transform, font, "새 게임", 0, false);
            CreateMenu(_canvas.transform, font, "이어하기 (8 STAGE)", 1, true);
            CreateMenu(_canvas.transform, font, "옵션", 2, false);
            _listenGroup = CreateListen(_canvas.transform, font);
            _listenGroup.alpha = 0f;
        }

        public void SetListening(bool listening)
        {
            if (_listenGroup == null)
            {
                return;
            }

            _listenGroup.alpha = listening ? 1f : 0f;
            _listenGroup.gameObject.SetActive(listening);
        }

        public IEnumerator HighlightContinue()
        {
            float elapsed = 0f;
            const float duration = 0.42f;
            Vector3 home = Vector3.one;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float pulse = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
                _continue.localScale = home * (1f + (0.045f * pulse));
                _continueBar.color = Color.Lerp(DemoUi.BarDim, DemoUi.BarHot, pulse);
                _continueLabel.color = Color.Lerp(DemoUi.Paper, Color.white, pulse);
                yield return null;
            }

            _continue.localScale = home;
        }

        public IEnumerator Disperse()
        {
            yield return Spread(_title, 0f);
            StartCoroutine(Spread(_tagline, 0.08f));
            for (int i = 0; i < _menuGroups.Length; i++)
            {
                StartCoroutine(FadeMenu(_menuGroups[i], 0.16f + (i * 0.06f)));
            }

            if (_listenGroup != null)
            {
                StartCoroutine(FadeMenu(_listenGroup, 0.1f));
            }

            yield return new WaitForSecondsRealtime(DisperseSeconds + 0.28f);
        }

        public void Hide()
        {
            if (_hidden || _canvas == null)
            {
                return;
            }

            _hidden = true;
            _canvas.gameObject.SetActive(false);
        }

        IEnumerator Spread(List<Glyph> glyphs, float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }

            float elapsed = 0f;
            while (elapsed < DisperseSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / DisperseSeconds));
                float mid = (glyphs.Count - 1) * 0.5f;
                for (int i = 0; i < glyphs.Count; i++)
                {
                    Glyph glyph = glyphs[i];
                    float side = i - mid;
                    float wave = Mathf.Sin((i * 0.85f) + (t * 5.5f)) * 26f * t;
                    glyph.Rect.anchoredPosition = glyph.Home + new Vector2((side * 78f * t) + (Mathf.Sign(side == 0f ? 1f : side) * 90f * t), wave);
                    glyph.Rect.localScale = Vector3.one * (1f + (0.12f * t));
                    Color color = glyph.Text.color;
                    color.a = 1f - t;
                    glyph.Text.color = color;
                }

                yield return null;
            }
        }

        IEnumerator FadeMenu(CanvasGroup group, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            RectTransform rect = group.transform as RectTransform;
            Vector2 home = rect.anchoredPosition;
            float elapsed = 0f;
            const float duration = 0.7f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                group.alpha = 1f - t;
                rect.anchoredPosition = home + new Vector2(0f, -18f * t);
                yield return null;
            }

            group.alpha = 0f;
        }

        void BuildGlyphs(Transform parent, TMP_FontAsset font, string value, float size, float spacing, FontStyles style, Color color, Vector2 anchored, List<Glyph> into)
        {
            TextMeshProUGUI measure = DemoUi.CreateText(parent, "Measure", font, size, color, FontStyles.Normal);
            measure.fontStyle = style;
            measure.characterSpacing = spacing;
            measure.alignment = TextAlignmentOptions.Center;
            RectTransform measureRect = measure.rectTransform;
            measureRect.anchorMin = measureRect.anchorMax = new Vector2(0.5f, 0.5f);
            measureRect.sizeDelta = new Vector2(1400f, size + 30f);
            measureRect.anchoredPosition = anchored;
            measure.text = value;
            measure.ForceMeshUpdate();
            TMP_TextInfo info = measure.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible)
                {
                    continue;
                }

                string letter = value.Substring(character.index, 1);
                TextMeshProUGUI glyphText = DemoUi.CreateText(parent, "Glyph", font, size, color, style);
                glyphText.characterSpacing = 0f;
                glyphText.alignment = TextAlignmentOptions.Center;
                glyphText.text = letter;
                RectTransform rect = glyphText.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                Vector3 center = (character.bottomLeft + character.topRight) * 0.5f;
                rect.sizeDelta = new Vector2(size, size + 16f);
                rect.anchoredPosition = anchored + new Vector2(center.x, center.y);
                into.Add(new Glyph
                {
                    Rect = rect,
                    Text = glyphText,
                    Home = rect.anchoredPosition
                });
            }

            measure.gameObject.SetActive(false);
        }

        void CreateMenu(Transform parent, TMP_FontAsset font, string label, int index, bool featured)
        {
            var row = new GameObject(label, typeof(RectTransform), typeof(CanvasGroup));
            row.transform.SetParent(parent, false);
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(520f, 52f);
            rect.anchoredPosition = new Vector2(0f, -36f - (index * 58f));
            Image bar = row.AddComponent<Image>();
            bar.color = featured ? DemoUi.BarDim : new Color(0.04f, 0.06f, 0.09f, 0.55f);
            bar.raycastTarget = false;
            TextMeshProUGUI text = DemoUi.CreateText(row.transform, "Label", font, MenuSize, featured ? DemoUi.Paper : DemoUi.Muted, FontStyles.Normal);
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            Stretch(text.rectTransform);
            _menuGroups[index] = row.GetComponent<CanvasGroup>();
            if (!featured)
            {
                return;
            }

            _continue = rect;
            _continueBar = bar;
            _continueLabel = text;
        }

        CanvasGroup CreateListen(Transform parent, TMP_FontAsset font)
        {
            var badge = new GameObject("Lobby Listen", typeof(RectTransform), typeof(CanvasGroup));
            badge.transform.SetParent(parent, false);
            RectTransform rect = badge.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(168f, 36f);
            rect.anchoredPosition = new Vector2(0f, 36f);
            Image image = badge.AddComponent<Image>();
            image.color = new Color(0.1f, 0.16f, 0.18f, 0.82f);
            image.raycastTarget = false;
            TextMeshProUGUI text = DemoUi.CreateText(badge.transform, "Label", font, 20f, DemoUi.Listen, FontStyles.Normal);
            text.alignment = TextAlignmentOptions.Center;
            text.text = "듣는 중";
            Stretch(text.rectTransform);
            return badge.GetComponent<CanvasGroup>();
        }

        static void CreateFrame(Transform parent)
        {
            CreateBracket(parent, new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(150f, 2f));
            CreateBracket(parent, new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(2f, -64f));
            CreateBracket(parent, new Vector2(1f, 1f), new Vector2(-36f, -28f), new Vector2(150f, 2f));
            CreateBracket(parent, new Vector2(1f, 0f), new Vector2(-36f, 28f), new Vector2(150f, 2f));
        }

        static void CreateStripes(Transform parent)
        {
            Color[] colors = { DemoUi.Red, DemoUi.Green, DemoUi.Blue };
            for (int i = 0; i < colors.Length; i++)
            {
                var mark = new GameObject("Stripe", typeof(RectTransform));
                mark.transform.SetParent(parent, false);
                RectTransform rect = mark.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(36f, 3f);
                rect.anchoredPosition = new Vector2(-40f + (i * 40f), 8f);
                Image image = mark.AddComponent<Image>();
                image.color = colors[i];
                image.raycastTarget = false;
            }
        }

        static void CreateBracket(Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var mark = new GameObject("Bracket", typeof(RectTransform));
            mark.transform.SetParent(parent, false);
            RectTransform rect = mark.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = mark.AddComponent<Image>();
            image.color = new Color(0.85f, 0.92f, 1f, 0.45f);
            image.raycastTarget = false;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        sealed class Glyph
        {
            public RectTransform Rect;
            public TextMeshProUGUI Text;
            public Vector2 Home;
        }
    }
}
