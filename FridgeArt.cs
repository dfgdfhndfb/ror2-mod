using UnityEngine;

namespace FrostRelay
{
    internal static class FridgeArt
    {
        private static Material green, dark, cream, metal;
        private static Material Paint(Color color)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            return new Material(shader) { color = color };
        }

        private static void Block(Transform parent, string name, Vector3 pos, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var collider = part.GetComponent<Collider>();
            if (collider) Object.Destroy(collider);
        }

        internal static GameObject MakeModel()
        {
            if (!green)
            {
                green = Paint(new Color(0.19f, 0.57f, 0.34f));
                dark = Paint(new Color(0.08f, 0.17f, 0.15f));
                cream = Paint(new Color(0.70f, 0.91f, 0.75f));
                metal = Paint(new Color(0.52f, 0.66f, 0.65f));
            }
            var root = new GameObject("MiniFridge");
            var t = root.transform;
            Block(t, "Cabinet", Vector3.zero, new Vector3(0.78f, 1.12f, 0.64f), green);
            Block(t, "DoorSeal", new Vector3(0, 0.02f, 0.325f), new Vector3(0.73f, 1.02f, 0.035f), dark);
            Block(t, "Door", new Vector3(0, 0.03f, 0.36f), new Vector3(0.68f, 0.95f, 0.055f), cream);
            Block(t, "Handle", new Vector3(0.24f, 0.13f, 0.415f), new Vector3(0.055f, 0.28f, 0.07f), dark);
            for (int i = 0; i < 3; i++)
                Block(t, "Vent", new Vector3(0, -0.34f + i * 0.055f, 0.397f), new Vector3(0.40f, 0.018f, 0.025f), metal);
            Block(t, "Badge", new Vector3(-0.17f, 0.36f, 0.4f), new Vector3(0.17f, 0.07f, 0.025f), green);
            foreach (float x in new[] { -0.26f, 0.26f })
                Block(t, "Foot", new Vector3(x, -0.59f, 0), new Vector3(0.13f, 0.10f, 0.43f), dark);
            return root;
        }

        internal static Sprite MakeIcon()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n * n];
            void Rect(int x, int y, int w, int h, Color32 c)
            {
                for (int j = y; j < y + h; j++)
                    for (int i = x; i < x + w; i++) pixels[j * n + i] = c;
            }
            var outline = new Color32(22, 48, 40, 255);
            var body = new Color32(49, 147, 87, 255);
            var door = new Color32(177, 225, 187, 255);
            Rect(15, 7, 34, 50, outline);
            Rect(17, 10, 30, 45, body);
            Rect(19, 15, 25, 37, outline);
            Rect(21, 17, 21, 33, door);
            Rect(37, 30, 3, 11, outline);
            for (int y = 20; y <= 26; y += 3) Rect(24, y, 11, 1, body);
            Rect(23, 44, 6, 3, body);
            Rect(19, 5, 6, 3, outline);
            Rect(39, 5, 6, 3, outline);
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 64);
        }
    }
}
