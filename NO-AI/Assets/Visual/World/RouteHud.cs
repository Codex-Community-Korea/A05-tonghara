using System;
using UnityEngine;

namespace Signa.Visual
{
    // Owned by GrayboxRoute. Draw never reads input or makes gameplay decisions.
    public sealed class RouteHud : IDisposable
    {
        static readonly Color Paper = new Color32(247,251,249,255);
        static readonly Color Amber = new Color32(255,173,87,255);
        static readonly Color Alert = new Color32(255,115,77,255);
        static readonly Color Mint = new Color32(104,237,186,255);
        static readonly Color Ink = new Color32(12,24,30,255);
        static readonly Color Shadow = new Color32(3,11,15,210);
        static readonly int[] Wave = { 4,9,15,7,12,5,8 };
        readonly GUIContent content = new GUIContent();
        GUIStyle type;
        Font font;
        Texture2D shade;
        float scale;

        void Prepare()
        {
            if (type != null) return;
            font = Font.CreateDynamicFontFromOSFont(new[] {
                "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR",
                "Noto Sans KR", "NanumGothic", "Arial Unicode MS"
            }, 22);
            type = new GUIStyle { richText = false, clipping = TextClipping.Clip };
            type.font = font ? font : GUI.skin.font;
            type.normal.textColor = Color.white;
            // One feathered mask. The top-left uses one quadrant, subtitles use it whole.
            const int w = 128, h = 64;
            shade = new Texture2D(w,h,TextureFormat.RGBA32,false,true) {
                name = "Route HUD | shade", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[w*h];
            for (int j=0;j<h;j++)
            for (int i=0;i<w;i++)
            {
                float x = Mathf.Abs(2f*i/(w-1)-1);
                float y = Mathf.Abs(2f*j/(h-1)-1);
                float a = Mathf.SmoothStep(1,0,Mathf.InverseLerp(.68f,1,x))
                        * Mathf.SmoothStep(1,0,Mathf.InverseLerp(.58f,1,y));
                pixels[i+j*w] = new Color32(255,255,255,(byte)(255*a));
            }
            shade.SetPixels32(pixels);
            shade.Apply(false,true);
        }

        public void Dispose()
        {
            if (shade) UnityEngine.Object.Destroy(shade);
            if (font) UnityEngine.Object.Destroy(font);
            shade = null;
            font = null;
            type = null;
        }

        static bool Has(string value) => !string.IsNullOrWhiteSpace(value);
        int Px(float n) => Mathf.Max(1,Mathf.RoundToInt(n*scale));

        static void Fill(float x,float y,float w,float h,Color c)
        {
            if (w<=0 || h<=0) return;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }

        void Scrim(Rect box,bool corner)
        {
            GUI.color = new Color(.018f,.048f,.065f,corner ? .76f : .84f);
            GUI.DrawTextureWithTexCoords(box,shade,corner ? new Rect(.5f,0,.5f,.5f) : new Rect(0,0,1,1));
        }

        void SetType(int size,bool bold,bool wrap=false)
        {
            type.fontSize = size;
            type.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            type.wordWrap = wrap;
        }

        float Width(string text,int size,bool bold=false)
        {
            if (!Has(text)) return 0;
            SetType(size,bold);
            content.text = text;
            return Mathf.Ceil(type.CalcSize(content).x)+2;
        }

        int Fit(string text,int size,int minimum,float available,bool bold)
        {
            float w = Width(text,size,bold);
            return w <= available ? size : Mathf.Max(minimum,Mathf.FloorToInt(size*available/w)-1);
        }

        float Height(string text,int size,float width,bool bold=false)
        {
            if (!Has(text)) return 0;
            SetType(size,bold,true);
            content.text = text;
            return Mathf.Ceil(type.CalcHeight(content,width))+Px(4);
        }

        void Text(Rect box,string value,int size,Color color,bool bold=false,
                  bool center=false,bool wrap=false,bool shadow=true)
        {
            if (!Has(value)) return;
            SetType(size,bold,wrap);
            type.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            content.text = value;
            if (shadow)
            {
                var under = box;
                under.y += Px(1);
                GUI.color = Shadow;
                GUI.Label(under,content,type);
            }
            GUI.color = color;
            GUI.Label(box,content,type);
        }

        public void Draw(string area,string goal,string key,string action,string radio,
                         string notice,float progress,bool danger,bool latch)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (!Has(area) && !Has(goal) && !Has(key) && !Has(action) &&
                !Has(radio) && !Has(notice) && !(progress>=0)) return;
            Prepare();
            Color tint = GUI.color, ink = GUI.contentColor, bg = GUI.backgroundColor;
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = true;
                GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
                Rect safe = Screen.safeArea;
                if (safe.width<1 || safe.height<1) safe = new Rect(0,0,Screen.width,Screen.height);
                safe.y = Screen.height-safe.yMax;
                scale = Mathf.Clamp(Mathf.Min(safe.width/1440f,safe.height/810f),.71f,3.6f);
                float pad = Px(safe.height<540 ? 17 : 32);
                float width = safe.width-2*pad;
                if (width<80) return;
                Header(safe.x+pad,safe.y+pad,width,area,goal,key,action,notice,progress,danger,latch);
                if (Has(radio)) Subtitle(safe,radio,pad);
            }
            finally
            {
                GUI.color = tint;
                GUI.contentColor = ink;
                GUI.backgroundColor = bg;
                GUI.enabled = enabled;
            }
        }

        void Header(float x,float y,float width,string area,string goal,string key,string action,
                    string notice,float progress,bool danger,bool latch)
        {
            bool hint = Has(key) || Has(action);
            bool meter = progress>=0;
            if (!Has(area) && !Has(goal) && !hint && !Has(notice) && !meter) return;
            float limit = Mathf.Min(width,Px(760));
            int title = Fit(goal,Px(25),Px(17),limit,true);
            int small = Fit(area,Px(16),Px(13),limit-Px(19),true);
            int cap = Fit(key,Px(17),Px(12),Has(action) ? limit*.44f : limit-Px(22),true);
            float kw = Has(key) ? Mathf.Min(limit,Mathf.Max(Px(36),Width(key,cap,true)+Px(20))) : 0;
            float offset = kw>0 ? kw+Px(11) : 0;
            float aw = Mathf.Max(1,limit-offset);
            int verb = Fit(action,Px(19),Px(15),aw,false);
            float gh = Height(goal,title,limit,true);
            float hh = hint ? Mathf.Max(Px(31),Height(action,verb,aw)) : 0;
            float nh = Height(notice,Px(17),limit-Px(14));
            float bar = Mathf.Min(limit,Px(302));
            float length = Mathf.Max(Width(goal,title,true),offset+Width(action,verb));
            length = Mathf.Max(length,Width(area,small,true)+Px(19));
            length = Mathf.Max(length,Width(notice,Px(17))+Px(14));
            if (meter) length = Mathf.Max(length,bar);
            length = Mathf.Clamp(length,Px(176),limit);
            float high = (Has(area)?Px(26):0)+gh+(hint?hh+Px(9):0)+(meter?Px(29):0)+(nh>0?nh+Px(10):0);
            Scrim(new Rect(0,0,(x+length+Px(6))*1.34f,(y+high+Px(3))*1.55f),true);
            if (Has(area))
            {
                Fill(x,y+Px(7),Px(11),Px(4),Amber);
                Text(new Rect(x+Px(19),y-Px(3),limit-Px(19),Px(24)),area,small,Amber,true);
                y += Px(26);
            }
            Text(new Rect(x,y,limit,gh),goal,title,Paper,true,false,true);
            y += gh;
            if (hint)
            {
                y += Px(9);
                if (kw>0)
                {
                    float top = y+(hh-Px(30))*.5f;
                    Fill(x,top+Px(2),kw,Px(30),Shadow);
                    Fill(x,top,kw,Px(30),danger?Alert:Paper);
                    Text(new Rect(x,top,kw,Px(30)),key,cap,Ink,true,true,false,false);
                }
                Text(new Rect(x+offset,y,aw,hh),action,verb,danger?Alert:Paper,false,false,true);
                y += hh;
            }
            if (meter)
            {
                Gauge(x,y+Px(16),bar,Mathf.Clamp01(progress),danger,latch);
                y += Px(29);
            }
            if (nh>0)
            {
                y += Px(10);
                Fill(x,y+Px(4),Px(3),nh-Px(8),danger?Alert:Amber);
                Text(new Rect(x+Px(14),y,limit-Px(14),nh),notice,Px(17),Paper,false,false,true);
            }
        }

        void Gauge(float x,float y,float w,float value,bool danger,bool latch)
        {
            float h = Px(8);
            Fill(x,y,w,h,new Color32(91,111,119,255));
            Fill(x,y,w*value,h,danger?Alert:Amber);
            if (latch)
            {
                Fill(x+w*.52f,y,w*.32f,h,Mint);
                Fill(x+w*.52f,y-Px(3),Px(2),h+Px(6),Mint);
                Fill(x+w*.84f-Px(2),y-Px(3),Px(2),h+Px(6),Mint);
            }
            float cursor = x+w*value;
            Fill(cursor-Px(3),y-Px(5),Px(6),h+Px(10),Ink);
            Fill(cursor-Px(1.5f),y-Px(4),Px(3),h+Px(8),Paper);
        }

        void Subtitle(Rect safe,string line,float pad)
        {
            if (line.StartsWith("무전 · ",StringComparison.Ordinal)) line = line.Substring(5);
            if (!Has(line)) return;
            int size = Px(22);
            float mid = safe.center.x;
            float w = Mathf.Min(safe.width-2*pad,Px(900));
            float natural = Width(line,size);
            if (natural>w && natural<1.8f*w) w = Mathf.Min(w,natural*.56f);
            float h = Height(line,size,w);
            float bottom = safe.yMax-pad;
            float label = Px(25);
            float top = bottom-h-label;
            float span = Mathf.Max(Px(184),Mathf.Min(w,natural)+Px(20));
            float sw = span*1.44f, sh = (h+label+Px(7))*1.75f;
            Scrim(new Rect(mid-sw*.5f,(top+bottom-sh)*.5f,sw,sh),false);
            float tag = Width("무전",Px(16),true);
            float start = mid-(tag+Px(35))*.5f;
            for (int n=0;n<Wave.Length;n++)
            {
                float height = Px(Wave[n]);
                Fill(start+Px(4)*n,top+(label-height)*.5f,Px(2),height,Amber);
            }
            Text(new Rect(start+Px(35),top,tag,label),"무전",Px(16),Amber,true);
            Text(new Rect(mid-w*.5f,bottom-h,w,h),line,size,Paper,false,true,true);
        }
    }
}
