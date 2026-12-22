// City print plates. Distances are measured from the local top-left corner
// so patterns travel with lifts without changing the sprite or its collider.
float deckBar(float d,float halfWidth,float aa){
    return 1-smoothstep(halfWidth-aa,halfWidth+aa,abs(d));
}
float deckBox(float2 p,float2 r,float aa){
    return 1-smoothstep(-aa,aa,max(abs(p.x)-r.x,abs(p.y)-r.y));
}
float deckCell(float value,float size){
    return (frac(value/size)-.5)*size;
}
float3 deckPaint(float3 c,float3 paint,float mask){
    return lerp(c,paint,saturate(mask));
}
float3 deckBolt(float3 c,float2 p,float aa){
    float d=length(p);
    c=deckPaint(c,black,deckBar(d,.059,aa));
    return deckPaint(c,milk,deckBar(length(p+float2(.007,.011)),.027,aa)*.88);
}

float3 roofInk(float2 p,float w,float aa,float screenTone){
    float x=p.x, y=p.y;
    float bay=w/max(1,floor(w/3.35+.5));
    float b=deckCell(x,bay);
    float row=deckCell(y,.72);
    float3 brick=float3(.56,.225,.19);
    float3 c=brick*(.96-.18*screenTone);
    float seam=deckBar(deckCell(x+.19*floor(y/.17),.39),.012,aa);
    c=deckPaint(c,black,.48*max(deckBar(deckCell(y+.085,.17),.012,aa),seam));
    // Stone lintels, brick piers, deep window reveals and air grilles.
    float glass=deckCell(b+.31,.62);
    float2 win=float2(glass,row);
    if(abs(b)<bay*.5-.31){
        c=deckPaint(c,black,deckBox(win,float2(.26,.305),aa));
        float3 skyGlass=lerp(float3(.20,.34,.46),float3(1,.73,.34),step(.67,hash(floor(b/.62)+floor(x/bay)*5)));
        float shine=deckBar(glass+row*.54+.04,.048,aa);
        c=deckPaint(c,skyGlass+.14*shine,deckBox(win,float2(.19,.24),aa));
        c=deckPaint(c,black,deckBox(win+float2(0,.075),float2(.217,.02),aa));
        c=deckPaint(c,milk,deckBox(win-float2(0,.269),float2(.258,.02),aa)*.72);
    }
    if(abs(b)<.334){
        c=deckPaint(c,black,deckBox(float2(b,row),float2(.33,.265),aa));
        c=deckPaint(c,float3(.44,.47,.50),deckBox(float2(b,row),float2(.266,.19),aa)*deckBar(deckCell(row,.09),.018,aa));
    }
    c=deckPaint(c,float3(.88,.63,.43),deckBar(row-.326,.028,aa));
    return c;
}

float3 containerInk(float2 p,float2 extent,float aa,float screenTone){
    float2 n=max(1,floor(extent/float2(4.4,1.56)+.5));
    float2 size=extent/n;
    float2 cell=floor(p/size);
    float2 q=p-cell*size;
    float2 edge=min(q,size-q);
    float pick=fmod(cell.x+2*cell.y+floor(extent.x),3);
    float3 paint=pick<1?float3(.81,.205,.145):pick<2?float3(.045,.46,.51):float3(.20,.34,.615);
    float rib=frac(q.x/.228);
    float3 c=paint*(.86+.13*step(.33,rib)-.28*step(.78,rib)-.13*screenTone);
    c+=.19*deckBar(rib-.33,.053,aa*3.4);
    if(edge.x<.47){
        c=paint*.77;
        c=deckPaint(c,black,deckBar(edge.x-.326,.06,aa));
        c=deckPaint(c,milk,deckBar(edge.x-.31,.019,aa)*.89);
        c=deckPaint(c,black,deckBox(float2(edge.x-.32,edge.y-.24),float2(.088,.031),aa));
    }
    if(min(edge.x,edge.y)<.102)c=paint*.86;
    c=deckPaint(c,black,deckBar(min(edge.x,edge.y),.036,aa));
    c=deckPaint(c,black,deckBox(edge-float2(.114,.112),float2(.1,.08),aa));
    c=deckPaint(c,milk,deckBox(edge-float2(.114,.112),float2(.047,.028),aa)*.72);
    float2 label=q-float2(.79,.285);
    c=deckPaint(c,milk,deckBox(label,float2(.235,.115),aa));
    c=deckPaint(c,black,deckBox(label,float2(.192,.075),aa)*step(.4,frac(label.x*14)));
    float2 tape=q-float2(size.x-.84,.23);
    c=deckPaint(c,lerp(black,float3(1,.78,.23),step(.5,frac((q.x+q.y)*5))),deckBox(tape,float2(.33,.073),aa));
    return c;
}

float3 districtDeck(float2 uv,float2 extent,float chapter){
    float id=chapter-8;
    float2 p=float2(uv.x,1-uv.y)*extent;
    float2 edge=min(p,extent-p);
    float aa=clamp(fwidth(p.x)*.59,.005,.026);
    float top=min(.17,extent.y*.24);
    float foot=min(.105,extent.y*.16);
    float2 area=float2(extent.x,max(.1,extent.y-top-foot));
    p.y-=top;
    float screenTone=dots(p*9,.255);
    float x=p.x;
    float h=area.y/max(1,floor(area.y/.75+.5));
    float y=deckCell(p.y,h);
    float t=y/h;
    float3 c=black;
    float3 lip=milk;
    float3 stripe=scarlet;
    float3 gold=float3(1,.69,.185);
    float3 steel=float3(.20,.32,.43);
    float3 cyan=float3(.24,.82,.87);

    UNITY_BRANCH if(id==1){
        c=roofInk(float2(x,p.y*.72/h),area.x,aa,screenTone);
        lip=float3(1,.865,.63);
        stripe=float3(.69,.29,.20);
    }else if(id==2){
        c=containerInk(p,area,aa,screenTone);
        lip=gold;
        stripe=steel;
    }else if(id==3){
        // Old town: carved stone voussoirs over dark arched windows.
        float bx=deckCell(x,.94);
        float arch=length(float2(bx,min(.0,y-.12)));
        c=float3(.535,.32,.395)*(.92-.14*screenTone);
        float joint=max(deckBar(deckCell(x+floor(p.y/.19)*.25,.49),.013,aa),deckBar(deckCell(y,.19),.014,aa));
        c*=1-.27*joint;
        c=deckPaint(c,black,deckBar(arch,.386,aa));
        c=deckPaint(c,float3(.985,.737,.472),deckBar(arch-.309,.042,aa));
        c=deckPaint(c,float3(.92,.443,.22),deckBar(arch,.205,aa));
        c=deckPaint(c,black,deckBar(arch,.245,aa)*max(deckBar(bx,.024,aa),deckBar(y-.084,.028,aa)));
        c=deckPaint(c,milk,deckBox(float2(bx,y+.2),float2(.061,.059),aa));
        lip=float3(1,.795,.49);stripe=float3(.51,.19,.26);
    }else if(id==4){
        // Painted steel bridge girder with crossed braces and rivets.
        float a=deckCell(x,1.24);
        float brace=abs(abs(a)*.88-abs(t));
        c=float3(.075,.16,.216)+.038*screenTone;
        c=deckPaint(c,float3(.135,.57,.59),deckBar(brace,.098,aa));
        c=deckPaint(c,cyan,deckBar(brace-.064,.02,aa));
        c=deckPaint(c,black,deckBar(abs(a)-.62,.133,aa));
        c=deckPaint(c,steel,deckBar(abs(a)-.62,.093,aa));
        c=deckBolt(c,float2(abs(a)-.62,abs(y)-h*.29),aa);
        lip=gold;stripe=cyan;
    }else if(id==5){
        // Fairground marquee with alternating bulbs and pennants.
        float a=deckCell(x,.51);
        float r=length(float2(a,y));
        c=lerp(float3(.48,.08,.23),scarlet,step(.5,frac((x+y*.65)*2)));
        c=deckPaint(c,black,deckBar(y,h*.365,aa));
        c=deckPaint(c,gold,deckBar(r,min(.15,h*.28),aa));
        c=deckPaint(c,milk,deckBar(r,min(.1,h*.18),aa));
        lip=milk;stripe=gold;
    }else if(id==6){
        // Broadcast station: perforated equipment racks and a warm signal trace.
        float a=deckCell(x,2.56);
        c=float3(.20,.159,.286)+.04*screenTone;
        c=deckPaint(c,black,deckBox(float2(a,t),float2(1.19,.38),aa));
        float graph=abs(sin(a*6.1359))*.26+.055;
        c=deckPaint(c,lerp(scarlet,gold,step(.17,abs(t))),step(abs(a),.74)*step(abs(t),graph)*deckBar(deckCell(a,.135),.037,aa));
        c=deckPaint(c,steel,deckBox(float2(abs(a)-.98,t),float2(.148,.31),aa)*deckBar(deckCell(y,.104),.027,aa));
        c=deckBolt(c,float2(abs(a)-1.28,y),aa);
        lip=float3(1,.55,.32);stripe=scarlet;
    }else if(id==7){
        // Cable station: varnished boards, iron straps and timber braces.
        float a=deckCell(x,1.66);
        float plank=frac(p.y/.185);
        c=lerp(float3(.43,.203,.124),float3(.73,.43,.20),plank);
        c*=.76+.24*step(.14,plank);
        c=deckPaint(c,black,deckBar(abs(a)*.65-t,.075,aa)*.66);
        c=deckPaint(c,black,deckBar(a,.145,aa));
        c=deckPaint(c,float3(.11,.39,.334),deckBar(a,.103,aa));
        c=deckBolt(c,float2(a,abs(y)-h*.26),aa);
        lip=float3(.77,.98,.69);stripe=float3(.14,.52,.398);
    }else if(id==8){
        // Observatory: orbital tracery, four-point stars and brass portholes.
        float a=deckCell(x,1.72);
        float r=length(float2(a,y));
        c=float3(.137,.117,.32)+screenTone*.068;
        c=deckPaint(c,float3(.64,.54,.89),deckBar(y-.15*sin(x*3.653),.016,aa));
        c=deckPaint(c,black,deckBar(r,.29,aa));
        c=deckPaint(c,gold,deckBar(r-.206,.025,aa));
        c=deckPaint(c,float3(.31,.56,.83),deckBar(r,.16,aa));
        c=deckPaint(c,milk,deckBar(length(float2(a+.046,y+.056)),.043,aa));
        float2 star=abs(float2(abs(a)-.67,y));
        c=deckPaint(c,milk,step(sqrt(star.x)+sqrt(star.y*.7),.36));
        lip=float3(.78,.77,1);stripe=gold;
    }else if(id==9){
        // Metro viaduct: alternating inspection bays and warning chevrons.
        float a=deckCell(x,2.18);
        c=steel*(.94-.18*screenTone);
        c=deckPaint(c,black,deckBox(float2(a,t),float2(.93,.36),aa));
        float vents=deckBar(deckCell(x,.185),.04,aa);
        c=deckPaint(c,float3(.37,.52,.59),vents*deckBox(float2(a,t),float2(.805,.24),aa));
        float tape=step(.5,frac((x+abs(y)*.84)*3.1));
        c=deckPaint(c,lerp(black,gold,tape),step(.317,abs(t)));
        c=deckBolt(c,float2(abs(a)-1.09,y),aa);
        lip=gold;stripe=scarlet;
    }else{
        // Finale: stepped gilded sunbursts and crimson enamel.
        float a=abs(deckCell(x,1.86));
        c=lerp(black,float3(.58,.075,.18),.35+.52*step(.46,frac((a-y)*4.5))-.11*screenTone);
        c=deckPaint(c,black,step(a,.83-abs(t)*.42));
        c=deckPaint(c,gold,deckBar(a+.42*abs(t)-.76,.031,aa));
        float wing=.34-.096*floor(a*8.15);
        c=deckPaint(c,gold,step(abs(t),wing)*step(.36,frac(a*8.15)));
        c=deckPaint(c,scarlet,deckBar(a+abs(y)*.68,.151,aa));
        c=deckPaint(c,milk,deckBar(a+abs(y)*.68,.072,aa));
        lip=gold;stripe=float3(.92,.11,.26);
    }
    // Keep the exact walkable edge in solid black above a narrow enamel strip.
    if(p.y<0)c=lerp(black,lip,deckBar(p.y+top*.49,top*.19,aa));
    if(edge.y<foot && p.y>0)c=lerp(black,stripe,deckBar(edge.y-foot*.68,foot*.24,aa));
    c=deckPaint(c,black,deckBar(edge.x,.046,aa));
    return c;
}
