using UnityEngine;

// Optional dependency-free test HUD. Replace with Canvas/Slider for production.
public class DengsheBossHUD : MonoBehaviour
{
    public DengsheAnimatorBridge boss;
    void OnGUI()
    {
        if (!boss || boss.MaxHp <= 0) return;
        float w = Mathf.Min(420, Screen.width - 32);
        var r = new Rect((Screen.width-w)*.5f, 16, w, 24);
        GUI.Box(r, "");
        var old = GUI.color;
        GUI.color = boss.Enraged ? new Color(.7f,.15f,.2f) : new Color(.15f,.6f,.48f);
        GUI.DrawTexture(new Rect(r.x+2,r.y+2,(w-4)*Mathf.Clamp01(boss.Hp/boss.MaxHp),20),Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(r.x,r.y+26,w,24),$"Dengshe  {boss.Hp:0}/{boss.MaxHp:0}  {(boss.Enraged?"ENRAGED":"NORMAL")}");
    }
}
