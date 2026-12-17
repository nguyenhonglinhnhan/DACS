using UnityEngine;
[CreateAssetMenu(menuName="Abyss Hound/VFX Library")]
public sealed class AbyssHoundVfxLibrary : ScriptableObject {
    [System.Serializable] public class Entry {public HoundVfx kind;public Sprite[] frames;public int fps=12;public bool loop;}
    public Entry[] entries;
    public Entry Find(HoundVfx type){if(entries!=null)foreach(var e in entries)if(e!=null&&e.kind==type)return e;return null;}
}
