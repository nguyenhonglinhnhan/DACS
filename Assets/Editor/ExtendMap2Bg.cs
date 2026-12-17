using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MapTools
{
    public static class ExtendMap2Bg
    {
        [MenuItem("Tools/Extend Map2 Background")]
        public static void ExtendBackground()
        {
            GameObject root = GameObject.Find("Background_XianxiaParallax");
            if (root == null)
            {
                Debug.LogWarning("[ExtendMap2Bg] Open Map2.unity first (Background_XianxiaParallax not found).");
                return;
            }

            Transform bg0 = root.transform.Find("Xianxia_BG_0");
            Transform bg1 = root.transform.Find("Xianxia_BG_1");
            if (bg0 == null) return;

            float stepX = 21.3f;
            // Extend to the right: Xianxia_BG_5 .. Xianxia_BG_9
            for (int p = 5; p <= 9; p++)
            {
                string name = $"Xianxia_BG_{p}";
                if (root.transform.Find(name) != null) continue;

                Transform src = (p % 2 == 1 && bg1 != null) ? bg1 : bg0;
                GameObject copy = Object.Instantiate(src.gameObject, root.transform);
                copy.name = name;
                copy.transform.localPosition = new Vector3(-2.0f + (p + 0.5f) * stepX, src.localPosition.y, 0f);
            }

            // Extend 1 tile to the left: Xianxia_BG_Left
            if (root.transform.Find("Xianxia_BG_Left") == null)
            {
                Transform src = bg1 != null ? bg1 : bg0;
                GameObject copyL = Object.Instantiate(src.gameObject, root.transform);
                copyL.name = "Xianxia_BG_Left";
                copyL.transform.localPosition = new Vector3(-2.0f - 0.5f * stepX, src.localPosition.y, 0f);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[ExtendMap2Bg] Extended Map2 background (Xianxia_BG_Left + Xianxia_BG_5..9).");
        }

        [MenuItem("Tools/Make Seg10 Upper Foreground")]
        public static void MakeSeg10UpperForeground()
        {
            GameObject seg10 = GameObject.Find("Seg10_EndGoal");
            if (seg10 == null)
            {
                Debug.LogWarning("[ExtendMap2Bg] Open Map2.unity first (Seg10_EndGoal not found).");
                return;
            }

            var sr = seg10.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            GameObject oldFg = GameObject.Find("Seg10_EndGoal_Foreground");
            if (oldFg != null) Object.DestroyImmediate(oldFg);

            // Create Foreground overlay for the upper archway/pillars/signpost above the walkable floor
            string srcPath = AssetDatabase.GetAssetPath(sr.sprite);
            var ti = AssetImporter.GetAtPath(srcPath) as TextureImporter;
            if (ti != null && !ti.isReadable)
            {
                ti.isReadable = true;
                ti.SaveAndReimport();
            }

            Texture2D srcTex = sr.sprite.texture;
            int w = srcTex.width, h = srcTex.height;
            Texture2D fgTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = srcTex.GetPixels32();
            // Clear the lower ground portion (y=0 is bottom in Unity Texture2D) so only upper props/archway render in Foreground
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int cutY = (x < (int)(w * 0.62f)) ? (int)(h * 0.39f) : (int)(h * 0.48f);
                    if (y < cutY) pixels[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
            fgTex.SetPixels32(pixels);
            fgTex.Apply();

            string fgPath = "Assets/sprites/RuinsMap/ruins_seg10_fg.png";
            System.IO.File.WriteAllBytes(fgPath, fgTex.EncodeToPNG());
            AssetDatabase.ImportAsset(fgPath, ImportAssetOptions.ForceUpdate);

            var fgTi = AssetImporter.GetAtPath(fgPath) as TextureImporter;
            if (fgTi != null)
            {
                fgTi.textureType = TextureImporterType.Sprite;
                fgTi.spriteImportMode = SpriteImportMode.Single;
                fgTi.spritePixelsToUnits = sr.sprite.pixelsPerUnit;
                fgTi.SaveAndReimport();
            }

            Sprite fgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(fgPath);
            GameObject fgGo = new GameObject("Seg10_EndGoal_Foreground");
            int fgLayer = LayerMask.NameToLayer("Foreground");
            if (fgLayer >= 0) fgGo.layer = fgLayer;
            try { fgGo.tag = "Foreground"; } catch { }
            fgGo.transform.position = seg10.transform.position;
            fgGo.transform.localScale = seg10.transform.localScale;

            var fgSr = fgGo.AddComponent<SpriteRenderer>();
            fgSr.sprite = fgSprite;
            fgSr.sortingOrder = 15; // In front of Player (Order = 10)

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[ExtendMap2Bg] Created Seg10_EndGoal_Foreground (Order=15, Layer/Tag=Foreground).");
        }
        [MenuItem("Tools/Rebuild Map2 Ground Collider")]
        public static void RebuildMap2GroundCollider()
        {
            GameObject terrain = GameObject.Find("RuinsLinearTerrain");
            if (terrain == null)
            {
                Debug.LogWarning("[ExtendMap2Bg] Open Map2.unity first (RuinsLinearTerrain not found).");
                return;
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 9;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            // Ensure SmoothWalkPath_EdgeCollider exists and has Ground Tag/Layer
            Transform edgeTr = terrain.transform.Find("SmoothWalkPath_EdgeCollider");
            GameObject edgeGo = edgeTr != null ? edgeTr.gameObject : new GameObject("SmoothWalkPath_EdgeCollider");
            if (edgeTr == null) edgeGo.transform.SetParent(terrain.transform, false);
            edgeGo.layer = groundLayer;
            try { edgeGo.tag = "Ground"; } catch { }

            var edge = edgeGo.GetComponent<EdgeCollider2D>();
            if (edge == null) edge = edgeGo.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = 0.02f;
            if (zeroFriction != null) edge.sharedMaterial = zeroFriction;

            // Collect all terrain SpriteRenderers (Seg1..Seg10, etc.)
            var srs = new System.Collections.Generic.List<SpriteRenderer>();
            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (var sr in terrain.GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr.gameObject.name.StartsWith("Seg") && !sr.gameObject.name.EndsWith("Foreground") && sr.sprite != null)
                {
                    srs.Add(sr);
                    if (sr.bounds.min.x < minX) minX = sr.bounds.min.x;
                    if (sr.bounds.max.x > maxX) maxX = sr.bounds.max.x;
                    string path = AssetDatabase.GetAssetPath(sr.sprite);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti != null && !ti.isReadable) { ti.isReadable = true; ti.SaveAndReimport(); }
                }
            }

            if (srs.Count == 0) return;

            var pts = new System.Collections.Generic.List<Vector2>();
            for (float wx = minX + 0.05f; wx <= maxX - 0.05f; wx += 0.18f)
            {
                float bestY = float.MinValue;
                bool found = false;
                foreach (var sr in srs)
                {
                    if (wx < sr.bounds.min.x || wx > sr.bounds.max.x) continue;
                    Texture2D tex = sr.sprite.texture;
                    if (tex == null || !tex.isReadable) continue;

                    float u = (wx - sr.bounds.min.x) / Mathf.Max(0.001f, sr.bounds.size.x);
                    if (sr.flipX) u = 1f - u;
                    int px = Mathf.Clamp(Mathf.RoundToInt(u * (tex.width - 1)), 0, tex.width - 1);

                    for (int py = tex.height - 1; py >= 0; py--)
                    {
                        if (tex.GetPixel(px, py).a > 0.7f)
                        {
                            float v = py / (float)(tex.height - 1);
                            float wy = sr.bounds.min.y + v * sr.bounds.size.y;
                            if (!found || wy > bestY) { bestY = wy; found = true; }
                            break;
                        }
                    }
                }
                if (found)
                {
                    Vector3 localPt = edgeGo.transform.InverseTransformPoint(new Vector3(wx, bestY - 0.14f, 0f));
                    pts.Add(new Vector2(localPt.x, localPt.y));
                }
            }

            // Smooth + clamp steep steps so player never snags
            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < pts.Count - 1; i++)
                    pts[i] = new Vector2(pts[i].x, (pts[i - 1].y + pts[i].y * 2f + pts[i + 1].y) * 0.25f);

            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < pts.Count; i++)
                {
                    float dx = pts[i].x - pts[i - 1].x;
                    float maxDy = dx * 0.78f;
                    float dy = pts[i].y - pts[i - 1].y;
                    if (dy > maxDy) pts[i] = new Vector2(pts[i].x, pts[i - 1].y + maxDy);
                    else if (dy < -maxDy) pts[i] = new Vector2(pts[i].x, pts[i - 1].y - maxDy);
                }

            if (pts.Count >= 2) edge.SetPoints(pts);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[ExtendMap2Bg] Rebuilt Map2 Ground EdgeCollider2D with {pts.Count} points.");
        }
    }
}
