Shader "Wuti/InkSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Ink ("Ink", Vector) = (.059, .059, .082, 1)
        _Paper ("Paper", Vector) = (1, .98, .91, 1)
        _Accent ("Accent", Vector) = (.878, .169, .212, 1)
        _DotFreq ("Dot Frequency", Float) = 150
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"
               "PreviewType"="Plane" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Ink, _Paper, _Accent;
            float _DotFreq;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float2 world : TEXCOORD1;
                float2 rel : TEXCOORD2;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.rel = o.world - mul(unity_ObjectToWorld, float4(0,0,0,1)).xy;
                return o;
            }

            float printDot(float radius, float dist)
            {
                return 1.0 - smoothstep(radius - 0.06, radius + 0.06, dist);
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                float alpha = tex.a * i.color.a;
                float3 baseCol = LinearToGammaSpace(tex.rgb * i.color.rgb);
                float2 cam = _WorldSpaceCameraPos.xy;
                float2 ortho = max(unity_OrthoParams.xy, float2(0.0001, 0.0001));
                float2 q = (i.world - cam) * 0.5 / ortho + 0.5;
                float2 p = (q - 0.5) * float2(ortho.x / ortho.y, 1.0);
                float2 grid = float2(p.x + p.y, p.y - p.x) * 0.70710678 * _DotFreq;
                float dotDist = length(frac(grid) - 0.5);

                float lit = saturate(0.35 + i.rel.y * 0.65 - i.rel.x * 0.65);
                float luma = dot(baseCol, float3(0.299, 0.587, 0.114));
                float isColored = smoothstep(0.14, 0.28, luma);
                float inkDot = printDot(smoothstep(0.58, 0.96, lit) * 0.24, dotDist);
                float3 dark = lerp(baseCol, _Paper.rgb, 0.15 * inkDot);
                float shDot = printDot(smoothstep(0.60, 0.08, lit) * 0.34, dotDist);
                float hiDot = printDot(smoothstep(0.54, 0.95, lit) * 0.26, dotDist);
                float3 colored = lerp(baseCol, _Ink.rgb, 0.42 * shDot);
                colored = lerp(colored, _Paper.rgb, 0.28 * hiDot);
                float3 col = lerp(dark, colored, isColored);
                return float4(GammaToLinearSpace(col), alpha);
            }
            ENDCG
        }
    }
}
