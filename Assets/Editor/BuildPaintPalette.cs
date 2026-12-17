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
    public static class BuildPaintPalette
    {
        private const string SessionKey = "DACN_BuiltPaintPalettes_v4";
        private const string OpenRuinsKey = "DACN_OpenedRuinsMap_v7";
        private const string PaletteDir = "Assets/TilePalettes";
        private const string TilesDir = "Assets/Tiles";

        static BuildPaintPalette()
        {
            EditorApplication.delayCall += RunOnceOnLoad;
        }

        private static void RunOnceOnLoad()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);

            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(PaletteDir + "/Xianxia_NewPaint.prefab") ||
                !File.Exists(PaletteDir + "/Xianxia_ClassicProps.prefab") ||
                !File.Exists(PaletteDir + "/Xianxia_StoneMossBlocks.prefab"))
            {
                BuildAllPalettes();
            }

            if (!SessionState.GetBool(OpenRuinsKey, false))
            {
                SessionState.SetBool(OpenRuinsKey, true);
                var active = EditorSceneManager.GetActiveScene();
                if (active.path != "Assets/Scenes/RuinsLinearMap.unity" ||
                    UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length == 0)
                {
                    OpenRuinsMapForce();
                }
            }
        }

        [MenuItem("Tools/Open Ruins Linear Map")]
        public static void OpenRuinsMap()
        {
            string path = "Assets/Scenes/RuinsLinearMap.unity";
            if (File.Exists(path) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }

        private static void OpenRuinsMapForce()
        {
            string path = "Assets/Scenes/RuinsLinearMap.unity";
            if (File.Exists(path))
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }

        [MenuItem("Tools/Clear All Drawn Map")]
        public static void ClearAllDrawnMap()
        {
            var tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
            foreach (var tm in tilemaps)
            {
                tm.ClearAllTiles();
            }

            // Also remove any loose SpriteRenderer objects drawn outside Main Camera / Global Light 2D / PaintGrid
            var sprites = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            foreach (var sr in sprites)
            {
                if (sr != null && sr.gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(sr.gameObject);
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[BuildPaintPalette] Cleared all drawn tiles and sprites in active scene.");
        }

        [MenuItem("Tools/Build Xianxia Tile Palettes")]
        public static void BuildAllPalettes()
        {
            EnsureFolder("Assets", "Tiles");
            EnsureFolder(TilesDir, "PaintTileset");
            EnsureFolder(TilesDir, "OptimizedMap");
            EnsureFolder(TilesDir, "StoneMossBlocks");
            EnsureFolder("Assets", "TilePalettes");

            // 1. Build New Paint Palette (from PaintTileset - 96 sprites organized by category rows)
            var newEntries = CreateTilesFromFolder("Assets/sprites/PaintTileset", TilesDir + "/PaintTileset");
            BuildOrganizedNewPalette(newEntries);

            // 2. Build Classic Props Palette (from OptimizedMap)
            var classicEntries = CreateTilesFromFolder(
                "Assets/sprites/OptimizedMap",
                TilesDir + "/OptimizedMap",
                excludeNames: new HashSet<string> { "xianxia_bg_clean", "player_placeholder" }
            );
            BuildGridPalette("Xianxia_ClassicProps", classicEntries, 10);

            // 3. Build Stone Moss Blocks Palette (from StoneMossBlocks - 82 sprites)
            var stoneEntries = CreateTilesFromFolder("Assets/sprites/StoneMossBlocks", TilesDir + "/StoneMossBlocks");
            BuildGridPalette("Xianxia_StoneMossBlocks", stoneEntries, 8);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BuildPaintPalette] Built Xianxia_NewPaint ({newEntries.Count}), Xianxia_ClassicProps ({classicEntries.Count}), and Xianxia_StoneMossBlocks ({stoneEntries.Count}).");
        }

        [MenuItem("Tools/Setup Paint Tilemap Layers in Active Scene")]
        public static void SetupPaintGridMenu()
        {
            SetupPaintGridInActiveScene(true);
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
        }

        public static void SetupPaintGridInActiveScene(bool focusSelection)
        {
            if (GameObject.Find("PaintGrid") != null)
            {
                if (focusSelection)
                {
                    var existing = GameObject.Find("PaintGrid");
                    Selection.activeGameObject = existing;
                }
                return;
            }

            var gridGo = new GameObject("PaintGrid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            CreateTilemapLayer(gridGo.transform, "Tilemap_Background", -40, false);
            CreateTilemapLayer(gridGo.transform, "Tilemap_Midground", -15, false);
            CreateTilemapLayer(gridGo.transform, "Tilemap_Ground", 0, true);
            CreateTilemapLayer(gridGo.transform, "Tilemap_Props", -4, false);
            CreateTilemapLayer(gridGo.transform, "Tilemap_Foreground", 10, false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (focusSelection)
            {
                Selection.activeGameObject = gridGo.transform.Find("Tilemap_Ground").gameObject;
            }
        }

        private static void CreateTilemapLayer(Transform parent, string name, int sortingOrder, bool withCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;

            if (withCollider)
            {
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;

                var tmCol = go.AddComponent<TilemapCollider2D>();
                tmCol.compositeOperation = Collider2D.CompositeOperation.Merge;

                var compCol = go.AddComponent<CompositeCollider2D>();
                compCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
        }

        private static List<(string name, Tile tile)> CreateTilesFromFolder(
            string spritesFolder,
            string tilesOutFolder,
            HashSet<string> excludeNames = null)
        {
            var result = new List<(string, Tile)>();
            if (!AssetDatabase.IsValidFolder(spritesFolder)) return result;

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { spritesFolder });
            var sprites = guids
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p))
                .Where(s => s != null && (excludeNames == null || !excludeNames.Contains(s.name)))
                .OrderBy(s => s.name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var sprite in sprites)
            {
                string tilePath = $"{tilesOutFolder}/{sprite.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = sprite.name;
                    AssetDatabase.CreateAsset(tile, tilePath);
                }
                tile.sprite = sprite;
                tile.color = Color.white;
                tile.colliderType = IsSolidGroundTile(sprite.name)
                    ? Tile.ColliderType.Sprite
                    : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                result.Add((sprite.name, tile));
            }
            return result;
        }

        private static bool IsSolidGroundTile(string name)
        {
            return name.StartsWith("grass_slope_")
                || name.StartsWith("stone_terrace_")
                || name.StartsWith("bridge_rope_set_")
                || name.StartsWith("bridge_stone_arch_")
                || name.StartsWith("cliff_edge_")
                || name.StartsWith("cliff_base_")
                || name.StartsWith("wall_moss_")
                || name.StartsWith("wall_mid_")
                || name.StartsWith("sm_grass_top_")
                || name.StartsWith("sm_stone_")
                || name.StartsWith("sm_brick_")
                || name.StartsWith("sm_cube_")
                || name.StartsWith("sm_heavy_wall_")
                || name.StartsWith("sm_mini_tile_")
                || name.StartsWith("sm_plat_")
                || name.StartsWith("sm_thin_plat_")
                || name.StartsWith("sm_ramp_")
                || name.StartsWith("sm_stairs_")
                || name.StartsWith("sm_steps_");
        }

        private static void BuildOrganizedNewPalette(List<(string name, Tile tile)> entries)
        {
            string prefabPath = $"{PaletteDir}/Xianxia_NewPaint.prefab";
            if (File.Exists(prefabPath))
            {
                AssetDatabase.DeleteAsset(prefabPath);
            }

            GameObject prefab = GridPaletteUtility.CreateNewPalette(
                PaletteDir,
                "Xianxia_NewPaint",
                GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Manual,
                new Vector3(1f, 1f, 0f),
                GridLayout.CellSwizzle.XYZ
            );
            if (prefab == null) return;

            string[] rowPrefixes =
            {
                "grass_slope_",
                "cave_wall_",
                "stone_terrace_",
                "stone_railing_",
                "bridge_rope_set_",
                "bridge_stone_arch_",
                "roof_|temple_wall_|pillar_wood_|door_|window_",
                "pine_|vines_|plant_",
                "lantern_|shrine_|fence_|rubble_|steps_|rock_pile|stairs_",
                "waterfall_|water_splash|mist_clouds_|mountain_|arch_"
            };

            var used = new HashSet<string>();
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Tilemap tilemap = root.GetComponentInChildren<Tilemap>();

            int rowY = 0;
            foreach (string pattern in rowPrefixes)
            {
                string[] parts = pattern.Split('|');
                var rowItems = entries
                    .Where(e => !used.Contains(e.name) && parts.Any(p => e.name.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (rowItems.Count == 0) continue;

                int colX = 0;
                int maxRowCellsH = 1;
                foreach (var item in rowItems)
                {
                    Sprite sp = item.tile.sprite;
                    int cw = Mathf.Max(1, Mathf.CeilToInt(sp.rect.width / sp.pixelsPerUnit));
                    int ch = Mathf.Max(1, Mathf.CeilToInt(sp.rect.height / sp.pixelsPerUnit));
                    if (ch > maxRowCellsH) maxRowCellsH = ch;

                    int placeX = colX + cw / 2;
                    int placeY = (sp.pivot.y > sp.rect.height * 0.6f) ? (rowY + ch - 1) : rowY;
                    tilemap.SetTile(new Vector3Int(placeX, placeY, 0), item.tile);
                    used.Add(item.name);

                    // Space every item apart by at least 1 empty cell so nothing touches!
                    colX += cw + 1;
                }
                rowY -= (maxRowCellsH + 2);
            }

            // Any remaining items spaced cleanly too
            var rest = entries.Where(e => !used.Contains(e.name)).ToList();
            if (rest.Count > 0)
            {
                int colX = 0;
                int maxH = 1;
                for (int i = 0; i < rest.Count; i++)
                {
                    Sprite sp = rest[i].tile.sprite;
                    int cw = Mathf.Max(1, Mathf.CeilToInt(sp.rect.width / sp.pixelsPerUnit));
                    int ch = Mathf.Max(1, Mathf.CeilToInt(sp.rect.height / sp.pixelsPerUnit));
                    if (ch > maxH) maxH = ch;
                    tilemap.SetTile(new Vector3Int(colX + cw / 2, rowY, 0), rest[i].tile);
                    colX += cw + 1;
                    if ((i + 1) % 8 == 0)
                    {
                        colX = 0;
                        rowY -= (maxH + 1);
                        maxH = 1;
                    }
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void BuildGridPalette(string paletteName, List<(string name, Tile tile)> entries, int columns)
        {
            string prefabPath = $"{PaletteDir}/{paletteName}.prefab";
            if (File.Exists(prefabPath))
            {
                AssetDatabase.DeleteAsset(prefabPath);
            }

            GameObject prefab = GridPaletteUtility.CreateNewPalette(
                PaletteDir,
                paletteName,
                GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Manual,
                new Vector3(1f, 1f, 0f),
                GridLayout.CellSwizzle.XYZ
            );
            if (prefab == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Tilemap tilemap = root.GetComponentInChildren<Tilemap>();

            int colX = 0;
            int rowY = 0;
            int maxRowH = 1;
            for (int i = 0; i < entries.Count; i++)
            {
                Sprite sp = entries[i].tile.sprite;
                int cw = Mathf.Max(1, Mathf.CeilToInt(sp.rect.width / sp.pixelsPerUnit));
                int ch = Mathf.Max(1, Mathf.CeilToInt(sp.rect.height / sp.pixelsPerUnit));
                if (ch > maxRowH) maxRowH = ch;

                tilemap.SetTile(new Vector3Int(colX + cw / 2, rowY, 0), entries[i].tile);
                colX += cw + 1;

                if ((i + 1) % columns == 0)
                {
                    colX = 0;
                    rowY -= (maxRowH + 1);
                    maxRowH = 1;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
