using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using SG;

public static class SerpentGuardianSetup
{
    private const string Root="Assets/SerpentGuardian";
    private const string Gen=Root+"/Generated";
    private const string Animations="Assets/Animations/SerpentGuardian";
    private const string UI=Root+"/04_UI";
    private static readonly string[] Sheets={"01_Idle","02_Move","03_Attack","04_SweepAttack","05_HeavyAttack","06_ComboAttack","07_Defense","08_Parry","09_CounterAttack","10_Dodge","11_Hurt","12_Knockback","13_Die","14_Spawn","15_Skill","16_SpecialAttack","17_VFX_Sweep","18_VFX_Thrust","19_VFX_Defense","20_VFX_Impact","21_VFX_Warning"};
    private static readonly string[] Layers={"Background","Damage","Fill","Frame","Gem","Full"};
    [MenuItem("Tools/Serpent Guardian/Build Complete Prefab")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogError("Exit Play mode first.");return;}
        foreach(string layer in Layers)if(!File.Exists(UI+"/HP_Bar_"+layer+".png")){Debug.LogError("Missing UI layer: "+layer+" in "+UI);return;}
        for(int i=0;i<Sheets.Length;i++)if(!File.Exists(SheetPath(i))){Debug.LogError("Missing: "+SheetPath(i));return;}
        if(!Application.isBatchMode && !EditorUtility.DisplayDialog("Serpent Guardian","Create/update generated clips, controller and prefab? Existing generated prefab edits will be replaced. CombatSettings is preserved.","Build","Cancel"))return;
        SerpentGuardianImporter.ImportAll();
        var frames=new Sprite[21][];
        for(int i=0;i<21;i++){
            frames[i]=AssetDatabase.LoadAllAssetsAtPath(SheetPath(i)).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
            int count=i<16?SGAnimation.Frames((ActionId)(i+1)):8;
            if(frames[i].Length!=count||frames[i].Where((s,j)=>s.name!=Sheets[i]+"_"+(j+1).ToString("D2")).Any()) {Debug.LogError("Incorrect slicing: "+Sheets[i]);return;}
        }
        foreach(string layer in Layers)ImportUI(layer);
        if(!AssetDatabase.IsValidFolder(Gen))AssetDatabase.CreateFolder(Root,"Generated");
        if(!AssetDatabase.IsValidFolder(Animations))AssetDatabase.CreateFolder("Assets/Animations","SerpentGuardian");
        if(!AssetDatabase.IsValidFolder(Animations+"/Clips"))AssetDatabase.CreateFolder(Animations,"Clips");
        string controllerPath=Animations+"/SerpentGuardian.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine=controller.layers[0].stateMachine;
        for(int i=0;i<21;i++){
            string name=i<16?((ActionId)(i+1)).ToString():Sheets[i].Substring(3);
            int fps=i<16?SGAnimation.Fps((ActionId)(i+1)):i==20?8:i==18?12:16;
            bool loop=i==0||i==1||i==20;
            var clip=MakeClip(name,frames[i],fps,loop);
            if(i>=16)continue;
            var state=machine.states.FirstOrDefault(s=>s.state.name==name).state;
            if(!state)state=machine.AddState(name,new Vector3(250+(i%4)*230,40+(i/4)*80));
            state.motion=clip;state.speed=1;state.writeDefaultValues=true;
            if(i==0)machine.defaultState=state;
        }
        EditorUtility.SetDirty(controller);EditorUtility.SetDirty(machine);
        var settings=AssetDatabase.LoadAssetAtPath<SGSettings>(Gen+"/CombatSettings.asset");
        if(!settings){settings=ScriptableObject.CreateInstance<SGSettings>();AssetDatabase.CreateAsset(settings,Gen+"/CombatSettings.asset");}
        var root=new GameObject("SerpentGuardian");
        try{
            var body=root.AddComponent<Rigidbody2D>();body.gravityScale=3;body.constraints=RigidbodyConstraints2D.FreezeRotation;body.interpolation=RigidbodyInterpolation2D.Interpolate;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            var collider=root.AddComponent<CapsuleCollider2D>();collider.size=new Vector2(1.45f,2.25f);collider.offset=new Vector2(0,1.125f);
            var visual=root.AddComponent<SpriteRenderer>();visual.sprite=frames[0][0];visual.sortingOrder=3;
            var animator=root.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var animation=root.AddComponent<SGAnimation>();animation.animator=animator;animation.visual=visual;
            var vfx=root.AddComponent<SGVfx>();vfx.sweep=frames[16];vfx.thrust=frames[17];vfx.defense=frames[18];vfx.impact=frames[19];vfx.warning=frames[20];
            var ai=root.AddComponent<SerpentGuardianAI>();ai.settings=settings;ai.groundMask=LayerMask.GetMask("Ground");ai.healthBar=BuildBar(root.transform);
            int enemyLayer=LayerMask.NameToLayer("Enemy");if(enemyLayer>=0)root.layer=enemyLayer;
            PrefabUtility.SaveAsPrefabAsset(root,Gen+"/SerpentGuardian.prefab");
        }finally{UnityEngine.Object.DestroyImmediate(root);}
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(Gen+"/SerpentGuardian.prefab");
        Debug.Log("Serpent Guardian: 196 sprites, 21 clips, 16 character states, 5 VFX arrays, layered HP UI and prefab generated. Assign Ground and add SGPlayerBridge to player.");
    }
    private static string SheetPath(int index)=>Root+(index<16?"/01_Animations/":"/02_VFX/")+Sheets[index]+".png";
    private static AnimationClip MakeClip(string name,Sprite[] frames,int fps,bool loop)
    {
        string path=Animations+"/Clips/"+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        clip.frameRate=fps;
        var keys=new ObjectReferenceKeyframe[frames.Length+1];
        for(int i=0;i<frames.Length;i++)keys[i]=new ObjectReferenceKeyframe{time=i/(float)fps,value=frames[i]};
        keys[frames.Length]=new ObjectReferenceKeyframe{time=frames.Length/(float)fps,value=loop?frames[0]:frames[frames.Length-1]};
        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
        var cs=AnimationUtility.GetAnimationClipSettings(clip);cs.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,cs);EditorUtility.SetDirty(clip);return clip;
    }
    private static void ImportUI(string layer)
    {
        var ti=(TextureImporter)AssetImporter.GetAtPath(UI+"/HP_Bar_"+layer+".png");
        ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.spritePixelsPerUnit=100;
        var ts=new TextureImporterSettings();ti.ReadTextureSettings(ts);ts.spriteMeshType=SpriteMeshType.FullRect;ts.spriteAlignment=(int)SpriteAlignment.Center;ti.SetTextureSettings(ts);
        ti.alphaSource=TextureImporterAlphaSource.FromInput;ti.alphaIsTransparency=true;ti.mipmapEnabled=false;ti.npotScale=TextureImporterNPOTScale.None;ti.maxTextureSize=2048;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.filterMode=FilterMode.Bilinear;
        var p=ti.GetDefaultPlatformTextureSettings();p.maxTextureSize=2048;p.format=TextureImporterFormat.RGBA32;p.textureCompression=TextureImporterCompression.Uncompressed;ti.SetPlatformTextureSettings(p);ti.SaveAndReimport();
    }
    private static BossUI.SharedWorldHealthBar BuildBar(Transform parent)
    {
        var hp=BossUI.Editor.SharedWorldHealthBarBuilder.InstantiateBar(parent);
        hp.transform.localPosition=new Vector3(0,3.9f,0);
        hp.transform.localScale=Vector3.one*(2.82f/832f);
        return hp;
    }
    private static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
}
