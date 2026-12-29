using System.Collections.Generic;
using UnityEngine;

namespace FrostRelay
{
    internal static class FridgeArt
    {
        private static Material enamel, door, chrome, shadow, ruby;
        private static Mesh starMesh;
        private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        private static Material Paint(Color color, float gloss)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", gloss);
            return material;
        }

        private static void InitMaterials()
        {
            if (enamel) return;
            enamel = Paint(new Color(0.31f, 0.62f, 0.47f), 0.65f);
            door = Paint(new Color(0.78f, 0.87f, 0.72f), 0.7f);
            chrome = Paint(new Color(0.72f, 0.80f, 0.79f), 0.85f);
            shadow = Paint(new Color(0.12f, 0.20f, 0.17f), 0.3f);
            ruby = Paint(new Color(0.72f, 0.10f, 0.08f), 0.65f);
        }

        // Rounded cuboids, with smooth normals along the enamel edges.
        private static Mesh RoundedMesh(Vector3 size, float radius)
        {
            string key = $"{size.x:F3}/{size.y:F3}/{size.z:F3}/{radius:F3}";
            if (meshes.TryGetValue(key, out var existing) && existing) return existing;
            Vector3 half = size * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.95f);
            Vector3 core = half - Vector3.one * r;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            const int steps = 12;
            foreach (Vector3 n in faces)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                float hn = Mathf.Abs(Vector3.Dot(n, half));
                float hu = Mathf.Abs(Vector3.Dot(u, half));
                float hv = Mathf.Abs(Vector3.Dot(v, half));
                int start = vertices.Count;
                for (int y = 0; y <= steps; y++)
                for (int x = 0; x <= steps; x++)
                {
                    Vector3 p = n * hn + u * Mathf.Lerp(-hu, hu, x / (float)steps)
                        + v * Mathf.Lerp(-hv, hv, y / (float)steps);
                    Vector3 c = new Vector3(Mathf.Clamp(p.x, -core.x, core.x),
                        Mathf.Clamp(p.y, -core.y, core.y), Mathf.Clamp(p.z, -core.z, core.z));
                    Vector3 normal = (p - c).normalized;
                    vertices.Add(c + normal * r);
                    normals.Add(normal);
                }
                for (int y = 0; y < steps; y++)
                for (int x = 0; x < steps; x++)
                {
                    int i = start + y * (steps + 1) + x;
                    triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + steps + 1);
                    triangles.Add(i + 1); triangles.Add(i + steps + 2); triangles.Add(i + steps + 1);
                }
            }
            var mesh = new Mesh { name = "FrostRelayRounded" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            meshes[key] = mesh;
            return mesh;
        }

        private static void Part(Transform parent, string name, Vector3 pos, Vector3 size, float radius, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.AddComponent<MeshFilter>().sharedMesh = RoundedMesh(size, radius);
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void Star(Transform parent, Vector3 pos)
        {
            var obj = new GameObject("Ruby enamel badge");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            if (!starMesh)
            {
                var verts = new Vector3[11];
                var indices = new int[30];
                for (int i = 0; i < 10; i++)
                {
                    float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    float radius = i % 2 == 0 ? 0.085f : 0.037f;
                    verts[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
                    indices[i * 3] = 0;
                    indices[i * 3 + 1] = i + 1;
                    indices[i * 3 + 2] = (i + 1) % 10 + 1;
                }
                starMesh = new Mesh { name = "Star badge", vertices = verts, triangles = indices };
                starMesh.RecalculateNormals();
                starMesh.RecalculateBounds();
            }
            obj.AddComponent<MeshFilter>().sharedMesh = starMesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = ruby;
        }

        internal static GameObject MakeModel()
        {
            InitMaterials();
            var root = new GameObject("MiniFridge");
            Transform t = root.transform;
            Part(t, "Rounded enamel cabinet", Vector3.zero, new Vector3(0.84f, 1.22f, 0.70f), 0.16f, enamel);
            Part(t, "Door gasket", new Vector3(0, 0.02f, 0.34f), new Vector3(0.79f, 1.13f, 0.10f), 0.05f, shadow);
            Part(t, "Cold interior", new Vector3(0, 0.02f, 0.395f), new Vector3(0.65f, 0.98f, 0.025f), 0.012f, shadow);
            for (int i = 0; i < 3; i++)
                Part(t, "Cooling coil", new Vector3(0, -0.32f + i * 0.27f, 0.414f),
                    new Vector3(0.53f, 0.022f, 0.025f), 0.01f, chrome);
            var hinge = new GameObject("DoorHinge").transform;
            hinge.SetParent(t, false);
            hinge.localPosition = new Vector3(-0.38f, 0, 0.40f);
            var panels = new GameObject("DoorPanels").transform;
            panels.SetParent(hinge, false);
            panels.localPosition = -hinge.localPosition;
            Part(panels, "Domed enamel door", new Vector3(0, 0.025f, 0.395f), new Vector3(0.76f, 1.10f, 0.16f), 0.078f, door);
            Part(panels, "Chrome trim", new Vector3(0, 0.30f, 0.476f), new Vector3(0.59f, 0.022f, 0.025f), 0.01f, chrome);
            Part(panels, "Latch mount upper", new Vector3(0.25f, 0.12f, 0.49f), new Vector3(0.09f, 0.09f, 0.09f), 0.04f, chrome);
            Part(panels, "Latch mount lower", new Vector3(0.25f, -0.12f, 0.49f), new Vector3(0.09f, 0.09f, 0.09f), 0.04f, chrome);
            Part(panels, "Chromed latch", new Vector3(0.25f, 0, 0.55f), new Vector3(0.068f, 0.32f, 0.07f), 0.033f, chrome);
            Part(panels, "Badge mount", new Vector3(-0.19f, 0.42f, 0.475f), new Vector3(0.19f, 0.18f, 0.035f), 0.016f, chrome);
            Star(panels, new Vector3(-0.19f, 0.42f, 0.496f));
            for (int i = 0; i < 3; i++)
                Part(panels, "Lower grille", new Vector3(-0.05f, -0.40f + i * 0.047f, 0.475f),
                    new Vector3(0.39f, 0.016f, 0.022f), 0.007f, chrome);
            foreach (float x in new[] { -0.27f, 0.27f })
                Part(t, "Foot", new Vector3(x, -0.62f, 0), new Vector3(0.15f, 0.10f, 0.48f), 0.045f, shadow);
            return root;
        }

        private static float RoundRect(float x, float y, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x - cx) - hx + r;
            float qy = Mathf.Abs(y - cy) - hy + r;
            return Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0))
                + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        internal static Sprite MakeIcon()
        {
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = RoundRect(x, y, 47.5f, 47, 24, 34, 9);
                Color32 c = new Color32(0, 0, 0, 0);
                if (d > 0 && d < 6)
                    c = new Color32(76, 242, 99, (byte)(100 * (1 - d / 6)));
                if (d <= 1.7f) c = new Color32(78, 230, 91, 255);
                if (d <= -0.4f) c = new Color32(39, 74, 57, 255);
                if (d <= -2.4f) c = new Color32(67, 151, 105, 255);
                if (RoundRect(x, y, 46, 48, 20, 30, 7) < 0)
                    c = new Color32((byte)(160 + (y - 18) * 0.8f), (byte)(194 + (y - 18) * 0.7f), (byte)(151 + (y - 18) * 0.8f), 255);
                if (x >= 27 && x <= 65 && y == 61) c = new Color32(216, 232, 222, 255);
                if (RoundRect(x, y, 61, 46, 2.2f, 10, 2) < 0) c = new Color32(218, 231, 223, 255);
                if (RoundRect(x, y, 35, 69, 5, 5, 2) < 0) c = new Color32(173, 49, 36, 255);
                if (x >= 31 && x <= 53 && y >= 24 && y <= 29 && (y - 24) % 3 == 0)
                    c = new Color32(112, 145, 126, 255);
                pixels[y * n + x] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }
}
