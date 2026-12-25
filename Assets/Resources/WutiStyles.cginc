// Multiverse style-plate procedural surface & sky helpers for Wuti/PrintedStage.
// Style IDs: 0 = Print (base), 1 = Graffiti, 2 = Watercolor, 3 = Collage, 4 = Cyber (cool-white streamlined).

float hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float valueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + float2(1.0, 0.0));
    float c = hash21(i + float2(0.0, 1.0));
    float d = hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float softFbm(float2 p)
{
    float v = 0.0;
    float amp = 0.52;
    for (int i = 0; i < 3; i++)
    {
        v += amp * valueNoise(p);
        p = p * 2.06 + float2(7.3, 4.1);
        amp *= 0.48;
    }
    return v;
}

float revSmoothstep(float hi, float lo, float x)
{
    return 1.0 - smoothstep(lo, hi, x);
}

// Plate 1: Graffiti — street spray speckles, magenta/yellow mist bursts, and dripping paint streaks.
float3 styleGraffitiSkyOverlay(float3 c, float2 p, float2 q, float2 cam, float2 sun, float radius, float3 accent2)
{
    // Spray-paint mist clouds in magenta (_Accent) & vivid yellow (_Accent2)
    float mistA = revSmoothstep(0.37, 0.07, length(p - float2(-0.34, 0.14))) * softFbm(p * 11.0 + float2(cam.x * 0.01, 0.0));
    float mistB = revSmoothstep(0.36, 0.07, length(p - float2(0.28, 0.22))) * softFbm(p * 9.5 + float2(3.4 - cam.x * 0.008, 1.7));
    c = lerp(c, scarlet, saturate(mistA * 0.34));
    c = lerp(c, accent2, saturate(mistB * 0.40));

    // Fine spray-paint speckles across upper sky
    float2 sp = p * 44.0 + float2(cam.x * 0.14, 0.0);
    float spRnd = hash21(floor(sp));
    float spDot = revSmoothstep(0.32, 0.10, length(frac(sp) - 0.5)) * step(0.89, spRnd) * smoothstep(0.22, 0.85, q.y);
    c = lerp(c, spRnd > 0.92 ? accent2 : scarlet, spDot * 0.52);

    // Paint drips hanging below the sun disc
    float dripCol = floor((sun.x + 1.0) * 34.0);
    float dripHash = hash21(float2(dripCol, 5.2));
    float dripLen = 0.018 + 0.085 * dripHash;
    float inSunX = step(abs(sun.x), radius * 0.78);
    float dripX = revSmoothstep(0.22, 0.12, abs(frac((sun.x + 1.0) * 34.0) - 0.5));
    float dripY = step(sun.y, -sqrt(max(0.0, radius * radius - sun.x * sun.x)) + .003) * step(-radius - dripLen, sun.y) * step(0.55, dripHash);
    c = lerp(c, scarlet, inSunX * dripX * dripY * 0.62);

    // Street stencil arrows along mid horizon
    float2 arrowP = float2(frac(p.x * 2.4 + cam.x * 0.04) - 0.5, p.y + 0.12);
    float shaft = box(arrowP, float2(0.11, 0.009));
    float headA = box(float2(arrowP.x - 0.09, arrowP.y - 0.02 + (arrowP.x - 0.09) * 0.7), float2(0.035, 0.007));
    float headB = box(float2(arrowP.x - 0.09, arrowP.y + 0.02 - (arrowP.x - 0.09) * 0.7), float2(0.035, 0.007));
    float arrow = saturate(shaft + headA + headB) * step(0.18, abs(p.x + 0.1));
    c = lerp(c, accent2, arrow * 0.45);
    return c;
}

// Plate 2: Watercolor (Gwen Earth-65) — wet-on-wet flowing pink/aqua/warm washes, zero halftone, sketchy softness.
float3 styleWatercolorSky(float2 p, float2 q, float2 cam, float2 sun, float radius, float3 hue, float3 accent2)
{
    float drift = sin(_Time.y * 0.35) * 0.04;
    float n1 = softFbm(p * 3.2 + float2(cam.x * 0.015 + drift, 1.2));
    float n2 = softFbm(p * 4.4 + float2(-cam.x * 0.012 - drift, 5.7));
    float n3 = softFbm(p * 6.5 + float2(cam.x * 0.02, 9.1));

    // Luminous paper base with soft translucent washes
    float3 c = lerp(milk, lerp(milk, hue, 0.45), smoothstep(0.10, 0.92, q.y));

    float pinkMask = smoothstep(0.36, 0.76, n1 + (0.45 - p.x) * 0.28 + (q.y - 0.35) * 0.32);
    float aquaMask = smoothstep(0.38, 0.78, n2 + (p.x + 0.25) * 0.26 + (q.y - 0.28) * 0.25);
    float warmMask = smoothstep(0.46, 0.80, n3 + (0.45 - abs(p.x)) * 0.20) * revSmoothstep(0.75, 0.15, q.y);

    // Pigment bleed + subtle darker wet-edge ring around wash boundaries
    float pinkRim = smoothstep(0.34, 0.43, n1 + (0.45 - p.x) * 0.28) * (1.0 - smoothstep(0.45, 0.56, n1 + (0.45 - p.x) * 0.28));
    float aquaRim = smoothstep(0.36, 0.45, n2 + (p.x + 0.25) * 0.26) * (1.0 - smoothstep(0.47, 0.58, n2 + (p.x + 0.25) * 0.26));

    c = lerp(c, lerp(milk, scarlet, 0.52), pinkMask * 0.58);
    c = lerp(c, lerp(milk, accent2, 0.54), aquaMask * 0.56);
    c = lerp(c, lerp(milk, float3(1.0, 0.84, 0.50), 0.55), warmMask * 0.42);
    c = lerp(c, scarlet * 0.88, pinkRim * 0.22);
    c = lerp(c, accent2 * 0.85, aquaRim * 0.22);

    // Delicate hand-sketched sun ring (broken fine ink line, soft pale wash inside)
    float d = length(sun);
    float sunAngle = atan2(sun.y, sun.x + 0.0001);
    float broken = step(0.18, frac(sunAngle * 1.9 + 0.3));
    if (d < radius)
        c = lerp(c, milk, 0.55 + 0.15 * n3);
    float sunOutline = revSmoothstep(0.0055, 0.0012, abs(d - radius)) * broken;
    c = lerp(c, black, sunOutline * 0.55);

    // Soft paper tooth texture
    c = lerp(c, milk, (n3 - 0.5) * 0.06);
    return c;
}

// Plate 3: Collage (Spider-Punk) — coarse dots, jagged scissor-torn diagonal newsprint/ink/scarlet bands & xerox grain.
float3 styleCollageSky(float2 p, float2 q, float2 cam, float2 sun, float radius, float2 grid, float3 accent2)
{
    // Subtle 1s/mixed xerox grain flicker
    float flick = floor(_Time.y * 12.0);
    float grain = hash21(floor(p * 140.0) + float2(flick * 0.37, flick * 0.19));
    float3 newsprint = lerp(milk, accent2, 0.22);

    // Diagonal jagged scissor-cut paper strips across the sky
    float zigA = abs(frac((q.x * 18.0 + q.y * 6.0)) - 0.5) * 0.028;
    float zigB = abs(frac((q.x * 14.0 - q.y * 5.0)) - 0.5) * 0.024;
    float tear1 = q.y - 0.36 * q.x - 0.56 + zigA;
    float tear2 = q.y - 0.36 * q.x - 0.45 + zigB;

    float3 c = newsprint;
    // Chunky oversized halftone dots
    float bigDots = dots(grid * _DotScale, 0.31);
    c = lerp(c, black, bigDots * 0.16);

    // Middle dark ink torn strip with white paper-tear border
    if (tear2 > 0.0 && tear1 <= 0.0)
    {
        bool paperEdge = tear2 < 0.018 || tear1 > -0.018;
        c = paperEdge ? milk : lerp(black, newsprint, 0.12 * bigDots);
    }
    // Upper scarlet zine halftone strip
    if (tear1 > 0.0)
    {
        bool paperEdge = tear1 < 0.018;
        c = paperEdge ? milk : lerp(scarlet, black, 0.30 * dots(grid * 0.52, 0.33));
    }

    // Punk paper-cut halftone sun disc
    float d = length(sun);
    if (d < radius + 0.014) c = milk;
    if (d < radius) c = lerp(milk, black, 0.26 * dots(grid * 0.62, 0.30));

    // Xerox dust speckles
    c = lerp(c, black, step(0.955, grain) * 0.28);
    return c;
}

// Plate 4: Cyber (Restrained Cool-White Streamlined Future) — ceramic white, micro-scanlines, curved towers & monorail.
float3 styleCyberSky(float2 p, float2 q, float2 fullQ, bool isInset, float2 cam, float2 sun, float radius, float3 accent2)
{
    // Calm luminous ceramic-white sky gradient (cool ice tint near top)
    float3 topWhite = lerp(milk, accent2, 0.42);
    float3 c = lerp(float3(0.985, 0.992, 0.998), topWhite, smoothstep(0.18, 0.95, q.y));

    // Ultra-restrained precision micro-scanlines (barely perceptible technical texture)
    float scan = step(0.78, frac(q.y * 135.0));
    c = lerp(c, accent2, scan * 0.11);

    // Minimalist white ceramic sun disc + hairline concentric orbital rings
    float d = length(sun);
    if (d < radius)
        c = lerp(c, float3(1.0, 1.0, 1.0), 0.85);
    float ring1 = revSmoothstep(0.004, 0.001, abs(d - radius));
    float ring2 = revSmoothstep(0.003, 0.0008, abs(d - radius * 1.26));
    float ring3 = revSmoothstep(0.0025, 0.0007, abs(d - radius * 1.48)) * step(0.0, sun.x + sun.y * 0.5);
    c = lerp(c, lerp(accent2, black, 0.35), ring1 * 0.55);
    c = lerp(c, accent2, ring2 * 0.85);
    c = lerp(c, scarlet, ring3 * 0.45);

    // Clean sleek horizontal wind/horizon hairline strokes
    for (int j = 0; j < 3; j++)
    {
        float2 t = float2(frac((p.x + cam.x * 0.010) * 0.55 + 0.31 * j) - 0.5, p.y - 0.14 - 0.09 * j);
        float lineMask = box(t, float2(0.18, 0.0022));
        c = lerp(c, accent2, lineMask * 0.72);
    }

    // Streamlined curved-roof white/silver architectural skyline (two parallax layers)
    for (int layer = 0; layer < 2; layer++)
    {
        float speed = layer == 0 ? 0.20 : 0.36;
        float scaleX = layer == 0 ? 7.5 : 5.2;
        float2 bp = float2(p.x * scaleX + cam.x * speed, (p.y + (layer == 0 ? 0.25 : 0.31)) * 7.2 + cam.y * (layer == 0 ? 0.14 : 0.24));
        float id = floor(bp.x);
        float rnd = hash(id + (layer == 0 ? 23.0 : 61.0));
        float h = 0.65 + 1.85 * rnd;
        float lx = frac(bp.x) - 0.5;
        float halfW = 0.38;

        // Smooth aerodynamic sloped/domed roofline
        float roofSlope = max(0.0, abs(lx) - 0.16);
        float roofCurve = h - max(0.0, (lx + 0.15) * 0.55) - (roofSlope * roofSlope) * 1.8;
        float inside = step(bp.y, roofCurve) * step(abs(lx), halfW);
        float edge = inside * (1.0 - step(bp.y, roofCurve - 0.045) * step(abs(lx), halfW - 0.025));

        float3 towerFill = layer == 0 ? lerp(milk, accent2, 0.48) : lerp(milk, accent2, 0.24);
        float3 towerShade = lerp(towerFill, black, 0.12);
        float3 fill = lerp(towerFill, towerShade, step(0.05, lx) * 0.65);

        // Sleek vertical trim line on select towers (restrained ice-cyan _Accent)
        float trim = inside * step(abs(lx + 0.12), 0.014) * step(bp.y, roofCurve - 0.18) * step(0.52, rnd);
        c = lerp(c, fill, inside);
        c = lerp(c, lerp(accent2, black, 0.35), edge * 0.65);
        c = lerp(c, scarlet, trim * 0.55);
    }

    // Sweeping elevated streamlined monorail viaduct & calm gliding white bullet train
    float archY = -0.155 + 0.018 * sin((p.x + cam.x * 0.045) * 3.0);
    float deck = revSmoothstep(0.012, 0.003, abs(p.y - archY));
    float deckEdge = revSmoothstep(0.0035, 0.001, abs(p.y - (archY + 0.011)));
    float pillarX = abs(frac((p.x + cam.x * 0.045) * 2.2) - 0.5);
    float pillar = step(pillarX, 0.032) * step(p.y, archY);
    c = lerp(c, lerp(milk, accent2, 0.45), saturate(deck + pillar * 0.85));
    c = lerp(c, lerp(accent2, black, 0.40), deckEdge * 0.70);

    // Gliding streamlined bullet train silhouette
    float trainX = frac((p.x + cam.x * 0.045 - _Time.y * 0.055) * 0.55) - 0.5;
    float trainY = p.y - (archY + 0.022);
    float trainBody = revSmoothstep(0.014, 0.008, abs(trainY)) * revSmoothstep(0.11, 0.085, abs(trainX) + max(0.0, trainY) * 1.4);
    float trainStripe = revSmoothstep(0.0035, 0.001, abs(trainY - 0.002)) * step(abs(trainX), 0.085);
    c = lerp(c, float3(0.99, 0.995, 1.0), trainBody);
    c = lerp(c, scarlet, trainStripe * 0.75);

    // Restrained sleek diagonal architectural fin on top-right with single surgical ice-cyan line
    float cut = fullQ.x + 0.29 * fullQ.y;
    if (!isInset && cut > 1.145)
    {
        float3 fin = lerp(milk, accent2, 0.32);
        c = cut < 1.153 ? lerp(accent2, black, 0.55)
          : cut < 1.161 ? scarlet
          : fin;
    }

    // Clean bright lower horizon band (no dark comic blotch at bottom)
    if (!isInset && fullQ.y < 0.09)
        c = lerp(c, lerp(milk, accent2, 0.50), 0.75);

    return c;
}

// Style-specific Floor (_Kind == 1)
float3 styleFloor(float2 uv, float2 w, float styleId, float3 accent2)
{
    float t = 1.0 - uv.y;
    float3 col = black;

    UNITY_BRANCH if (styleId > 3.5)
    {
        // Cyber (Cool-White Streamlined): ceramic-white & graphite chamfered deck + calm gliding ice-cyan light rail
        col = milk;
        if (t < 0.07) col = black;
        else if (t < 0.24) col = milk;
        else if (t < 0.52)
        {
            col = lerp(black, accent2, 0.14);
            // Recessed calm ice-cyan rail + slow smooth light pulse
            float pulse = revSmoothstep(0.28, 0.0, abs(frac(w.x * 0.06 - _Time.y * 0.18) - 0.5));
            if (t > 0.34 && t < 0.43)
                col = lerp(scarlet * 0.85, float3(0.75, 0.96, 1.0), pulse * 0.45);
        }
        else if (t < 0.88) col = lerp(milk, accent2, 0.45);
        else col = lerp(accent2, black, 0.32);
        if (uv.x > 0.996 || uv.x < 0.004) col = black;
    }
    else if (styleId > 2.5)
    {
        // Collage: chunky punk halftone floor with jagged torn-paper top & alternating zine patches
        float zig = abs(frac(w.x * 1.9) - 0.5) * 0.08;
        col = black + 0.14 * dots(w * 4.8, 0.33);
        if (t < 0.16 + zig) col = milk;
        if (t < 0.05) col = black;
        float patchId = floor(w.x * 0.42);
        float patchRnd = hash(patchId + 7.1);
        if (t > 0.32 && t < 0.80 && patchRnd > 0.58)
            col = patchRnd > 0.80 ? lerp(scarlet, black, 0.25 * dots(w * 5.0, 0.32)) : lerp(milk, accent2, 0.45);
        if (t > 0.88) col = black;
        if (uv.x > 0.997 || uv.x < 0.003) col = black;
    }
    else if (styleId > 1.5)
    {
        // Watercolor: soft paper-washed platform with translucent pink/aqua bleed & fine broken ink top line
        float n = softFbm(w * 0.9 + float2(1.4, 0.8));
        col = lerp(milk, lerp(scarlet, accent2, step(0.5, frac(w.x * 0.14 + n * 0.4))), 0.34 + 0.18 * n);
        if (t < 0.09) col = lerp(col, black, 0.82 * step(0.14, frac(w.x * 1.4)));
        if (t > 0.86) col = lerp(col, black, 0.45);
        if (uv.x > 0.996 || uv.x < 0.004) col = black;
    }
    else if (styleId > 0.5)
    {
        // Graffiti: dark street asphalt with colorful stenciled sticker blocks & yellow/magenta paint trim
        float stripe = frac((w.x - w.y * 0.58) * 1.85);
        col += 0.05 * step(0.53, stripe);
        if (t < 0.16) col = black;
        if (t > 0.05 && t < 0.11) col = milk;
        // Street stickers along the deck
        float sid = floor(w.x * 0.72);
        float sr = hash(sid + 13.7);
        float sx = abs(frac(w.x * 0.72) - 0.5);
        if (t > 0.24 && t < 0.74 && sx < 0.34 && sr > 0.46)
            col = sr > 0.74 ? accent2 : scarlet;
        if (t > 0.83) col = sr > 0.5 ? scarlet : accent2;
        if (t > 0.93) col = black;
        if (uv.x > 0.997 || uv.x < 0.003) col = black;
    }
    else
    {
        // Plate 0: Print (exact original)
        float stripe0 = frac((w.x - w.y * 0.58) * 1.85);
        col += 0.044 * step(0.53, stripe0);
        if (t < 0.18) col = black;
        if (t > 0.065 && t < 0.128) col = milk;
        if (t > 0.22 && t < 0.69) col += 0.125 * dots(w * 8.0, 0.28);
        if (t > 0.84) col = scarlet;
        if (t > 0.94) col = black;
        if (uv.x > 0.997 || uv.x < 0.003) col = black;
    }
    return col;
}

// Style-specific Gate (_Kind == 2)
float3 styleGate(float2 uv, float2 w, float styleId, float3 accent2)
{
    float3 col = black;
    UNITY_BRANCH if (styleId > 3.5)
    {
        // Cyber: clean white/graphite precision barrier with fine ice-cyan horizontal bars
        col = black;
        if (abs(uv.x - 0.5) < 0.36)
        {
            float bar = frac(w.y * 2.2);
            col = bar > 0.82 ? scarlet : milk;
        }
    }
    else if (styleId > 1.5 && styleId < 2.5)
    {
        // Watercolor: soft translucent striped wash barrier
        float stripe = frac((w.y - w.x * 0.72) * 1.5);
        col = black;
        if (abs(uv.x - 0.5) < 0.365)
            col = stripe > 0.48 ? lerp(milk, scarlet, 0.62) : lerp(milk, accent2, 0.35);
    }
    else
    {
        float stripe = frac((w.y - w.x * 0.72) * 1.65);
        col = black;
        if (abs(uv.x - 0.5) < 0.365)
            col = stripe > 0.48 ? scarlet : (styleId > 0.5 && styleId < 1.5 ? accent2 : milk);
    }
    return col;
}

// Style-specific Hazard (_Kind == 3)
float3 styleHazard(float2 uv, float2 w, float styleId, float3 accent2)
{
    float3 col = black;
    float stripe = frac((w.x + w.y * 0.65) * 1.32);
    UNITY_BRANCH if (styleId > 3.5)
    {
        // Cyber: crisp graphite & ice-cyan warning hazard
        col = lerp(black, scarlet, 0.25 + 0.15 * step(0.5, frac(w.y * 5.0)));
        if (uv.y > 0.88) col = stripe > 0.52 ? black : scarlet;
        if (uv.y > 0.977) col = black;
    }
    else if (styleId > 1.5 && styleId < 2.5)
    {
        // Watercolor: dotless soft pink wash hazard with sketchy top rim
        float n = softFbm(w * 1.2 + float2(2.1, 0.7));
        col = lerp(milk, scarlet, 0.58 + 0.22 * n);
        if (uv.y > 0.88) col = stripe > 0.52 ? lerp(col, black, 0.65) : scarlet;
        if (uv.y > 0.977) col = black;
    }
    else
    {
        float dotMask = step(0.05, _DotScale) * dots(w * 7.0 * max(0.5, _DotScale), 0.3);
        col = lerp(scarlet, black, 0.25 * dotMask);
        if (uv.y > 0.88) col = stripe > 0.52 ? black : (styleId > 0.5 && styleId < 1.5 ? accent2 : scarlet);
        if (uv.y > 0.977) col = black;
    }
    return col;
}

// Keep facade texture in building coordinates as the camera pans.
float3 sprayBack(float panes)
{
    return lerp(lerp(black,float3(.24,.21,.30),.72),lerp(milk,_Accent2.rgb,.32),panes*.36);
}

float3 styleFacade(float3 c,float2 p,float2 town,float front,bool spray)
{
    if(spray){
        float3 asphalt=lerp(black,float3(.15,.13,.21),.55);
        float seed=hash(floor(town.x)+17);
        float2 uv=float2(frac(town.x)-.5,town.y-.32*seed);
        float paint=1-smoothstep(.11,.25,abs(uv.y-.43*uv.x)+.17*abs(uv.x));
        paint*=step(.39,seed)*(.4+.6*hash21(floor(town*32)));
        asphalt=lerp(asphalt,seed>.71 ? scarlet : _Accent2.rgb,.4*paint);
        return lerp(c,asphalt,front*.93);
    }
    float2 diag=float2(town.x+town.y,town.y-town.x);
    float halftone=dots(diag*2.25,.32);
    return lerp(c,black,front*(.32*halftone+.10*step(.65,frac(p.y*85))));
}
