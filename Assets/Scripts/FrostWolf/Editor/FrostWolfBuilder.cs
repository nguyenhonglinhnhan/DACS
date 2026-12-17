#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using FrostGame.Enemies;

namespace FrostGame.EditorTools
{
    public static class FrostWolfBuilder
    {
        const string Root="Assets/Enemies/FrostWolf";
        static readonly string[] Names={"Idle","Walk","Run","Attack","Skill","Hurt","Defense","Dodge","Knockback","Stun","Alert","Spawn","Die","VFX_Attack","VFX_Skill","VFX_Impact","VFX_Defense","VFX_FrostMist","VFX_Slow","VFX_Warning","VFX_Death"};
        static readonly int[] Counts={8,8,8,8,12,4,4,6,6,6,6,6,8,8,12,8,8,8,8,8,8};
        static readonly int[] Fps={8,10,15,12,12,12,8,12,12,8,10,8,8,16,16,16,16,8,8,12,8};
        static readonly int[] Loops={0,1,2,9,17,18,19};
        [MenuItem("Tools/Frost Wolf/Build assets and prefab")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogError("Exit Play Mode first.");return;}
            int ground=LayerMask.NameToLayer("Ground"),player=LayerMask.NameToLayer("Player"),enemy=LayerMask.NameToLayer("Enemy");
            if(ground<0||player<0||enemy<0){EditorUtility.DisplayDialog("Frost Wolf","Create layers Ground, Player, Enemy in Project Settings > Tags and Layers first.","OK");return;}
            var paths=Names.Select((n,i)=>$"{Root}/{(i<13?"02_Character":"03_VFX")}/FrostWolf_{i+1:00}_{n}.png").ToArray();
            var missing=paths.Where(p=>AssetImporter.GetAtPath(p)==null).ToArray();
            if(missing.Length>0){Debug.LogError("Missing PNG(s):\n"+string.Join("\n",missing));return;}
            if(!Application.isBatchMode && !EditorUtility.DisplayDialog("Build Frost Wolf","Build Frost Wolf assets?","Build","Cancel"))return;
            if(!AssetDatabase.IsValidFolder("Assets/Animations/FrostWolf")) AssetDatabase.CreateFolder("Assets/Animations","FrostWolf");
            string output="Assets/Animations/FrostWolf";
            if(!AssetDatabase.IsValidFolder(output+"/Clips")) AssetDatabase.CreateFolder(output,"Clips");
            string clips=output+"/Clips";
            var sprites=new Sprite[21][];var animations=new AnimationClip[21];
            var data=ScriptableObject.CreateInstance<FrostWolfData>();AssetDatabase.CreateAsset(data,output+"/FrostWolfData.asset");
            try
            {
                for(int i=0;i<21;i++)
                {
                    EditorUtility.DisplayProgressBar("Frost Wolf",Names[i],i/21f);
                    bool center=i==13||i==15||i==16;
                    sprites[i]=Slice(paths[i],Counts[i],center?new Vector2(.5f,.5f):new Vector2(.5f,40f/1024f));
                    animations[i]=Clip(Names[i],sprites[i],Fps[i],Loops.Contains(i),data,i);
                    AssetDatabase.CreateAsset(animations[i],clips+"/"+Names[i]+".anim");
                }
                var animator=AnimatorController.CreateAnimatorControllerAtPath(output+"/FrostWolf.controller");
                var machine=animator.layers[0].stateMachine;
                for(int i=0;i<13;i++)
                {
                    var state=machine.AddState(Names[i],new Vector3(240+(i%3)*210,40+(i/3)*80,0));state.motion=animations[i];state.writeDefaultValues=false;if(i==0)machine.defaultState=state;
                }
                var root=new GameObject("FrostWolf");
                try
                {
                    root.layer=enemy;
                    var body=root.AddComponent<Rigidbody2D>();body.gravityScale=3;body.mass=1;body.linearDamping=0;body.constraints=RigidbodyConstraints2D.FreezeRotation;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.interpolation=RigidbodyInterpolation2D.Interpolate;
                    var phys=root.AddComponent<BoxCollider2D>();phys.size=new Vector2(2.15f,1.15f);phys.offset=new Vector2(0,.575f);
                    var visual=Child(root.transform,"Visual",Vector3.zero);var sr=visual.gameObject.AddComponent<SpriteRenderer>();sr.sprite=sprites[0][0];sr.sortingOrder=3;
                    var anim=visual.gameObject.AddComponent<Animator>();anim.runtimeAnimatorController=animator;anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    var relay=visual.gameObject.AddComponent<FrostWolfAnimationEvents>();
                    var bite=Child(visual,"BitePoint",new Vector3(1.25f,.65f,0));
                    var hurt=Child(root.transform,"Hurtbox",new Vector3(0,.65f,0));hurt.gameObject.layer=enemy;var hc=hurt.gameObject.AddComponent<BoxCollider2D>();hc.isTrigger=true;hc.size=new Vector2(2.4f,1.25f);
                    // Add RequireComponent dependencies explicitly for stable collider/rigidbody setup.
                    var move=root.AddComponent<FrostWolfMovement>();move.groundMask=1<<ground;move.visual=visual;move.edgeDistance=1.15f;move.wallDistance=1.15f;
                    var combat=root.AddComponent<FrostWolfCombat>();combat.targetMask=1<<player;combat.bitePoint=bite;
                    var ai=root.AddComponent<FrostWolfAI>();ai.playerMask=1<<player;
                    root.AddComponent<FrostWolfAttack>();root.AddComponent<FrostWolfSkill>();root.AddComponent<FrostWolfPackAI>();
                    var animation=root.AddComponent<FrostWolfAnimation>();animation.animator=anim;
                    var fx=root.AddComponent<FrostWolfVFX>();fx.effects=new FrostFXDefinition[8];
                    float[] scales={.48f,.72f,.26f,.5f,.8f,.38f,.75f,.9f};
                    for(int i=0;i<8;i++)fx.effects[i]=new FrostFXDefinition{type=(FrostFX)i,frames=sprites[13+i],fps=Fps[13+i],loop=Loops.Contains(13+i),scale=scales[i],sortingOrder=i==4||i==6?0:2,alpha=i==4?.55f:i==5?.7f:1,fadeEnd=i==7};
                    var wolf=root.AddComponent<FrostWolfController>();wolf.data=data;wolf.hurtboxes=new Collider2D[]{hc};relay.wolf=wolf;
                    var prefab=PrefabUtility.SaveAsPrefabAsset(root,output+"/FrostWolf.prefab");
                    Selection.activeObject=prefab;
                    Debug.Log("Frost Wolf built: "+output+". Configure Player and ground; test collider and VFX warning radius.");
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
                AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            }
            catch(Exception e){Debug.LogException(e);Debug.LogError("Build incomplete. See Console; partial generated assets: "+output);}
            finally{EditorUtility.ClearProgressBar();}
        }
        static Transform Child(Transform parent,string name,Vector3 local){var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=local;return go.transform;}
        static Sprite[] Slice(string path,int count,Vector2 pivot)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=256;
            importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);int height=((count+3)/4)*1024;
            if(texture.width!=4096||texture.height!=height)throw new InvalidOperationException($"{path} expected 4096x{height}, got {texture.width}x{texture.height}. Check platform override.");
            var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects().ToDictionary(x=>x.name,x=>x.spriteID);var rects=new SpriteRect[count];var pairs=new List<SpriteNameFileIdPair>();
            string baseName=System.IO.Path.GetFileNameWithoutExtension(path);
            for(int i=0;i<count;i++)
            {
                string name=$"{baseName}_{i+1:00}";var guid=old.TryGetValue(name,out var id)?id:GUID.Generate();
                rects[i]=new SpriteRect{name=name,spriteID=guid,rect=new Rect(i%4*1024,height-(i/4+1)*1024,1024,1024),alignment=SpriteAlignment.Custom,pivot=pivot};pairs.Add(new SpriteNameFileIdPair(name,guid));
            }
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);provider.Apply();importer.SaveAndReimport();
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(x=>x.name,StringComparer.Ordinal).ToArray();
            if(sprites.Length!=count)throw new InvalidOperationException($"{path}: expected {count} sprites, got {sprites.Length}.");return sprites;
        }
        static AnimationClip Clip(string name,Sprite[] sprites,int fps,bool loop,FrostWolfData d,int id)
        {
            var clip=new AnimationClip{name=name,frameRate=120};var keys=new List<ObjectReferenceKeyframe>();var events=new List<AnimationEvent>();
            float t=0;
            for(int i=0;i<sprites.Length;i++)
            {
                keys.Add(new ObjectReferenceKeyframe{time=t,value=sprites[i]});
                if(id==3&&i==1)events.Add(Event(t,"AttackVFX"));if(id==3&&i==4)events.Add(Event(t,"AttackHit"));
                if(id==4&&i==4)events.Add(Event(t,"SkillLaunch"));if(id==4&&i==8)events.Add(Event(t,"SkillLanding"));
                if(id==12&&i==7)events.Add(Event(t,"DeathVFX"));
                t+=id==4?(i<4?d.skillWindup/4:i<8?d.skillFlight/4:d.skillRecovery/4):1f/fps;
            }
            // Hold last sprite until full intended duration (one frame before loop boundary).
            keys.Add(new ObjectReferenceKeyframe{time=Mathf.Max(keys[keys.Count-1].time,t-1f/120),value=sprites[sprites.Length-1]});
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AnimationUtility.SetAnimationEvents(clip,events.ToArray());return clip;
        }
        static AnimationEvent Event(float t,string name)=>new AnimationEvent{time=t,functionName=name};
    }
}
#endif
