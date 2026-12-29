using System.Collections.Generic;
using RoR2;
using UnityEngine;
using UnityEngine.Rendering;

namespace Devourer
{
    internal static class DevourerRig
    {
        private static Material dark, plate, red, glass, glow;
        private static readonly Dictionary<PrimitiveType, Mesh> shapes = new Dictionary<PrimitiveType, Mesh>();

        private static Material Paint(Color c, bool emission = false)
        {
            var m = new Material(Shader.Find("Standard") ?? Shader.Find("Diffuse")) { color = c };
            if (emission && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.5f);
            }
            return m;
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        private static void Shape(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 rotation = default)
        {
            if (!shapes.TryGetValue(type, out var mesh) || !mesh)
            {
                var primitive = GameObject.CreatePrimitive(type);
                mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                shapes[type] = mesh;
                Object.DestroyImmediate(primitive);
            }
            var part = new GameObject("Armor");
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        internal static GameObject Create(Transform parent)
        {
            if (!dark)
            {
                dark = Paint(new Color(0.09f, 0.10f, 0.14f));
                plate = Paint(new Color(0.68f, 0.71f, 0.73f));
                red = Paint(new Color(0.36f, 0.045f, 0.10f));
                glass = Paint(new Color(0.11f, 0.055f, 0.10f));
                glow = Paint(new Color(0.95f, 0.055f, 0.12f), true);
            }
            var root = Joint(parent, "DevourerRig", Vector3.zero);
            var hips = Joint(root, "Hips", new Vector3(0, 0.91f, 0));
            Shape(hips, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.45f, 0.25f, 0.29f), dark);
            Shape(hips, PrimitiveType.Cube, new Vector3(0, 0.08f, 0.02f), new Vector3(0.43f, 0.09f, 0.27f), red);
            var chest = Joint(hips, "Chest", new Vector3(0, 0.12f, 0));
            Shape(chest, PrimitiveType.Sphere, new Vector3(0, 0.24f, 0), new Vector3(0.53f, 0.56f, 0.31f), dark);
            Shape(chest, PrimitiveType.Cube, new Vector3(0, 0.28f, 0.12f), new Vector3(0.42f, 0.32f, 0.10f), plate, new Vector3(-9, 0, 0));
            Shape(chest, PrimitiveType.Sphere, new Vector3(0, 0.30f, 0.18f), new Vector3(0.11f, 0.15f, 0.045f), glow);
            Shape(chest, PrimitiveType.Cube, new Vector3(0, 0.23f, -0.18f), new Vector3(0.34f, 0.42f, 0.16f), red);
            for (int i = 0; i < 3; i++)
                Shape(chest, PrimitiveType.Cube, new Vector3(0, 0.11f + i * 0.11f, -0.265f), new Vector3(0.24f, 0.025f, 0.025f), glow);
            var head = Joint(chest, "Head", new Vector3(0, 0.53f, 0));
            Shape(head, PrimitiveType.Sphere, new Vector3(0, 0.13f, 0), new Vector3(0.29f, 0.34f, 0.29f), plate);
            Shape(head, PrimitiveType.Sphere, new Vector3(0, 0.15f, 0.105f), new Vector3(0.25f, 0.15f, 0.14f), glass);
            Shape(head, PrimitiveType.Cube, new Vector3(0, 0.19f, 0.171f), new Vector3(0.19f, 0.022f, 0.018f), glow);
            Shape(head, PrimitiveType.Cube, new Vector3(0, 0.28f, -0.015f), new Vector3(0.065f, 0.065f, 0.23f), red);
            foreach (int side in new[] { -1, 1 })
            {
                string suffix = side < 0 ? "L" : "R";
                var arm = Joint(chest, "Arm" + suffix, new Vector3(side * 0.29f, 0.39f, 0));
                Shape(arm, PrimitiveType.Sphere, new Vector3(0, -0.13f, 0), new Vector3(0.17f, 0.32f, 0.17f), dark);
                Shape(arm, PrimitiveType.Sphere, new Vector3(0, -0.035f, 0), new Vector3(0.23f, 0.18f, 0.25f), plate);
                Shape(arm, PrimitiveType.Cube, new Vector3(side * 0.095f, -0.05f, 0), new Vector3(0.035f, 0.08f, 0.15f), red);
                var fore = Joint(arm, "Fore" + suffix, new Vector3(0, -0.27f, 0));
                Shape(fore, PrimitiveType.Sphere, new Vector3(0, -0.12f, 0), new Vector3(0.15f, 0.29f, 0.16f), plate);
                Shape(fore, PrimitiveType.Cube, new Vector3(0, -0.14f, 0.075f), new Vector3(0.055f, 0.18f, 0.025f), red);
                Shape(fore, PrimitiveType.Sphere, new Vector3(0, -0.28f, 0), new Vector3(0.12f, 0.15f, 0.12f), dark);
                var leg = Joint(hips, "Leg" + suffix, new Vector3(side * 0.135f, -0.04f, 0));
                Shape(leg, PrimitiveType.Sphere, new Vector3(0, -0.21f, 0), new Vector3(0.19f, 0.46f, 0.22f), dark);
                Shape(leg, PrimitiveType.Cube, new Vector3(0, -0.19f, 0.083f), new Vector3(0.15f, 0.28f, 0.075f), plate);
                var knee = Joint(leg, "Knee" + suffix, new Vector3(0, -0.41f, 0));
                Shape(knee, PrimitiveType.Sphere, new Vector3(0, -0.015f, 0.055f), new Vector3(0.18f, 0.16f, 0.18f), red);
                Shape(knee, PrimitiveType.Sphere, new Vector3(0, -0.20f, 0), new Vector3(0.17f, 0.39f, 0.18f), plate);
                Shape(knee, PrimitiveType.Cube, new Vector3(0, -0.385f, 0.052f), new Vector3(0.18f, 0.13f, 0.30f), dark);
            }
            return root.gameObject;
        }

        internal static CharacterModel.RendererInfo[] RendererInfos(GameObject rig)
        {
            var renderers = rig.GetComponentsInChildren<Renderer>(true);
            var infos = new CharacterModel.RendererInfo[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                infos[i] = new CharacterModel.RendererInfo {
                    renderer = renderers[i], defaultMaterial = renderers[i].sharedMaterial,
                    defaultShadowCastingMode = ShadowCastingMode.On
                };
            return infos;
        }

        internal static Texture2D Portrait()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - 64) / 1f;
                bool head = dx * dx / 330f + (y - 88) * (y - 88) / 530f < 1;
                bool body = y < 73 && y > 10 && Mathf.Abs(dx) < 20 + (73 - y) * 0.48f;
                Color32 c = new Color32(0, 0, 0, 0);
                if (head || body) c = new Color32(151, 161, 169, 255);
                if (head && y > 82 && y < 94 && Mathf.Abs(dx) < 16) c = new Color32(46, 22, 38, 255);
                if ((head && y == 88 && Mathf.Abs(dx) < 14) ||
                    (body && dx * dx + (y - 51) * (y - 51) < 35))
                    c = new Color32(255, 50, 77, 255);
                pixels[y * n + x] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
