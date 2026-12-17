using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Requires 46 PNGs already sliced as described in the Animator guide.
// Writes only to Assets/Dengshe/Generated. Refuses to overwrite existing assets.
public static class DengsheBuilder
{
    const string Root = "Assets/Dengshe/Generated";
    static readonly string[] Names = { "Idle", "Hover", "Fly", "Takeoff", "Landing", "Turn", "Attack", "WingSlash", "TailWhip", "EnergyBreath", "Hurt", "Defense", "Dodge", "Knockback", "Stun", "Enrage", "Death", "Bite", "WingSlash", "TailWhip", "EnergyBreath", "Charge", "Impact", "Warning" };
    static readonly int[] Counts = { 8,8,8,8,8,6,8,8,8,12,4,4,4,6,8,12,16,8,8,8,16,8,8,8 };
    static readonly int[] Cols = { 4,4,4,4,4,3,4,4,4,4,2,2,2,3,4,4,4,4,4,4,4,4,4,4 };
    static int Fps(int id) => id <= 17 ? 12 : (id == 21 || id == 22 || id == 24 ? 16 : 24);
    static bool Loop(int id) => id == 1 || id == 2 || id == 3 || id == 15 || id == 24;
    static bool HasRed(int id) => id != 16 && id != 17;
    static string ClipName(int id, bool red) => id >= 18 ? "FX_" + (red ? "R_" : "N_") + Names[id-1] : (id == 16 || id == 17 ? "T_" : red ? "R_" : "N_") + Names[id-1];
    static Sprite[] Read(int id, bool red)
    {
        string folder = "Assets/Dengshe/Sprites/" + (red ? "Red" : "Normal");
        if (!AssetDatabase.IsValidFolder(folder)) throw new Exception("Missing folder: " + folder);
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[]{folder}).Select(AssetDatabase.GUIDToAssetPath).Where(p => System.IO.Path.GetFileName(p).StartsWith($"Dengshe_NEW_{id:00}_", StringComparison.Ordinal) && p.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).Distinct().ToArray();
        if (paths.Length != 1) throw new Exception($"Expected one PNG for {id:00}, red={red}; found {paths.Length}");
        var s = AssetDatabase.LoadAllAssetsAtPath(paths[0]).OfType<Sprite>().OrderByDescending(x=>x.rect.y).ThenBy(x=>x.rect.x).ToArray();
        int w = id <= 17 || id == 21 ? 1024 : 512, h = id <= 17 ? 1024 : id == 24 ? 256 : 512;
        int rows = Counts[id-1] / Cols[id-1];
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(paths[0]);
        if (!texture || texture.width != w*Cols[id-1] || texture.height != h*rows || s.Length != Counts[id-1]) throw new Exception("Wrong texture dimensions/frame count: " + paths[0]);
        for (int j=0;j<s.Length;j++)
        {
            var r=s[j].rect;
            var pivot = id == 21 ? new Vector2(w,h*.5f) : id == 24 ? new Vector2(w*.5f,0) : new Vector2(w*.5f,h*.5f);
            if (r.width!=w || r.height!=h || r.x!=j%Cols[id-1]*w || r.y!=(rows-1-j/Cols[id-1])*h || Vector2.Distance(s[j].pivot,pivot)>.1f || Mathf.Abs(s[j].pixelsPerUnit-100)>.01f)
                throw new Exception("Wrong frame rect/pivot/PPU: " + paths[0] + " frame " + (j+1));
        }
        return s;
    }
    [MenuItem("Tools/Dengshe/1. Validate sliced sprites")]
    static void Validate()
    {
        try { LoadAll(); Debug.Log("Dengshe: validated 46 sheets / 372 frames."); }
        catch(Exception e) { Debug.LogError(e.Message); }
    }
    static Dictionary<string,Sprite[]> LoadAll()
    {
        var d=new Dictionary<string,Sprite[]>();
        for(int id=1;id<=24;id++)
        { d.Add(ClipName(id,false),Read(id,false)); if(HasRed(id)) d.Add(ClipName(id,true),Read(id,true)); }
        return d;
    }
    static void AddEvent(List<AnimationEvent> events, AnimationClip c, int tick, string fn, int arg=0)
    {
        events.Add(new AnimationEvent { time = tick / c.frameRate, functionName = fn, intParameter = arg });
    }
    static AnimationClip MakeClip(string name, Sprite[] s,int fps,bool loop,bool body,int id)
    {
        var c=new AnimationClip{name=name,frameRate=fps};
        var events = new List<AnimationEvent>();
        var keys=new ObjectReferenceKeyframe[s.Length+1];
        for(int i=0;i<keys.Length;i++) keys[i]=new ObjectReferenceKeyframe{time=i/(float)fps,value=s[Math.Min(i,s.Length-1)]};
        var binding=EditorCurveBinding.PPtrCurve(body?"Facing/Body":"",typeof(SpriteRenderer),"m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(c,binding,keys);
        var settings=AnimationUtility.GetAnimationClipSettings(c); settings.loopTime=loop; AnimationUtility.SetAnimationClipSettings(c,settings);
        if(id==7){AddEvent(events,c,3,"AE_Fx",18);AddEvent(events,c,4,"AE_Hit",7);AddEvent(events,c,4,"AE_Fx",23);}
        if(id==8){foreach(int t in new[]{3,4,5})AddEvent(events,c,t,"AE_Fx",19);}
        if(id==9){AddEvent(events,c,1,"AE_Fx",24);AddEvent(events,c,5,"AE_TailHit");}
        if(id==10){AddEvent(events,c,1,"AE_Fx",22);AddEvent(events,c,4,"AE_Fx",21);foreach(int t in new[]{4,6,8})AddEvent(events,c,t,"AE_Hit",10);AddEvent(events,c,10,"AE_StopBreath");}
        // SetAnimationEvents persists the event list into the .anim asset during serialization.
        AnimationUtility.SetAnimationEvents(c, events.ToArray());
        AssetDatabase.CreateAsset(c,Root+"/"+name+".anim"); return c;
    }
    static AnimatorStateTransition Setup(AnimatorStateTransition t,bool exit)
    {t.hasExitTime=exit;t.exitTime=1;t.duration=0;t.hasFixedDuration=true;t.offset=0;t.canTransitionToSelf=false;t.interruptionSource=TransitionInterruptionSource.None;return t;}
    static void Bool(AnimatorStateTransition t,string n,bool v)=>t.AddCondition(v?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,n);
    static void Loc(AnimatorState from,AnimatorState[] states,bool exit,bool stunned=false)
    {
        for(int j=1;j<=3;j++)
        {
            if(from==states[j])continue;
            var t=Setup(from.AddTransition(states[j]),exit);Bool(t,"Dead",false);Bool(t,"Airborne",j!=1);
            if(j!=1)Bool(t,"Moving",j==3);if(stunned)Bool(t,"Stunned",false);
        }
    }
    [MenuItem("Tools/Dengshe/2. Build controller, VFX and boss prefab")]
    public static void Build()
    {
        if(EditorApplication.isPlaying){Debug.LogError("Exit Play Mode first.");return;}
        if(AssetDatabase.IsValidFolder(Root)){Debug.LogError("Generated exists. Back up or rename the folder before rebuilding; nothing overwritten.");return;}
        try
        {
            var data=LoadAll();
            AssetDatabase.CreateFolder("Assets/Dengshe","Generated");
            var clips=new Dictionary<string,AnimationClip>();
            for(int id=1;id<=24;id++)
            {
                string n=ClipName(id,false);clips.Add(n,MakeClip(n,data[n],Fps(id),Loop(id),id<=17,id));
                if(HasRed(id)){n=ClipName(id,true);clips.Add(n,MakeClip(n,data[n],Fps(id),Loop(id),id<=17,id));}
            }
            clips.Add("T_DeathNormal",MakeClip("T_DeathNormal",data["T_Death"].Skip(10).ToArray(),12,false,true,0));
            var ac=AnimatorController.CreateAnimatorControllerAtPath(Root+"/AC_Dengshe.controller");
            ac.AddParameter("Request",AnimatorControllerParameterType.Int);
            foreach(var p in new[]{"Airborne","Moving","Stunned","Dead","Enraged"})ac.AddParameter(p,AnimatorControllerParameterType.Bool);
            var sm=ac.layers[0].stateMachine;
            // Flat generated graph: same states/parameters/events as the manual nested graph.
            var states=new AnimatorState[19];
            for(int id=1;id<=17;id++)
            {
                states[id]=sm.AddState(id==17?"DeathRed":Names[id-1],new Vector3(260+(id-1)/6*240,60+(id-1)%6*70));
                states[id].motion=clips[ClipName(id,false)];
                if(id>=4 && id<=16)states[id].AddStateMachineBehaviour<DengsheActionBehaviour>().actionId=id;
            }
            states[18]=sm.AddState("DeathNormal",new Vector3(980,130));states[18].motion=clips["T_DeathNormal"];
            sm.defaultState=states[1];
            foreach(int id in new[]{17,18}){var t=Setup(sm.AddAnyStateTransition(states[id]),false);Bool(t,"Dead",true);Bool(t,"Enraged",id==17);}
            for(int id=4;id<=16;id++){var t=Setup(sm.AddAnyStateTransition(states[id]),false);Bool(t,"Dead",false);t.AddCondition(AnimatorConditionMode.Equals,id,"Request");}
            for(int id=1;id<=16;id++)Loc(states[id],states,id>3 && id!=15,id==15);
            var aoc=new AnimatorOverrideController(ac){name="AOC_Dengshe_Red"};
            var pairs=new List<KeyValuePair<AnimationClip,AnimationClip>>();aoc.GetOverrides(pairs);
            for(int i=0;i<pairs.Count;i++){var p=pairs[i];if(p.Key.name.StartsWith("N_"))pairs[i]=new KeyValuePair<AnimationClip,AnimationClip>(p.Key,clips["R_"+p.Key.name.Substring(2)]);}
            aoc.ApplyOverrides(pairs);AssetDatabase.CreateAsset(aoc,Root+"/AOC_Dengshe_Red.overrideController");
            var normal=new GameObject[7];var red=new GameObject[7];
            for(int id=18;id<=24;id++)for(int variant=0;variant<2;variant++)
            {
                bool r=variant==1;string n=ClipName(id,r);var fxAc=AnimatorController.CreateAnimatorControllerAtPath(Root+"/AC_"+n+".controller");
                var fxState=fxAc.layers[0].stateMachine.AddState("Play");fxState.motion=clips[n];fxAc.layers[0].stateMachine.defaultState=fxState;
                var go=new GameObject(n);go.AddComponent<SpriteRenderer>().sprite=data[n][0];go.AddComponent<Animator>().runtimeAnimatorController=fxAc;go.AddComponent<DengsheFxLife>();
                (r?red:normal)[id-18]=PrefabUtility.SaveAsPrefabAsset(go,Root+"/"+n+".prefab");UnityEngine.Object.DestroyImmediate(go);
            }
            MakeBoss(ac,aoc,normal,red,data["N_Idle"][0]);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();Debug.Log("Dengshe: generated 47 clips, 15 controllers + 1 override, 14 FX prefabs and boss prefab. Set target, Player layer and arena bounds.");
        }
        catch(Exception e){Debug.LogError("Build stopped. A partial Generated folder may remain; inspect or rename it before retrying.\n"+e);}
    }
    static Transform Child(Transform parent,string n,Vector3 pos)
    {var t=new GameObject(n).transform;t.SetParent(parent,false);t.localPosition=pos;return t;}
    static void Ref(UnityEngine.Object owner,string field,UnityEngine.Object value)
    {var so=new SerializedObject(owner);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void ArrayRef(UnityEngine.Object owner,string field,GameObject[] values)
    {var so=new SerializedObject(owner);var p=so.FindProperty(field);p.arraySize=values.Length;for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];so.ApplyModifiedPropertiesWithoutUndo();}
    static void MakeBoss(AnimatorController ac,AnimatorOverrideController red,GameObject[] n,GameObject[] r,Sprite idle)
    {
        var go=new GameObject("Dengshe");
        int enemyLayer=LayerMask.NameToLayer("Enemy");if(enemyLayer>=0)go.layer=enemyLayer;
        var facing=Child(go.transform,"Facing",Vector3.zero);
        var body=Child(facing,"Body",Vector3.zero);body.localScale=Vector3.one*.2f;body.gameObject.AddComponent<SpriteRenderer>().sprite=idle;
        var mouth=Child(facing,"Mouth",new Vector3(-.8f,.45f,0));Child(facing,"Tail",new Vector3(.8f,.2f,0));var ground=Child(go.transform,"GroundPoint",new Vector3(-1.2f,-1.5f,0));
        var anim=go.AddComponent<Animator>();anim.runtimeAnimatorController=ac;anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var rb=go.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;rb.gravityScale=0;rb.interpolation=RigidbodyInterpolation2D.Interpolate;rb.freezeRotation=true;
        var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(1.6f,1.8f);box.offset=new Vector2(0,.75f);box.isTrigger=true;
        var combat=go.AddComponent<DengsheCombat>();combat.mouth=mouth;combat.groundPoint=ground;combat.facing=facing;combat.playerMask=LayerMask.GetMask("Player");
        var fx=go.AddComponent<DengsheFxBank>();Ref(fx,"mouth",mouth);Ref(fx,"groundPoint",ground);Ref(fx,"facing",facing);Ref(fx,"combat",combat);ArrayRef(fx,"normal",n);ArrayRef(fx,"red",r);
        var b=go.AddComponent<DengsheAnimatorBridge>();Ref(b,"animator",anim);Ref(b,"redController",red);Ref(b,"facing",facing);Ref(b,"fx",fx);Ref(b,"combat",combat);
        var ai=go.AddComponent<DengsheAI>();ai.groundPoint=ground;ai.floorY=0;ai.groundRootY=1.5f;
        PrefabUtility.SaveAsPrefabAsset(go,Root+"/Dengshe.prefab");UnityEngine.Object.DestroyImmediate(go);
    }
}
