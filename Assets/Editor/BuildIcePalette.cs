using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MapTools
{
    [InitializeOnLoad]
    public static class BuildIcePalette
    {
        private const string SessionKey = "DACN_MapBang_BuiltIcePalette_v1";
        private const string BridgeSessionKey = "DACN_MapBang_DrewIceBridge_v12";
        private const string PaletteDir = "Assets/TilePalettes";
        private const string TilesDir = "Assets/Tiles";

        static BuildIcePalette()
        {
            EditorApplication.delayCall += RunOnceOnLoad;
        }

        private static void RunOnceOnLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!SessionState.GetBool(SessionKey, false))
            {
                SessionState.SetBool(SessionKey, true);
                if (!File.Exists(PaletteDir + "/Ice_Tileset.prefab"))
                {
                    BuildIceTilePalette();
                }
                SetupIcePaintGrid(false);
            }

            if (!SessionState.GetBool(BridgeSessionKey, false))
            {
                SessionState.SetBool(BridgeSessionKey, true);
                DrawIceBridge();
            }
        }

        [MenuItem("Tools/Build Ice Tile Palette")]
        public static void BuildIceTilePalette()
        {
            EnsureFolder("Assets", "Tiles");
            EnsureFolder(TilesDir, "IceTiles");
            EnsureFolder("Assets", "TilePalettes");

            var tiles = CreateTilesFromFolder("Assets/sprites/IceTileset", TilesDir + "/IceTiles");
            BuildGridPalette("Ice_Tileset", tiles, 8);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BuildIcePalette] Built Ice_Tileset ({tiles.Count} tiles).");
        }

        [MenuItem("Tools/Setup Ice Paint Grid")]
        public static void SetupIcePaintGridMenu()
        {
            SetupIcePaintGrid(true);
        }

        public static void SetupIcePaintGrid(bool logIfExists)
        {
            GameObject gridGo = GameObject.Find("PaintGrid");
            if (gridGo == null)
            {
                gridGo = new GameObject("PaintGrid");
                var grid = gridGo.AddComponent<Grid>();
                grid.cellSize = new Vector3(1f, 1f, 0f);
                grid.cellLayout = GridLayout.CellLayout.Rectangle;
                Undo.RegisterCreatedObjectUndo(gridGo, "Create PaintGrid");
            }

            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            int fgLayer = LayerMask.NameToLayer("Foreground");
            if (fgLayer < 0) fgLayer = 0;

            EnsureTilemapLayer(gridGo.transform, "Tilemap_Background", -20, 0, "Untagged", false, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Midground", -10, 0, "Untagged", false, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Ground", 0, groundLayer, "Ground", true, zeroFriction);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Foreground", 5, fgLayer, "Foreground", false, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Props", 8, fgLayer, "Untagged", false, null);

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.08f, 0.12f, 0.18f, 1f);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (logIfExists)
            {
                Debug.Log("[BuildIcePalette] PaintGrid layers ready (Background, Midground, Ground, Foreground, Props).");
            }
        }

        [MenuItem("Tools/Draw Ice Bridge")]
        public static void DrawIceBridge()
        {
            string bridgePath = "Assets/sprites/IceBridge/ice_bridge_01.png";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(bridgePath);
            if (sp == null)
            {
                AssetDatabase.ImportAsset(bridgePath, ImportAssetOptions.ForceUpdate);
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(bridgePath);
                if (sp == null) return;
            }

            GameObject old = GameObject.Find("IceBridge_Main");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject go = new GameObject("IceBridge_Main");
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) go.layer = groundLayer;
            try { go.tag = "Ground"; } catch { }

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 0;

            var edge = go.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = 0.05f;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");
            if (zeroFriction != null) edge.sharedMaterial = zeroFriction;

            Texture2D tex = sp.texture;
            if (tex != null && tex.isReadable)
            {
                int w = tex.width, h = tex.height;
                float ppu = sp.pixelsPerUnit;
                var pts = new List<Vector2>();
                for (int px = 4; px < w - 4; px += 12)
                {
                    for (int py = h - 1; py >= 0; py--)
                    {
                        if (tex.GetPixel(px, py).a > 0.7f)
                        {
                            float lx = (px - w * 0.5f) / ppu;
                            float ly = (py - h * 0.5f) / ppu;
                            pts.Add(new Vector2(lx, ly));
                            break;
                        }
                    }
                }
                if (pts.Count >= 2) edge.SetPoints(pts);
            }

            // Append IceBridge_Seg2 seamlessly to the right of IceBridge_Main
            string seg2Path = "Assets/sprites/IceBridge/ice_bridge_02.png";
            Sprite sp2 = AssetDatabase.LoadAssetAtPath<Sprite>(seg2Path);
            if (sp2 == null)
            {
                AssetDatabase.ImportAsset(seg2Path, ImportAssetOptions.ForceUpdate);
                sp2 = AssetDatabase.LoadAssetAtPath<Sprite>(seg2Path);
            }
            if (sp2 != null)
            {
                GameObject old2 = GameObject.Find("IceBridge_Seg2");
                if (old2 != null) UnityEngine.Object.DestroyImmediate(old2);

                GameObject go2 = new GameObject("IceBridge_Seg2");
                if (groundLayer >= 0) go2.layer = groundLayer;
                try { go2.tag = "Ground"; } catch { }

                float posX = (sp.bounds.size.x * 0.5f) + (sp2.bounds.size.x * 0.5f) - 0.12f;
                go2.transform.position = new Vector3(posX, -1.55f, 0f);

                var sr2 = go2.AddComponent<SpriteRenderer>();
                sr2.sprite = sp2;
                sr2.sortingOrder = 1;

                var edge2 = go2.AddComponent<EdgeCollider2D>();
                edge2.edgeRadius = 0.05f;
                if (zeroFriction != null) edge2.sharedMaterial = zeroFriction;

                Texture2D tex2 = sp2.texture;
                if (tex2 != null && tex2.isReadable)
                {
                    int w2 = tex2.width, h2 = tex2.height;
                    float ppu2 = sp2.pixelsPerUnit;
                    var pts2 = new List<Vector2>();
                    for (int px = 4; px < w2 - 4; px += 12)
                    {
                        for (int py = h2 - 1; py >= 0; py--)
                        {
                            if (tex2.GetPixel(px, py).a > 0.7f)
                            {
                                pts2.Add(new Vector2((px - w2 * 0.5f) / ppu2, (py - h2 * 0.5f) / ppu2));
                                break;
                            }
                        }
                    }
                    if (pts2.Count >= 2) edge2.SetPoints(pts2);
                }

                // Place 3 floating ice islands continuing to the right of IceBridge_Seg2
                float curX = posX + (sp2.bounds.size.x * 0.5f) + 1.4f;
                float[] yOffsets = { -1.25f, -0.85f, -1.25f };
                for (int k = 1; k <= 3; k++)
                {
                    string islPath = $"Assets/sprites/IceBridge/ice_island_{k}.png";
                    Sprite spIsl = AssetDatabase.LoadAssetAtPath<Sprite>(islPath);
                    if (spIsl == null)
                    {
                        AssetDatabase.ImportAsset(islPath, ImportAssetOptions.ForceUpdate);
                        spIsl = AssetDatabase.LoadAssetAtPath<Sprite>(islPath);
                    }
                    if (spIsl == null) continue;

                    string goName = $"IceIsland_{k}";
                    GameObject oldIsl = GameObject.Find(goName);
                    if (oldIsl != null) UnityEngine.Object.DestroyImmediate(oldIsl);

                    GameObject goIsl = new GameObject(goName);
                    if (groundLayer >= 0) goIsl.layer = groundLayer;
                    try { goIsl.tag = "Ground"; } catch { }

                    float islX = curX + spIsl.bounds.size.x * 0.5f;
                    goIsl.transform.position = new Vector3(islX, yOffsets[k - 1], 0f);
                    curX = islX + spIsl.bounds.size.x * 0.5f + 1.2f;

                    var srIsl = goIsl.AddComponent<SpriteRenderer>();
                    srIsl.sprite = spIsl;
                    srIsl.sortingOrder = 1;

                    var edgeIsl = goIsl.AddComponent<EdgeCollider2D>();
                    edgeIsl.edgeRadius = 0.05f;
                    if (zeroFriction != null) edgeIsl.sharedMaterial = zeroFriction;

                    Texture2D texIsl = spIsl.texture;
                    if (texIsl != null && texIsl.isReadable)
                    {
                        int wi = texIsl.width, hi = texIsl.height;
                        float ppui = spIsl.pixelsPerUnit;
                        var ptsI = new List<Vector2>();
                        for (int px = 4; px < wi - 4; px += 10)
                        {
                            for (int py = hi - 1; py >= 0; py--)
                            {
                                if (texIsl.GetPixel(px, py).a > 0.7f)
                                {
                                    ptsI.Add(new Vector2((px - wi * 0.5f) / ppui, (py - hi * 0.5f) / ppui));
                                    break;
                                }
                            }
                        }
                        if (ptsI.Count >= 2) edgeIsl.SetPoints(ptsI);
                    }
                }

                // Append IceCliff_End to the right of IceIsland_3
                string cliffPath = "Assets/sprites/IceBridge/ice_cliff_end.png";
                Sprite spCliff = AssetDatabase.LoadAssetAtPath<Sprite>(cliffPath);
                if (spCliff == null)
                {
                    AssetDatabase.ImportAsset(cliffPath, ImportAssetOptions.ForceUpdate);
                    spCliff = AssetDatabase.LoadAssetAtPath<Sprite>(cliffPath);
                }
                if (spCliff != null)
                {
                    GameObject oldC = GameObject.Find("IceCliff_End");
                    if (oldC != null) UnityEngine.Object.DestroyImmediate(oldC);

                    GameObject goC = new GameObject("IceCliff_End");
                    if (groundLayer >= 0) goC.layer = groundLayer;
                    try { goC.tag = "Ground"; } catch { }

                    goC.transform.position = new Vector3(curX + spCliff.bounds.size.x * 0.5f, -1.35f, 0f);
                    var srC = goC.AddComponent<SpriteRenderer>();
                    srC.sprite = spCliff;
                    srC.sortingOrder = 1;

                    var edgeC = goC.AddComponent<EdgeCollider2D>();
                    edgeC.edgeRadius = 0.05f;
                    if (zeroFriction != null) edgeC.sharedMaterial = zeroFriction;

                    Texture2D texC = spCliff.texture;
                    if (texC != null && texC.isReadable)
                    {
                        int wc = texC.width, hc = texC.height;
                        float ppuc = spCliff.pixelsPerUnit;
                        var ptsC = new List<Vector2>();
                        for (int px = 4; px < wc - 4; px += 10)
                        {
                            for (int py = hc - 1; py >= 0; py--)
                            {
                                if (texC.GetPixel(px, py).a > 0.7f)
                                {
                                    ptsC.Add(new Vector2((px - wc * 0.5f) / ppuc, (py - hc * 0.5f) / ppuc));
                                    break;
                                }
                            }
                        }
                        if (ptsC.Count >= 2) edgeC.SetPoints(ptsC);
                    }

                    // Append IcePath_Flat to the right of IceCliff_End
                    string pathFlat = "Assets/sprites/IceBridge/ice_path_flat.png";
                    Sprite spFlat = AssetDatabase.LoadAssetAtPath<Sprite>(pathFlat);
                    if (spFlat == null)
                    {
                        AssetDatabase.ImportAsset(pathFlat, ImportAssetOptions.ForceUpdate);
                        spFlat = AssetDatabase.LoadAssetAtPath<Sprite>(pathFlat);
                    }
                    if (spFlat != null)
                    {
                        GameObject oldF = GameObject.Find("IcePath_Flat");
                        if (oldF != null) UnityEngine.Object.DestroyImmediate(oldF);

                        GameObject goF = new GameObject("IcePath_Flat");
                        if (groundLayer >= 0) goF.layer = groundLayer;
                        try { goF.tag = "Ground"; } catch { }

                        float cliffRightX = curX + spCliff.bounds.size.x;
                        goF.transform.position = new Vector3(cliffRightX + spFlat.bounds.size.x * 0.5f - 0.08f, -0.35f, 0f);
                        var srF = goF.AddComponent<SpriteRenderer>();
                        srF.sprite = spFlat;
                        srF.sortingOrder = 1;

                        var edgeF = goF.AddComponent<EdgeCollider2D>();
                        edgeF.edgeRadius = 0.05f;
                        if (zeroFriction != null) edgeF.sharedMaterial = zeroFriction;

                        Texture2D texF = spFlat.texture;
                        if (texF != null && texF.isReadable)
                        {
                            int wf = texF.width, hf = texF.height;
                            float ppuf = spFlat.pixelsPerUnit;
                            var ptsF = new List<Vector2>();
                            for (int px = 4; px < wf - 4; px += 10)
                            {
                                for (int py = hf - 1; py >= 0; py--)
                                {
                                    if (texF.GetPixel(px, py).a > 0.7f)
                                    {
                                        ptsF.Add(new Vector2((px - wf * 0.5f) / ppuf, (py - hf * 0.5f) / ppuf));
                                        break;
                                    }
                                }
                            }
                            if (ptsF.Count >= 2) edgeF.SetPoints(ptsF);
                        }

                        // Append IceBridge_Broken to the right of IcePath_Flat
                        string brokenPath = "Assets/sprites/IceBridge/ice_bridge_broken.png";
                        Sprite spB = AssetDatabase.LoadAssetAtPath<Sprite>(brokenPath);
                        if (spB == null)
                        {
                            AssetDatabase.ImportAsset(brokenPath, ImportAssetOptions.ForceUpdate);
                            spB = AssetDatabase.LoadAssetAtPath<Sprite>(brokenPath);
                        }
                        if (spB != null)
                        {
                            GameObject oldB = GameObject.Find("IceBridge_Broken");
                            if (oldB != null) UnityEngine.Object.DestroyImmediate(oldB);

                            GameObject goB = new GameObject("IceBridge_Broken");
                            if (groundLayer >= 0) goB.layer = groundLayer;
                            try { goB.tag = "Ground"; } catch { }

                            float flatRightX = cliffRightX + spFlat.bounds.size.x - 0.08f;
                            goB.transform.position = new Vector3(flatRightX + spB.bounds.size.x * 0.5f - 0.06f, -0.75f, 0f);
                            var srB = goB.AddComponent<SpriteRenderer>();
                            srB.sprite = spB;
                            srB.sortingOrder = 1;

                            var edgeB = goB.AddComponent<EdgeCollider2D>();
                            edgeB.edgeRadius = 0.05f;
                            if (zeroFriction != null) edgeB.sharedMaterial = zeroFriction;

                            Texture2D texB = spB.texture;
                            if (texB != null && texB.isReadable)
                            {
                                int wb = texB.width, hb = texB.height;
                                float ppub = spB.pixelsPerUnit;
                                var ptsB = new List<Vector2>();
                                for (int px = 4; px < wb - 4; px += 10)
                                {
                                    for (int py = hb - 1; py >= 0; py--)
                                    {
                                        if (texB.GetPixel(px, py).a > 0.7f)
                                        {
                                            ptsB.Add(new Vector2((px - wb * 0.5f) / ppub, (py - hb * 0.5f) / ppub));
                                            break;
                                        }
                                    }
                                }
                                if (ptsB.Count >= 2) edgeB.SetPoints(ptsB);
                            }

                            // Append IceBridge_Broken_2 to the right of IceBridge_Broken
                            GameObject oldB2 = GameObject.Find("IceBridge_Broken_2");
                            if (oldB2 != null) UnityEngine.Object.DestroyImmediate(oldB2);

                            GameObject goB2 = new GameObject("IceBridge_Broken_2");
                            if (groundLayer >= 0) goB2.layer = groundLayer;
                            try { goB2.tag = "Ground"; } catch { }

                            float brokenRightX = flatRightX + spB.bounds.size.x - 0.06f;
                            goB2.transform.position = new Vector3(brokenRightX + spB.bounds.size.x * 0.5f - 0.06f, -0.75f, 0f);
                            var srB2 = goB2.AddComponent<SpriteRenderer>();
                            srB2.sprite = spB;
                            srB2.sortingOrder = 1;

                            var edgeB2 = goB2.AddComponent<EdgeCollider2D>();
                            edgeB2.edgeRadius = 0.05f;
                            if (zeroFriction != null) edgeB2.sharedMaterial = zeroFriction;
                            if (edgeB.pointCount >= 2)
                            {
                                var ptsB2 = new List<Vector2>();
                                edgeB.GetPoints(ptsB2);
                                edgeB2.SetPoints(ptsB2);
                            }

                            // Append IceBridge_Suspension to the right of IceBridge_Broken_2
                            string suspPath = "Assets/sprites/IceBridge/ice_suspension_bridge.png";
                            Sprite spS = AssetDatabase.LoadAssetAtPath<Sprite>(suspPath);
                            if (spS == null)
                            {
                                AssetDatabase.ImportAsset(suspPath, ImportAssetOptions.ForceUpdate);
                                spS = AssetDatabase.LoadAssetAtPath<Sprite>(suspPath);
                            }
                            if (spS != null)
                            {
                                GameObject oldS = GameObject.Find("IceBridge_Suspension");
                                if (oldS != null) UnityEngine.Object.DestroyImmediate(oldS);

                                GameObject goS = new GameObject("IceBridge_Suspension");
                                if (groundLayer >= 0) goS.layer = groundLayer;
                                try { goS.tag = "Ground"; } catch { }

                                float b2RightX = brokenRightX + spB.bounds.size.x - 0.06f;
                                goS.transform.position = new Vector3(b2RightX + spS.bounds.size.x * 0.5f - 0.08f, -1.0f, 0f);
                                var srS = goS.AddComponent<SpriteRenderer>();
                                srS.sprite = spS;
                                srS.sortingOrder = 1;

                                var edgeS = goS.AddComponent<EdgeCollider2D>();
                                edgeS.edgeRadius = 0.05f;
                                if (zeroFriction != null) edgeS.sharedMaterial = zeroFriction;
                                float halfW = spS.bounds.size.x * 0.5f;
                                edgeS.SetPoints(new List<Vector2> {
                                    new Vector2(-halfW + 0.05f, 0.25f),
                                    new Vector2(0f, -0.35f),
                                    new Vector2(halfW - 0.05f, 0.25f)
                                });

                                // Repeat the entire ice map sequence 1 more time to the right
                                float totalSpan = (b2RightX + spS.bounds.size.x - 0.08f) - (-sp.bounds.size.x * 0.5f) - 0.10f;
                                string[] partNames = {
                                    "IceBridge_Main", "IceBridge_Seg2", "IceIsland_1", "IceIsland_2", "IceIsland_3",
                                    "IceCliff_End", "IcePath_Flat", "IceBridge_Broken", "IceBridge_Broken_2", "IceBridge_Suspension"
                                };
                                foreach (string pn in partNames)
                                {
                                    string repName = pn + "_Repeat";
                                    GameObject oldRep = GameObject.Find(repName);
                                    if (oldRep != null) UnityEngine.Object.DestroyImmediate(oldRep);

                                    GameObject srcGo = GameObject.Find(pn);
                                    if (srcGo != null)
                                    {
                                        GameObject rep = UnityEngine.Object.Instantiate(srcGo);
                                        rep.name = repName;
                                        rep.transform.position = srcGo.transform.position + new Vector3(totalSpan, 0f, 0f);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(0f, 0f, -10f);
                Camera.main.orthographicSize = 5.5f;
            }

            SetupIceBackground();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[BuildIcePalette] Drew IceBridge_Main + IceBackground.");
        }

        [MenuItem("Tools/Add 3 Ice Extras")]
        public static void AddThreeIceExtras()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            float curX = 20f;
            for (int k = 1; k <= 3; k++)
            {
                string path = $"Assets/sprites/IceBridge/ice_extra_{k}.png";
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
                if (sp == null) continue;

                string goName = $"IceExtra_{k}";
                if (GameObject.Find(goName) != null) continue;

                var go = new GameObject(goName);
                go.layer = groundLayer;
                try { go.tag = "Ground"; } catch { }
                float px = curX + sp.bounds.size.x * 0.5f;
                go.transform.position = new Vector3(px, 2.0f, 0f);
                curX = px + sp.bounds.size.x * 0.5f + 0.5f;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = 1;

                var edge = go.AddComponent<EdgeCollider2D>();
                edge.edgeRadius = 0.05f;
                if (zeroFriction != null) edge.sharedMaterial = zeroFriction;

                Texture2D tex = sp.texture;
                if (tex != null && tex.isReadable)
                {
                    int w = tex.width, h = tex.height;
                    float ppu = sp.pixelsPerUnit;
                    var pts = new List<Vector2>();
                    for (int x = 4; x < w - 4; x += 12)
                    {
                        for (int y = h - 1; y >= 0; y--)
                        {
                            if (tex.GetPixel(x, y).a > 0.7f)
                            {
                                pts.Add(new Vector2((x - w * 0.5f) / ppu, (y - h * 0.5f) / ppu));
                                break;
                            }
                        }
                    }
                    if (pts.Count >= 2) edge.SetPoints(pts);
                }
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Tools/Add Ice Extra 4")]
        public static void AddIceExtra4()
        {
            string path = "Assets/sprites/IceBridge/ice_extra_4.png";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            if (sp == null || GameObject.Find("IceExtra_4") != null) return;

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            var go = new GameObject("IceExtra_4");
            go.layer = groundLayer;
            try { go.tag = "Ground"; } catch { }
            go.transform.position = new Vector3(25f, 2.0f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 1;

            var edge = go.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = 0.05f;
            if (zeroFriction != null) edge.sharedMaterial = zeroFriction;

            Texture2D tex = sp.texture;
            if (tex != null && tex.isReadable)
            {
                int w = tex.width, h = tex.height;
                float ppu = sp.pixelsPerUnit;
                var pts = new List<Vector2>();
                for (int x = 4; x < w - 4; x += 12)
                {
                    for (int y = h - 1; y >= 0; y--)
                    {
                        if (tex.GetPixel(x, y).a > 0.7f)
                        {
                            pts.Add(new Vector2((x - w * 0.5f) / ppu, (y - h * 0.5f) / ppu));
                            break;
                        }
                    }
                }
                if (pts.Count >= 2) edge.SetPoints(pts);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Tools/Setup Ice Background")]
        public static void SetupIceBackground()
        {
            string[] bgPaths = {
                "Assets/sprites/IceBackground/bg_ice_1.jpg",
                "Assets/sprites/IceBackground/bg_ice_2.jpg"
            };
            foreach (string p in bgPaths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spritePixelsToUnits != 64f))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsToUnits = 64f;
                    ti.SaveAndReimport();
                }
            }

            Sprite s1 = AssetDatabase.LoadAssetAtPath<Sprite>(bgPaths[0]);
            Sprite s2 = AssetDatabase.LoadAssetAtPath<Sprite>(bgPaths[1]);
            if (s1 == null && s2 == null) return;

            GameObject old = GameObject.Find("Background_Ice");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject root = new GameObject("Background_Ice");
            root.transform.position = new Vector3(4.0f, 3.0f, 0f);
            float bgScale = 1.85f;
            float tileW = (s1 != null ? s1.bounds.size.x : s2.bounds.size.x) * bgScale;
            for (int i = 0; i < 10; i++)
            {
                Sprite sp = (i % 2 == 0) ? (s1 ?? s2) : (s2 ?? s1);
                var go = new GameObject($"Ice_BG_{i}");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-16f + (i + 0.5f) * tileW, 0f, 0f);
                go.transform.localScale = new Vector3(bgScale, bgScale, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = -50;
                sr.flipX = (i % 2 == 1);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        private static void EnsureTilemapLayer(
            Transform parent,
            string name,
            int sortingOrder,
            int layer,
            string tagName,
            bool addCollider,
            PhysicsMaterial2D material)
        {
            Transform child = parent.Find(name);
            GameObject go = child != null ? child.gameObject : new GameObject(name);
            if (child == null) go.transform.SetParent(parent, false);

            go.layer = layer;
            try
            {
                if (!string.IsNullOrEmpty(tagName)) go.tag = tagName;
            }
            catch { }

            if (go.GetComponent<Tilemap>() == null) go.AddComponent<Tilemap>();
            var tr = go.GetComponent<TilemapRenderer>();
            if (tr == null) tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                var tc = go.GetComponent<TilemapCollider2D>();
                if (tc == null) tc = go.AddComponent<TilemapCollider2D>();

                var rb = go.GetComponent<Rigidbody2D>();
                if (rb == null) rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                rb.simulated = true;

                var comp = go.GetComponent<CompositeCollider2D>();
                if (comp == null) comp = go.AddComponent<CompositeCollider2D>();
                comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
                if (material != null) comp.sharedMaterial = material;

                tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            }
        }

        private static List<Tile> CreateTilesFromFolder(string spriteFolder, string tileOutFolder)
        {
            var tiles = new List<Tile>();
            if (!Directory.Exists(spriteFolder)) return tiles;

            string[] files = Directory.GetFiles(spriteFolder, "*.png")
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null) continue;

                string baseName = Path.GetFileNameWithoutExtension(assetPath);
                string tilePath = $"{tileOutFolder}/{baseName}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = baseName;
                    tile.sprite = sprite;
                    tile.colliderType = Tile.ColliderType.Sprite;
                    AssetDatabase.CreateAsset(tile, tilePath);
                }
                else if (tile.sprite != sprite)
                {
                    tile.sprite = sprite;
                    EditorUtility.SetDirty(tile);
                }
                tiles.Add(tile);
            }
            return tiles;
        }

        private static void BuildGridPalette(string paletteName, List<Tile> tiles, int columns)
        {
            string prefabPath = $"{PaletteDir}/{paletteName}.prefab";
            GameObject root = new GameObject(paletteName);
            var grid = root.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            GameObject layerGo = new GameObject("Layer1");
            layerGo.transform.SetParent(root.transform, false);
            Tilemap tm = layerGo.AddComponent<Tilemap>();
            layerGo.AddComponent<TilemapRenderer>();

            for (int i = 0; i < tiles.Count; i++)
            {
                int col = i % columns;
                int row = -(i / columns);
                tm.SetTile(new Vector3Int(col, row, 0), tiles[i]);
            }

            if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            var paletteAsset = ScriptableObject.CreateInstance<GridPalette>();
            paletteAsset.name = "GridPalette";
            paletteAsset.cellSizing = GridPalette.CellSizing.Automatic;
            AssetDatabase.AddObjectToAsset(paletteAsset, prefab);
            AssetDatabase.ImportAsset(prefabPath);
        }

        private static void EnsureFolder(string parent, string name)
        {
            string full = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
