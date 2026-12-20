using System;
using UnityEngine;

namespace Signa.Visual
{
    // Owned by GrayboxRoute. Draw never reads input or makes gameplay decisions.
    public sealed class RouteHud : IDisposable
    {
        // Keep the route warning and its key visible without a competing waypoint.
        bool StreetPriority;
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
            lastRadio=null;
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
            GUI.color = new Color(.018f,.048f,.065f,corner ? .70f : .75f);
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

        static readonly string[] Keys = { "WASD","Shift","마우스","Space","E","F","R","T","H" };
        static readonly string[] Verbs = { "이동","달리기","시점","점프","연결·놓기","조사","재시도","무전","도움말" };
        readonly float[] capWidths = new float[9], columns = new float[3];
        float headerBottom;

        static Rect View()
        {
            Rect r = Screen.safeArea;
            if (r.width<1 || r.height<1) r = new Rect(0,0,Screen.width,Screen.height);
            r.y = Screen.height-r.yMax;
            return r;
        }

        void Layout(Rect safe)
        {
            scale = Mathf.Clamp(Mathf.Min(safe.width/1440f,safe.height/810f),.71f,3.6f);
        }

        // Caller owns visibility, input and fade timing. No controls consume pointer events.
        public void DrawThought(string line,string input)
        {
            Prepare();
            var safe=View();
            Layout(safe);
            var old=GUI.color;
            int depth=GUI.depth;
            GUI.depth=-6;
            int tall=Px(155);
            float y=safe.yMax-tall;
            GUI.color=new Color(.015f,.031f,.044f,.80f);
            GUI.DrawTexture(new Rect(0,y,Screen.width,Screen.height-y),Texture2D.whiteTexture);
            Text(new Rect(safe.x,y+Px(18),safe.width,Px(60)),line,Fit(line,Px(32),1,safe.width-Px(38),true),Paper,true,true);
            Text(new Rect(safe.x,y+Px(78),safe.width,Px(46)),input,Fit(input,Px(22),1,safe.width-Px(32),true),new Color(1,.817f,.49f),true,true);
            const string skip="F   넘기기";
            Text(new Rect(safe.xMax-Px(138),safe.y+Px(19),Px(123),Px(37)),skip,Px(18),Paper,false,true);
            GUI.depth=depth;GUI.color=old;
        }

        public void DrawControls(float opacity)
        {
            if (StreetPriority || !(opacity>0) || Event.current == null || Event.current.type!=EventType.Repaint) return;
            Rect safe = View();
            if (safe.width<260 || safe.height<220) return;
            Prepare();
            Layout(safe);
            float alpha = Mathf.Clamp01(opacity);
            Color tint=GUI.color, ink=GUI.contentColor, bg=GUI.backgroundColor;
            bool enabled=GUI.enabled;
            try
            {
                GUI.enabled=true;
                GUI.contentColor=GUI.backgroundColor=Color.white;
                float pad=Px(safe.height<540 ? 17 : 28);
                bool stacked=safe.width<2*Px(410)+2*pad;
                float budget=stacked ? safe.width-2*pad : Mathf.Min(Px(390),safe.width*.43f);
                int size=Px(16), gap=Px(17), inset=Px(7);
                float total;
                do
                {
                    Array.Clear(columns,0,3);
                    for (int i=0;i<Keys.Length;i++)
                    {
                        int col=i%3;
                        capWidths[i]=Mathf.Max(Px(22),Width(Keys[i],size-1,true)+Px(11));
                        columns[col]=Mathf.Max(columns[col],capWidths[i]+inset+Width(Verbs[i],size));
                    }
                    total=columns[0]+columns[1]+columns[2]+2*gap;
                    if (total<=budget || size<=9) break;
                    size--;
                } while (true);
                float x=stacked ? safe.x+pad : safe.x+safe.width-pad-total;
                float y=stacked ? Mathf.Max(headerBottom+Px(12),safe.y+pad) : safe.y+pad;
                float pitch=Px(30), h=Px(23);
                float width=total+Px(10);
                GUI.color=new Color(.016f,.041f,.055f,.76f*alpha);
                if (stacked)
                    GUI.DrawTextureWithTexCoords(new Rect(x+total*.5f-width*.72f,y-pitch,1.44f*width,4.8f*pitch),shade,new Rect(0,0,1,1));
                else
                {
                    // Limit the left feather so short windows retain goal contrast.
                    float fade=Mathf.Max(1,Mathf.Min(Px(48),x-safe.x));
                    float extent=y+pitch*4.6f;
                    GUI.DrawTextureWithTexCoords(new Rect(x-fade,0,fade,extent),shade,new Rect(0,0,.16f,.5f));
                    GUI.DrawTextureWithTexCoords(new Rect(x,0,total+pad,extent),shade,new Rect(.16f,0,.34f,.5f));
                }
                for (int i=0;i<Keys.Length;i++)
                {
                    int col=i%3;
                    float left=x+(col>0?columns[0]+gap:0)+(col>1?columns[1]+gap:0);
                    float top=y+pitch*(i/3);
                    float w=capWidths[i];
                    Color cap=i==8 ? Amber : Paper;
                    cap.a=.95f*alpha;
                    Fill(left,top,w,h,cap);
                    Color dark=Ink, light=Paper;
                    dark.a=light.a=alpha;
                    Text(new Rect(left,top,w,h),Keys[i],size-1,dark,true,true,false,false);
                    Text(new Rect(left+w+inset,top,columns[col]-w-inset,h),Verbs[i],size,light,false,false,false,false);
                }
            }
            finally
            {
                GUI.color=tint;
                GUI.contentColor=ink;
                GUI.backgroundColor=bg;
                GUI.enabled=enabled;
            }
        }

        static readonly Color Guide = new Color32(255,215,135,255);
        float captionTop;
        Transform traveller;
        int lastMetres=-1;
        string metres;

        // Draw both legs from the tip. Rotation is local to each stroke.
        void Chevron(float x,float y,float direction,Color tint)
        {
            Matrix4x4 saved=GUI.matrix;
            try
            {
                float w=Px(2), length=Px(10);
                for(int pass=0;pass<2;pass++)
                {
                    float cy=y+(pass==0 ? Px(1) : 0);
                    for(int side=-1;side<=1;side+=2)
                    {
                        GUI.matrix=saved;
                        GUIUtility.RotateAroundPivot(direction+side*36,new Vector2(x,cy));
                        Fill(x-length,cy-w*.5f,length+w*.25f,w,pass==0 ? Shadow : tint);
                    }
                }
            }
            finally { GUI.matrix=saved; }
        }

        // One call per current destination. Distance is measured from the player,
        // independent of the following camera's zoom or shoulder offset.
        public void DrawWaypoint(Vector3 world,string label,bool optional)
        {
            if (StreetPriority || !Has(label) || Event.current==null || Event.current.type!=EventType.Repaint) return;
            Camera camera=Camera.main;
            if (!camera) return;
            Rect safe=View();
            if (safe.width<260 || safe.height<220) return;
            if (!traveller)
            {
                var player=GameObject.Find("Player");
                if (!player) return;
                traveller=player.transform;
            }
            Vector3 local=camera.transform.InverseTransformPoint(world);
            int distance=Mathf.RoundToInt(Vector3.Distance(traveller.position,world));
            if (distance!=lastMetres)
            {
                lastMetres=distance;
                metres=distance+" m";
            }
            Prepare();
            Layout(safe);
            Vector3 point=camera.WorldToScreenPoint(world);
            float sx=point.x, sy=Screen.height-point.y;
            bool behind=local.z<=camera.nearClipPlane;
            bool visible=!behind && sx>=safe.x && sx<=safe.x+safe.width && sy>=safe.y && sy<=safe.yMax;
            bool below=behind ? Mathf.Abs(local.x)<.6f*Mathf.Abs(local.z)
                              : sy>safe.yMax && sx>=safe.x && sx<=safe.x+safe.width;
            bool right=local.x>=0;
            int size=Px(17), small=Px(15);
            float name=visible ? Width(label,size,true)+Px(7) : 0;
            float unit=Width(metres,small,true);
            float width=name+unit, half=width*.5f, h=Px(24);
            float pad=Px(safe.height<540 ? 17 : 28);
            bool stacked=safe.width<2*Px(410)+2*pad;
            float high=Mathf.Max(headerBottom,safe.y+pad+Px(90));
            if (stacked) high=Mathf.Max(high,headerBottom+Px(102));
            float low=captionTop>safe.y ? captionTop : safe.yMax;
            float top=high+Px(21)+h*.5f, bottom=low-Px(23)-h*.5f;
            if (bottom<top) return;
            float margin=half+Px(28);
            float left=safe.x+margin, end=safe.x+safe.width-margin;
            float x=visible ? Mathf.Clamp(sx,left,end) : below ? safe.center.x : right ? end : left;
            float y=visible ? Mathf.Clamp(sy-Px(42),top,bottom)
                            : below ? bottom : behind ? (top+bottom)*.5f : Mathf.Clamp(sy,top,bottom);

            // Reserve the top centre for the beacon and the projected head for the hero.
            if (visible || below)
            {
                Vector3 head=camera.WorldToScreenPoint(traveller.position+Vector3.up*1.64f);
                float headY=Screen.height-head.y;
                Vector3 feet=camera.WorldToScreenPoint(traveller.position);
                float body=Mathf.Abs(feet.y-head.y);
                float band=Mathf.Clamp(body*.198f,Px(46),safe.width*.16f);
                bool portrait=head.z>0 && y>=headY-band-h && y<=headY+.61f*body+h;
                bool gate=visible && y<safe.y+safe.height*.50f && traveller.position.z>13;
                float a=gate ? safe.center.x-safe.width*.16f : head.x-band;
                float b=gate ? safe.center.x+safe.width*.11f : head.x+band;
                if (portrait) { a=Mathf.Min(a,head.x-band); b=Mathf.Max(b,head.x+band); }
                if ((gate || portrait) && x+margin>a && x-margin<b)
                {
                    float west=a-margin, east=b+margin;
                    if (east<=end && (west<left || (portrait && x>=head.x-band) || x-west>=east-x)) x=east;
                    else if (west>=left) x=west;
                    else y=bottom;
                }
            }
            Color tint=optional ? Mint : Guide;
            Color old=GUI.color, ink=GUI.contentColor, bg=GUI.backgroundColor;
            bool enabled=GUI.enabled;
            try
            {
                GUI.enabled=true;
                GUI.contentColor=GUI.backgroundColor=Color.white;
                float dx=visible ? sx-x : below ? 0 : right ? 1 : -1;
                float dy=visible ? sy-y : below ? 1 : 0;
                bool sideArrow=Mathf.Abs(dx)>half && Mathf.Abs(dx)>Mathf.Abs(dy);
                if (!visible) sideArrow=!below;
                float tipX=sideArrow ? x+(dx>0 ? 1 : -1)*(half+Px(15)) : x;
                float tipY=sideArrow ? y : y+(dy>=0 ? 1 : -1)*(h*.5f+Px(12));
                float angle=visible && !sideArrow && Mathf.Abs(dx)<half
                    ? (dy>=0 ? 90 : -90) : Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;
                Chevron(tipX,tipY,angle,tint);
                if (visible) GuideText(new Rect(x-half,y-h*.5f,name-Px(7),h),label,size,tint);
                GuideText(new Rect(x-half+name,y-h*.5f,unit,h),metres,small,visible ? Paper : tint);
            }
            finally
            {
                GUI.color=old;
                GUI.contentColor=ink;
                GUI.backgroundColor=bg;
                GUI.enabled=enabled;
            }
        }

        void GuideText(Rect box,string value,int size,Color tint)
        {
            Rect under=box;
            under.y-=Px(1);
            Text(under,value,size,Shadow,true,true,false,false);
            under.y=box.y;
            under.x=box.x-Px(1);
            Text(under,value,size,Shadow,true,true,false,false);
            under.x=box.x+Px(1);
            Text(under,value,size,Shadow,true,true,false,false);
            Text(box,value,size,tint,true,true);
        }

        public void Draw(string area,string goal,string key,string action,string radio,
                         string notice,float progress,bool danger,bool latch)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            StreetPriority = danger && (key=="WASD" || key=="Shift");
            headerBottom=View().y;
            captionTop=View().yMax;
            if (!Has(area) && !Has(goal) && !Has(key) && !Has(action) &&
                !Has(radio) && !Has(notice) && !(progress>=0)) return;
            Prepare();
            Color tint = GUI.color, ink = GUI.contentColor, bg = GUI.backgroundColor;
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = true;
                GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
                Rect safe = View();
                Layout(safe);
                headerBottom=safe.y;
                // Leave the departing drone clear of the upper-left gauge.
                bool inFlight = progress>=0 && !latch && key=="E" && Has(goal);
                float pad = Px(inFlight ? 16 : safe.height<540 ? 17 : 28);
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
            // Persistent navigation keys are in the help grid. Keep time-sensitive prompts.
            if (!danger && progress<0 && (key=="Shift" || key=="T" || (key=="WASD" && action=="이동")))
                key=action=null;
            bool hint = Has(key) || Has(action);
            bool meter = progress>=0;
            if (!Has(area) && !Has(goal) && !hint && !Has(notice) && !meter) return;
            float limit = Mathf.Min(width,Mathf.Max(Px(315),width*.31f));
            if (width>=2*Px(410)) limit=Mathf.Min(limit,width-Px(395));
            int title = Fit(goal,Px(25),Px(17),limit,true);
            int small = Fit(area,Px(16),Px(13),limit-Px(19),true);
            int cap = Fit(key,Px(17),Px(12),Has(action) ? limit*.44f : limit-Px(22),true);
            float kw = Has(key) ? Mathf.Min(limit,Mathf.Max(Px(36),Width(key,cap,true)+Px(20))) : 0;
            float offset = kw>0 ? kw+Px(11) : 0;
            float aw = Mathf.Max(1,limit-offset);
            int verb = Fit(action,Px(19),Px(15),aw,false);
            float gh = Height(goal,title,limit,true)+Px(3);
            float hh = hint ? Mathf.Max(Px(31),Height(action,verb,aw)) : 0;
            float nh = Height(notice,Px(17),limit-Px(14));
            float bar = Mathf.Min(limit,Px(meter && !latch && key=="E" ? 242 : 302));
            float length = Mathf.Max(Width(goal,title,true),offset+Width(action,verb));
            length = Mathf.Max(length,Width(area,small,true)+Px(19));
            length = Mathf.Max(length,Width(notice,Px(17))+Px(14));
            if (meter) length = Mathf.Max(length,bar);
            length = Mathf.Clamp(length,Px(176),limit);
            float high = (Has(area)?Px(26):0)+gh+(hint?hh+Px(9):0)+(meter?Px(29):0)+(nh>0?nh+Px(10):0);
            headerBottom=y+high;
            float end=x+length+Px(5);
            float fade=Px(36);
            GUI.color=new Color(.018f,.048f,.065f,.71f);
            float depth=(y+high+Px(2))*1.35f;
            GUI.DrawTextureWithTexCoords(new Rect(0,0,end,depth),shade,new Rect(.5f,0,.34f,.5f));
            GUI.DrawTextureWithTexCoords(new Rect(end,0,fade,depth),shade,new Rect(.84f,0,.16f,.5f));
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

        string lastRadio;
        float lastLimit, captionWidth;
        int lastSize, captionSize;
        string[] lines = Array.Empty<string>();

        // Keep Korean words intact. Prefer sentence boundaries, then balance
        // the remaining lines. The measured layout is reused during playback.
        void BreakCaption(string line,int size,float limit)
        {
            if (lastRadio==line && lastSize==size && lastLimit==limit) return;
            lastRadio=line;
            lastSize=size;
            lastLimit=limit;
            if (line.StartsWith("무전 · ",StringComparison.Ordinal)) line=line.Substring(5);
            string[] words=line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
            captionSize=size;
            foreach (string word in words)
                captionSize=Fit(word,captionSize,1,limit,false);
            int n=words.Length;
            var cost=new float[n+1];
            var next=new int[n];
            for (int i=n-1;i>=0;i--)
            {
                cost[i]=float.PositiveInfinity;
                for (int j=i;j<n;j++)
                {
                    string part=string.Join(" ",words,i,j-i+1);
                    float width=Width(part,captionSize);
                    if (width>limit && j>i) break;
                    float space=1-width/limit;
                    bool end=".?!…".IndexOf(part[part.Length-1])>=0;
                    float penalty=1+space*space+(end || j==n-1 ? 0 : .085f);
                    if (j==i && n>1) penalty+=.12f;
                    float score=penalty+cost[j+1];
                    if (score>=cost[i]) continue;
                    cost[i]=score;
                    next[i]=j+1;
                }
            }
            int count=0;
            for (int i=0;i<n;i=next[i]) count++;
            lines=new string[count];
            captionWidth=0;
            int index=0;
            for (int i=0;i<n;i=next[i])
            {
                string part=string.Join(" ",words,i,next[i]-i);
                captionWidth=Mathf.Max(captionWidth,Width(part,captionSize));
                lines[index++]=part;
            }
        }

        void Subtitle(Rect safe,string line,float pad)
        {
            float mid=safe.center.x;
            float w=Mathf.Min(safe.width-2*pad,Px(854));
            BreakCaption(line,Px(22),w-Px(8));
            if (lines.Length==0) return;
            float pitch=Mathf.Ceil(captionSize*1.36f);
            float h=lines.Length*pitch;
            float bottom=safe.yMax-Px(16);
            float label=Px(21);
            float top=bottom-h-label;
            captionTop=top;
            float span=Mathf.Max(Px(184),Mathf.Min(w,captionWidth)+Px(24));
            float sw=span*1.27f, sh=(h+label+Px(5))*1.36f;
            Scrim(new Rect(mid-sw*.5f,(top+bottom-sh)*.5f,sw,sh),false);
            float tag=Width("무전",Px(16),true);
            float start=mid-(tag+Px(35))*.5f;
            for (int n=0;n<Wave.Length;n++)
            {
                float height=Px(Wave[n]);
                Fill(start+Px(4)*n,top+(label-height)*.5f,Px(2),height,Amber);
            }
            Text(new Rect(start+Px(35),top,tag,label),"무전",Px(16),Amber,true);
            for (int n=0;n<lines.Length;n++)
                Text(new Rect(mid-w*.5f,bottom-h+pitch*n,w,pitch),lines[n],captionSize,Paper,false,true);
        }
    }
}
