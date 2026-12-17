// Optional Unity 6 Editor utility; requires the 2D Sprite package.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SerpentGuardianImporter
{
    private const string Root = "Assets/SerpentGuardian";
    private const int Cell = 1024;
    private static readonly int[] FrameCounts = {8,8,8,8,12,16,8,8,12,8,4,8,12,8,12,16,8,8,8,8,8};
    [MenuItem("Tools/Serpent Guardian/Import and Slice All")]
    public static void ImportAll()
    {
        var folders = new[] {Root+"/01_Animations", Root+"/02_VFX"};
        if (folders.Any(f => !AssetDatabase.IsValidFolder(f)))
        { Debug.LogError("Expected Assets/SerpentGuardian/01_Animations and 02_VFX."); return; }
        var paths = AssetDatabase.FindAssets("t:Texture2D", folders)
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).OrderBy(p => Path.GetFileName(p)).ToArray();
        if(paths.Length != 21) { Debug.LogError("Expected 21 PNG sheets; found " + paths.Length); return; }
        // Validate all source dimensions and numbered filenames before changing import settings.
        for(int i=0;i<paths.Length;i++)
        {
            string p=paths[i]; var importer=AssetImporter.GetAtPath(p) as TextureImporter;
            if(importer==null || !Path.GetFileName(p).StartsWith((i+1).ToString("D2")+"_"))
            { Debug.LogError("Invalid sheet: "+p); return; }
            importer.GetSourceTextureWidthAndHeight(out int w,out int h);
            if(w!=4096 || h!=FrameCounts[i]/4*Cell) { Debug.LogError("Unexpected dimensions: "+p); return; }
        }
        int total=0;
        var factory=new SpriteDataProviderFactories(); factory.Init();
        foreach(string path in paths)
        {
            string stem=Path.GetFileNameWithoutExtension(path); int id=int.Parse(stem.Substring(0,2)); int rows=FrameCounts[id-1]/4;
            bool bottom=id<=16 || id==21;
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=256;
            var textureSettings=new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType=SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);
            importer.mipmapEnabled=false;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency=true;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=4096;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.filterMode=FilterMode.Bilinear;
            importer.wrapMode=TextureWrapMode.Clamp;
            var settings=importer.GetDefaultPlatformTextureSettings(); settings.maxTextureSize=4096;
            settings.textureCompression=TextureImporterCompression.Uncompressed; settings.format=TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
            importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var provider=factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects().GroupBy(s=>s.name).ToDictionary(g=>g.Key,g=>g.First().spriteID);
            var rects=new List<SpriteRect>();
            for(int j=0;j<FrameCounts[id-1];j++)
            {
                string name=stem+"_"+(j+1).ToString("D2");
                rects.Add(new SpriteRect {name=name, spriteID=old.TryGetValue(name,out GUID existing)?existing:GUID.Generate(),
                    rect=new Rect((j%4)*Cell,(rows-1-j/4)*Cell,Cell,Cell),
                    alignment=bottom?SpriteAlignment.BottomCenter:SpriteAlignment.Center,
                    pivot=bottom?new Vector2(.5f,0f):new Vector2(.5f,.5f)});
            }
            provider.SetSpriteRects(rects.ToArray());
            var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names.SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply(); importer.SaveAndReimport();
            int actual=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
            if(actual!=FrameCounts[id-1]) Debug.LogWarning(path+": expected "+FrameCounts[id-1]+", found "+actual);
            total+=actual;
        }
        Debug.Log("Serpent Guardian: imported "+total+"/196 sprites. Check platform overrides and animation playback.");
    }
}
