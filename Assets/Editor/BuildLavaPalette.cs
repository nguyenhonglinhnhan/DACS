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
    public static class BuildLavaPalette
    {
        private const string SessionKey = "DACN_MapLua_BuiltLavaPalettes_v4";
        private const string DrawMapSessionKey = "DACN_MapLua_DrewLavaGorge_v13";
        private const string StairsSessionKey = "DACN_MapLua_AddedTwoStairs_v1";
        private const string TerraceSessionKey = "DACN_MapLua_AddedTerrace_v1";
        private const string GorgeBlocksSessionKey = "DACN_MapLua_AddedGorgeBlocks_v1";
        private const string ExtrasSessionKey = "DACN_MapLua_AddedThreeExtras_v1";
        private const string PaletteDir = "Assets/TilePalettes";
        private const string TilesDir = "Assets/Tiles";

        static BuildLavaPalette()
        {
            EditorApplication.delayCall += RunOnceOnLoad;
        }

        private static void RunOnceOnLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!SessionState.GetBool(SessionKey, false))
            {
                SessionState.SetBool(SessionKey, true);
                if (!File.Exists(PaletteDir + "/Lava_GroundBlocks.prefab") ||
                    !File.Exists(PaletteDir + "/Lava_LiquidBlocks.prefab") ||
                    !File.Exists(PaletteDir + "/Lava_StairsAndProps.prefab"))
                {
                    BuildAllLavaPalettes();
                }
            }
        }

        [MenuItem("Tools/Save Current Map")]
        public static void SaveCurrentMap()
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildLavaPalette] Saved current scene and assets.");
        }

        [MenuItem("Tools/Build Lava Tile Palettes")]
        public static void BuildAllLavaPalettes()
        {
            EnsureFolder("Assets", "Tiles");
            EnsureFolder(TilesDir, "LavaGround");
            EnsureFolder(TilesDir, "LavaLiquid");
            EnsureFolder(TilesDir, "LavaProps");
            EnsureFolder("Assets", "TilePalettes");

            var gTiles = CreateTilesFromFolder("Assets/sprites/LavaBlocks/Ground", TilesDir + "/LavaGround");
            BuildGridPalette("Lava_GroundBlocks", gTiles, 8);

            var lTiles = CreateTilesFromFolder("Assets/sprites/LavaBlocks/Lava", TilesDir + "/LavaLiquid");
            BuildGridPalette("Lava_LiquidBlocks", lTiles, 8);

            var pTiles = CreateTilesFromFolder("Assets/sprites/LavaBlocks/Props", TilesDir + "/LavaProps");
            BuildGridPalette("Lava_StairsAndProps", pTiles, 8);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BuildLavaPalette] Built Lava_GroundBlocks ({gTiles.Count}), Lava_LiquidBlocks ({lTiles.Count}), Lava_StairsAndProps ({pTiles.Count}).");
        }

        [MenuItem("Tools/Setup Lava Paint Grid")]
        public static void SetupLavaPaintGridMenu()
        {
            SetupLavaPaintGrid(true);
        }

        public static void SetupLavaPaintGrid(bool logIfExists)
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
            int lavaLayer = LayerMask.NameToLayer("Lava");
            if (lavaLayer < 0) lavaLayer = 0;
            int fgLayer = LayerMask.NameToLayer("Foreground");
            if (fgLayer < 0) fgLayer = 0;

            EnsureTilemapLayer(gridGo.transform, "Tilemap_Background", -20, 0, "Untagged", false, false, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Midground", -10, 0, "Untagged", false, false, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Ground", 0, groundLayer, "Ground", true, false, zeroFriction);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Lava", 2, lavaLayer, "Lava", true, true, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Foreground", 5, fgLayer, "Foreground", false, false, null);
            EnsureTilemapLayer(gridGo.transform, "Tilemap_Props", 8, fgLayer, "Untagged", false, false, null);

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.11f, 0.08f, 0.10f, 1f);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (logIfExists)
            {
                Debug.Log("[BuildLavaPalette] PaintGrid layers ready (Background, Midground, Ground, Lava, Foreground, Props).");
            }
        }

        [MenuItem("Tools/Draw Lava Gorge Map")]
        public static void DrawLavaGorgeMap()
        {
            SetupLavaPaintGrid(false);
            GameObject gridGo = GameObject.Find("PaintGrid");
            if (gridGo == null) return;

            var tmBg = gridGo.transform.Find("Tilemap_Background")?.GetComponent<Tilemap>();
            var tmMid = gridGo.transform.Find("Tilemap_Midground")?.GetComponent<Tilemap>();
            var tmGround = gridGo.transform.Find("Tilemap_Ground")?.GetComponent<Tilemap>();
            var tmLava = gridGo.transform.Find("Tilemap_Lava")?.GetComponent<Tilemap>();
            var tmFg = gridGo.transform.Find("Tilemap_Foreground")?.GetComponent<Tilemap>();
            var tmProps = gridGo.transform.Find("Tilemap_Props")?.GetComponent<Tilemap>();

            foreach (var tm in new[] { tmBg, tmMid, tmGround, tmLava, tmFg, tmProps })
            {
                if (tm != null) tm.ClearAllTiles();
            }

            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(11.5f, -0.2f, -10f);
                Camera.main.orthographicSize = 5.6f;
            }

            SetupVolcanoBackground();

            // Place LavaBridge_01
            string lbPath = "Assets/sprites/LavaBridge/lava_bridge_01.png";
            Sprite spLb = AssetDatabase.LoadAssetAtPath<Sprite>(lbPath);
            if (spLb == null)
            {
                AssetDatabase.ImportAsset(lbPath, ImportAssetOptions.ForceUpdate);
                spLb = AssetDatabase.LoadAssetAtPath<Sprite>(lbPath);
            }
            if (spLb != null)
            {
                GameObject oldLb = GameObject.Find("LavaBridge_01");
                if (oldLb != null) UnityEngine.Object.DestroyImmediate(oldLb);

                GameObject goLb = new GameObject("LavaBridge_01");
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer >= 0) goLb.layer = groundLayer;
                try { goLb.tag = "Ground"; } catch { }

                goLb.transform.position = new Vector3(11.5f, -0.5f, 0f);
                var srLb = goLb.AddComponent<SpriteRenderer>();
                srLb.sprite = spLb;
                srLb.sortingOrder = 1;

                var edgeLb = goLb.AddComponent<EdgeCollider2D>();
                edgeLb.edgeRadius = 0.05f;
                PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");
                if (zeroFriction != null) edgeLb.sharedMaterial = zeroFriction;

                Texture2D texLb = spLb.texture;
                if (texLb != null && texLb.isReadable)
                {
                    int wl = texLb.width, hl = texLb.height;
                    float ppul = spLb.pixelsPerUnit;
                    var ptsLb = new List<Vector2>();
                    for (int px = 4; px < wl - 4; px += 10)
                    {
                        for (int py = hl - 1; py >= 0; py--)
                        {
                            if (texLb.GetPixel(px, py).a > 0.7f)
                            {
                                ptsLb.Add(new Vector2((px - wl * 0.5f) / ppul, (py - hl * 0.5f) / ppul));
                                break;
                            }
                        }
                    }
                    if (ptsLb.Count >= 2) edgeLb.SetPoints(ptsLb);
                }

                // Place LavaBridge_Arch to the right of LavaBridge_01
                string archPath = "Assets/sprites/LavaBridge/lava_bridge_arch.png";
                Sprite spArch = AssetDatabase.LoadAssetAtPath<Sprite>(archPath);
                if (spArch == null)
                {
                    AssetDatabase.ImportAsset(archPath, ImportAssetOptions.ForceUpdate);
                    spArch = AssetDatabase.LoadAssetAtPath<Sprite>(archPath);
                }
                if (spArch != null)
                {
                    GameObject oldArch = GameObject.Find("LavaBridge_Arch");
                    if (oldArch != null) UnityEngine.Object.DestroyImmediate(oldArch);

                    GameObject goArch = new GameObject("LavaBridge_Arch");
                    if (groundLayer >= 0) goArch.layer = groundLayer;
                    try { goArch.tag = "Ground"; } catch { }

                    float archX = 11.5f + spLb.bounds.size.x * 0.5f + spArch.bounds.size.x * 0.5f - 0.10f;
                    goArch.transform.position = new Vector3(archX, -0.35f, 0f);
                    var srArch = goArch.AddComponent<SpriteRenderer>();
                    srArch.sprite = spArch;
                    srArch.sortingOrder = 1;

                    var edgeArch = goArch.AddComponent<EdgeCollider2D>();
                    edgeArch.edgeRadius = 0.05f;
                    if (zeroFriction != null) edgeArch.sharedMaterial = zeroFriction;

                    Texture2D texA = spArch.texture;
                    if (texA != null && texA.isReadable)
                    {
                        int wa = texA.width, ha = texA.height;
                        float ppua = spArch.pixelsPerUnit;
                        var ptsA = new List<Vector2>();
                        for (int px = 4; px < wa - 4; px += 10)
                        {
                            for (int py = ha - 1; py >= 0; py--)
                            {
                                if (texA.GetPixel(px, py).a > 0.7f)
                                {
                                    ptsA.Add(new Vector2((px - wa * 0.5f) / ppua, (py - ha * 0.5f) / ppua));
                                    break;
                                }
                            }
                        }
                        if (ptsA.Count >= 2) edgeArch.SetPoints(ptsA);
                    }

                    // Place all 6 volcanic platforms/stairs/islands (p_s1_plat_15..20) to the right of LavaBridge_Arch
                    float curX = archX + spArch.bounds.size.x * 0.5f + 0.35f;
                    float[] yOffsets = { -0.4f, -0.45f, -0.15f, 0.15f, -0.15f, -0.45f };
                    for (int k = 15; k <= 20; k++)
                    {
                        string pPath = $"Assets/sprites/LavaBlocks/Props/p_s1_plat_{k}.png";
                        Sprite spP = AssetDatabase.LoadAssetAtPath<Sprite>(pPath);
                        if (spP == null) continue;

                        string goName = $"LavaPlat_{k}";
                        GameObject oldP = GameObject.Find(goName);
                        if (oldP != null) UnityEngine.Object.DestroyImmediate(oldP);

                        GameObject goP = new GameObject(goName);
                        if (groundLayer >= 0) goP.layer = groundLayer;
                        try { goP.tag = "Ground"; } catch { }

                        float pxPos = curX + spP.bounds.size.x * 0.5f;
                        goP.transform.position = new Vector3(pxPos, yOffsets[k - 15], 0f);
                        curX = pxPos + spP.bounds.size.x * 0.5f + 0.7f;

                        var srP = goP.AddComponent<SpriteRenderer>();
                        srP.sprite = spP;
                        srP.sortingOrder = 1;

                        var edgeP = goP.AddComponent<EdgeCollider2D>();
                        edgeP.edgeRadius = 0.05f;
                        if (zeroFriction != null) edgeP.sharedMaterial = zeroFriction;

                        float hw = spP.bounds.size.x * 0.5f;
                        float hh = spP.bounds.size.y * 0.5f;
                        edgeP.SetPoints(new List<Vector2> {
                            new Vector2(-hw + 0.05f, hh * 0.55f),
                            new Vector2(hw - 0.05f, hh * 0.55f)
                        });
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[BuildLavaPalette] Cleared all drawn tiles in mapLua, keeping only Volcano Background.");
        }

        [MenuItem("Tools/Add 2 Lava Stairs")]
        public static void AddTwoStairsOnly()
        {
            string[] paths = {
                "Assets/sprites/LavaBridge/lava_stairs_down.png",
                "Assets/sprites/LavaBridge/lava_stairs_up.png"
            };
            string[] names = { "LavaStairs_Down", "LavaStairs_Up" };
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            for (int i = 0; i < 2; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                if (sp == null)
                {
                    AssetDatabase.ImportAsset(paths[i], ImportAssetOptions.ForceUpdate);
                    sp = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                }
                if (sp == null) continue;
                if (GameObject.Find(names[i]) != null) continue;

                var go = new GameObject(names[i]);
                go.layer = groundLayer;
                try { go.tag = "Ground"; } catch { }
                go.transform.position = new Vector3(12f + i * 3.5f, 2.0f, 0f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = 1;

                var edge = go.AddComponent<EdgeCollider2D>();
                edge.edgeRadius = 0.05f;
                if (zeroFriction != null) edge.sharedMaterial = zeroFriction;
                float hw = sp.bounds.size.x * 0.5f, hh = sp.bounds.size.y * 0.5f;
                edge.SetPoints(new List<Vector2> {
                    new Vector2(-hw + 0.05f, i == 0 ? hh * 0.8f : -hh * 0.8f),
                    new Vector2(hw - 0.05f, i == 0 ? -hh * 0.8f : hh * 0.8f)
                });
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Tools/Add Lava Terrace")]
        public static void AddLavaTerraceOnly()
        {
            string tPath = "Assets/sprites/LavaBridge/lava_terrace_step.png";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(tPath);
            if (sp == null)
            {
                AssetDatabase.ImportAsset(tPath, ImportAssetOptions.ForceUpdate);
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(tPath);
            }
            if (sp == null) return;
            if (GameObject.Find("LavaTerrace_Step") != null) return;

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            var go = new GameObject("LavaTerrace_Step");
            go.layer = groundLayer;
            try { go.tag = "Ground"; } catch { }
            go.transform.position = new Vector3(18f, 1.0f, 0f);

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
                for (int px = 4; px < w - 4; px += 12)
                {
                    for (int py = h - 1; py >= 0; py--)
                    {
                        if (tex.GetPixel(px, py).a > 0.7f)
                        {
                            pts.Add(new Vector2((px - w * 0.5f) / ppu, (py - h * 0.5f) / ppu));
                            break;
                        }
                    }
                }
                if (pts.Count >= 2) edge.SetPoints(pts);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Tools/Add 6 Gorge Blocks")]
        public static void AddGorgeBlocksOnly()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            float curX = 22f;
            for (int k = 1; k <= 6; k++)
            {
                string path = $"Assets/sprites/LavaBridge/lava_gorge_blk_{k}.png";
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
                if (sp == null) continue;

                string goName = $"LavaGorgeBlk_{k}";
                if (GameObject.Find(goName) != null) continue;

                var go = new GameObject(goName);
                go.layer = groundLayer;
                try { go.tag = "Ground"; } catch { }
                float px = curX + sp.bounds.size.x * 0.5f;
                go.transform.position = new Vector3(px, 1.5f, 0f);
                curX = px + sp.bounds.size.x * 0.5f + 0.1f;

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
                    for (int x = 4; x < w - 4; x += 10)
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

        [MenuItem("Tools/Add 3 Lava Extras")]
        public static void AddThreeExtrasOnly()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            float curX = 40f;
            for (int k = 1; k <= 3; k++)
            {
                string path = $"Assets/sprites/LavaBridge/lava_extra_{k}.png";
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
                if (sp == null) continue;

                string goName = $"LavaExtra_{k}";
                if (GameObject.Find(goName) != null) continue;

                var go = new GameObject(goName);
                go.layer = groundLayer;
                try { go.tag = "Ground"; } catch { }
                float px = curX + sp.bounds.size.x * 0.5f;
                go.transform.position = new Vector3(px, 2.5f, 0f);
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

        [MenuItem("Tools/Setup Volcano Background")]
        public static void SetupVolcanoBackground()
        {
            string[] bgPaths = {
                "Assets/sprites/LavaBackground/bg_volcano_1.jpg",
                "Assets/sprites/LavaBackground/bg_volcano_2.jpg"
            };
            foreach (string p in bgPaths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spritePixelsToUnits != 74f))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsToUnits = 74f;
                    ti.SaveAndReimport();
                }
            }

            Sprite s1 = AssetDatabase.LoadAssetAtPath<Sprite>(bgPaths[0]);
            Sprite s2 = AssetDatabase.LoadAssetAtPath<Sprite>(bgPaths[1]);
            if (s1 == null && s2 == null) return;

            GameObject old = GameObject.Find("Background_Volcano");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject root = new GameObject("Background_Volcano");
            float tileW = (s1 != null ? s1.bounds.size.x : s2.bounds.size.x) * 1.15f;
            for (int i = 0; i < 12; i++)
            {
                Sprite sp = (i % 2 == 0) ? (s1 ?? s2) : (s2 ?? s1);
                var go = new GameObject($"Volcano_BG_{i}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(-4f + (i + 0.5f) * tileW, 1.5f, 0f);
                go.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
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
            bool isTrigger,
            PhysicsMaterial2D material)
        {
            Transform child = parent.Find(name);
            GameObject go = child != null ? child.gameObject : new GameObject(name);
            if (child == null)
            {
                go.transform.SetParent(parent, false);
            }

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
                if (isTrigger)
                {
                    tc.isTrigger = true;
                }
                else
                {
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
