Shader "Hidden/Link/Kakimoji"
{
    Properties
    {
        _Mode ("Style Mode", Float) = 0
        _TimeStep ("Time Step", Float) = 0
        _MainTex ("Font Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _CutNormal ("Cut Normal", Vector) = (0,1,0,0)
        _CutSide ("Cut Side", Float) = 0
        _Hatch ("Hatch Strength", Float) = 0
        _HatchColor ("Hatch Color", Color) = (0.06,0.06,0.08,1)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float2 localPos : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _CutNormal;
            float _CutSide;
            float _Hatch, _Mode, _TimeStep;
            fixed4 _HatchColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.localPos = v.localPos;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_CutSide != 0.0)
                {
                    float side = dot(i.localPos, _CutNormal.xy);
                    clip(side * _CutSide);
                }

                fixed alpha = tex2D(_MainTex, i.uv).a;
                fixed4 col = _Color;
                col.a *= alpha;

                if (_Mode > 3.5)
                    col.rgb *= 1.0 - 0.12 * step(0.75, frac(i.localPos.y * 0.28));
                else if (_Mode > 2.5)
                {
                    float2 pos = float2(i.localPos.x + i.localPos.y, i.localPos.y - i.localPos.x);
                    float stamp = 1.0 - smoothstep(.20, .31, length(frac(pos * .115) - .5));
                    if (_Hatch > .001) col.rgb = lerp(col.rgb, _HatchColor.rgb, stamp * _Hatch);
                }
                else if (_Mode > .5)
                {
                    float2 cell = floor(i.localPos * .72);
                    float grain = frac(sin(dot(cell, float2(12.9898, 78.233)) + _TimeStep) * 43758.5453);
                    if (_Mode > 1.5)
                        col.a *= (.85 + .15 * grain) * smoothstep(0, .65, alpha);
                    else if (_Hatch > .001 && alpha > .35)
                        col.rgb = lerp(col.rgb, _HatchColor.rgb, step(.85, grain) * _Hatch);
                }
                else if (_Hatch > 0.001 && i.localPos.y > 0.0 && alpha > 0.35)
                {
                    float stripe = frac((i.localPos.x + i.localPos.y * 0.72) * 0.145);
                    float mask = step(stripe, 0.34) * saturate(i.localPos.y * 0.045);
                    col.rgb = lerp(col.rgb, _HatchColor.rgb, mask * _Hatch);
                }

                return col;
            }
            ENDCG
        }
    }
}
