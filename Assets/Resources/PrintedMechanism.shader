Shader "Wuti/PrintedMechanism"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Style ("Style", Float) = 0
        _Ink ("Ink", Vector) = (.059, .059, .082, 1)
        _Paper ("Paper", Vector) = (1, .98, .91, 1)
        _Accent ("Accent", Vector) = (.878, .169, .212, 1)
        _Accent2 ("Accent2", Vector) = (.086, .345, .667, 1)
        _DotScale ("DotScale", Float) = 1
        [PerRendererData] _PulseTime ("Pulse Time", Float) = -10
        [PerRendererData] _Drain ("Drain Amount", Float) = 0
        [PerRendererData] _BadgeType ("Badge Type", Float) = 0
        [PerRendererData] _BadgeState ("Badge State", Float) = 0
        [PerRendererData] _PadAxis ("Pad Axis", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Ink, _Paper, _Accent, _Accent2;
            float _Style, _DotScale, _PulseTime, _Drain, _BadgeType, _BadgeState, _PadAxis;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                float2 localPos : TEXCOORD2;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                float age = _Time.y - _PulseTime;
                float4 vpos = v.vertex;
                if (_PulseTime > .001 && age >= 0 && age < .22)
                {
                    float t = saturate(age / .22);
                    // Normalize the damped sine to a 9% peak.
                    float pop = sin(t * UNITY_PI) * (1-t) * (.09 / .57923);
                    vpos.xy *= 1 + pop;
                }
                o.pos = UnityObjectToClipPos(vpos);
                o.world = mul(unity_ObjectToWorld, vpos).xy;
                o.localPos = v.vertex.xy;
                o.color = v.color;
                o.uv = v.texcoord.xy;
                return o;
            }

            float stroke(float d, float radius, float aa)
            {
                return 1 - smoothstep(radius-aa, radius+aa, abs(d));
            }

            float dots(float2 grid, float radius)
            {
                float aa = clamp(fwidth(grid.x)*.45, .025, .22);
                return 1 - smoothstep(radius-aa, radius+aa, length(frac(grid)-.5));
            }

            float3 badge(float3 col, v2f i, float2 pixel)
            {
                float2 q = abs(i.uv - .5);
                float aa = max(.001, max(pixel.x, pixel.y)*.55);
                if (_BadgeType == 1)
                {
                    float corners = stroke(max(q.x,q.y)-.322, .024, aa)
                        * smoothstep(.15-aa,.15+aa,min(q.x,q.y));
                    float target = max(stroke(q.x+q.y-.16,.034,aa*1.4), stroke(length(q),.044,aa));
                    return lerp(col, lerp(_Ink.rgb,_Paper.rgb,_BadgeState),
                        max(corners,target) * lerp(.78,.88,_BadgeState));
                }
                if (_BadgeType < 2) return col;

                float x = i.world.x - unity_ObjectToWorld._m03;
                float dx = max(.001, fwidth(x)*.5);
                float groove, glint;
                if (_BadgeType == 4)
                {
                    float slot = abs(x) - .078;
                    groove = stroke(slot,.035,dx);
                    glint = stroke(slot-.048,.012,dx);
                }
                else
                {
                    float slope = (_BadgeType == 2 ? 1 : -1) * lerp(.034,.08,_PadAxis);
                    float pitch = lerp(.25,.175,_PadAxis);
                    float d = (frac((x + i.uv.y*slope)/pitch + .5) - .5)*pitch;
                    groove = stroke(d,.027,dx);
                    glint = stroke(d-.044,.013,dx);
                    if (_PadAxis < .5) groove = max(groove, stroke(q.y-.17,.055,pixel.y*.45));
                }
                float caps = smoothstep(.449-pixel.x,.449+pixel.x,q.x);
                col = lerp(col, _Ink.rgb, .54*max(caps,groove));
                col = lerp(col, _Paper.rgb, glint*(1-caps)*lerp(.48,.9,_BadgeState));
                return lerp(col, _Paper.rgb, .8*smoothstep(.73,.92,i.uv.y));
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                float alpha = tex.a * i.color.a;
                clip(alpha - .001);
                const float3 luma = float3(.299,.587,.114);
                float isBody = smoothstep(.28,.52,dot(tex.rgb,luma));
                float3 col = LinearToGammaSpace(tex.rgb*i.color.rgb);
                float lit = saturate(.5 + (i.uv.y-i.uv.x)*.65);
                float shade = 1 - smoothstep(.08,.62,lit);
                float2 pixel = max(fwidth(i.uv),.00001);
                float2 p = (i.world - _WorldSpaceCameraPos.xy)*.5/max(unity_OrthoParams.y,.0001);
                float2 grid = float2(p.x+p.y,p.y-p.x)*.70710678*92*max(.45,_DotScale);
                float2 cell = floor((i.world - float2(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13)) * 180);
                float grain = frac(52.982*frac(dot(cell,float2(.06711,.00584))))-.5;
                if (_Style > 3.5)
                {
                    float scan = .5 + .5*cos(p.y*2400);
                    col = lerp(col,_Ink.rgb,shade*(.10+.09*scan));
                    col = lerp(col,lerp(_Paper.rgb,float3(.83,.98,1),.65),.83*stroke(lit-.83,.022,.012));
                }
                else if (_Style > 1.5 && _Style < 2.5)
                {
                    float wet = shade*(.12 + .11*exp(-lit*12) + .04*grain);
                    col = lerp(col,_Ink.rgb,wet);
                    col = lerp(col,_Paper.rgb,.17*smoothstep(.55,1,lit));
                }
                else
                {
                    bool collage = _Style > 2.5;
                    float screenInk = dots(grid*(collage ? .74 : 1),collage ? .37 : .32);
                    col = lerp(col,_Ink.rgb,shade*screenInk*(collage ? .34 : .24));
                    col = lerp(col,_Paper.rgb,.22*smoothstep(.78,.81,lit));
                }
                col += grain*.02;

                // Block.png is a 16px white sprite. Keep the symbol silhouettes free of square bevels.
                if (_BadgeType >= 1 || _MainTex_TexelSize.z <= 16)
                {
                    float2 edge = min(i.uv,1-i.uv)/pixel;
                    float rim = stroke(min(edge.x,edge.y)-1.45,.52,.55);
                    col = lerp(col,lerp(_Ink.rgb,_Paper.rgb,smoothstep(.4,.6,lit)),rim*.38);
                }
                col = badge(col,i,pixel);
                if (_Drain > .001)
                {
                    float d = dot(i.uv,float2(.14,.86)) - (1-saturate(_Drain));
                    float3 dry = lerp(col,dot(col,luma).xxx,.76);
                    dry = lerp(dry,_Ink.rgb,.18+.42*dots(grid*.7,.37));
                    col = lerp(col,dry,smoothstep(-.01,.01,d));
                    col = lerp(col,_Paper.rgb,stroke(d,.035,.009));
                }
                float age = _Time.y - _PulseTime;
                if (_PulseTime > .001 && age >= 0 && age < .24)
                {
                    float t = saturate(age/.24);
                    float band = 1-smoothstep(0,.18,abs((i.uv.x+i.uv.y)*.5-(t*1.65-.32)));
                    col = lerp(col,_Paper.rgb,band*(1-t*.4)*.72);
                }
                col = lerp(_Ink.rgb,col,isBody);
                return float4(GammaToLinearSpace(saturate(col)),alpha);
            }
            ENDCG
        }
    }
}
