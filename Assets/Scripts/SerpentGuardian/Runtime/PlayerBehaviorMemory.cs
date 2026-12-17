using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SG
{
    // Shared profile, independent of any one enemy or scene. No ML package/network needed.
    public sealed class PlayerBehaviorMemory : MonoBehaviour
    {
        [Serializable] private class Profile
        {
            public int version=1, observations;
            public float[] habits=new float[5];
            // Two distance contexts x 17 action IDs. Reward in [-1,1].
            public float[] rewards=new float[34];
            public int[] trials=new int[34];
        }
        public static PlayerBehaviorMemory Instance {get; private set;}
        private Profile data;
        private bool dirty;
        private float nextSave;
        private static string SavePath => Path.Combine(Application.persistentDataPath,"enemy_behavior_v1.json");
        public int Observations => data.observations;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { Instance=null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() { Ensure(); }
        public static PlayerBehaviorMemory Ensure()
        {
            if (!Instance) new GameObject("SharedEnemyLearning").AddComponent<PlayerBehaviorMemory>();
            return Instance;
        }
        private void Awake()
        {
            if(Instance && Instance!=this) { Destroy(gameObject); return; }
            Instance=this; DontDestroyOnLoad(gameObject); data=new Profile();
            try {
                if(File.Exists(SavePath)) {
                    var p=JsonUtility.FromJson<Profile>(File.ReadAllText(SavePath));
                    if(p!=null && p.version==1 && p.habits?.Length==5 && p.rewards?.Length==34 && p.trials?.Length==34) {
                        p.observations=Mathf.Clamp(p.observations,0,1000000);
                        for(int i=0;i<5;i++) p.habits[i]=Finite(p.habits[i],0,1);
                        for(int i=0;i<34;i++){p.rewards[i]=Finite(p.rewards[i],-1,1);p.trials[i]=Mathf.Clamp(p.trials[i],0,1000000);}
                        data=p;
                    }
                }
            } catch(Exception e){Debug.LogWarning("Learning load: "+e.Message);}
            SceneManager.sceneUnloaded+=OnSceneUnloaded;
        }
        private static float Finite(float x,float lo,float hi)=>float.IsNaN(x)||float.IsInfinity(x)?0:Mathf.Clamp(x,lo,hi);
        public void Observe(PlayerHabit habit)
        {
            if((int)habit<0 || (int)habit>=5) return;
            for(int i=0;i<5;i++) data.habits[i]*=.94f;
            data.habits[(int)habit]+=.06f;
            data.observations=Mathf.Min(data.observations+1,1000000); dirty=true;
        }
        public float Habit(PlayerHabit habit)=>data.habits[(int)habit]*Mathf.Clamp01(data.observations/20f);
        private static int Index(ActionId action,bool far)=> (far?17:0)+(int)action;
        public float LearnedBonus(ActionId action,bool far)
        {
            int i=Index(action,far); return data.rewards[i]*Mathf.Clamp01(data.trials[i]/6f)*.65f;
        }
        public void Record(ActionId action,bool far,float reward)
        {
            int i=Index(action,far); data.rewards[i]=Mathf.Lerp(data.rewards[i],Finite(reward,-1,1),.18f);
            data.trials[i]=Mathf.Min(data.trials[i]+1,1000000); dirty=true;
        }
        private void Update(){if(Time.unscaledTime>=nextSave){nextSave=Time.unscaledTime+10f;Save();}}
        private void OnSceneUnloaded(Scene scene)=>Save();
        private void OnApplicationPause(bool pause){if(pause)Save();}
        private void OnApplicationQuit()=>Save();
        private void OnDestroy(){if(Instance==this){SceneManager.sceneUnloaded-=OnSceneUnloaded;Save();Instance=null;}}
        public void Save()
        {
            if(!dirty||data==null)return;
            try{var temp=SavePath+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(data,true));File.Copy(temp,SavePath,true);File.Delete(temp);dirty=false;}
            catch(Exception e){Debug.LogWarning("Learning save: "+e.Message);}
        }
        [ContextMenu("Reset shared learning")]
        public void ResetProfile(){data=new Profile();dirty=true;Save();}
    }
}
