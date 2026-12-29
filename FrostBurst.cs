using UnityEngine;

namespace FrostRelay
{
    // Local, short-lived effects. The server sends only the charge amount.
    internal sealed class FrostBurst : MonoBehaviour
    {
        private static Material snowMaterial, mistMaterial, shardMaterial, ringMaterial;
        private static Mesh shardMesh;
        private static AudioClip slamClip;
        private LineRenderer[] rings;
        private Light flash;
        private TextMesh label;
        private float age;

        internal static void Spawn(Vector3 position, Quaternion rotation, float percent)
        {
            var go = new GameObject("FrostRelaySlam");
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<FrostBurst>().Build(percent);
        }

        private static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Vector2.Distance(new Vector2(x, y), new Vector2(ax + t * dx, ay + t * dy));
        }

        private static Texture2D MakeTexture(bool snow)
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float px = (x + 0.5f - n * 0.5f) / (n * 0.5f);
                float py = (y + 0.5f - n * 0.5f) / (n * 0.5f);
                float alpha;
                if (snow)
                {
                    float d = 10;
                    for (int arm = 0; arm < 6; arm++)
                    {
                        float a = arm * Mathf.PI / 3f;
                        float u = px * Mathf.Cos(a) + py * Mathf.Sin(a);
                        float v = -px * Mathf.Sin(a) + py * Mathf.Cos(a);
                        d = Mathf.Min(d, Segment(u, v, 0, 0, 0.85f, 0));
                        d = Mathf.Min(d, Segment(u, v, 0.48f, 0, 0.26f, 0.22f));
                        d = Mathf.Min(d, Segment(u, v, 0.48f, 0, 0.26f, -0.22f));
                    }
                    alpha = Mathf.Clamp01(1 - d / 0.075f);
                }
                else
                {
                    float r = Mathf.Sqrt(px * px + py * py);
                    float wisps = 0.82f + 0.18f * Mathf.Sin(px * 17 + py * 8) * Mathf.Cos(py * 13 - px * 5);
                    alpha = Mathf.Pow(Mathf.Clamp01(1 - r * r), 3) * wisps;
                }
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static void InitAssets()
        {
            if (snowMaterial) return;
            var shader = Shader.Find("Sprites/Default");
            snowMaterial = new Material(shader) { mainTexture = MakeTexture(true) };
            mistMaterial = new Material(shader) { mainTexture = MakeTexture(false) };
            shardMaterial = new Material(shader);
            ringMaterial = new Material(shader);
            shardMesh = new Mesh
            {
                name = "Ice crystal",
                vertices = new[] {
                    new Vector3(0, 1.5f, 0), new Vector3(0.5f, 0, 0),
                    new Vector3(0, 0, 0.5f), new Vector3(-0.5f, 0, 0),
                    new Vector3(0, 0, -0.5f), new Vector3(0, -0.9f, 0) },
                triangles = new[] {
                    0,2,1, 0,3,2, 0,4,3, 0,1,4,
                    5,1,2, 5,2,3, 5,3,4, 5,4,1 }
            };
            shardMesh.RecalculateNormals();
            shardMesh.RecalculateBounds();
            const int rate = 22050;
            int count = (int)(rate * 0.23f);
            var samples = new float[count];
            var random = new System.Random(1948);
            float lowNoise = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                lowNoise = lowNoise * 0.84f + noise * 0.16f;
                float thump = Mathf.Sin(2 * Mathf.PI * (92 * t - 105 * t * t)) * Mathf.Exp(-24 * t);
                float snap = (noise - lowNoise) * Mathf.Exp(-75 * t);
                float tick = Mathf.Sin(2 * Mathf.PI * 1850 * t) * Mathf.Exp(-95 * t);
                samples[i] = Mathf.Clamp(0.56f * thump + 0.26f * snap + 0.10f * tick, -1, 1);
            }
            slamClip = AudioClip.Create("Frost latch", count, 1, rate, false);
            slamClip.SetData(samples, 0);
        }

        private void Particles(string name, Material material, int count, float lifeMin, float lifeMax,
            float speedMin, float speedMax, float sizeMin, float sizeMax, float alpha, bool shards, int seed)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false;
            ps.randomSeed = (uint)seed;
            var main = ps.main;
            main.duration = 1;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.35f, 0.82f, 1f, alpha), new Color(0.88f, 0.98f, 1f, alpha));
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 68;
            shape.radius = 0.17f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.45f, 0.77f, 1), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0, 1) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-5, 5);
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (shards)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = shardMesh;
            }
            ps.Play();
        }

        private LineRenderer Ring(float z, float width)
        {
            var obj = new GameObject("Ice shock ring");
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(0, 0, z);
            var line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 72;
            line.sharedMaterial = ringMaterial;
            line.startWidth = line.endWidth = width;
            line.numCornerVertices = 2;
            for (int i = 0; i < 72; i++)
            {
                float a = i * Mathf.PI * 2 / 72;
                float r = 1 + 0.045f * Mathf.Cos(a * 6);
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0));
            }
            return line;
        }

        private void Build(float percent)
        {
            InitAssets();
            Particles("Crystal splinters", shardMaterial, 42, 0.45f, 0.95f, 2.1f, 5.3f, 0.035f, 0.105f, 1, true, 31);
            Particles("Snowflakes", snowMaterial, 32, 0.75f, 1.35f, 1.1f, 3.1f, 0.09f, 0.23f, 1, false, 57);
            Particles("Cold vapor", mistMaterial, 16, 0.55f, 1.05f, 0.45f, 1.55f, 0.3f, 0.62f, 0.42f, false, 83);
            rings = new[] { Ring(0.02f, 0.035f), Ring(0.17f, 0.018f) };
            var lightObject = new GameObject("Frost flash");
            lightObject.transform.SetParent(transform, false);
            flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(0.37f, 0.82f, 1);
            flash.range = 3.5f;
            flash.shadows = LightShadows.None;
            var source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1;
            source.minDistance = 3;
            source.maxDistance = 28;
            source.volume = 0.55f;
            source.PlayOneShot(slamClip);
            var textObject = new GameObject("Charge confirmation");
            textObject.transform.SetParent(transform, false);
            label = textObject.AddComponent<TextMesh>();
            label.text = "+" + percent.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
            label.fontSize = 48;
            label.characterSize = 0.12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (flash) flash.intensity = 3.2f * Mathf.Exp(-age * 14);
            if (rings != null)
            {
                for (int i = 0; i < rings.Length; i++)
                {
                    float t = Mathf.Clamp01((age - i * 0.07f) / 0.42f);
                    float radius = Mathf.Lerp(0.12f, 1.8f, 1 - Mathf.Pow(1 - t, 3));
                    rings[i].transform.localScale = new Vector3(radius, radius, 1);
                    Color c = new Color(0.48f, 0.90f, 1, (1 - t) * 0.85f);
                    rings[i].startColor = rings[i].endColor = c;
                }
            }
            if (label)
            {
                label.transform.position = transform.position + Vector3.up * (0.72f + age * 0.75f);
                var camera = Camera.main;
                if (camera) label.transform.rotation = Quaternion.LookRotation(label.transform.position - camera.transform.position);
                label.color = new Color(0.60f, 0.94f, 1, Mathf.Clamp01((1.15f - age) * 3));
            }
            if (age >= 1.6f) Destroy(gameObject);
        }
    }
}
