using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Devourer
{
    // The native skeleton and animator remain intact. Only the head surface is replaced.
    internal sealed class AnimeAppearance : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>();
        private bool applied;
        private Material skin, hair, highlight, iris, white, lip, gold;

        internal static Texture2D Portrait()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n*n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x-64)/29f, dy = (y-78)/35f;
                Color32 c = new Color32(0,0,0,0);
                if (y > 8 && y < 52 && Mathf.Abs(x-64) < 19+(52-y)*.65f)
                    c = new Color32(91,47,68,255);
                if (dx*dx+dy*dy < 1.30f) c = new Color32(64,25,44,255);
                if (dx*dx+dy*dy < .82f && y < 94) c = new Color32(232,182,151,255);
                if (y > 77 && y < 86 && (Mathf.Abs(x-52)<6 || Mathf.Abs(x-76)<6)
                    && dx*dx+dy*dy < .82f) c = new Color32(55,139,151,255);
                if (y == 65 && Mathf.Abs(x-64)<5) c = new Color32(126,66,59,255);
                if (y > 91-Mathf.Abs(x-58)*.32f && dx*dx+dy*dy < 1.3f)
                    c = new Color32(84,33,53,255);
                pixels[y*n+x] = c;
            }
            tex.SetPixels32(pixels); tex.Apply(); return tex;
        }

        private IEnumerator Start()
        {
            yield return null;
            yield return null;
            Apply();
        }

        private Material Paint(Color color)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            var m = new Material(shader) { color = color };
            owned.Add(m);
            return m;
        }

        private void Oval(Transform parent, Vector3 position, Vector3 size, Material material, Vector3 angles)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider = part.GetComponent<Collider>();
            if (collider) Destroy(collider);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(angles);
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void Apply()
        {
            if (applied) return;
            SkinnedMeshRenderer chosen = null;
            Transform head = null;
            int headIndex = -1;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                for (int i = 0; i < r.bones.Length; i++)
                {
                    var b = r.bones[i];
                    if (!b) continue;
                    string name = b.name.ToLowerInvariant();
                    if (name == "head" || name.EndsWith(".head") || name.EndsWith("_head"))
                    { chosen = r; head = b; headIndex = i; break; }
                }
                if (head) break;
            }
            if (!chosen || !head || !chosen.sharedMesh) { Debug.LogWarning("Devourer head bone not found."); return; }
            var frame = transform.rotation;
            var inv = Quaternion.Inverse(frame);
            var bounds = new Bounds(new Vector3(0, .11f, .075f), new Vector3(.20f, .24f, .20f));
            Mesh mesh = null;
            if (chosen.sharedMesh.isReadable)
            {
            var original = chosen.sharedMesh;
            var weights = original.boneWeights;
            var vertices = original.vertices;
            var binds = original.bindposes;
            if (headIndex >= binds.Length || weights.Length != vertices.Length) return;
            bool IsHead(BoneWeight w)
            {
                float amount = (w.boneIndex0 == headIndex ? w.weight0 : 0)
                    + (w.boneIndex1 == headIndex ? w.weight1 : 0)
                    + (w.boneIndex2 == headIndex ? w.weight2 : 0)
                    + (w.boneIndex3 == headIndex ? w.weight3 : 0);
                return amount > 0.65f;
            }
            // Convert the rest-pose head vertices to the character's upright frame.
            var headMatrix = head.localToWorldMatrix * binds[headIndex];
            bounds = new Bounds();
            bool first = true;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (!IsHead(weights[i])) continue;
                var p = inv * (headMatrix.MultiplyPoint3x4(vertices[i]) - head.position);
                if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                else bounds.Encapsulate(p);
            }
            if (first || bounds.size.y < 0.06f || bounds.size.y > 0.8f) return;
            mesh = Instantiate(original);
            mesh.name = "Devourer head surface replacement";
            owned.Add(mesh);
            int removed = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var triangles = original.GetTriangles(s);
                var kept = new List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    if (IsHead(weights[triangles[i]]) && IsHead(weights[triangles[i+1]]) &&
                        IsHead(weights[triangles[i+2]])) { removed++; continue; }
                    kept.Add(triangles[i]); kept.Add(triangles[i+1]); kept.Add(triangles[i+2]);
                }
                mesh.SetTriangles(kept, s);
            }
            if (removed == 0) return;
            }
            skin = Paint(new Color(0.91f, 0.69f, 0.56f));
            hair = Paint(new Color(0.20f, 0.075f, 0.13f));
            highlight = Paint(new Color(0.44f, 0.15f, 0.23f));
            iris = Paint(new Color(0.15f, 0.52f, 0.59f));
            white = Paint(new Color(0.95f, 0.91f, 0.84f));
            lip = Paint(new Color(0.48f, 0.20f, 0.20f));
            gold = Paint(new Color(0.83f, 0.60f, 0.25f));
            var root = new GameObject("Devourer face");
            root.transform.SetParent(head, false);
            root.transform.position = head.position + frame * bounds.center;
            root.transform.rotation = frame;
            float h = Mathf.Clamp(bounds.size.y, 0.12f, 0.32f);
            root.transform.localScale = new Vector3(h, h, h);
            // Compensate for inherited bone scale.
            var scale = root.transform.lossyScale;
            if (Mathf.Abs(scale.x * scale.y * scale.z) < 0.0000001f)
            { Destroy(root); return; }
            root.transform.localScale = Vector3.Scale(root.transform.localScale,
                new Vector3(h / scale.x, h / scale.y, h / scale.z));
            var t = root.transform;
            Oval(t, Vector3.zero, new Vector3(.70f,.88f,.68f), skin, Vector3.zero);
            foreach (int side in new[] { -1, 1 })
            {
                Oval(t, new Vector3(side*.35f,-.04f,0), new Vector3(.13f,.24f,.15f), skin, Vector3.zero);
                Oval(t, new Vector3(side*.36f,-.16f,0), new Vector3(.07f,.10f,.07f), gold, Vector3.zero);
                var eye = new Vector3(side*.155f,.025f,.295f);
                Oval(t, eye, new Vector3(.245f,.175f,.095f), hair, new Vector3(0,side*20,side*8));
                Oval(t, eye + new Vector3(0,-.014f,.037f), new Vector3(.21f,.135f,.078f), white, new Vector3(0,side*20,side*8));
                Oval(t, eye + new Vector3(0,-.012f,.070f), new Vector3(.095f,.135f,.05f), iris, Vector3.zero);
                Oval(t, eye + new Vector3(-.018f,.026f,.094f), new Vector3(.028f,.035f,.018f), white, Vector3.zero);
                Oval(t, new Vector3(side*.15f,.16f,.29f), new Vector3(.20f,.035f,.045f), hair, new Vector3(0,side*20,side*8));
            }
            Oval(t, new Vector3(0,-.08f,.325f), new Vector3(.075f,.095f,.09f), skin, Vector3.zero);
            Oval(t, new Vector3(0,-.23f,.284f), new Vector3(.115f,.026f,.025f), lip, Vector3.zero);
            Oval(t, new Vector3(0,.25f,-.08f), new Vector3(.78f,.49f,.75f), hair, Vector3.zero);
            Oval(t, new Vector3(0,-.04f,-.27f), new Vector3(.68f,.78f,.35f), hair, Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                float x = (i-3)*.095f;
                Oval(t, new Vector3(x,.28f-Mathf.Abs(x)*.27f,.245f-Mathf.Abs(x)*.14f),
                    new Vector3(.17f,.31f,.15f), i%3 == 0 ? highlight : hair,
                    new Vector3(-12,0,-24));
            }
            foreach (int side in new[] { -1, 1 })
            {
                Oval(t, new Vector3(side*.34f,-.12f,-.03f), new Vector3(.16f,.60f,.27f), hair, new Vector3(0,0,side*12));
                Oval(t, new Vector3(side*.22f,-.25f,-.31f), new Vector3(.26f,.62f,.23f), highlight, new Vector3(20,0,side*8));
            }
            if (mesh) chosen.sharedMesh = mesh;
            applied = true;
        }

        private void OnDestroy()
        {
            foreach (var obj in owned) if (obj) Destroy(obj);
        }
    }
}
