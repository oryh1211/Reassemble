Shader "Wuti/TornPortal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Open ("Open 0..1", Float) = 1
        _Ready ("Ready 0..1", Float) = 1
        _Burst ("Warp Burst 0..1", Float) = 0
        _Style ("Current Style", Float) = 0
        _NextStyle ("Inner Universe Style", Float) = 0
        _Ink ("Current Ink", Vector) = (.059,.059,.082,1)
        _Paper ("Current Paper", Vector) = (1,.98,.91,1)
        _Accent ("Current Accent", Vector) = (.878,.169,.212,1)
        _NextInk ("Inner Ink", Vector) = (.059,.059,.082,1)
        _NextPaper ("Inner Paper", Vector) = (1,.98,.91,1)
        _NextAccent ("Inner Accent", Vector) = (.878,.169,.212,1)
        _NextAccent2 ("Inner Accent2", Vector) = (.086,.345,.667,1)
        _Seed ("Seed", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Open, _Ready, _Burst, _Style, _NextStyle, _Seed;
            float4 _Paper, _Ink, _Accent, _NextInk, _NextPaper, _NextAccent, _NextAccent2;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float2 rot(float2 p, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(c*p.x-s*p.y, s*p.x+c*p.y);
            }

            float tri(float x) { return 4*abs(frac(x)-.5)-1; }

            float sdHexagon(float2 p, float r)
            {
                const float3 k = float3(-.8660254, .5, .5773503);
                p = abs(p);
                p -= 2*min(dot(k.xy,p),0)*k.xy;
                p -= float2(clamp(p.x,-k.z*r,k.z*r),r);
                return length(p)*sign(p.y);
            }

            // Integer frequencies keep the teeth continuous across the polar seam.
            float tear(float2 p, float angle, float boil)
            {
                float u = angle / (2*UNITY_PI);
                float jag = .031*tri(u*17+_Seed*.23) + .019*tri(u*39+boil)
                          + .011*tri(u*83+_Seed*.47-boil);
                return sdHexagon(rot(p,.14),.5) + jag;
            }

            float3 panels(float2 p, float a, float t, float pulse)
            {
                float2 ip = rot(p,-.244346);
                float r = length(p);
                float gutter = abs(abs(ip.x)-.159);
                float side = step(.159,abs(ip.x));
                float3 pigment = lerp(_NextAccent.rgb,_NextAccent2.rgb,side);
                float shade = saturate(.68 + ip.y * (ip.x < 0 ? 1 : -1) + .15*pulse);
                float3 col = lerp(_NextPaper.rgb,pigment,shade);
                float2 grid = frac(rot(ip,.785398)*16)-.5;
                float dots = 1-smoothstep(.11,.24,length(grid));
                if (abs(_NextStyle-2)<.5)
                {
                    float wash = sin(ip.x*14+t+sin(ip.y*13-t))*.5+.5;
                    col = lerp(col,_NextPaper.rgb,.42*wash);
                }
                else if (_NextStyle > 3.5)
                {
                    float scan = smoothstep(.68,.94,tri(p.y*19-t));
                    col = lerp(_NextPaper.rgb,float3(.08,.91,1),.48*shade+.35*scan);
                    col *= 1-.38*side;
                }
                else
                {
                    col = lerp(col,_NextInk.rgb,dots*.38);
                    if (abs(_NextStyle-1)<.5)
                        col = lerp(col,pigment,.55+.4*step(.3,tri(ip.y*7+ip.x*5)));
                    if (abs(_NextStyle-3)<.5)
                        col *= .87+.13*step(0,tri(ip.x*5-ip.y*9));
                }
                float angle = a + .11*sin(t*1.7)*_Ready;
                float rays = smoothstep(.63,.98,tri(angle*37/(2*UNITY_PI)+.25*sin(angle*11)));
                rays *= smoothstep(.065,.39,r+.08*sin(17*angle));
                col = lerp(col,_NextInk.rgb,rays*.72);
                col = lerp(col,_NextPaper.rgb,(1-smoothstep(.02,.24,r))*.85);
                col = lerp(col,_NextInk.rgb,1-smoothstep(.023,.032,gutter));
                col = lerp(col,_NextPaper.rgb,1-smoothstep(.009,.015,gutter));
                float gray = dot(col,float3(.299,.587,.114));
                return lerp(.46*lerp(col,gray.xxx,.65),col*(1+.09*pulse),_Ready);
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Open <= .015) discard;
                float2 p = (i.uv-.5)*2;
                float fps = _Style > 3.5 ? 0 : (_Style > 1.5 && _Style < 2.5 ? 8 : 12);
                float t = fps > .5 ? floor(_Time.y*fps)/max(fps,1) : _Time.y;
                float pulse = .5+.5*sin(4*t+_Seed);
                float boil = _Style > 3.5 ? 0 : .075*sin(t*13+_Seed);
                float2 across = float2(.4067366,.9135455);
                p += across*dot(p,across)*(1/max(.02,_Open)-1);
                p /= 1+.22*_Burst;
                float r = length(p);
                if (r > 1) discard;
                float a = atan2(p.y,p.x+1e-6);
                float d = tear(p,a,boil);
                float3 gold = lerp(float3(1,.659,.102),_Accent.rgb,.16);
                float3 col = _Ink.rgb;
                float alpha = 1;
                if (d > .11)
                {
                    // Fold the six vertex directions into one sector, then fork each vein.
                    float sector = (a+.14)*3/UNITY_PI;
                    float ray = (frac(sector+.5)-.5)*r;
                    float id = fmod(floor(sector+.5)+6.0,6.0);
                    float along = r-.58;
                    float kink = .029*tri(along*8+id*.32)+.012*tri(along*17);
                    float vein = abs(ray+kink);
                    float branch = abs(ray+kink*.65-.54*(along-.18));
                    if (along > .18 && along < .32) vein = min(vein,branch+.006);
                    float width = (.008+.011*_Ready)*saturate(1.45-3*along);
                    float reach = .394+.024*sin(id*4+_Seed)-.157*_Burst;
                    float crack = (1-smoothstep(width,width+.012,vein))*(1-smoothstep(reach-.095,reach,d));
                    crack *= 1-smoothstep(.935,1,r*(1+.22*_Burst));
                    float2 q = p-float2(.04,-.05);
                    float shadow = .55*(1-smoothstep(.082,.145,tear(q,atan2(q.y,q.x+1e-6),boil)));
                    alpha = max(shadow,crack*lerp(.22,1,_Ready));
                    col = lerp(col,gold*(1+.36*pulse),_Ready*saturate(crack/max(.001,alpha)));
                }
                else if (d > 0)
                {
                    float fold = frac((a+.14)*3/UNITY_PI+.5);
                    float crease = fold-.52+.29*d;
                    float flap = step(abs(crease),d*2.35);
                    col = _Paper.rgb*(1-flap*(.12+.32*step(0,crease)));
                    float3 fringe = p.x > 0 ? float3(.1,.77,.85) : float3(.96,.2,.18);
                    col = lerp(col,fringe,.55*smoothstep(.078,.094,d));
                    col = lerp(col,_Ink.rgb,smoothstep(.09,.102,d));
                }
                else
                {
                    col = lerp(_Ink.rgb,panels(p,a,t,pulse),1-smoothstep(-.065,-.035,d));
                    float flash = 1-smoothstep(_Burst-.13,_Burst+.015,r+.015);
                    col = lerp(col,lerp(gold,1.0.xxx,saturate(3*(_Burst-r))),flash);
                }
                return float4(GammaToLinearSpace(max(0,col)),alpha);
            }
            ENDCG
        }
    }
}
