using UnityEngine;

namespace Puzzle3D
{
    /// <summary>
    /// 벽이 부서질 때 벽 색으로 터지는 반짝임. 듣는 중 스파클과 같은 텍스처를 쓴다.
    /// </summary>
    public sealed class WallBreakBurst : MonoBehaviour
    {
        const float LifeSeconds = 0.85f;
        const string TextureRoot = "Assets/Mirza Beig/Particle Systems/Ultimate VFX/Textures/Particles/Sprites/";

        float _age;

        public static void Play(Vector3 position, RobotColor color)
        {
            var root = new GameObject("Wall Break Burst");
            root.transform.position = position;
            WallBreakBurst burst = root.AddComponent<WallBreakBurst>();
            Color tint = Tint(color);
            burst.CreateBurst("Glow", "tex_vfx-ult_particle_sprite_point-blurred.png", tint, 22, 0.7f, 1.4f, 2.2f);
            burst.CreateBurst("Sparkle", "tex_vfx-ult_particle_sprite_sparkle.png", tint, 36, 0.24f, 0.56f, 3.4f);
        }

        void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age >= LifeSeconds)
            {
                Destroy(gameObject);
            }
        }

        void CreateBurst(string name, string textureFile, Color tint, int count, float minSize, float maxSize, float speed)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            ParticleSystem system = child.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = LifeSeconds;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(tint, Color.Lerp(tint, Color.white, 0.72f));
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, 0.35f),
                    new GradientAlphaKey(0f, 1f)
                });
            fade.color = gradient;
            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
            ParticleSystemRenderer particleRenderer = system.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.maxParticleSize = 2f;
            particleRenderer.material = CreateMaterial(LoadTexture(textureFile));
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            system.Play(true);
        }

        static Color Tint(RobotColor color)
        {
            switch (color)
            {
                case RobotColor.Green:
                    return new Color(0.25f, 1f, 0.45f, 1f);
                case RobotColor.Blue:
                    return new Color(0.3f, 0.55f, 1f, 1f);
                default:
                    return new Color(1f, 0.28f, 0.22f, 1f);
            }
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
