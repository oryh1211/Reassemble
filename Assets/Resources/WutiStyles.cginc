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

// Two octaves, shared by the broad wash and its pigment edges.
float fastFbm2(float2 p)
{
    return .68*valueNoise(p)+.32*valueNoise(p*2.06+float2(7.3,4.1));
}

// Distances are in screen heights. Keep the same world-space scroll rate at any zoom.
float skyScroll(float camX)
{
    return camX*.5/max(.001,unity_OrthoParams.y);
}

// One column per drop. The last few pixels widen into a round bead.
float paintDrop(float column, float down, float reach, float softness)
{
    float h=hash21(float2(floor(column),7.1));
    float tip=reach*(.08+.92*h*h);
    float w=.048+.126*frac(h*18.3);
    float2 v=float2(abs(frac(column)-.5),down-tip);
    float d=min(max(v.x-w,v.y),length(v)-1.5*w);
    return revSmoothstep(softness,-softness,d)*smoothstep(-.15,0,down);
}

// G1. The hard parapet edge also separates the two pixel workloads.
float3 styleGraffitiWallSky(float2 p,float2 fullQ,bool isInset,float viewportHeight,float scroll,float drive)
{
    float3 yellow=_Accent2.rgb;
    UNITY_BRANCH if(p.y>-.02){
        float3 c=lerp(float3(232,224,206),float3(244,239,226),saturate(p.y*2))/255.;
        float u=(p.x+.12*scroll)*5;
        float h=hash21(float2(floor(u),13));
        float x=frac(u)-.5, y=p.y-.015-.075*h;
        float mill=step(y,0);
        mill=max(mill,box(float2(x+.29,y-.04),float2(.039,.05))*step(.42,h));
        float tankX=abs(x-.19);
        float tank=max(step(tankX,.111)*step(.045,y)*step(y,.115-.21*tankX),
                       step(abs(tankX-.075),.009)*step(y,.05));
        c=lerp(c,float3(168,162,152)/255.,max(mill,tank*step(h,.36)));
        UNITY_BRANCH if(!isInset && fullQ.y>.61){
            float2 edge=float2(min(fullQ.x,1-fullQ.x),1-fullQ.y);
            float2 r=edge*float2(2.28,3.9);
            float mist=1-dot(r,r)+.87*(fastFbm2(fullQ*float2(13,9))-.5);
            float dust=hash21(floor(fullQ*float2(860,480)));
            float reach=(10+3*drive)*min(1,1.43*viewportHeight);
            float drips=paintDrop(fullQ.x*72,edge.y*40,reach,.026);
            float cover=max(smoothstep(.04,.82,mist),drips*revSmoothstep(.39,.19,edge.x));
            cover=max(cover,step(.966,dust)*smoothstep(-.5,.25,mist));
            c=lerp(c,lerp(scarlet,yellow,step(.5,fullQ.x)),cover);
        }
        return c;
    }

    else {
        float wx=p.x+.32*scroll;
        float2 brick=float2(wx*4,p.y*12);
        brick.x+=frac(floor(brick.y)*.5);
        float grain=hash21(floor(float2(wx,p.y)*420));
        float3 c=lerp(float3(23,21,34),float3(35,32,48),saturate(1+p.y*2))/255.;
        c+=.023*(grain-.5)+.018*hash21(floor(brick))-.024*step(.98,max(frac(brick.x),frac(brick.y)));

        float u=wx-.51*p.y;
        float zig=abs(frac(u*2.35+.23*abs(frac(u*1.28)-.5))-.5);
        float band=abs(p.y+.385-.54*zig+.058*(frac(u*1.75)-.5));
        float slash=abs(frac(u*3.1+p.y*.92)-.5)*.32+.11*abs(p.y+.245);
        float dist=min(band-.043,slash-.049)+.016*(grain-.5);
        float mask=smoothstep(-.49,-.38,p.y)*revSmoothstep(-.058,-.105,p.y);
        float3 paint=lerp(float3(.098,.827,.902),scarlet,step(band-.006,slash));
        paint=lerp(paint,yellow,step(.81,frac(u*3.1+p.y*.92+.21)));
        c=lerp(c,black,mask*revSmoothstep(.028,.012,dist));
        c=lerp(c,paint,mask*(.42+.16*grain)*revSmoothstep(.009,-.005,dist));

        float2 a=float2(frac(wx*1.42)-.5,p.y+.17);
        a.y-=a.x*.21;
        float arrow=max(box(a,float2(.092,.009)),step(abs(abs(a.y)+a.x-.1),.014)*step(.047,a.x)*step(a.x,.11));
        c=lerp(c,milk,.62*arrow);
        float2 s=float2(frac(wx*2.62)-.5,p.y+.437);
        s.y+=s.x*.065;
        float label=box(s,float2(.072,.021));
        float id=frac(floor(wx*2.62)*.39+.43);
        c=lerp(c,id<.33?yellow:id<.66?scarlet:milk,label*.78);
        c=lerp(c,black,label*step(.63,frac(s.y*170))*step(abs(s.x),.05));
        if(p.y>-.053) c=p.y<-.045?black:float3(.28,.26,.33)+.052*grain+.105*step(-.026,p.y);
        return c;
    }
}

// W4B. Pigment follows its source layer, including below the awning hem.
float3 styleWatercolorNycSky(float2 p,float2 q,float scroll,float drive)
{
    float emo=saturate(drive*1.15);
    float3 paper=float3(255,246,236)/255.;
    float3 rose=lerp(float3(255,102,164),float3(255,64,158),emo)/255.;
    float3 violet=lerp(float3(134,116,230),float3(142,104,245),emo)/255.;
    float3 gold=lerp(float3(255,227,196),float3(255,200,132),emo)/255.;
    float3 lake=lerp(float3(86,212,204)/255.,violet,emo);
    float wx=p.x+.28*scroll;
    float farX=p.x+.12*scroll;
    float n=fastFbm2(float2(farX,p.y)*3.8);
    float fiber=hash21(floor(p*570))-.5;
    float bloom=n+.19*p.x;
    float3 dye=lerp(lake,rose,smoothstep(.28,.73,bloom+.16*emo));
    float backrun=revSmoothstep(.032,.003,abs(n-.48));
    float3 c=lerp(paper,dye,.22+.45*n+.31*emo);
    c=lerp(c,gold,saturate(.72-abs(p.x)*1.5-abs(p.y-.07)+.35*(n-.5)));
    c=lerp(c,float3(1,.957,.894),.54*smoothstep(.32,.59,p.y+.13*n));
    c-=.052*backrun;

    float y=q.y+.012*(n-.5)+.003*fiber;
    float u=farX*6.5;
    float h=hash21(float2(floor(u),4));
    float dx=abs(frac(u)-.5);
    float roof=.43+.31*h+.05*step(dx,.32)+.042*step(dx,.18)+.122*step(dx,.025)*step(.64,h);
    float tower=revSmoothstep(.009,-.009,max(y-roof,(dx-.46)*.15));
    float trail=paintDrop(farX*22,(roof-.14-y)*22,2+6*emo,.1);
    float3 tint=lerp(violet,gold,.52*h);
    c=lerp(c,tint,tower*(.35+.23*n)*smoothstep(.29,.61,y));
    c=lerp(c,lerp(lake,rose,emo),trail*tower*(.12+.29*emo));
    c=lerp(c,gold,.41*revSmoothstep(.23,.01,abs(y-.42)));

    // Skip the entire storefront and reflection pass above the tallest facade.
    UNITY_BRANCH if(y<.595){
        float shop=wx*3;
        float seed=hash21(float2(floor(shop),3));
        float x=(frac(shop)-.5)/3;
        float3 facade=lerp(lake,rose,smoothstep(.22,.76,seed+.14*emo));
        float top=.38+.2*seed;
        float wall=revSmoothstep(.011,-.008,y-top);
        float2 pane=abs(frac(float2(shop*4,y*12))-.5);
        float glass=revSmoothstep(.32,.19,max(pane.x,pane.y));
        c=lerp(c,facade,wall*(.33+.29*n+.18*emo));
        c=lerp(c,violet,wall*glass*.27);
        float hem=.258+.043*seed;
        float2 arch=float2(x*7.2,(y-hem)*11);
        float awning=revSmoothstep(1.09,.94,dot(arch,arch))*smoothstep(-.011,.001,y-hem);
        float stripe=smoothstep(.21,.35,abs(frac(shop*11)-.5));
        c=lerp(c,lerp(facade,paper,.53*stripe),awning*.87);

        // A quarter-circle neck joins the pole and the hanging lantern.
        float2 pole=float2(frac(wx*1.5)/1.5-.15,y-.404);
        float2 arc=pole-float2(.089,0);
        float lamp=max(step(abs(pole.x),.004)*step(pole.y,0),
                       step(abs(length(arc)-.089),.004)*step(0,pole.y)*step(arc.x,0));
        float2 signalPos=pole-float2(.022,-.071);
        float2 news=pole+float2(.061,.22);
        float hardware=max(lamp,max(box(signalPos,float2(.023,.035)),box(news,float2(.033,.047))));
        c=lerp(c,lerp(violet,lake,.4)*.69,.79*hardware);
        float light=max(revSmoothstep(.018,.009,length(signalPos)),
                        revSmoothstep(.031,.011,length(arc-float2(0,.089))));
        c=lerp(c,float3(1,.91,.65),max(light,box(news-float2(0,.018),float2(.025,.014))*.7));

        float start=abs(signalPos.x)<.024?.298:abs(x)<.139?hem:top;
        float drip=paintDrop(wx*22,(start-y)*22,2.4+4.8*emo,.085);
        float thin=paintDrop(wx*46,(start-y)*46,3+9*emo,.072);
        float3 wet=lerp(facade*.91,lerp(rose,violet,thin),emo);
        c=lerp(c,wet,max(drip,.82*thin)*(.44+.46*emo));
        if(q.y<.14){
            float ripple=frac(y*63+.18*n);
            float streak=smoothstep(.1,.88,frac(wx*12+.28*ripple));
            float3 reflection=lerp(lerp(lake,rose,.28+.46*streak),facade,.42);
            c=lerp(c,lerp(paper,reflection,.42+.28*n+.12*ripple),revSmoothstep(.14,.11,q.y));
        }
    }
    return c+.036*fiber;
}

// C3B. Roof height includes the conical tank. Cut edge and ink shadow
// use the same profile without fetching another column.
float3 xeroxLayer(float3 c,float wx,float y,float nearLayer,float grit,float screenDot)
{
    float scale=lerp(7,5,nearLayer);
    float u=wx*scale;
    float id=floor(u), x=frac(u)-.5;
    float h=hash21(float2(id,5+nearLayer));
    float baseY=lerp(.44+.26*h,.26+.22*h,nearLayer);
    float roofY=baseY+.042*step(abs(x),.34)*step(nearLayer,.5);
    // Project the same analytical silhouette right and down, without texture taps.
    float shadowY=baseY+.119*step(.61,h)*step(abs(x+.105-.014*scale),.139);
    float tankX=abs(x+.105);
    float tank=step(.61,h)*step(tankX,.139);
    roofY+=tank*(.119-.21*tankX);
    float rel=y-baseY;
    float2 pane=abs(frac(float2(u*4,y*14))-.5);
    float windows=step(max(pane.x,pane.y),.331)*step(.039,min(pane.x,pane.y))*step(rel,-.032);
    float brick=step(.88,frac(y*89));
    float trim=step(abs(rel+.018),.01);
    float tone=.61+.25*h-.11*brick-.62*windows-.47*trim-.24*step(.35,x);
    float stair=abs(frac(y*7)-.5)*2;
    float ladder=step(abs(x-.13),.22)*step(rel,-.037)*
        max(step(abs(stair-(x+.09)*2.27),.047),max(step(.94,frac(y*14)),step(.19,abs(x-.13))));
    tone=lerp(tone,.053,ladder*nearLayer);
    if(rel>.042*(1-nearLayer) && tank>.5)
        tone=rel<.029+.042*(1-nearLayer) && abs(tankX-.092)>.017?.93:.21+.18*step(.052,tankX);

    // Four out of every ten near cells form a suspension span.
    float span=frac(u*.1+.2)*2;
    UNITY_BRANCH if(nearLayer>.5 && span<.8){
        float b=abs(span-.4);
        float mast=abs(b-.255);
        float cable=b<.255?.29+3.32*b*b:.506-1.33*(b-.255);
        roofY=max(cable,.546*step(mast,.023));
        float sb=abs(span-.414);
        shadowY=max(sb<.255?.29+3.32*sb*sb:.506-1.33*(sb-.255),.546*step(abs(sb-.255),.023));
        float wire=max(step(abs(y-cable),.007),step(abs(frac(span*32)-.5),.043)*step(y,cable));
        float steel=step(mast,.023)*max(step(.011,mast),step(.77,frac(y*17)));
        float deck=step(abs(y-.21),.012);
        float truss=step(abs(y-.178),.027)*step(abs(y-.156-.094*abs(frac(span*13)-.5)),.005);
        float struts=max(max(wire,steel),max(deck,truss));
        tone=y<.151?.29+.14*brick:lerp(.91,.062,struts);
    }

    float edge=y-roofY+.012*(grit-.5);
    float rim=lerp(.011,.022,nearLayer);
    float gray=step(.48,tone+.44*(grit-.5)-.24*screenDot)*.65+.23*tone+.055;
    gray=lerp(.53+.44*gray,gray,nearLayer);
    float3 photo=edge>0?float3(1,.992,.963):gray.xxx;
    float shadow=step(y+.011,shadowY+rim)*nearLayer;
    c=lerp(c,black,shadow);
    return lerp(c,photo,step(edge,rim));
}

float3 styleCollagePhotoSky(float2 p,float2 q,float2 fullQ,bool isInset,float scroll,float drive,float fullFx)
{
    float tick=floor(_Time.y*12)*fullFx;
    float2 jitter=(hash21(float2(tick,3))-.5)*float2(.002,.001)*fullFx;
    float grit=hash21(floor((p+jitter)*540));
    float screenDot=dots((p+jitter)*69,.23+.084*drive);
    float3 c=float3(231,224,206)/255.+(.095+.065*drive)*(grit-.5)-.065*screenDot;
    c-=step(.98-.022*drive,grit)*.22;
    float wx=p.x+.36*scroll;
    UNITY_BRANCH if(q.y<.89)
        c=xeroxLayer(c,p.x+.18*scroll,q.y,0,grit,screenDot);
    UNITY_BRANCH if(q.y<.63)
        c=xeroxLayer(c,wx,q.y,1,grit,screenDot);

    float2 seam=float2(frac((wx-.4)*.5+.5)*2-1,q.y-.273);
    float2 tape=float2(seam.x+.48*seam.y,seam.y-.48*seam.x);
    float tear=.006*abs(frac(tape.y*135)-.5);
    c=lerp(c,float3(230,214,172)/255.,.78*box(tape,float2(.135+tear,.039)));

    UNITY_BRANCH if(!isInset && fullQ.y>.63){
        float2 e=float2(min(fullQ.x,1-fullQ.x),1-fullQ.y);
        float dust=hash21(floor(fullQ*float2(900,510)));
        float cut=e.y+e.x*1.12-.244-.062*drive;
        cut+=.027*(dust-.5)+.058*(abs(frac(e.x*23+fullQ.x*3)-.5)-.25);
        float dotsRed=dots((fullQ+jitter)*float2(83,47),.29+.072*drive);
        float3 red=scarlet*float3(.960,.907,1.13);
        if(cut<.025) c=cut>.014?black:cut>0?1:lerp(red,black,.42*dotsRed+.11*dust);

        // Two pasted letters on the left, one reversed Z on the right.
        float side=step(.5,fullQ.x);
        float index=step(.166,e.x)*(1-side)+2*side;
        float2 a=float2((e.x-.135-.06*step(.5,index)*(1-side))*1.78,.093-e.y);
        a.x*=1-2*side;
        float tilt=index==1?-.18:.24;
        a+=float2(a.y,-a.x)*tilt;
        if(box(a,float2(.046,.057))>.5){
            float2 v=a/float2(.034,.045);
            float glyph=step(abs(abs(v.x)-abs(v.y)),.33);
            if(index==0) glyph=max(step(v.x,-.49),step(-.22,v.y)*(1-box(v-float2(0,.39),float2(.47,.205))));
            if(index==2) glyph=max(step(.61,abs(v.y)),step(abs(v.x-v.y),.32));
            glyph*=box(v,float2(1,1));
            c=lerp(black,milk,index==0?1-glyph:glyph);
        }
    }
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
