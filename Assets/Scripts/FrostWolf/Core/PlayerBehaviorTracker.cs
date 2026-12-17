using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrostGame.Enemies
{
    [Serializable] public class PlayerBehaviorProfile
    {
        public int jumps,dodges,melee,ranged,retreats,encounters;
        public int Observations=>jumps+dodges+melee+ranged+retreats;
        public float JumpBias=>Ratio(jumps); public float DodgeBias=>Ratio(dodges);
        public float MeleeBias=>Ratio(melee); public float RangedBias=>Ratio(ranged); public float RetreatBias=>Ratio(retreats);
        float Ratio(int value)=>Mathf.Clamp01(value/(float)Mathf.Max(12,Observations));
        public void Decay(){jumps/=2;dodges/=2;melee/=2;ranged/=2;retreats/=2;}
    }
    // Call hooks only after the Player actually performs the action, never from raw key polling.
    [DisallowMultipleComponent] public sealed class PlayerBehaviorTracker : MonoBehaviour
    {
        const string Key="FrostGame.PlayerBehavior.v1";
        public static PlayerBehaviorProfile Profile {get;private set;}=new PlayerBehaviorProfile();
        static bool loaded;
        float nextRetreat,nextSave;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics(){loaded=false;Profile=new PlayerBehaviorProfile();}
        void Awake(){EnsureLoaded();}
        void OnEnable(){SceneManager.activeSceneChanged+=SceneChanged;}
        void OnDisable(){SceneManager.activeSceneChanged-=SceneChanged;Save();}
        void OnApplicationPause(bool paused){if(paused) Save();}
        void OnApplicationQuit()=>Save();
        void Update(){if(Time.unscaledTime>=nextSave){nextSave=Time.unscaledTime+15;Save();}}
        void SceneChanged(Scene a,Scene b)=>Save();
        static void EnsureLoaded()
        {
            if(loaded)return;loaded=true;
            if(PlayerPrefs.HasKey(Key)) try {Profile=JsonUtility.FromJson<PlayerBehaviorProfile>(PlayerPrefs.GetString(Key))??new PlayerBehaviorProfile();}catch(Exception){Profile=new PlayerBehaviorProfile();}
        }
        static void Count(Action action){EnsureLoaded();if(Profile.Observations>=400)Profile.Decay();action();}
        public void RecordJump()=>Count(()=>Profile.jumps++);
        public void RecordDodge()=>Count(()=>Profile.dodges++);
        public void RecordMelee()=>Count(()=>Profile.melee++);
        public void RecordRanged()=>Count(()=>Profile.ranged++);
        public void RecordRetreat(){if(Time.time<nextRetreat)return;nextRetreat=Time.time+1;Count(()=>Profile.retreats++);}
        public static void RecordEncounter(){EnsureLoaded();Profile.encounters=Mathf.Min(Profile.encounters+1,100000);}
        public static void Save(){if(!loaded)return;PlayerPrefs.SetString(Key,JsonUtility.ToJson(Profile));PlayerPrefs.Save();}
        public static void ClearHistory(){Profile=new PlayerBehaviorProfile();loaded=true;PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();}
    }
}
