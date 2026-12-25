Shader "Wuti/PrintedStage"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _Kind("Kind",Float)=0 _Chapter("Chapter",Float)=0 _Style("Style",Float)=0 _Sky("Sky",Color)=(1,1,1,1)
    _Ink("Ink",Vector)=(.059,.055,.086,1)
    _Paper("Paper",Vector)=(1,.976,.887,1)
    _Accent("Accent",Vector)=(.89,.135,.196,1)
    _Accent2("Accent2",Vector)=(.086,.345,.667,1)
    _DotScale("DotScale",Float)=1
    _Tension("Tension",Float)=0
    _SafeMode("SafeMode",Float)=0
 }
 SubShader
 {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct v2f { float4 pos:SV_POSITION; float2 world:TEXCOORD0; float2 local:TEXCOORD1; };
 v2f vert(appdata_base v){
    v2f o; o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xy;
    o.local=v.vertex.xy+.5; return o;
 }
 float _Chapter,_Kind,_Style,_DotScale,_Tension,_SafeMode;
 float4 _Sky;
 float4 _Ink,_Paper,_Accent,_Accent2;
 float4 _LinkSkyViewport;
 #define black (_Ink.rgb)
 #define milk (_Paper.rgb)
 #define scarlet (_Accent.rgb)
 float hash(float n){ return frac(sin(n*12.9898)*4375.5453); }
 float dots(float2 p,float radius){
    float d=length(frac(p)-.5);
    return 1-smoothstep(radius-.055,radius+.055,d);
 }
 float box(float2 p,float2 size){return step(max(abs(p.x)-size.x,abs(p.y)-size.y),0);}
 float city(float2 p,float seed,out float panes){
    float id=floor(p.x);
    float rnd=hash(id+seed);
    float h=.55+1.95*rnd;
    float x=frac(p.x)-.5;
    float y=p.y-h;
    float wall=step(y,0)*step(abs(x),.46);
    float roof=box(float2(x-.08,y),float2(.23,.18));
    float antenna=box(float2(x+.15,y),float2(.016,.65))*step(.55,rnd);
    float2 windows=frac(p*float2(6,5));
    panes=wall*step(abs(x),.36)*step(y,-.13)*step(windows.x,.45)*step(windows.y,.52);
    return max(wall,max(roof,antenna));
 }
 #include "WutiStyles.cginc"
 #include "WutiCity.cginc"
 float4 sky(float2 world){
    float2 cam=_WorldSpaceCameraPos.xy;
    float2 q=(world-cam)*.5/unity_OrthoParams.xy+.5;
    float aspect=unity_OrthoParams.x/max(0.001,unity_OrthoParams.y);
    float2 p=(q-.5)*float2(aspect,1);
    float4 vp=(_LinkSkyViewport.z>0.001 && _LinkSkyViewport.w>0.001) ? _LinkSkyViewport : float4(0,0,1,1);
    float2 fullQ=vp.xy+q*vp.zw;
    bool isInset=(vp.z<0.45 && vp.w<0.45);
    float2 grid=p*59;
    float3 hue=LinearToGammaSpace(_Sky.rgb);
    float3 tone=lerp(black,hue,.37);
    float3 c=lerp(milk,hue,smoothstep(.15,.94,q.y)*.88+.09);
    float2 sunOffset=float2(-.42+.15*fmod(_Chapter,3)-.009*cam.x,.21+.055*sin(_Chapter*2));
    if(_Chapter>=9 && _Chapter<=18){
        float dusk=(_Chapter==10 || _Chapter==13) ? 1-fmod(_Chapter,2) : fmod(_Chapter,2);
        sunOffset=float2(lerp(.22,-.22,dusk)-.003*cam.x,.23+.055*cos(_Chapter));
    }
    if(_Chapter==0) sunOffset-=float2(.146,-.094);
    if(_Chapter==5) sunOffset-=float2(.25,-.09);
    float radius=.126+.022*cos(_Chapter);
    if(!isInset){
        float halfAspect=aspect*0.5;
        float minSunX=-(halfAspect-radius-0.06);
        float maxSunX=halfAspect-radius-0.14;
        if(maxSunX>minSunX) sunOffset.x=clamp(sunOffset.x,minSunX,maxSunX);
    }
    float2 sun=p-sunOffset;
    float tensionDrive=saturate((_Tension-.35)/.65);
    float fullFx=1.0-step(.5,_SafeMode);

    // Plate 4: Cool-white streamlined future replaces the print sky entirely.
    UNITY_BRANCH if(_Style>3.5){
        float3 cyberCol=styleCyberSky(p,q,fullQ,isInset,cam,sun,radius,_Accent2.rgb);
        if(tensionDrive>.001){
            float scanBoost=step(.72,frac(q.y*135.0))*fullFx;
            cyberCol=lerp(cyberCol,lerp(milk,scarlet,.38),tensionDrive*(.18+.16*scanBoost));
        }
        c=cyberCol;
    }else{

    float d=length(sun);
    float angle=atan2(sun.y,sun.x+.000001);
    float ray=step(.79,frac(angle*3.1831+.025*_Chapter));

    UNITY_BRANCH if(_Style>2.5){
        // Plate 3: Collage (Spider-Punk) — coarse dots & diagonal scissor-torn sky.
        c=styleCollageSky(p,q,cam,sun,radius,grid,_Accent2.rgb);
        if(tensionDrive>.001){
            float denseDots=dots(grid*max(.42,_DotScale),(.31+.12*tensionDrive));
            c=lerp(c,lerp(c,scarlet,.52),tensionDrive*(.24+.22*denseDots));
        }
    }else if(_Style>1.5){
        // Plate 2: Watercolor (Gwen Earth-65) — flowing pigment washes, zero halftone.
        c=styleWatercolorSky(p,q,cam,sun,radius,hue,_Accent2.rgb);
        if(tensionDrive>.001){
            c=lerp(c,lerp(milk,scarlet,.68),tensionDrive*.42*smoothstep(.08,.92,q.y));
        }
    }else{
        if(_Chapter==0 || _Chapter==5 || _Chapter==7) {
           float ring=abs(frac(d*12)-.5);
           c=lerp(c,milk,.82*step(ring,.035));
           if(_Chapter==7 && abs(length(float2(sun.x,sun.y*2.6+sun.x))-.26)<.004) c=lerp(c,tone,.45);
        }
        else if(_Chapter==3 || _Chapter==8) {
           float bar=frac((p.y-.32*p.x)*24);
           c=lerp(c,milk,.55*step(bar,.16)*smoothstep(.15,.62,d));
        } else c=lerp(c,milk,ray*.6*smoothstep(.1,.45,d));
        // Emotional sky shift toward scarlet + denser halftone dots as rope tension rises.
        if(tensionDrive>.001){
            c=lerp(c,lerp(milk,scarlet,.70),tensionDrive*.44*smoothstep(.12,.92,q.y));
        }
        float dotFreq=max(.4,_DotScale)*(1.0+.28*tensionDrive*fullFx);
        float dotRad=.05+.24*saturate((q.y-.55)*2.5)+.14*tensionDrive*fullFx;
        float3 dotTint=lerp(tone,scarlet,tensionDrive*.65);
        c=lerp(c,dotTint,(.19+.22*tensionDrive)*dots(grid*dotFreq,dotRad)*smoothstep(.45-.25*tensionDrive,.85,q.y));
        if(d<radius+.009) c=lerp(c,milk,.78);
        if(d<radius) c=lerp(milk,scarlet,.31+.32*tensionDrive+.18*dots(grid*dotFreq,.29+.08*tensionDrive));
        // Offset horizontal strokes cut into the sky disc like screen-printed clouds.
        for(int j=0;j<4;j++){
            float2 t=float2(frac((p.x+cam.x*.013)*.68+.26*j+_Chapter*.13)-.5,p.y-.105-.073*j);
            t.x-=t.y*1.4;
            float stroke=max(box(t,float2(.129,.005)),box(t-float2(.062,.016),float2(.093,.002)));
            c=lerp(c,milk,.93*stroke);
        }
        UNITY_BRANCH if(_Style>.5){
            c=styleGraffitiSkyOverlay(c,p,q,cam,sun,radius,_Accent2.rgb);
        }
    }

    // Independent parallax layers in both split-screen cameras.
    float3 preCity=c;
    bool spray = _Style > .5 && _Style < 1.5;
    bool punk = _Style > 2.5 && _Style < 3.5;
    UNITY_BRANCH if(_Chapter>=9 && _Chapter<=18){
        c=district(c,p,cam,hue,grid*max(.45,_DotScale),_Chapter);
        // Campaign districts use bespoke landmarks and a separate parallax skyline.
        if (spray || punk) {
            float v=clamp((cam.y-2)*.83,-6,8);
            float2 nearPos=float2(p.x*100+cam.x*3.7,p.y*100+22+v);
            float2 low=float2(p.x*100+cam.x*5.3,p.y*100+33+v);
            float frontNear=rooftops(0,nearPos,1,1,34+(_Chapter-8)*5,0).r;
            float frontLow=rooftops(0,low*1.12,1,1,73+(_Chapter-8),0).r;
            // Only texture the visible roof at each pixel, in its own parallax space.
            c=styleFacade(c,p,nearPos*.08,frontNear*(1-frontLow),spray);
            c=styleFacade(c,p,low*1.12*.08,frontLow,spray);
        }
    }else{
    if(_Chapter==4 || _Chapter==0){
        float z=p.x+.027*cam.x;
        float ridge=.108-abs(frac(z*1.7)-.5)*.39+.035*sin(z*24);
        if(p.y<ridge) c=lerp(c,tone,.15+.09*dots(grid*max(.45,_DotScale),.25));
    }
    if(_Chapter==2 || _Chapter==6){
        float x=frac(p.x*1.28+cam.x*.032)-.5;
        float arc=.88*x*x-.035;
        float bridge=step(abs(p.y-arc),.004)+step(.487,abs(x))*step(p.y,.24)
          +step(frac(x*24),.056)*step(p.y,arc)*step(-.066,p.y)+step(abs(p.y+.065),.009);
        c=lerp(c,tone,.28*saturate(bridge));
    }
    float panes;
    float2 town=float2(p.x*10+cam.x*.24, (p.y+.23)*8+cam.y*.16);
    float back=city(town,18+_Chapter,panes);
    if(spray) c=lerp(c,sprayBack(panes),back);
    else c=lerp(c,lerp(milk,hue,.74)*.91,back*(.95-.37*panes));
    town=float2(p.x*7+cam.x*.42,(p.y+.30)*8+cam.y*.29);
    float front=city(town,41+_Chapter*3,panes);
    c=lerp(c,lerp(hue,black,.25),front*(.95-.27*panes));
    if(spray || punk) c=styleFacade(c,p,town,front,spray);
    else if(_DotScale>.05) c=lerp(c,tone,.23*front*dots(grid*_DotScale,.21));
    }
    // Soften architectural silhouette into translucent pigment wash for Watercolor.
    UNITY_BRANCH if(_Style>1.5 && _Style<2.5){
        c=lerp(preCity,lerp(c,milk,.24),.56);
    }

    // Accent corner, ink separator and tapered speed lines (anchored to full-screen UV, hidden in inset PiP).
    float cut=fullQ.x+.29*fullQ.y+.028*sin(_Chapter*2)-(_Chapter==8?.045:0);
    if(_Style>2.5 && _Style<3.5) cut+=abs(frac(fullQ.y*16.0)-.5)*.022;
    if(!isInset && cut>1.145) {
        UNITY_BRANCH if(_Style>1.5 && _Style<2.5){
            float3 washCorner=lerp(c,lerp(milk,scarlet,.55),.62);
            c=cut<1.153 ? lerp(c,black,.48) : washCorner;
        }else if(_Style>2.5 && _Style<3.5){
            float3 punkRed=lerp(scarlet,black,.32*dots(grid*.50,.32));
            c=cut<1.159 ? black : cut<1.169 ? milk : punkRed;
        }else{
            float3 red=lerp(scarlet,black,.24*dots(grid*.73*max(.4,_DotScale),.28));
            c=cut<1.156 ? black : cut<1.163 ? milk : red;
        }
    }
    float slash=fullQ.x+.61*fullQ.y;
    if(!isInset && (_Style<1.5 || _Style>2.5)){
        if(fullQ.x>.61 && fullQ.y>.79 && abs(slash-1.535)<.007*saturate((fullQ.y-.79)*6)) c=black;
        if(fullQ.x>.61 && fullQ.y>.84 && abs(slash-1.555)<.004) c=milk;
    }
    if(!isInset && fullQ.y<.10+.025*fullQ.x+.008*sin(fullQ.x*17)){
       UNITY_BRANCH if(_Style>1.5 && _Style<2.5)
           c=lerp(c,lerp(milk,_Accent2.rgb,.45),.55);
       else
           c=black+float3(.047,.042,.048)*step(.6,frac((p.x+p.y)*21));
    }
    }
    return float4(GammaToLinearSpace(c),1);
 }
 float4 frag(v2f i):SV_Target{
    if(_Kind<.5)return sky(i.world);
    float2 uv=i.local;
    float2 w=i.world;
    float3 col;
    if(_Kind<1.5) col=styleFloor(uv,w,_Style,_Accent2.rgb);
    else if(_Kind<2.5) col=styleGate(uv,w,_Style,_Accent2.rgb);
    else col=styleHazard(uv,w,_Style,_Accent2.rgb);
    return float4(GammaToLinearSpace(col),1);
 }
 ENDCG
 }
 }
}
