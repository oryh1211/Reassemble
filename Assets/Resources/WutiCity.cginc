// Printed city districts. Coordinates are percentages of viewport height.
float band(float d,float w){return 1-smoothstep(w-.085,w+.085,abs(d));}
float stroke(float2 p,float2 a,float2 b,float w){
    float2 u=b-a;
    return band(length(p-a-u*saturate(dot(p-a,u)/dot(u,u))),w);
}
float rectInk(float2 p,float x,float y,float w,float h){
    return 1-smoothstep(-.08,.08,max(abs(p.x-x)-w,abs(p.y-y)-h));
}
float wrapCity(float v,float period){return (frac(v/period+.5)-.5)*period;}
float disc(float2 p,float r){return 1-smoothstep(r-.09,r+.09,length(p));}
float3 silhouette(float3 c,float3 ink,float alpha){
    return lerp(c,ink,saturate(alpha));
}

// Stepped crowns, vertical window strips and illuminated setbacks.
float3 deco(float3 c,float2 p,float3 ink,float3 paper,float hatch){
    float x=abs(p.x);
    float w=3.6+1.5*step(p.y,18)+1.6*step(p.y,12)+2*step(p.y,4);
    float roof=step(p.y,23-x*.84);
    float wall=step(x,w)*roof;
    float mast=rectInk(p,0,23,.26,6)+rectInk(p,0,22,.62,2.6);
    c=silhouette(c,ink,wall+mast+disc(p-float2(0,29),.55));
    float light=wall*step(x,w-.48)*step(p.y,22-x*.84);
    float panes=band(wrapCity(x,1.65),.32)*step(.2,frac(p.y*.54));
    return lerp(c,paper,light*(.18+.22*step(0,p.x)+.35*panes+.1*hatch));
}

float3 wheel(float3 c,float2 z,float3 ink,float3 paper,float r){
    float2 p=z/r;
    float d=length(p);
    float spokes=abs(frac(atan2(p.y,p.x+.0001)*2.54648+.5)-.5);
    float rim=band((d-1)*r,.32)+band((d-.88)*r,.16);
    float frame=stroke(float2(abs(z.x),z.y),float2(0,0),float2(.84*r,-2.5*r),.43);
    c=silhouette(c,ink,frame+rim+step(d,1)*step(spokes*d,.014)+disc(z,.105*r));
    c=silhouette(c,paper,disc(z,.045*r));
    float cab=length(float2((d-1)*r,spokes*.3927*r));
    c=silhouette(c,ink,band(cab,1.28));
    return silhouette(c,paper,band(cab,.78));
}

float3 crane(float3 c,float2 p,float3 ink){
    float truss=band(abs(p.x)-1.15,.24)*step(p.y,19)
        +band(abs(wrapCity(p.y,4.6))-1.15-p.x,.22)*step(abs(p.x),1.2)*step(p.y,18);
    truss+=rectInk(p,8,17,18,.22)+rectInk(p,8,18.3,18,.2)
        +rectInk(p,-7,16,2,1)+rectInk(p,2,15.6,1.7,1.35);
    truss+=stroke(p,float2(-10,18),float2(0,24),.2)+stroke(p,float2(0,24),float2(26,18),.19)
        +rectInk(p,0,21,.32,3)+rectInk(p,20,12,.11,5)+rectInk(p,20,6,3.2,1.35);
    return silhouette(c,ink,truss);
}

float3 bridge(float3 c,float2 p,float3 ink,float3 light){
    float x=wrapCity(p.x,56);
    float y=p.y;
    float curve=.019*x*x+1.5;
    float tower=abs(abs(x)-27);
    float cable=band(y-curve,.32)+band(wrapCity(x,3.5),.105)*step(-4,y)*step(y,curve);
    float beam=band(y+4.4,.8)+band(tower,.83)*step(y,20)+band(tower,1.28)*band(y-18,.9);
    c=silhouette(c,ink,cable+beam);
    return silhouette(c,light,band(y+4.2,.18)+band(tower,.25)*step(y,17));
}

float3 railway(float3 c,float2 p,float3 ink,float3 light,float motion){
    p.y-=.043*p.x;
    float x=wrapCity(p.x-motion,131);
    float y=p.y;
    float bay=wrapCity(p.x,18);
    float arch=stroke(float2(abs(bay),y),float2(0,-6),float2(4,0),.48);
    c=silhouette(c,ink,band(y,.75)+arch+band(bay,.86)*step(y,0));
    float car=step(abs(x),31.9)*rectInk(float2(wrapCity(x,16),y),0,2.9,7.83,2.05);
    float pane=band(wrapCity(x,2.65),.94)*band(y-3.42,.75);
    c=silhouette(c,ink,car);
    return silhouette(c,light,car*(pane*.9+band(y-1.8,.15)));
}

float3 broadcast(float3 c,float2 z,float3 ink,float3 light){
    float2 p=float2(abs(z.x),z.y);
    float w=1.05+.009*(p.y-20)*(p.y-20);
    float tower=band(p.x-w,.45)*step(p.y,20)+band(p.x,.32)*step(19,p.y)*step(p.y,32);
    tower+=band(p.x-w*abs(wrapCity(p.y*.27,2)),.22)*step(p.y,16);
    tower+=rectInk(p,0,16,4,1.6)+rectInk(p,0,24,1.9,1.1)+disc(p-float2(0,32),.6);
    c=silhouette(c,ink,tower);
    return silhouette(c,light,band(p.y-16.3,.45)*step(p.x,3.8)+band(p.y-24,.3)*step(p.x,1.7));
}

float3 clockTower(float3 c,float2 p,float3 ink,float3 light){
    float x=abs(p.x);
    float body=step(x,5.1)*step(p.y,18)+rectInk(p,0,18,6.1,.58)+rectInk(p,0,5,5.8,.65);
    body+=step(18,p.y)*step(p.y,27-1.5*x)+rectInk(p,0,27,.18,3);
    c=silhouette(c,ink,body);
    float2 dial=p-float2(0,11.5);
    c=silhouette(c,light,disc(dial,4.1)+band(x-2.7,.52)*step(x,4)*step(p.y,3.8));
    return silhouette(c,ink,stroke(dial,0,float2(-2,1.3),.28)+stroke(dial,0,float2(.8,3.4),.22)
        +band(length(dial)-3.55,.13)+disc(dial,.52));
}

float3 gondola(float3 c,float2 p,float3 ink,float3 light,float motion){
    float y=p.y-.24*p.x;
    float x=wrapCity(p.x+motion,36);
    float2 z=float2(x,y);
    c=silhouette(c,ink,band(y,.18)+band(y-1,.095)+rectInk(z,0,-2,.19,2)
        +rectInk(z,0,-6,3.9,2.6)+rectInk(z,0,-3.6,4.35,.32));
    return silhouette(c,light,rectInk(z,0,-5.52,3.35,1.25)*step(.18,abs(x)));
}
float3 dome(float3 c,float2 p,float3 ink,float3 light){
    float n=length(p);
    float2 tube=float2(.8*p.x+.6*p.y,-.6*p.x+.8*p.y);
    c=silhouette(c,ink,disc(p,10)+rectInk(p,0,-35,10,35)+rectInk(p,0,0,11,.65)
        +rectInk(tube,10,0,7,1.1)+rectInk(tube,17,0,.65,1.7));
    return silhouette(c,light,band(n-8.8,.26)*step(1,p.y)+rectInk(p,0,-2,10,.44)
        +rectInk(p,0,-5,9,1.45)*step(.3,abs(wrapCity(p.x,3)))+step(p.y,-8)*step(abs(p.x),8.9)*band(wrapCity(p.y,3),.24));
}

float3 airship(float3 c,float2 p,float3 ink,float3 light){
    p.y-=.08*p.x;
    float d=length(p*float2(.4,1));
    float tail=step(abs(p.x+8),1.9)*step(abs(p.y),2.1-.4*(p.x+6));
    c=silhouette(c,ink,band(d,3.65)+tail+rectInk(p,0,-3.7,3,1));
    c=silhouette(c,light,band(d,3.14));
    return silhouette(c,ink,stroke(p,float2(2.5,2),float2(-1.9,0),.51)+stroke(p,float2(-1.9,0),float2(1.8,0),.5)+stroke(p,float2(1.8,0),float2(-2.3,-2),.5));
}

// A second, closer row of varied facades; dark accents stay below the play area.
float3 rooftops(float3 c,float2 t,float3 ink,float3 paper,float seed,float hatch){
    float id=floor(t.x/13);
    float rand=hash(id+seed);
    float2 u=float2(wrapCity(t.x-6.5,13),t.y-rand*10);
    float x=abs(u.x);
    float roof=step(u.y,0)*step(x,6.45);
    if(rand<.25) roof+=step(x,6.44)*step(u.y,3.7-.58*x);
    else if(rand<.52) roof+=rectInk(u,0,1,4.2,.95)+rectInk(u,0,2.6,2.8,.76);
    else if(rand<.78) roof+=rectInk(u,-2,2.3,1.12,2.4)+rectInk(u,2,1.6,.7,1.9);
    else roof+=rectInk(u,0,2.3,3.9,1.5)+rectInk(u,0,1,2.6,1);
    float windows=band(wrapCity(u.x,2.32),.58)*band(wrapCity(u.y+2,3.4),.95)*step(x,5.8)*step(u.y,-.8);
    float face=step(0,u.x)*.12+windows*.32+.08*hatch+.22*band(u.y+.43,.21);
    return lerp(c,lerp(ink,paper,face),saturate(roof));
}

float3 district(float3 c,float2 p,float2 cam,float3 hue,float2 grid,float chapter){
    float id=chapter-8;
    float hatch=dots(grid,.235);
    float3 blue=float3(.095,.18,.31);
    float3 accent=(id==1||id==4||id==6||id==9) ? float3(.56,.18,.24) : float3(.16,.27,.51);
    float3 wash=lerp(milk,hue,.6);
    float3 ink=lerp(wash,accent,.52);
    float3 shade=lerp(wash,blue,.41);
    float motion=_Time.y;
    // Constrain vertical parallax so the horizon stays in view on elevated maps.
    float v=clamp((cam.y-2)*.83,-6,8);
    float2 z=p*100+float2(cam.x*1.24,v*.66);
    float2 left=float2(wrapCity(z.x+48,191),z.y);
    float2 right=float2(wrapCity(z.x-46,191),z.y);
    float panes;
    float2 town=float2(p.x*10+cam.x*.18,(p.y+.22+v*.006)*7.8);
    float farWall=city(town,18+chapter,panes);
    if(_Style>.5 && _Style<1.5) c=lerp(c,sprayBack(panes),farWall);
    else c=lerp(c,lerp(wash,blue,.16),farWall*(.96-.47*panes));
    // Keep structural silhouettes paler than the player, switches and platforms.
    UNITY_BRANCH if(id==1){
        c=deco(c,left+float2(10,9),shade,milk,hatch);
        c=deco(c,left,ink,milk,hatch);
        c=deco(c,right+float2(-9,12),shade,milk,hatch);
        c=railway(c,float2(z.x,z.y+3),ink,milk,motion*3.5);
    }else if(id==2){
        c=crane(c,left+float2(9,1),shade);
        c=crane(c,float2(-right.x+3,right.y-3),ink);
        c=crane(c,right+float2(-19,8),shade);
    }else if(id==3){
        c=clockTower(c,left,ink,milk);
        c=dome(c,right-float2(6,3),shade,milk);
        c=clockTower(c,(right+float2(9,9))*1.32,shade,milk);
    }else if(id==4){
        c=deco(c,right+float2(5,11),shade,milk,hatch);
        c=bridge(c,float2(z.x+12,z.y),ink,milk);
    }else if(id==5){
        c=broadcast(c,left+float2(0,2),shade,milk);
        c=wheel(c,right-float2(6,7),ink,milk,17);
        c=wheel(c,left+float2(19,1),shade,milk,9);
    }else if(id==6){
        c=broadcast(c,right-float2(1,2),ink,milk);
        c=airship(c,float2(wrapCity(z.x+42-motion*1.6,171),z.y-19),ink,milk);
        c=deco(c,left+float2(13,10),shade,milk,hatch);
        float r=length(right-float2(1,34));
        c=lerp(c,ink,.65*band(wrapCity(r,3.2),.19)*step(r,11)*step(2,r));
    }else if(id==7){
        float m=abs(wrapCity(z.x,64));
        c=lerp(c,shade,.46*step(z.y,16-.62*m+1.6*sin(.4*m)));
        c=broadcast(c,left+float2(6,9),ink,milk);
        c=gondola(c,float2(z.x,z.y-11),ink,milk,motion*1.55);
    }else if(id==8){
        c=dome(c,left-float2(0,10),ink,milk);
        c=dome(c,right+float2(0,1),shade,milk);
        c=dome(c,(right+float2(-17,3))*1.55,ink,milk);
        float orbit=length(float2(right.x*.42,right.y-21+right.x*.23));
        c=lerp(c,ink,.75*saturate(band(orbit-6,.2)+disc(right-float2(10,23),2)));
    }else if(id==9){
        c=crane(c,left-float2(0,1),ink);
        c=deco(c,right+float2(-12,4),shade,milk,hatch);
        c=railway(c,float2(-z.x,z.y-3),shade,milk,motion*4.2);
        c=railway(c,float2(z.x,z.y+7),ink,milk,motion*2.5);
    }else{
        c=deco(c,right+float2(11,5),shade,milk,hatch);
        c=deco(c,right*.76,ink,milk,hatch);
        c=deco(c,right+float2(-13,9),shade,milk,hatch);
        c=wheel(c,left-float2(0,9),ink,milk,14);
        c=airship(c,float2(wrapCity(z.x-6+motion*1.45,165),z.y-30),shade,milk);
    }
    // Rooftop water tanks, radio masts and industrial stacks at medium depth.
    float2 roofPos=float2(wrapCity(p.x*100+cam.x*2.65+id*16,65),p.y*100+v+10);
    float2 tank=float2(abs(roofPos.x),roofPos.y);
    float strut=band(tank.x-2.45,.25)*step(tank.y,0);
    float body=rectInk(tank,0,3.7,3.45,3.7)+step(7,tank.y)*step(tank.y,9-.45*tank.x)*step(tank.x,4.45);
    if(id==2 || id==6 || id==9){
        float2 stack=float2(wrapCity(roofPos.x,6),roofPos.y);
        float stacks=rectInk(roofPos,0,0,8,13)*step(abs(stack.x),1.05-.021*stack.y);
        c=lerp(c,shade,stacks);
        c=lerp(c,milk,stacks*.65*band(wrapCity(stack.y,3),.51));
    }else if(id==1 || id==3 || id==10){
        c=silhouette(c,shade,body+strut+rectInk(tank,0,0,4,.34));
        c=lerp(c,milk,.55*step(tank.x,3.4)*saturate(band(tank.y-1.4,.18)+band(tank.y-6,.18)));
    }
    float2 nearPos=float2(p.x*100+cam.x*3.7,p.y*100+22+v);
    c=rooftops(c,nearPos,lerp(wash,blue,.38),milk,34+id*5,hatch);
    float2 low=float2(p.x*100+cam.x*5.3,p.y*100+33+v);
    c=rooftops(c,low*1.12,lerp(wash,accent,.58),milk,73+id,hatch);
    // Folded ink shapes in the high sky.
    float2 birds=float2(wrapCity(p.x*100+cam.x*.7+id*39-motion*.78,116),p.y*100-32);
    for(int j=0;j<3;j++){
        float2 wing=birds+float2(5*j,j==1 ? -2.6 : j*1.45);
        wing.x=abs(wing.x);
        float feather=stroke(wing,0,float2(1.4,1.12),.21)+stroke(wing,float2(1.4,1.12),float2(2.3,.94),.14);
        c=silhouette(c,shade,feather*.89);
    }
    return lerp(c,milk,.06*hatch);
}
