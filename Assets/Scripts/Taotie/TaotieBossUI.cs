using UnityEngine;
using UnityEngine.UI;
namespace TaotieBoss {
    public class TaotieBossUI : MonoBehaviour {
        [SerializeField] TaotieAI boss;
        [SerializeField] GameObject panel;
        [SerializeField] Slider hpBar,poiseBar;
        [SerializeField] Text hpText,phaseText;
        [SerializeField] Image fill;
        [SerializeField] Color baseColor=new Color(.54f,.31f,.67f),redColor=new Color(.65f,.15f,.21f);
        // Dựng thanh máu và kháng choáng trên đầu boss nếu prefab chưa có giao diện tùy chỉnh.
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.gameObject.layer=5;
            rt.SetParent(parent,false);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }
        static Image ImageFor(RectTransform rect,Color color)
        {
            var img=rect.gameObject.AddComponent<Image>();img.color=color;img.raycastTarget=false;return img;
        }
        static Slider Bar(Transform parent,string name,int y,int height,Color c,out Image fill)
        {
            var r=Rect(parent,name,0,y,332,height);
            ImageFor(r,new Color(.04f,.025f,.06f,.95f));
            var inner=Rect(r,"Track",0,0,326,height-5);
            var filled=Rect(inner,"Fill",0,0,0,0);
            filled.anchorMin=Vector2.zero;filled.anchorMax=Vector2.one;
            fill=ImageFor(filled,c);
            var slider=r.gameObject.AddComponent<Slider>();
            slider.transition=Selectable.Transition.None;
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.interactable=false;slider.fillRect=filled;slider.value=1;
            return slider;
        }
        static Text Label(Transform parent,string name,float x,TextAnchor align)
        {
            var label=Rect(parent,name,x,23,162,32).gameObject.AddComponent<Text>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=19;label.fontStyle=FontStyle.Bold;label.alignment=align;label.raycastTarget=false;
            label.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1.5f,-1.5f);
            return label;
        }

        void Awake()
        {
            if (!boss) boss=GetComponent<TaotieAI>();
            if (!boss || panel) return;
            var hud=Rect(boss.transform,"TaotieHUD",0,3.02f,350,85);
            hud.localScale=Vector3.one*.009f;
            var canvas=hud.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.sortingLayerName="UI";
            canvas.sortingOrder=15;
            panel=hud.gameObject;
            hpBar=Bar(hud,"HP",0,17,baseColor,out fill);
            poiseBar=Bar(hud,"Poise",-14,9,new Color(1f,.75f,.3f),out _);
            phaseText=Label(hud,"Title",-84,TextAnchor.MiddleLeft);
            hpText=Label(hud,"Amount",84,TextAnchor.MiddleRight);
            panel.SetActive(false);
        }
        void LateUpdate(){
            if(!boss || !boss.Health)return;
            var h=boss.Health;
            if(h.MaxHP<=0)return;
            if(panel)panel.SetActive(boss.Active);
            if(hpBar){hpBar.maxValue=h.MaxHP;hpBar.value=h.HP;}
            if(poiseBar && boss.Poise){poiseBar.maxValue=boss.Poise.Limit;poiseBar.value=boss.Poise.Value;}
            if(hpText)hpText.text=$"{h.HP:N0} / {h.MaxHP:N0}";
            if(phaseText)phaseText.text=h.Dead?"HẠ GỤC":h.Transitioning?"CUỒNG NỘ":h.Red?"TAOTIE  ·  II":"TAOTIE  ·  I";
            if(fill)fill.color=h.Red?redColor:baseColor;
        }
    }
}
