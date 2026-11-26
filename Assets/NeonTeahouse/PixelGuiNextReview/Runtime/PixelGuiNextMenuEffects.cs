using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    public sealed class PixelGuiNextMenuEffects : MonoBehaviour
    {
        [Serializable] public sealed class Strip { public Image target; public Sprite[] frames; public float fps; }
        [Serializable] public sealed class Motion
        {
            public int kind;
            public RectTransform rect;
            public Image image;
            public Vector2 origin;
            public float duration, delay;
            public Color color;
        }
        public Strip[] strips;
        public GameObject atmosphere;
        public RectTransform exterior, sourcePlane, background;
        public Motion[] motions;
        public bool paused, reducedMotion;
        [SerializeField] float elapsed;
        public float Elapsed => elapsed;
        public int CountKind(int kind) => motions.Count(m => m.kind == kind);
        void Awake() { Apply(); }
        void Update()
        {
            if (!paused && !reducedMotion) elapsed += Time.unscaledDeltaTime;
            Apply();
        }
        public void SetPaused(bool value) { paused=value; Apply(); }
        public void SetReducedMotion(bool value) { reducedMotion=value; Apply(); }
        public void Apply()
        {
            if (atmosphere) atmosphere.SetActive(!reducedMotion);
            if (background && sourcePlane)
            {
                var size=background.rect.size; var scale=Mathf.Max(size.x/1280f,size.y/1024f);
                sourcePlane.localScale=new Vector3(scale,scale,1);
                sourcePlane.anchoredPosition=new Vector2((size.x-1280*scale)/2,0);
            }
            if (strips != null) foreach (var strip in strips)
            {
                if (!strip.target || strip.frames == null || strip.frames.Length == 0) continue;
                strip.target.sprite=strip.frames[reducedMotion ? 0 : Mathf.FloorToInt(elapsed*strip.fps)%strip.frames.Length];
            }
            if (motions == null) return;
            foreach (var m in motions)
            {
                var p=Mathf.Repeat(elapsed+m.delay,m.duration)/m.duration;
                var offset=Vector2.zero; float opacity;
                switch (m.kind)
                {
                    case 0: opacity=Keys(p,new[]{0f,.2f,.35f,.55f,.75f,1f},new[]{.08f,.65f,.3f,.65f,.3f,.08f},8); break;
                    case 1: offset=new Vector2(24*p,-72*p); opacity=Keys(p,new[]{0f,.2f,.75f,1f},new[]{0f,.9f,.55f,0f}); break;
                    case 2: var rain=Step(p,48); offset=new Vector2(8*rain,170*rain); opacity=.48f; break;
                    case 3: opacity=Keys(p,new[]{0f,.2f,.35f,.6f,.75f,1f},new[]{.12f,.65f,.27f,.65f,.27f,.12f},8); break;
                    default: offset.x=Keys(p,new[]{0f,.5f,1f},new[]{-3f,3f,-3f},6); opacity=Keys(p,new[]{0f,.5f,1f},new[]{.1f,.6f,.1f},6); break;
                }
                m.rect.anchoredPosition=new Vector2(m.origin.x+offset.x,-m.origin.y-offset.y);
                var color=m.color; color.a*=opacity; m.image.color=color;
                // Children provide the CSS box-shadow and inherit animated alpha.
                foreach (var shadow in m.image.GetComponentsInChildren<Image>())
                    if (shadow != m.image) { var c=shadow.color; c.a=opacity*(m.kind == 2 ? 85f/255f : 102f/255f); shadow.color=c; }
            }
        }
        static float Step(float p,int count) => Mathf.Floor(p*count)/count;
        static float Keys(float p,float[] times,float[] values,int steps=0)
        {
            for (var i=1;i<times.Length;i++) if (p<=times[i])
            {
                var progress=Mathf.InverseLerp(times[i-1],times[i],p);
                return Mathf.Lerp(values[i-1],values[i],steps > 0 ? Step(progress,steps) : progress);
            }
            return values[values.Length-1];
        }
        // Called by the isolated builder; all geometry and frame references serialize into the menu Prefab.
        public void BuildAtmosphere(RectTransform host,Sprite glow)
        {
            background=host;
            var layer=Rect(host,"SceneAtmosphere",0,0,host.sizeDelta.x,host.sizeDelta.y);
            layer.gameObject.AddComponent<RectMask2D>(); atmosphere=layer.gameObject;
            sourcePlane=Rect(layer,"SourcePlane",0,0,1280,1024);
            var interior=Rect(sourcePlane,"Interior",0,0,1280,1024);
            exterior=Rect(sourcePlane,"Exterior",578,428,126,127); exterior.gameObject.AddComponent<RectMask2D>();
            var all=new List<Motion>();
            var lamps=new[]{new Rect(102,331,63,91),new Rect(280,405,35,47),new Rect(462,360,31,44),new Rect(787,360,31,44),new Rect(950,405,34,47),new Rect(1100,331,63,91),new Rect(1204,105,76,177)};
            for (var i=0;i<lamps.Length;i++) { var r=lamps[i]; all.Add(Make(interior,0,r.x,r.y,r.width,r.height,2.8f+i*.37f,i*.61f,new Color32(255,213,138,255),glow)); }
            for (var i=0;i<14;i++) all.Add(Make(interior,1,i%2!=0 ? 745+(i*47)%350 : 185+(i*43)%320,500+(i*61)%340,5,5,5+i%4,i*.47f,new Color32(255,226,163,255)));
            for (var i=0;i<22;i++)
            {
                var m=Make(exterior,2,(i*37)%122,-28,2,6+i%4*3,.9f+i%5*.13f,i*.19f,new Color32(179,222,223,255)); all.Add(m);
                var shadow=Rect(m.rect,"RainShadow",2,-3,2,m.rect.sizeDelta.y).gameObject.AddComponent<Image>(); shadow.color=new Color32(118,184,201,85); shadow.raycastTarget=false;
            }
            var glints=new[]{new Rect(18,24,10,2),new Rect(49,41,3,13),new Rect(88,19,14,2),new Rect(101,65,2,10)};
            for (var i=0;i<4;i++) { var r=glints[i]; all.Add(Make(exterior,3,r.x,r.y,r.width,r.height,2.4f,i*.41f,i%2!=0 ? new Color32(237,149,196,255) : new Color32(120,213,211,255))); }
            for (var i=0;i<3;i++)
            {
                var m=Make(exterior,4,18+i*36,108+i*5,16+i*3,2,1.8f,i*.53f,new Color32(138,205,210,255)); all.Add(m);
                var shadow=Rect(m.rect,"WaterShadow",4,4,m.rect.sizeDelta.x,2).gameObject.AddComponent<Image>(); shadow.color=new Color32(217,137,177,102); shadow.raycastTarget=false;
            }
            motions=all.ToArray(); Apply();
        }
        static Motion Make(Transform parent,int kind,float x,float y,float w,float h,float duration,float delay,Color color,Sprite sprite=null)
        {
            var rect=Rect(parent,"Motion_" + kind,x,y,w,h); var image=rect.gameObject.AddComponent<Image>(); image.sprite=sprite; image.color=color; image.raycastTarget=false;
            return new Motion { kind=kind,rect=rect,image=image,origin=new Vector2(x,y),duration=duration,delay=delay,color=color };
        }
        public static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1); rect.anchoredPosition=new Vector2(x,-y); rect.sizeDelta=new Vector2(w,h); return rect;
        }
    }
}
