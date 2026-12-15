using TMPro;
using UnityEngine;

namespace Puzzle3D
{
    /// <summary>
    /// 듣는 중 표시. Mirza Beig 파티클 PNG를 파동을 따라 겹쳐 빛 띠로 만든다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VoiceInputVisualizer : MonoBehaviour
    {
        const int Points = 160;
        const int Ribbons = 9;
        const int Sparkles = 80;
        const float ShowSeconds = 1.5f;
        const float HideSeconds = 0.3f;
        const float RibbonInterval = 0.9f;
        const float RibbonFadeSeconds = 1.5f;
        const float HalfWidth = 1.9f;
        // 3D 글자 메시는 같은 숫자라도 UI보다 약 10배 작다. 360이면 예전 36과 같은 크기다.
        const float CaptionFontSize = 360f;
        const string TextureRoot = "Assets/Mirza Beig/Particle Systems/Ultimate VFX/Textures/Particles/Sprites/";

        static readonly Color[] Stops =
        {
            new Color(0.15f, 0.95f, 1f, 1f),
            new Color(0.28f, 0.45f, 1f, 1f),
            new Color(0.62f, 0.28f, 1f, 1f),
            new Color(1f, 0.28f, 0.78f, 1f),
            new Color(1f, 0.62f, 0.78f, 1f),
            new Color(1f, 0.92f, 0.45f, 1f),
            new Color(0.25f, 1f, 0.85f, 1f)
        };

        LineRenderer[] _lines;
        ParticleSystem _sparkles;
        ParticleSystem.Particle[] _sparkBuffer;
        TextMeshPro _label;
        float _shown;
        float _level = 0.35f;

        public void SetLevel(float level)
        {
            _level = Mathf.Clamp01(level);
        }
        float _listenTime;
        bool _target;

        public static VoiceInputVisualizer Create(Camera camera)
        {
            var root = new GameObject("Listen Wave");
            root.transform.SetParent(camera.transform, false);
            root.transform.localPosition = new Vector3(0f, -1.05f, 2.45f);
            root.transform.localRotation = Quaternion.identity;
            VoiceInputVisualizer wave = root.AddComponent<VoiceInputVisualizer>();
            wave.Build();
            root.SetActive(false);
            return wave;
        }

        public void SetShown(bool shown)
        {
            if (shown && !_target)
            {
                _listenTime = 0f;
            }

            _target = shown;
            if (shown && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        void Build()
        {
            Material ribbonMaterial = CreateMaterial(MakeSoftLine());
            _lines = new LineRenderer[Ribbons];
            for (int ribbon = 0; ribbon < Ribbons; ribbon++)
            {
                var child = new GameObject("Ribbon " + ribbon);
                child.transform.SetParent(transform, false);
                LineRenderer line = child.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = Points;
                line.numCornerVertices = 8;
                line.numCapVertices = 6;
                line.alignment = LineAlignment.View;
                line.textureMode = LineTextureMode.Stretch;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.material = ribbonMaterial;
                line.widthMultiplier = ribbon < 3 ? 0.07f : 0.02f + ((ribbon % 4) * 0.008f);
                line.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 0.2f),
                    new Keyframe(0.5f, 1f),
                    new Keyframe(1f, 0.2f));
                _lines[ribbon] = line;
            }

            var sparkObject = new GameObject("Sparkles");
            sparkObject.transform.SetParent(transform, false);
            _sparkles = sparkObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _sparkles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = Sparkles;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.simulationSpeed = 0f;
            main.useUnscaledTime = true;
            main.startLifetime = 5f;
            ParticleSystem.EmissionModule emission = _sparkles.emission;
            emission.enabled = false;
            ParticleSystemRenderer sparkRenderer = _sparkles.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            Texture2D sparkTexture = LoadTexture("tex_vfx-ult_particle_sprite_point-blurred.png");
            sparkRenderer.material = CreateMaterial(sparkTexture != null ? sparkTexture : LoadTexture("tex_vfx-ult_particle_sprite_sparkle.png"));
            sparkRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _sparkles.Play(true);
            _sparkBuffer = new ParticleSystem.Particle[Sparkles];

            TMP_FontAsset font = GameUi.CreateFont(out bool owns);
            var captionObject = new GameObject("Caption");
            captionObject.transform.SetParent(transform, false);
            captionObject.transform.localPosition = Vector3.zero;
            captionObject.transform.localRotation = Quaternion.identity;
            captionObject.transform.localScale = Vector3.one * 0.0035f;
            if (owns)
            {
                captionObject.AddComponent<GameFontOwner>().Font = font;
            }

            _label = captionObject.AddComponent<TextMeshPro>();
            _label.font = font;
            _label.fontSize = CaptionFontSize;
            _label.alignment = TextAlignmentOptions.Center;
            _label.characterSpacing = 6f;
            _label.color = Color.white;
            _label.text = "듣는 중";
            _label.rectTransform.sizeDelta = new Vector2(400f, 80f);
            _label.overflowMode = TextOverflowModes.Overflow;
            _label.raycastTarget = false;
            MeshRenderer captionRenderer = _label.GetComponent<MeshRenderer>();
            captionRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            captionRenderer.sortingOrder = 50;
        }

        void Update()
        {
            if (_target)
            {
                _listenTime += Time.unscaledDeltaTime;
            }

            float duration = _target ? ShowSeconds : HideSeconds;
            float speed = _target ? 1f : -1f;
            _shown = Mathf.Clamp01(_shown + (speed * Time.unscaledDeltaTime / duration));
            if (!_target && _shown <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }

            Paint(Time.unscaledTime, _shown, _listenTime);
            if (_label != null)
            {
                Color color = _label.color;
                color.a = _shown;
                _label.color = color;
            }
        }

        void Paint(float time, float visibility, float listenTime)
        {
            for (int ribbon = 0; ribbon < Ribbons; ribbon++)
            {
                LineRenderer line = _lines[ribbon];
                float age = ribbon == 0 ? listenTime + 1f : listenTime - (ribbon * RibbonInterval);
                if (age <= 0f)
                {
                    line.enabled = false;
                    continue;
                }

                line.enabled = true;
                float ribbonFade = Mathf.Clamp01(age / RibbonFadeSeconds) * visibility;
                float phase = ribbon * 0.42f;
                float tempo = 0.68f + ((ribbon % 4) * 0.07f);
                float amplitude = (0.12f + ((ribbon % 3) * 0.02f)) * Mathf.Lerp(0.45f, 1.8f, _level);
                var colorKeys = new GradientColorKey[Stops.Length];
                for (int stop = 0; stop < Stops.Length; stop++)
                {
                    float at = stop / (Stops.Length - 1f);
                    colorKeys[stop] = new GradientColorKey(SampleColor(at + (time * 0.04f) + (ribbon * 0.07f)), at);
                }

                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    colorKeys,
                    new[]
                    {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(ribbonFade, 0.06f),
                        new GradientAlphaKey(ribbonFade, 0.94f),
                        new GradientAlphaKey(0f, 1f)
                    });
                line.colorGradient = gradient;
                for (int point = 0; point < Points; point++)
                {
                    float u = point / (Points - 1f);
                    line.SetPosition(point, Curve(u, time * tempo, phase, amplitude));
                }
            }

            int sparkCount = Mathf.Clamp(Mathf.RoundToInt(Sparkles * Mathf.Clamp01(listenTime / (Ribbons * RibbonInterval))), 8, Sparkles);
            for (int spark = 0; spark < sparkCount; spark++)
            {
                float seed = spark * 0.173f;
                float u = Mathf.Repeat((seed * 0.41f) + (time * 0.018f), 1f);
                int layer = spark % 4;
                Vector3 position = Curve(u, time * (0.75f + (layer * 0.05f)), layer * 0.5f, 0.18f);
                position.y += (Hash(spark) - 0.5f) * 0.04f;
                float twinkle = 0.3f + (0.7f * Mathf.Abs(Mathf.Sin((time * 2.4f) + seed)));
                Color color = SampleColor(u + (spark * 0.02f));
                color.a = visibility * twinkle;
                ParticleSystem.Particle particle = _sparkBuffer[spark];
                particle.position = position;
                particle.startColor = color;
                particle.startSize = 0.012f + (Hash(spark + 7) * 0.02f);
                particle.startLifetime = 5f;
                particle.remainingLifetime = 5f;
                _sparkBuffer[spark] = particle;
            }

            _sparkles.SetParticles(_sparkBuffer, sparkCount);
        }

        static Vector3 Curve(float u, float time, float phase, float amplitude)
        {
            float x = Mathf.Lerp(-HalfWidth, HalfWidth, u);
            float wave = Mathf.Sin((u * Mathf.PI * 2.2f) + time + phase);
            wave += Mathf.Sin((u * Mathf.PI * 1.05f) - (time * 0.5f) + (phase * 1.35f)) * 0.45f;
            return new Vector3(x, wave * amplitude, 0f);
        }

        static Color SampleColor(float amount)
        {
            float wrapped = Mathf.Repeat(amount, 1f) * (Stops.Length - 1);
            int index = Mathf.FloorToInt(wrapped);
            int next = Mathf.Min(index + 1, Stops.Length - 1);
            return Color.Lerp(Stops[index], Stops[next], wrapped - index);
        }

        static float Hash(int value)
        {
            uint bits = (uint)value * 747796405u + 2891336453u;
            bits = ((bits >> ((int)(bits >> 28) + 4)) ^ bits) * 277803737u;
            return (bits & 65535u) / 65535f;
        }

        static Texture2D MakeSoftLine()
        {
            const int width = 8;
            const int height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y / (height - 1f)) * 2f - 1f;
                float alpha = Mathf.Exp(-v * v * 6f);
                for (int x = 0; x < width; x++)
                {
                    pixels[(y * width) + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static Material CreateMaterial(Texture2D texture)
        {
            Shader shader = Shader.Find("VoiceLink/WaveRibbon");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
                material.mainTexture = texture;
            }

            return material;
        }

        static Texture2D LoadTexture(string fileName)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(TextureRoot + fileName);
#else
            return null;
#endif
        }

    }
}
