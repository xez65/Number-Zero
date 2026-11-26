// Adapted from Design/PixelGuiNext/source/backroom-unity-scene.cs; preserves the existing rain-window artwork and motion.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed class BackroomScenePresenter : MonoBehaviour
    {
        public bool animationsPaused;
        [Serializable] sealed class Motion
        {
            public string kind;
            public RectTransform rect;
            public CanvasGroup group;
            public Vector2 origin;
            public float period, delay, width;
            public int steps;
        }
        [SerializeField] Transform configuredPage;
        [SerializeField] List<Motion> motions = new List<Motion>();
        float elapsed;
        Font labelFont;
        static readonly float[] Lights = { 0,.58f,.18f,.92f,.30f,.48f,.57f,.78f,.73f,.35f,.88f,.82f,1,.58f };
        static readonly float[] Cyan = { 0,.8f,.12f,.45f,.18f,1,.48f,.92f,.53f,.52f,.60f,.95f,1,.8f };
        static readonly float[] Pink = { 0,.65f,.22f,.92f,.29f,.35f,.35f,.9f,.71f,.76f,.76f,.42f,.84f,1,1,.65f };
        static readonly float[] Amber = { 0,.82f,.31f,.3f,.39f,.9f,.67f,.76f,.73f,.4f,.81f,.94f,1,.82f };
        static readonly float[] Flicker = { 0,.82f,.35f,1,.42f,.62f,.56f,.94f,.79f,.76f,1,.82f };
        static readonly float[] Lamp = { 0,.72f,.5f,1,1,.72f }, Steam = { 0,0,.45f,.75f,1,0 }, Reflection = { 0,0,.18f,.7f,.55f,.45f,1,0 };
        static readonly float[] GlintX = { 0,-4,.5f,6,1,-4 }, GlintAlpha = { 0,.2f,.5f,.8f,1,.2f }, SweepX = { 0,-.18f,.65f,.14f,1,-.18f }, SweepAlpha = { 0,.1f,.45f,.45f,.65f,.16f,1,.1f };
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        static Image Box(Transform p, string name, float x, float y, float w, float h, string hex)
        {
            var image = Rect(p, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = C(hex); image.raycastTarget = false; return image;
        }
        static Vector2 Size(RectTransform r) => new Vector2(r.rect.width > 0 ? r.rect.width : r.sizeDelta.x, r.rect.height > 0 ? r.rect.height : r.sizeDelta.y);
        static void Hide(Transform n) { foreach (var g in n.GetComponentsInChildren<Graphic>(true)) { g.enabled = false; g.raycastTarget = false; } }
        static void Border(Transform p, float w, float h, float b, string c)
        {
            Box(p,"Top",0,0,w,b,c); Box(p,"Bottom",0,h-b,w,b,c);
            Box(p,"Left",0,b,b,h-2*b,c); Box(p,"Right",w-b,b,b,h-2*b,c);
        }
        static RectTransform Surface(RectTransform n, string color, float border = 0, string edge = "#000000")
        {
            Hide(n); var s = Size(n); var r = Rect(n,"ProceduralVisual",0,0,s.x,s.y);
            Box(r,"Panel",0,0,s.x,s.y,color); if (border > 0) Border(r,s.x,s.y,border,edge); return r;
        }
        Motion Register(RectTransform r, string kind, float period, int steps, float delay = 0, float width = 0)
        {
            var g = r.gameObject.AddComponent<CanvasGroup>(); g.interactable = false; g.blocksRaycasts = false;
            var m = new Motion { kind=kind, rect=r, group=g, origin=r.anchoredPosition, period=period, steps=steps, delay=delay, width=width };
            motions.Add(m); return m;
        }
        RectTransform Node(Transform page, string name)
        {
            var n = page.Find(name) ?? page.Find("backroom."+name);
            if (!(n is RectTransform r)) throw new InvalidOperationException("Missing backroom node: "+name); return r;
        }
        public void Configure(Transform page, Font font)
        {
            if (configuredPage) { if (configuredPage == page) return; throw new InvalidOperationException("Scene already configured for another page."); }
            if (!page || !font) throw new ArgumentNullException(!page ? nameof(page) : nameof(font));
            labelFont = font; motions.Clear();
            foreach (var t in page.GetComponentsInChildren<Text>(true)) { t.supportRichText=false; t.raycastTarget=false; }
            var pageImage = page.GetComponent<Image>(); if (pageImage) pageImage.color=C("#0d141a");
            var bg=Node(page,"background"); foreach (var g in bg.GetComponentsInChildren<Graphic>(true)) g.raycastTarget=false;
            var dim=bg.GetComponent<CanvasGroup>(); if (!dim) dim=bg.gameObject.AddComponent<CanvasGroup>(); dim.alpha=.22f; dim.blocksRaycasts=false;
            var bs=Size(bg); Box(bg,"DarkCover",0,0,bs.x,bs.y,"#00000073");
            Surface(Node(page,"sceneShade"),"#0c131bdd");
            var room=Node(page,"roomScene"); var rs=Size(room); var rv=Surface(room,"#0c101d",4,"#3e414c");
            Box(rv,"RoomShadow",0,rs.y,rs.x,8,"#060a12");
            var inset=Rect(rv,"Inset",4,4,rs.x-8,rs.y-8); Border(inset,rs.x-8,rs.y-8,4,"#151e2c");
            var sweep=Rect(rv,"NeonSweep",10,10,rs.x-20,rs.y-20);
            for (int i=0;i<14;i++) Box(sweep,"SweepBand",rs.x*(.34f+i*.014f),0,rs.x*.014f,rs.y-20,"#7ed9d2" ).color=new Color(.494f,.851f,.824f,.11f*(1-Mathf.Abs(i-6.5f)/7));
            Register(sweep,"sweep",7,18,0,rs.x-20);
            BuildWindow(Node(page,"roomWindow")); BuildShelf(Node(page,"roomShelf"));
            Hide(Node(page,"actorSlot")); BuildDesk(Node(page,"roomDesk")); BuildLamp(Node(page,"roomLamp")); BuildSteam(Node(page,"roomSteam"));
            foreach (var g in Node(page,"roomCup").GetComponentsInChildren<Graphic>(true)) g.raycastTarget=false;
            Caption(Node(page,"roomCaption")); BuildPhone(page);
            string[] order={"roomWindow","roomShelf","actorSlot","roomDesk","roomLamp","roomSteam","roomCup","roomCaption"};
            for(int i=0;i<order.Length;i++) Node(page,order[i]).SetSiblingIndex(room.GetSiblingIndex()+1+i);
            configuredPage=page; elapsed=0; Apply(0);
        }
        void Caption(RectTransform n)
        {
            var original=n.GetComponent<Text>(); var s=Size(n);
            if (!original) { Box(n,"CaptionBacking",0,0,s.x,s.y,"#0c101d").transform.SetAsFirstSibling(); return; }
            original.enabled=false; Box(n,"CaptionBacking",0,0,s.x,s.y,"#0c101d").transform.SetAsFirstSibling();
            var t=Rect(n,"CaptionText",0,0,s.x,s.y).gameObject.AddComponent<Text>();
            t.font=original.font; t.text=original.text; t.fontSize=original.fontSize; t.color=original.color; t.alignment=original.alignment;
            t.supportRichText=false; t.raycastTarget=false; t.verticalOverflow=VerticalWrapMode.Overflow;
        }
        void BuildWindow(RectTransform n)
        {
            var s=Size(n); var v=Surface(n,"#111c33",5,"#252b3c");
            var city=Rect(v,"ClippedCity",5,5,s.x-10,s.y-10); city.gameObject.AddComponent<RectMask2D>();
            float w=s.x-10,h=s.y-10;
            for(int i=0;i<28;i++) {
                float t=i/27f; var c=t<.58f?Color.Lerp(C("#0b1022"),C("#272b45"),t/.58f):Color.Lerp(C("#272b45"),C("#131d32"),(t-.58f)/.42f);
                Box(city,"SkyBand",0,i*h/28,w,h/28+1,"#ffffff").color=c;
            }
            for(int b=0;b<2;b++) { var beam=Rect(city,"SkyBeam",w*.43f+b*180,h*.12f-b*30,w*.04f,h*.8f);
                for(int j=0;j<18;j++) Box(beam,"BeamStep",-j*4, j*h*.8f/18,w*.04f,h*.8f/18+1,b==0?"#8e86ad13":"#5773a017"); }
            var distant=Rect(city,"Distant",w*.05f,h*.04f,w*.9f,h*.91f); distant.gameObject.AddComponent<CanvasGroup>().alpha=.48f;
            Buildings(distant,new float[,]{{0,9,80,0},{10,7,98,2},{19,11,69,1},{32,8,86,2},{43,6,100,0},{52,10,76,2},{64,8,94,1},{75,11,67,2},{89,10,89,0}},0);
            for(int i=0;i<8;i++) Box(city,"HazeBand",w*(.1f+i*.03f),h*(.3f+i*.025f),w*(.8f-i*.06f),h*(.64f-i*.05f),"#8a7fa803");
            var skyline=Rect(city,"Skyline",0,0,w,h*.96f);
            Buildings(skyline,new float[,]{{-3,18,100,0},{17,17,72,1},{39,15,57,0},{61,20,84,2},{86,18,100,0}},1);
            Sign(skyline,"夜茶",.24f,.35f,20,"#d8b773","#244b54","cyan",3.8f,9,0);
            Sign(skyline,"便利",.68f,.21f,20,"#d58ac4","#50303f","pink",4.4f,11,1.8f);
            Sign(skyline,"夜市",.53f,.67f,16,"#d8b773","#4d4332","amber",5.2f,12,3.2f);
            float[] tops={.56f,.40f,.72f}, periods={19,26,23}, delays={4,17,11};
            for(int i=0;i<3;i++) { var r=Rect(city,"Transit",0,h*tops[i],20,7);
                Box(r,"Headlight",-5,2,20,5,i==1?"#c276b8":"#68a5e6"); Box(r,"Taillight",19,2,20,5,i==1?"#d3b16e":"#c276b8"); Box(r,"Vehicle",0,0,20,5,"#121a2b");
                Register(r,"transit",periods[i],100,delays[i]); }
            var near=Rect(city,"Near",0,0,w,h); Buildings(near,new float[,]{{-5,16,100,0},{89,16,100,2}},2);
            Street(city,w,h);
            foreach(float x in new[]{.22f,.48f,.74f}) { Box(city,"Mullion",w*x,0,w*.008f,h,"#080d18"); Box(city,"MullionEdge",w*(x+.008f),0,w*.002f,h,"#343a51"); }
            var rain=Rect(city,"Rain",-28,-28,w+56,h+56);
            for(int x=-80;x<w+140;x+=123) { var line=Box(rain,"RainLine",x,0,1,h+100,"#a2b8d044"); line.rectTransform.localEulerAngles=new Vector3(0,0,-11); }
            Register(rain,"rain",1.3f,8).group.alpha=.42f;
            Border(city,w,h,3,"#080c18");
        }
        void Buildings(RectTransform layer, float[,] specs, int depth)
        {
            var size=Size(layer); float[] delays={0,1.1f,2.7f,3.5f,.6f};
            for(int i=0;i<specs.GetLength(0);i++) {
                float w=size.x*specs[i,1]/100,h=size.y*specs[i,2]/100; int tone=(int)specs[i,3];
                var b=Rect(layer,"Building"+i,size.x*specs[i,0]/100,size.y-h,w,h);
                string fill=tone==1?"#172b3d":tone==2?"#1b2037":"#101a2c", edge=tone==1?"#354d63":tone==2?"#454261":"#33435f";
                Box(b,"Facade",0,0,w,h,fill);
                Box(b,"Roof",0,0,w,4,edge); Box(b,"Side",w-3,0,3,h,tone==0?"#35445c":edge);
                for(int y=4;y<h;y+=38) Box(b,"FloorBand",0,y,w-3,3,y==4?"#75639166":"#7181a01c");
                var lights=Rect(b,"WindowLights",0,0,w,h); lights.gameObject.AddComponent<RectMask2D>();
                float inset=depth==2?12:8, top=depth==2?24:18, dx=depth==0?8:depth==2?19:12, dy=depth==0?9:depth==2?23:14;
                for(float y=top;y<h-(depth==2?20:6);y+=dy) for(float x=inset;x<w-inset;x+=dx) {
                    var pixel=Box(lights,"Window",x,y,Mathf.Min(depth==2?5:depth==0?2:3,w-inset-x),Mathf.Min(depth==2?10:depth==0?2:5,h-6-y),depth==0?"#b5a589":"#547e9d");
                    var c=pixel.color; c.a=tone==0?.38f:.7f; pixel.color=c;
                }
                Register(lights,"lights",4.6f,8,i<5?delays[i]:0);
                int[] xx={0,24,54,9,67,28,8,53,33}, yy={0,19,46,83,111,137,175,209,238};
                string[] colors={"#856050","#c8ad7888","#609ab888","#b8a37688","#b95d7c88","#61b5be88","#c8ad7888","#6582b288","#c8ad7888"};
                for(int k=0;k<xx.Length;k++) if(12+yy[k]+5<h) Box(b,"LitAccent",w*.16f+xx[k],12+yy[k],5,5,colors[k]);
                if(depth==2) Box(b,"NearDarkCover",0,0,w,h,"#0000005c");
            }
        }
        void Sign(RectTransform layer,string text,float x,float y,float fontSize,string color,string shadow,string kind,float period,int steps,float delay)
        {
            var s=Size(layer); float w=fontSize+10,h=(fontSize*1.1f+5)*text.Length+16;
            var r=Rect(layer,"Neon"+kind,s.x*x,s.y*y,w,h); Box(r,"SignShadow",-3,0,w+6,h+3,shadow);
            Box(r,"SignPanel",0,0,w,h,"#10182b"); Border(r,w,h,2,color);
            for(int i=0;i<text.Length;i++) { var t=Rect(r,"Glyph",5,8+i*(fontSize*1.1f+5),fontSize,fontSize*1.2f).gameObject.AddComponent<Text>();
                t.font=labelFont; t.text=text[i].ToString(); t.fontSize=Mathf.RoundToInt(fontSize); t.color=C(color); t.supportRichText=false; t.raycastTarget=false; t.alignment=TextAnchor.MiddleCenter; t.verticalOverflow=VerticalWrapMode.Overflow; }
            Register(r,kind,period,steps,delay);
        }
        void Street(RectTransform city,float w,float h)
        {
            float sw=w*.62f,sh=h*.14f; var street=Rect(city,"WetStreet",w*.23f,h-sh,sw,sh); street.gameObject.AddComponent<CanvasGroup>().alpha=.65f;
            string[] colors={"#0b1b28","#377a7e","#153d48","#693d58","#0f2734","#72613f","#102533"}; float[] stops={0,.18f,.31f,.56f,.73f,.85f,.92f,1};
            for(int y=0;y<sh;y+=4) { float t=y/sh,l=sw*.36f*(1-t),right=sw*(.6f+.4f*t);
                var row=Rect(street,"StreetRow",l,y,right-l,Mathf.Min(3,sh-y)); row.gameObject.AddComponent<RectMask2D>();
                for(int i=0;i<7;i++) Box(row,"ReflectionColor",sw*stops[i]-l,0,sw*(stops[i+1]-stops[i]),3,colors[i]);
                var shimmer=Rect(row,"ReflectionSweep",-l,0,sw,3); Box(shimmer,"CyanReflection",sw*.18f,0,sw*.2f,3,"#7de0dc66"); Box(shimmer,"PinkReflection",sw*.53f,0,sw*.21f,3,"#e889aa55"); Register(shimmer,"reflection",4.8f,14,0,sw);
                if(y>=sh*.28f) { var glint=Rect(row,"StreetGlint",0,0,right-l,3); Box(glint,"Glint",sw*.12f-l+(y%5)*40,0,40,2,y%8==0?"#76c8c866":"#e993b355"); Register(glint,"glints",2.8f,8); }
            }
        }
        void BuildShelf(RectTransform n)
        {
            var s=Size(n); var r=Surface(n,"#151821",3,"#514536"); r.gameObject.AddComponent<RectMask2D>();
            Box(n,"ShelfDropShadow",0,s.y,s.x,3,"#050a13");
            for(int y=3;y<s.y-3;y+=34) { Box(r,"WoodBand",3,y+24,s.x-6,4,"#514536"); Box(r,"ShelfShadow",3,y+28,s.x-6,6,"#10141d"); }
            float[] x={10,34,62,18,50},ypos={9,9,9,41,41}; string[] c={"#496164","#796c54","#405764","#796c54","#496164"};
            for(int i=0;i<5;i++) Box(r,"Jar",3+x[i],3+ypos[i],10,15,c[i]); Border(r,s.x,s.y,3,"#514536");
        }
        void BuildDesk(RectTransform n)
        {
            var s=Size(n); var r=Surface(n,"#101623",2,"#695143"); Box(r,"DeskShadow",0,s.y,s.x,8,"#080e18");
            Box(r,"WoodTop",2,2,s.x-4,5,"#5c493e"); Box(r,"WoodFront",2,7,s.x-4,16,"#2f2b2b"); Box(r,"Highlight",2,2,s.x-4,1,"#9a81724d");
            for(int i=0;i<12;i++) Box(r,"DeskLight",2+i*s.x/12,8,s.x/12,16,i<4?"#617d9e15":i>5&&i<9?"#b5799b12":"#00000000");
        }
        void BuildLamp(RectTransform n)
        {
            Hide(n); var r=Rect(n,"Lamp",0,0,62,108); var shade=Rect(r,"Shade",3,0,56,54);
            float[] ys={0,5.4f,17.28f,32.4f},hs={5.4f,11.88f,15.12f,16.2f},left={.26f,.18f,.1f,0};
            for(int i=0;i<4;i++) Box(shade,"ShadeStep",56*left[i],ys[i],56*(1-2*left[i]),hs[i],"#d4b477");
            Box(r,"Post",28.9f,48,4.62f,56,"#8a775d"); Box(r,"Foot",10,99,42,5,"#8a775d"); Register(r,"lamp",3,5); Register(shade,"flicker",3,8);
        }
        void BuildSteam(RectTransform n)
        {
            Hide(n); for(int i=0;i<2;i++) { var r=Rect(n,"Steam",28+i*26,44,5,16);
                Box(r,"SteamLow",0,0,5,16,"#b6c6ad"); Box(r,"SteamMid",-4,-16,5,16,"#8ca99a"); Box(r,"SteamHigh",0,-32,5,16,"#7a9387"); Register(r,"steam",3,7,i*1.5f); }
        }
        void BuildPhone(Transform page)
        {
            var frame=Node(page,"phoneFrame"); var fs=Size(frame); var f=Surface(frame,"#131f24",9,"#b49a6a");
            Box(f,"PhoneShadow",fs.x,10,8,fs.y,"#070e13"); Box(f,"PhoneShadowBottom",8,fs.y,fs.x,10,"#070e13");
            var inset=Rect(f,"PhoneInset",9,9,fs.x-18,fs.y-18); Border(inset,fs.x-18,fs.y-18,6,"#294448");
            Box(f,"Speaker",209,27,120,6,"#53635a"); Box(f,"SpeakerShadow",209,33,120,6,"#080f14");
            var screen=Node(page,"phoneScreen"); var ss=Size(screen); var sc=Surface(screen,"#14262b",3,"#506c65"); var rim=Rect(sc,"ScreenInset",3,3,ss.x-6,ss.y-6); Border(rim,ss.x-6,ss.y-6,5,"#0e1c22");
            Surface(Node(page,"phoneRest"),"#080d13"); var home=Node(page,"phoneHomePanel"); var hs=Size(home); var hv=Surface(home,"#172a2e");
            for(int y=0;y<hs.y;y+=6) Box(hv,"Scanline",0,y,hs.x,2,"#172d30");
            foreach(string name in new[]{"phoneMessages","phoneForum","phoneNotes"}) { var n=Node(page,name); foreach(var img in n.GetComponentsInChildren<Image>(true)) img.color=Color.clear; }
        }
        void Awake() { elapsed=0; Apply(0); }
        void Update() { if(!Application.isPlaying || animationsPaused) return; elapsed+=Time.deltaTime; Apply(elapsed); }
        static float Curve(float p,int steps,params float[] keys)
        {
            for(int i=2;i<keys.Length;i+=2) if(p<=keys[i]) { float t=(p-keys[i-2])/(keys[i]-keys[i-2]); return Mathf.Lerp(keys[i-1],keys[i+1],Mathf.Floor(t*steps)/steps); }
            return keys[keys.Length-1];
        }
        void Apply(float time)
        {
            foreach(var m in motions) {
                if(!m.rect || !m.group) continue; float p=Mathf.Repeat((time+m.delay)/m.period,1),q=Mathf.Floor(p*m.steps)/m.steps; Vector2 d=Vector2.zero;
                switch(m.kind) {
                    case "rain": d=new Vector2(22*q,-28*q); m.group.alpha=.42f; break;
                    case "transit": d.x=Mathf.Lerp(-40,1100,q); break;
                    case "lights": m.group.alpha=Curve(p,m.steps,Lights); break;
                    case "cyan": m.group.alpha=Curve(p,m.steps,Cyan); break;
                    case "pink": m.group.alpha=Curve(p,m.steps,Pink); break;
                    case "amber": m.group.alpha=Curve(p,m.steps,Amber); break;
                    case "flicker": m.group.alpha=Curve(p,m.steps,Flicker); break;
                    case "lamp": m.group.alpha=Curve(p,m.steps,Lamp); break;
                    case "steam": m.group.alpha=Curve(p,m.steps,Steam); d=new Vector2(18*q,Mathf.Lerp(-20,42,q)); break;
                    case "reflection": d.x=Mathf.Lerp(-.8f,.8f,q)*m.width; m.group.alpha=Curve(p,m.steps,Reflection); break;
                    case "glints": d.x=Curve(p,m.steps,GlintX); m.group.alpha=Curve(p,m.steps,GlintAlpha); break;
                    case "sweep": d.x=Curve(p,m.steps,SweepX)*m.width; m.group.alpha=Curve(p,m.steps,SweepAlpha); break;
                }
                m.rect.anchoredPosition=m.origin+d;
            }
        }
    }
}
