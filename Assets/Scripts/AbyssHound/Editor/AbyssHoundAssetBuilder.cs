using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
public static class AbyssHoundAssetBuilder {
    const string Root="Assets/AbyssHound", Output="Assets/Animations/AbyssHound", Input=Root+"/Frames";
    static readonly int[] VfxFrames={8,8,8,8,12,12,8}, VfxFps={20,20,20,16,12,15,10};
    // Markers match gameplay timing; Controller executes the effects once in FixedUpdate.
    static readonly Dictionary<HoundState,(int frame,string cue)[]> Cues=new Dictionary<HoundState,(int,string)[]> {
        {HoundState.BiteAttack,new[]{(5,"DealBiteDamage / SpawnBiteVFX")}},
        {HoundState.ClawAttack,new[]{(5,"DealClawDamage / SpawnClawSlash")}},
        {HoundState.PounceAttack,new[]{(3,"LaunchPounce"),(6,"DealPounceDamage")}},
        {HoundState.BloodRush,new[]{(2,"StartCharge"),(5,"StartDash / EnableHitbox / SpawnBloodRushTrail"),(9,"DisableHitbox / StopDash")}},
        {HoundState.Howl,new[]{(4,"PlayHowlSound"),(5,"SpawnHowlWave")}},
        {HoundState.Dodge,new[]{(3,"EnableInvulnerability / ApplyBackwardForce"),(6,"DisableInvulnerability")}},
        {HoundState.Hurt,new[]{(1,"PlayHurtSound / StartHitStun")}},
        {HoundState.Knockback,new[]{(1,"ApplyKnockbackForce"),(5,"RecoverBalance")}},
        {HoundState.Die,new[]{(1,"StartDeath"),(8,"SpawnDeathVFX / SpawnLoot")}},
        {HoundState.Spawn,new[]{(1,"SpawnDarkMistVFX"),(8,"Spawn recovery")}},
        {HoundState.Enrage,new[]{(7,"PlayEnrageSound"),(8,"ActivateEnrage / SpawnEnrageAura")}},
        {HoundState.Alert,new[]{(2,"DetectTarget"),(6,"EnterCombat")}}
    };
    [MenuItem("Tools/Abyss Hound/Build Animation Assets")]
    public static void Build(){
        try{
            if(!AssetDatabase.IsValidFolder(Input))throw new Exception("Copy 03_IndividualFrames contents into "+Input);
            // Validate all names before generating or changing any assets.
            var folders=new List<string>();for(int i=0;i<23;i++){string name=i<16?((HoundState)i).ToString():"VFX_"+((HoundVfx)(i-16));string folder=$"{Input}/AbyssHound_{i+1:00}_{name}";int count=i<16?AbyssHoundAnimation.Frames[i]:VfxFrames[i-16];
                for(int f=1;f<=count;f++)if(!File.Exists($"{folder}/AbyssHound_{i+1:00}_{name}_{f:00}.png"))throw new Exception("Missing frame: "+folder+" #"+f);folders.Add(folder);}
            // Avoid overwriting assets the user has customized.
            if(AssetDatabase.IsValidFolder(Output))throw new Exception("Generated folder already exists. Back it up and rename/delete it before rebuilding.");
            AssetDatabase.CreateFolder("Assets/Animations","AbyssHound"); AssetDatabase.CreateFolder(Output,"Clips");
            var controller=AnimatorController.CreateAnimatorControllerAtPath(Output+"/AbyssHound.controller");
            var sm=controller.layers[0].stateMachine;var entries=new List<AbyssHoundVfxLibrary.Entry>();
            for(int i=0;i<23;i++){
                EditorUtility.DisplayProgressBar("Abyss Hound","Import sheet "+(i+1),(i+1)/23f);
                bool character=i<16;string name=character?((HoundState)i).ToString():"VFX_"+((HoundVfx)(i-16));
                int count=character?AbyssHoundAnimation.Frames[i]:VfxFrames[i-16];int fps=character?AbyssHoundAnimation.Fps[i]:VfxFps[i-16];
                bool loop=character?AbyssHoundAnimation.Loop((HoundState)i):i==20;
                Vector2 pivot=character||i>=20?new Vector2(.5f,0):i==18?new Vector2(1,.5f):new Vector2(.5f,.5f);
                var sprites=new Sprite[count];
                for(int f=0;f<count;f++){
                    string path=$"{folders[i]}/AbyssHound_{i+1:00}_{name}_{f+1:00}.png";
                    var imp=AssetImporter.GetAtPath(path) as TextureImporter;if(imp==null)throw new Exception("Import failed: "+path);
                    imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=256;
                    var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;settings.spriteMeshType=SpriteMeshType.FullRect;imp.SetTextureSettings(settings);
                    imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Bilinear;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=1024;imp.SaveAndReimport();
                    sprites[f]=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprites[f])throw new Exception("No sprite: "+path);
                }
                var clip=new AnimationClip{name=name,frameRate=fps};var keys=new ObjectReferenceKeyframe[count+1];
                for(int f=0;f<count;f++)keys[f]=new ObjectReferenceKeyframe{time=f/(float)fps,value=sprites[f]};
                keys[count]=new ObjectReferenceKeyframe{time=count/(float)fps,value=loop?sprites[0]:sprites[count-1]};
                AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
                var clipSettings=AnimationUtility.GetAnimationClipSettings(clip);clipSettings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,clipSettings);
                if(character&&Cues.TryGetValue((HoundState)i,out var cues))AnimationUtility.SetAnimationEvents(clip,cues.Select(c=>new AnimationEvent{time=(c.frame-1)/(float)fps,functionName="OnAnimationCue",stringParameter=c.cue}).ToArray());
                AssetDatabase.CreateAsset(clip,$"{Output}/Clips/{name}.anim");
                if(character){var state=sm.AddState(name);state.motion=clip;if(i==0)sm.defaultState=state;}
                else entries.Add(new AbyssHoundVfxLibrary.Entry{kind=(HoundVfx)(i-16),frames=sprites,fps=fps,loop=loop});
            }
            var library=ScriptableObject.CreateInstance<AbyssHoundVfxLibrary>();library.entries=entries.ToArray();AssetDatabase.CreateAsset(library,Output+"/VfxLibrary.asset");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AbyssHoundStats>(),Output+"/DefaultStats.asset");
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();Debug.Log("Abyss Hound: 23 clips, 16 states, 7 VFX, Stats generated.");
        }catch(Exception e){Debug.LogError(e);}
        finally{EditorUtility.ClearProgressBar();}
    }
}
