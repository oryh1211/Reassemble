Shader "Wuti/PrintPass"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Ink ("Ink", Vector) = (.059, .059, .082, 1)
        _Paper ("Paper", Vector) = (1, .98, .91, 1)
        _Accent ("Accent", Vector) = (.878, .169, .212, 1)
        _ViewportRect ("Viewport Rect", Vector) = (0, 0, 1, 1)
        _ScreenSize ("Screen Size", Vector) = (1280, 720, 0.00078125, 0.00138889)
        _Params ("Grain, Boil, ChromaPx, Vignette", Vector) = (0.042, 1, 1.15, 0.10)
        _Style ("Style", Float) = 0
        _Impact ("Impact", Float) = 0
        _ImpactCenter ("Impact Center UV", Vector) = (0.5, 0.5, 0, 0)
        _Tension ("Tension", Float) = 0
        _Tear ("Tear", Float) = 0
        _TearFrame ("Tear Frame", Float) = 0
        _SafeMode ("Safe Mode", Float) = 0
        _PrintTime ("Print Time", Float) = 0
    }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Ink, _Paper, _Accent;
            float4 _ViewportRect, _ScreenSize, _Params, _ImpactCenter;
            float _Style;
            float _Impact, _Tension, _Tear, _TearFrame, _SafeMode, _PrintTime;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash21(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float speedLines(float2 fullUv)
            {
                float screenAspect = _ScreenSize.x * _ScreenSize.w;
                float2 toCenter = (fullUv - _ImpactCenter.xy) * float2(screenAspect, 1.0);
                float distC = length(toCenter);
                float ang = atan2(toCenter.y, toCenter.x + 1e-5);
                float rayCoord = (ang + 3.14159265) * 14.0;
                float rayId = floor(rayCoord);
                float rayPhase = frac(rayCoord);
                float rayRnd = hash21(float2(rayId, 7.13));
                float innerR = 0.14 + rayRnd * 0.18;
                float width = lerp(0.06, 0.24, rayRnd) * smoothstep(innerR, innerR + 0.45, distC);
                return step(abs(rayPhase - 0.5), width) * smoothstep(innerR, innerR + 0.06, distC);
            }

            float4 frag(v2f i) : SV_Target
            {
                // Keep texture sampling local. Only the print coordinates follow Camera.rect.
                float2 screenUvLocal = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) screenUvLocal.y = 1.0 - screenUvLocal.y;
                #endif
                float2 fullUv = _ViewportRect.xy + screenUvLocal * _ViewportRect.zw;
                float2 sampleUv = i.uv;
                float tearSeamInk = 0.0;
                float tearSeamPaper = 0.0;
                float tearDesat = 0.0;
                float tearChroma = 0.0;
                float tearSlipBar = 0.0;

                // P5: 4-frame horizontal torn-paper glitch transition (Full mode only; Safe mode fades softly below).
                if (_Tear > 0.001 && _SafeMode < 0.5)
                {
                    float strips = 5.0;
                    float band = fullUv.y * strips;
                    float stripId = floor(band);
                    float localY = frac(band);
                    float toothX = floor(fullUv.x * 26.0);
                    float jagTop = (hash21(float2(toothX, stripId * 31.0 + _TearFrame * 5.0)) - 0.5) * 0.16 * _Tear;
                    float jagBot = (hash21(float2(toothX, (stripId + 1.0) * 31.0 + _TearFrame * 5.0)) - 0.5) * 0.16 * _Tear;
                    float adjY = localY + lerp(jagTop, jagBot, localY);
                    float effStrip = stripId + (adjY < 0.0 ? -1.0 : (adjY > 1.0 ? 1.0 : 0.0));
                    float dirSign = (fmod(abs(effStrip), 2.0) < 0.5 ? 1.0 : -1.0) * (fmod(_TearFrame, 2.0) < 0.5 ? 1.0 : -1.0);
                    float stripShift = dirSign * (0.042 + hash21(float2(effStrip * 13.0, _TearFrame * 7.0)) * 0.048) * _Tear;
                    sampleUv.x = saturate(sampleUv.x + stripShift);

                    float distBot = abs(adjY) + step(stripId, 0.5) * 10.0;
                    float distTop = abs(1.0 - adjY) + step(strips - 1.5, stripId) * 10.0;
                    float distEdge = min(distBot, distTop);
                    tearSeamInk = 1.0 - smoothstep(0.016 * _Tear, 0.044 * _Tear, distEdge);
                    tearSeamPaper = 1.0 - smoothstep(0.004 * _Tear, 0.018 * _Tear, distEdge);
                    tearDesat = (_TearFrame < 1.5 ? 0.62 : 0.25) * _Tear;
                    tearChroma = (_TearFrame > 0.5 && _TearFrame < 2.5 ? 1.0 : 0.45) * _Tear;
                    if (_TearFrame > 0.5 && _TearFrame < 1.5 && abs(effStrip - 2.0) < 0.5 && localY > 0.30 && localY < 0.52 && fullUv.x > 0.14 && fullUv.x < 0.86)
                        tearSlipBar = _Tear;
                }

                float4 src = tex2D(_MainTex, sampleUv);
                float3 rawCol = LinearToGammaSpace(src.rgb);
                float3 col = rawCol;
                float2 centered = fullUv - 0.5;
                float edgeDist = max(abs(centered.x) * 2.0, abs(centered.y) * 2.0);
                float tensionDrive = saturate((_Tension - 0.35) / 0.65);

                float edgeMask = smoothstep(0.70 - 0.14 * tensionDrive, 1.0, edgeDist);
                float styleChromaMul = (_Style > 2.5 && _Style < 3.5) ? 1.0
                    : (_Style > 0.5 && _Style < 1.5) ? 0.65 : 0.35;
                float chromaPx = _Params.z * styleChromaMul + tensionDrive * 3.8;
                if (_SafeMode < 0.5 && ((chromaPx > 0.01 && edgeMask > 0.0001) || tearChroma > 0.001))
                {
                    float2 dir = length(centered) > 0.0001 ? normalize(centered) : float2(1.0, 0.0);
                    float2 offsetLocal = dir * (chromaPx * edgeMask) * _MainTex_TexelSize.xy;
                    offsetLocal.x += tearChroma * 0.011;
                    float3 rCol = LinearToGammaSpace(tex2D(_MainTex, saturate(sampleUv + offsetLocal)).rgb);
                    float3 bCol = LinearToGammaSpace(tex2D(_MainTex, saturate(sampleUv - offsetLocal * 0.85)).rgb);
                    col = float3(rCol.r, rawCol.g, bCol.b);
                }

                float boilTick = (_Params.y > 0.5 && _SafeMode < 0.5) ? floor(_PrintTime * 12.0) : 0.0;
                float2 screenPx = fullUv * _ScreenSize.xy;
                float fine = hash21(floor(screenPx * 0.5) + boilTick * 17.3) - 0.5;
                float fiberX = sin(screenPx.y * 0.37 + sin(screenPx.x * 0.025) * 3.0) * 0.25;
                float fiberY = sin(screenPx.x * 0.29 + sin(screenPx.y * 0.03) * 2.5) * 0.18;
                float grain = fine * 0.72 + (fiberX + fiberY) * 0.45;
                col += grain * _Params.x;

                float vig = smoothstep(0.55 - 0.12 * tensionDrive, 1.18, length(centered * float2(1.15, 1.05)));
                float tensionPulse = _SafeMode < 0.5 ? (1.0 + 0.08 * sin(boilTick * 0.7)) : 1.0;
                float vigWeight = _Params.w + tensionDrive * (_SafeMode < 0.5 ? 0.28 : 0.14) * tensionPulse;
                float3 vigTint = lerp(_Ink.rgb, _Accent.rgb, (_SafeMode < 0.5 ? 0.34 : 0.16) * tensionDrive);
                col = lerp(col, vigTint, saturate(vig * vigWeight));

                if (_Tear > 0.001)
                {
                    if (_SafeMode > 0.5)
                    {
                        col = lerp(col, _Paper.rgb, _Tear * 0.58);
                    }
                    else
                    {
                        float tearLuma = dot(col, float3(0.299, 0.587, 0.114));
                        col = lerp(col, float3(tearLuma, tearLuma, tearLuma), tearDesat);
                        col = lerp(col, _Ink.rgb, tearSlipBar * 0.85);
                        col = lerp(col, _Ink.rgb, tearSeamInk * 0.92);
                        col = lerp(col, _Paper.rgb, tearSeamPaper * 0.96);
                    }
                }

                if (_Impact > 0.001)
                {
                    if (_SafeMode > 0.5)
                    {
                        float frameMask = smoothstep(0.86, 0.98, edgeDist);
                        col = lerp(col, _Ink.rgb, frameMask * 0.35 * _Impact);
                    }
                    else
                    {
                        float luma = dot(col, float3(0.299, 0.587, 0.114));
                        float3 inverted = lerp(_Paper.rgb, _Ink.rgb, smoothstep(0.18, 0.72, luma));
                        float redPop = saturate(col.r - max(col.g, col.b));
                        inverted = lerp(inverted, _Accent.rgb, smoothstep(0.25, 0.55, redPop) * 0.65);
                        inverted = lerp(inverted, _Paper.rgb, speedLines(fullUv) * 0.92);
                        col = lerp(col, inverted, _Impact);
                    }
                }
                return float4(GammaToLinearSpace(saturate(col)), src.a);
            }
            ENDCG
        }
    }
}
