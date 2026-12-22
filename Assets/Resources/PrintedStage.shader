Shader "Wuti/PrintedStage"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _Kind("Kind",Float)=0 _Chapter("Chapter",Float)=0 _Sky("Sky",Color)=(1,1,1,1)
    _Ink("Ink",Vector)=(.059,.055,.086,1)
    _Paper("Paper",Vector)=(1,.976,.887,1)
    _Accent("Accent",Vector)=(.89,.135,.196,1)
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
 float _Chapter,_Kind;
 float4 _Sky;
 float4 _Ink,_Paper,_Accent;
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
 #include "WutiCity.cginc"
 float4 sky(float2 world){
    float2 cam=_WorldSpaceCameraPos.xy;
    float2 q=(world-cam)*.5/unity_OrthoParams.xy+.5;
    float2 p=(q-.5)*float2(unity_OrthoParams.x/unity_OrthoParams.y,1);
    float2 grid=p*59;
    float3 hue=LinearToGammaSpace(_Sky.rgb);
    float3 tone=lerp(black,hue,.37);
    float3 c=lerp(milk,hue,smoothstep(.15,.94,q.y)*.88+.09);
    float2 sun=p-float2(-.42+.15*fmod(_Chapter,3)-.009*cam.x,.21+.055*sin(_Chapter*2));
    if(_Chapter>=9 && _Chapter<=18){
        float dusk=(_Chapter==10 || _Chapter==13) ? 1-fmod(_Chapter,2) : fmod(_Chapter,2);
        sun=p-float2(lerp(.22,-.22,dusk)-.003*cam.x,.23+.055*cos(_Chapter));
    }
    if(_Chapter==0) sun+=float2(.146,-.094);
    if(_Chapter==5) sun+=float2(.25,-.09);
    float radius=.126+.022*cos(_Chapter);
    float d=length(sun);
    float angle=atan2(sun.y,sun.x+.000001);
    float ray=step(.79,frac(angle*3.1831+.025*_Chapter));
    if(_Chapter==0 || _Chapter==5 || _Chapter==7) {
       float ring=abs(frac(d*12)-.5);
       c=lerp(c,milk,.82*step(ring,.035));
       if(_Chapter==7 && abs(length(float2(sun.x,sun.y*2.6+sun.x))-.26)<.004) c=lerp(c,tone,.45);
    }
    else if(_Chapter==3 || _Chapter==8) {
       float bar=frac((p.y-.32*p.x)*24);
       c=lerp(c,milk,.55*step(bar,.16)*smoothstep(.15,.62,d));
    } else c=lerp(c,milk,ray*.6*smoothstep(.1,.45,d));
    c=lerp(c,tone,.19*dots(grid,.05+.24*saturate((q.y-.55)*2.5))*smoothstep(.45,.85,q.y));
    if(d<radius+.009) c=lerp(c,milk,.78);
    if(d<radius) c=lerp(milk,scarlet,.31+.18*dots(grid,.29));
    // Offset horizontal strokes cut into the sky disc like screen-printed clouds.
    for(int j=0;j<4;j++){
        float2 t=float2(frac((p.x+cam.x*.013)*.68+.26*j+_Chapter*.13)-.5,p.y-.105-.073*j);
        t.x-=t.y*1.4;
        float stroke=max(box(t,float2(.129,.005)),box(t-float2(.062,.016),float2(.093,.002)));
        c=lerp(c,milk,.93*stroke);
    }
    // Independent parallax layers in both split-screen cameras.
    UNITY_BRANCH if(_Chapter>=9 && _Chapter<=18){
        c=district(c,p,cam,hue,grid,_Chapter);
    }else{
    if(_Chapter==4 || _Chapter==0){
        float z=p.x+.027*cam.x;
        float ridge=.108-abs(frac(z*1.7)-.5)*.39+.035*sin(z*24);
        if(p.y<ridge) c=lerp(c,tone,.15+.09*dots(grid,.25));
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
    c=lerp(c,lerp(milk,hue,.74)*.91,back*(.95-.37*panes));
    town=float2(p.x*7+cam.x*.42,(p.y+.30)*8+cam.y*.29);
    float front=city(town,41+_Chapter*3,panes);
    c=lerp(c,lerp(hue,black,.25),front*(.95-.27*panes));
    c=lerp(c,tone,.23*front*dots(grid,.21));
    }
    // A red corner, ink separator and tapered speed lines.
    float cut=q.x+.29*q.y+.028*sin(_Chapter*2)-(_Chapter==8?.094:0);
    if(cut>1.10) {
        float3 red=lerp(scarlet,black,.24*dots(grid*.73,.28));
        c=cut<1.111 ? black : cut<1.118 ? milk : red;
    }
    float slash=q.x+.61*q.y;
    if(q.x>.57 && q.y>.78 && abs(slash-1.49)<.007*saturate((q.y-.78)*6)) c=black;
    if(q.x>.57 && q.y>.84 && abs(slash-1.51)<.004) c=milk;
    if(q.y<.10+.025*q.x+.008*sin(q.x*17)){
       c=black+float3(.047,.042,.048)*step(.6,frac((p.x+p.y)*21));
    }
    return float4(GammaToLinearSpace(c),1);
 }
 float4 frag(v2f i):SV_Target{
    if(_Kind<.5)return sky(i.world);
    float2 uv=i.local;
    float2 w=i.world;
    float3 col=black;
    if(_Kind<1.5){
        float t=1-uv.y;
        float stripe=frac((w.x-w.y*.58)*1.85);
        col+=.044*step(.53,stripe);
        if(t<.18)col=black;
        if(t>.065 && t<.128)col=milk;
        if(t>.22 && t<.69)col+=.125*dots(w*8,.28);
        if(t>.84)col=scarlet;
        if(t>.94)col=black;
        if(uv.x>.997 || uv.x<.003) col=black;
    }else if(_Kind<2.5){
        float stripe=frac((w.y-w.x*.72)*1.65);
        if(abs(uv.x-.5)<.365) col=stripe>.48?scarlet:milk;
    }else{
        float stripe=frac((w.x+w.y*.65)*1.32);
        col=lerp(scarlet,black,.25*dots(w*7,.3));
        if(uv.y>.88)col=stripe>.52?black:scarlet;
        if(uv.y>.977)col=black;
    }
    return float4(GammaToLinearSpace(col),1);
 }
 ENDCG
 }
 }
}