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

// Distances below use screen heights, including the artwork on the wall.
float inkBar(float2 v,float2 extent)
{
    float2 d=abs(v)-extent;
    return revSmoothstep(.0016,-.0016,max(d.x,d.y));
}

float3 throwUp(float3 c,float2 v,float3 dye,float radius)
{
    v.x-=.22*v.y;
    float2 d=float2(v.x,max(0,abs(v.y)-.041));
    float rim=length(d)-radius;
    c=lerp(c,black,revSmoothstep(.021,.017,rim));
    c=lerp(c,dye*(.73+.27*smoothstep(-.14,.04,v.y)),revSmoothstep(.002,-.002,rim));
    float arc=abs(length(v-float2(0,.041))-radius+.022);
    float gloss=revSmoothstep(.008,.004,arc)*smoothstep(.045,.09,v.y-v.x)*step(v.x,.012);
    float hole=length(float2(v.x,max(0,abs(v.y)-.019)));
    return lerp(lerp(c,black,revSmoothstep(.019,.014,hole)),milk,gloss);
}

float3 pasteSheet(float3 c,float2 v,float2 size,float tilt,float3 paper,float3 dye)
{
    v+=tilt*float2(v.y,-v.x);
    float fold=size.x+size.y-v.x+v.y;
    c=lerp(c,black,.85*inkBar(v-float2(.011,-.014),size));
    float2 uv=v/size;
    float slash=uv.y-.66*uv.x;
    float mark=max(step(length(uv+float2(.24,-.24)),.46),step(abs(slash+.31),.17));
    float3 art=lerp(paper,dye,mark);
    art=lerp(art,black,max(step(abs(slash+.59),.047),inkBar(uv-float2(.34,.79),float2(.48,.065))));
    return lerp(c,fold<.078?paper*.56:art,inkBar(v,size)*step(.039,fold));
}

float3 wallMural(float2 pt,float grain)
{
    float3 cyan=float3(25,211,230)/255., yellow=_Accent2.rgb;
    float3 wall=lerp(float3(21,19,31),float3(32,29,45),saturate(1+pt.y*2))/255.;
    float2 brick=pt*float2(7,18);
    brick.x+=frac(.5*floor(brick.y));
    float2 b=floor(brick);
    float chip=hash21(float2(floor((b.x+b.y*.4)/4),floor(b.y/3)));
    float exposed=step(.78,chip)*step(.21,hash21(b))*step(.046,min(frac(brick.x),frac(brick.y)));
    wall+=float3(.18,.055,.032)*exposed-.041*step(.991,frac(pt.x*1.54));
    float unit=pt.x/1.45+.5;
    float id=floor(unit), r=hash21(float2(id,17));
    float2 v=float2((frac(unit)-.5)*1.45,(pt.y+.303)*1.23);
    v.y+=(r-.5)*.057*v.x;
    float3 c=wall;
    // Shuffle each group of three while keeping all three motifs in view on a long pan.
    float kind=frac((id+floor(3*hash21(float2(floor(id/3),2))))/3+.12);
    UNITY_BRANCH if(kind<.333){
        float drops=paintDrop((v.x+1)*34,(-v.y-.133)*34,4.2,.042);
        c=lerp(c,lerp(milk,cyan,step(.4,frac(v.x*3))),drops*step(abs(v.x),.459));
        c=throwUp(c,v+float2(.389,.015),scarlet,.154);
        c=throwUp(c,v+float2(.135,-.02),cyan,.149);
        c=throwUp(c,v-float2(.115,-.027),yellow,.134);
        c=throwUp(c,v-float2(.354,.018),scarlet,.147);
    } else UNITY_BRANCH if(kind<.666){
        v+=float2(.012*(grain-.5),.009*(grain-.5));
        float2 a=v+float2(.393,.004);
        a.y-=.21*a.x;
        float crown=max(abs(a.x)-.168-.24*a.y,max(-.083-a.y,a.y-.146+1.23*min(abs(a.x),abs(abs(a.x)-.20))));
        crown=min(crown,max(abs(a.x)-.142,abs(a.y+.119)-.015));
        float2 z=v+float2(.044,0);
        z.x-=z.y*.62;
        float bolt=max(abs(z.y)-.191,abs(z.x+.039*sign(z.y))-.086+.32*abs(z.y));
        float2 s=abs(v-float2(.213,.043));
        float star=min(max(s.x,s.y)+3*min(s.x,s.y),1.02*(s.x+s.y+3*abs(s.x-s.y)))-.125;
        float2 t=v-float2(.467,-.041);
        t.y-=.5*t.x;
        float arrow=min(max(abs(t.x)-.136,abs(t.y)-.032),max(abs(t.x-.075)-.071,abs(t.y)+t.x-.155));
        float d=min(min(crown,bolt),min(star,arrow));
        float3 dye=d==crown?yellow:d==bolt?milk:d==star?cyan:yellow;
        c=lerp(c,dye,.29*revSmoothstep(.066,0,d));
        c=lerp(c,dye,revSmoothstep(.006,-.005,d));
    } else {
        c=pasteSheet(c,v+float2(.342,.009),float2(.211,.153),-.158,milk,scarlet);
        c=pasteSheet(c,v-float2(.012,.02),float2(.187,.18),.123,yellow,black);
        c=pasteSheet(c,v-float2(.338,-.033),float2(.197,.124),-.07,scarlet,cyan);
    }
    return lerp(wall,c,.62+.11*grain)+.026*(grain-.5);
}

float3 styleGraffitiWallSky(float2 p,float2 fullQ,bool isInset,float viewportHeight,float scroll,float drive)
{
    float wx=p.x+.30*scroll;
    float slab=wx/1.3+.31;
    float wallTop=-.08+.12*hash21(float2(floor(slab),3));
    float height=p.y-wallTop;
    float3 yellow=_Accent2.rgb;
    float3 result=0;
    UNITY_BRANCH if(height<=0){
        float grain=hash21(floor(float2(wx,p.y)*440));
        float3 c=wallMural(float2(wx,p.y),grain);
        if(height>-.039) c=height<-.031?black:float3(.46,.44,.49)+.065*grain+.26*step(-.011,height);
        float spill=abs(frac(wx*1.39+.18)-.5);
        float run=paintDrop(wx*49,-height*49,7.8,.05);
        float cover=revSmoothstep(.146,.093,spill+.028*grain);
        result=lerp(c,lerp(scarlet,yellow,step(.5,frac(wx*.695+.09))),cover*max(run,revSmoothstep(.022,.005,-height+.009*grain))*.85);
    }
    else {
        float3 c=lerp(float3(232,224,206),float3(255,249,229),saturate(p.y*2))/255.;
        UNITY_BRANCH if(!isInset && fullQ.y>.61){
            float2 edge=float2(min(fullQ.x,1-fullQ.x),1-fullQ.y);
            float2 radial=edge*float2(2.46,3.9);
            float mist=1-dot(radial,radial)+.87*(fastFbm2(fullQ*float2(13,9))-.5);
            float dust=hash21(floor(fullQ*float2(860,480)));
            float reach=(10+3*drive)*min(1,1.43*viewportHeight);
            float drips=paintDrop(fullQ.x*72,edge.y*40,reach,.026);
            float cover=max(smoothstep(.04,.82,mist),drips*revSmoothstep(.39,.19,edge.x));
            cover=max(cover,step(.966,dust)*smoothstep(-.5,.25,mist));
            c=lerp(c,lerp(scarlet,yellow,smoothstep(.42,.58,fullQ.x)),cover);
        }
        float u=(p.x+.14*scroll)*2.64+.28;
        float h=hash21(float2(floor(u),13));
        float x=(frac(u)-.5)/2.64, y=p.y-.053-.098*h;
        float3 steel=float3(.35,.32,.33);
        float panes=inkBar(frac(float2(x*19,y*13))-.5,float2(.276,.31));
        if(y<0) c=lerp(float3(.74,.69,.65)-.16*h,steel,.35*panes+.32*step(-.012,y));
        else {
            float leg=abs(x);
            float brace=step(min(abs(leg-.061),abs(leg-abs(.061-y*1.7))),.0035)*step(y,.072);
            float mode=frac((floor(u)+1)/3+.12);
            if(mode<.333){
                float tank=inkBar(float2(x,y-.123),float2(.079,.061));
                c=lerp(c,steel,brace);
                c=lerp(c,float3(.55,.405,.34)+.092*frac(x*56)-.13*step(.89,frac(y*25)),tank);
                if(leg<.094 && y>.178 && y<.233-.54*leg) c=steel;
            } else if(mode<.666){
                c=lerp(c,steel,brace);
                float2 ad=float2(x,y-.125-(.21*h-.105)*x);
                c=lerp(c,steel,inkBar(ad,float2(.156,.078)));
                c=lerp(c,milk,inkBar(ad,float2(.151,.073)));
                float tag=frac((ad.x-.68*ad.y)*(4+3*h)+.16*step(0,ad.y)+h);
                float3 dye=tag<.37?scarlet:tag<.7?float3(.09,.78,.88):yellow;
                c=lerp(c,dye,.89*inkBar(ad,float2(.139,.061)));
            } else {
                float stack=inkBar(float2(x+.102,y),float2(.024,.144));
                stack=max(stack,inkBar(float2(x+.102,y-.138),float2(.03,.009)));
                float vent=max(inkBar(float2(x-.084,y),float2(.015,.086)),inkBar(float2(x-.101,y-.085),float2(.031,.016)));
                c=lerp(c,steel,max(stack,vent));
                if(abs(x)<.06 && y<.053) c=.56+.12*step(.46,frac(x*158));
            }
        }
        float lx=frac((p.x+.20*scroll)*.71+.12)-.5;
        float sag=lx*lx-.25;
        float wire=min(abs(p.y-.414-.46*sag),abs(p.y-.389-.59*sag));
        float post=.5-abs(lx);
        float pole=max(step(post,.005)*step(p.y,.446),inkBar(float2(post,p.y-.405),float2(.045,.006)));
        c=lerp(c,black,max(pole,revSmoothstep(.0027,.0004,wire)));
        float fence=.116+.048*step(.5,frac(floor(slab)*.5));
        float2 mesh=abs(frac((wx+float2(height,-height))*25)-.5);
        float net=revSmoothstep(.048,.006,min(mesh.x,mesh.y));
        float rail=max(step(abs(height-fence),.0035),step(.489,abs(frac(slab*4)-.5)));
        result=lerp(c,black,step(height,fence+.0035)*max(.48*net,.81*rail));
    }
    return result;
}

// Two scales of pigment pulled down from a wet edge, in the source's scroll frame.
float wetPull(float x,float down,float emo)
{
    float column=x*17;
    float reach=(.074+.156*emo)*(.35+.65*hash21(float2(floor(column),6)));
    float broad=revSmoothstep(.5,.025,abs(frac(column)-.5))*revSmoothstep(reach+.042,0,down)*smoothstep(-.047,0,down);
    float fine=paintDrop(x*48,down*48,5.4+6.8*emo,.175);
    return max(broad,.81*fine);
}

float3 styleWatercolorNycSky(float2 p,float2 q,float scroll,float drive)
{
    float emo=saturate(drive*1.15);
    float3 paper=float3(255,246,234)/255.;
    float3 rose=lerp(float3(255,102,164),float3(255,61,156),emo)/255.;
    float3 violet=lerp(float3(136,120,234),float3(142,98,245),emo)/255.;
    float3 gold=lerp(float3(255,229,204),float3(255,198,126),emo)/255.;
    float3 lake=lerp(float3(86,212,204)/255.,violet,emo);
    float wx=p.x+.28*scroll, farX=p.x+.12*scroll;
    float cloud=valueNoise(float2(farX*3.1,p.y*4.7));
    float brush=valueNoise(float2(farX*32,p.y*3.2));
    float wash=valueNoise(float2(wx*26,p.y*2.4));
    float fiber=hash21(floor(p*570))-.5;
    float2 halo=float2(p.x*1.18,(p.y-.194)*2.14);
    float glow=revSmoothstep(1.08,.015,dot(halo,halo)+.45*(cloud-.5));
    float3 skyDye=lerp(float3(107,224,214),float3(255,122,180),smoothstep(-.46,.29,p.x+.65*(cloud-.5)))/255.;
    skyDye=lerp(skyDye,float3(165,146,245)/255.,.67*smoothstep(.52,.93,cloud));
    skyDye=lerp(skyDye,lerp(violet,rose,smoothstep(.13,.59,cloud+.24*p.x)),emo);
    float3 c=lerp(paper,skyDye,.46+.29*cloud+.25*emo);
    c=lerp(c,lerp(gold,paper,glow*(.97-.77*emo)),glow);

    // Soft setbacks and a light-catching cornice. Fade to transparent at cell boundaries.
    float y=q.y+.033*(brush-.5)+.004*fiber;
    float u=farX*5.2;
    float h=hash21(float2(floor(u),4));
    float dx=abs(frac(u)-.5)/5.2;
    float roof=.486+.253*h+.059*revSmoothstep(.064,.03,dx)+.108*revSmoothstep(.026,0,dx)*step(.62,h);
    float body=revSmoothstep(.018,-.012,dx-.066+.018*(brush-.5));
    float tower=body*revSmoothstep(.018,-.019,y-roof);
    float3 tint=lerp(lerp(lake,violet,h),lerp(rose,gold,.46*h),smoothstep(.32,roof,y+.12*(brush-.5)));
    float streak=revSmoothstep(.44,.12,abs(frac(farX*35)-.5))*smoothstep(.38,.78,brush);
    tint=lerp(tint,paper,.46*revSmoothstep(.041,0,abs(y-roof))+.32*streak);
    float fall=wetPull(farX,.47-y,emo);
    c=lerp(c,tint,tower*(.39+.21*brush+.19*emo)*max(smoothstep(.34,.47,y),fall));
    c=lerp(c,gold,.34*revSmoothstep(.19,.01,abs(y-.385)));

    UNITY_BRANCH if(q.y<.69){
        // One variable split per pair keeps neighbouring blocks contiguous without a search.
        float pairId=floor(wx+.24), localX=frac(wx+.24);
        float split=.39+.22*hash21(float2(pairId,9));
        float right=step(split,localX);
        float width=lerp(split,1-split,right);
        float x=localX-right*split-.5*width;
        float id=pairId*2+right;
        float r=hash21(float2(id,3)), mixHue=hash21(float2(id,12));
        y=q.y+.036*(wash-.5)+.003*fiber;
        float top=.402+.223*r;
        float side=revSmoothstep(.015,-.015,abs(x)-.5*width+.026+.034*frac(17*r)+.019*(wash-.5));
        float wall=side*revSmoothstep(.018,-.017,y-top);
        float3 dye=lerp(lake,rose,smoothstep(.18,.81,mixHue+.16*emo));
        float3 baseDye=lerp(violet,dye,.28+.62*wash);
        float3 facade=lerp(baseDye,lerp(rose,gold,mixHue*.74),smoothstep(.19,top,y+.146*(wash-.5)));
        float windowLight=revSmoothstep(.42,.08,abs(frac(wx*18)-.5))*smoothstep(.42,.78,wash);
        facade=lerp(facade,paper,.52*windowLight+.53*revSmoothstep(.036,0,abs(y-top)));
        float shop=1-abs(right-step(.5,hash21(float2(pairId,23))));
        float hem=.258+.052*mixHue;
        float span=revSmoothstep(.016,-.014,abs(x)-.37*width);
        float glass=shop*span*smoothstep(.127,.21,y)*revSmoothstep(hem+.016,hem-.014,y);
        facade=lerp(facade,lerp(gold,paper,wash),glass*.82);
        float foot=.18+.055*frac(r*9);
        float melt=wetPull(wx,lerp(foot,hem,shop*span)-y,emo);
        c=lerp(c,facade,wall*(.58+.21*wash+.2*emo)*smoothstep(.078,foot+.054,y));
        float2 arch=float2(x/(.388*width),(y-hem)*9.6);
        float canopy=shop*revSmoothstep(1.18,.79,dot(arch,arch))*smoothstep(-.018,.01,y-hem);
        float stripe=smoothstep(.092,.418,abs(frac(x*24)-.5));
        c=lerp(c,lerp(dye,paper,.72*stripe),canopy*.94);
        c=lerp(c,lerp(dye,rose,emo),side*melt*(.48+.44*emo));

        float3 hardware=lerp(violet,lake,.31)*.65;
        float ground=smoothstep(.123,.176,q.y);
        float2 s=float2(x+.25*width+.004*(wash-.5),q.y-.39-.081*mixHue);
        float pole=revSmoothstep(.01,.001,abs(s.x))*ground;
        float prop=frac((id+floor(3*hash21(float2(floor(id/3),18))))/3+.12);
        if(prop<.333){
            float2 neck=s-float2(.099,0);
            float arc=revSmoothstep(.01,.001,abs(length(neck)-.099))*revSmoothstep(.005,0,neck.x);
            c=lerp(c,hardware,.81*(s.y<0?pole:arc));
            float lamp=length(neck-float2(0,.096));
            c=lerp(c,gold,.74*revSmoothstep(.109,.003,lamp));
            c=lerp(c,paper,revSmoothstep(.027,.008,lamp));
        } else if(prop<.666){
            s.y+=.056;
            float housing=revSmoothstep(.009,-.004,max(abs(s.x)-.033,abs(s.y)-.046));
            c=lerp(c,hardware,.88*max(housing,pole*step(s.y,0)));
            float man=min(length(s-float2(0,.021))-.007,max(abs(s.x)-.004,abs(s.y-.004)-.011));
            man=min(man,max(abs(abs(s.x)+.55*s.y)-.003,abs(s.y+.016)-.011));
            man=min(man,max(abs(s.y+.58*abs(s.x)-.01)-.003,abs(s.x)-.017));
            c=lerp(c,paper,revSmoothstep(.004,-.001,man));
        } else if(mixHue>.52){
            float2 news=abs(float2(x-.067,q.y-.191));
            c=lerp(c,hardware,.68*revSmoothstep(.012,-.008,max(news.x-.041,news.y-.048)));
            c=lerp(c,gold,.69*revSmoothstep(.009,-.004,max(news.x-.027,abs(q.y-.21)-.011)));
        }
        float mirror=wash*.69+.31*brush;
        float3 reflection=lerp(lerp(lake,rose,smoothstep(.18,.82,mirror)),gold,.43*streak);
        reflection=lerp(reflection,paper,(.19+.37*cloud)*(1-.75*emo));
        c=lerp(c,reflection,revSmoothstep(.163,.055,q.y+.014*(wash-.5))*(1-.53*melt));
    }
    return c+.029*fiber;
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
        if(cut<.025) c=cut>.014?black:cut>0?float3(1,1,1):lerp(red,black,.42*dotsRed+.11*dust);

        // Two pasted letters on the left, one upright Z on the right.
        float side=step(.5,fullQ.x);
        float index=step(.169,e.x)*(1-side)+2*side;
        float2 a=float2((e.x-.135-.068*step(.5,index)*(1-side))*1.78,.093-e.y);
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
