// All patterns are attached to the original mesh coordinates. Their contrast is filtered at distance.
float waveHeight(float2 p,float t)
{
    return sin(dot(p,float2(.78,.39))-.84*t)*.044+
        sin(dot(p,float2(-.56,.99))+.71*t)*.033+
        sin(dot(p,float2(1.45,.32))+.43*t)*.013;
}
float caustic(float2 p,float t)
{
    float2 q=p*.88;
    q+=.54*float2(sin(p.y*.61+.3*t),cos(p.x*.71-.21*t));
    float2 curl=float2(sin(q.y*1.7+.39*t)+.48*sin(q.x*2.05-.51*t),
                       cos(q.x*1.43-.32*t)+.54*cos(q.y*1.84+.41*t));
    float net=abs(sin(q.x+curl.x+.19*t)+.72*cos(q.y+curl.y-.25*t)
        +.22*sin(2.2*q.x+1.65*q.y+.28*t));
    return 1-smoothstep(.018,.17+fwidth(net),net);
}

float3 quartzLight(float3 p,float3 normal,float3 eye,float3 mineral,float grit,float depth)
{
    float3 n=faceforward(normal,eye,normal);
    float3 key=normalize(float3(lerp(-.72,.37,_Space.w),.58,-.66));
    float glint=pow(saturate(dot(reflect(eye,n),key)),34);
    float edge=pow(1-saturate(dot(-eye,n)),3.3);
    float fracture=abs(frac(dot(p,float3(.92,.74,-.37))*1.45+.12*sin(3*p.y)+dot(n,eye)*.24)-.5);
    float inclusion=(1-smoothstep(.004,.028+fwidth(fracture),fracture))*.55;
    float pool=.32+.68*pow(.5+.5*sin(.52*p.z+.48*p.x-.3*p.y),3);
    float lamp=saturate(.35+.65*dot(n,key));
    float transmitted=saturate(.53+.40*dot(refract(eye,n,.65),float3(.64,-.66,.28)));
    return mineral*(.32+.67*lamp+transmitted*.64)*(.86+.16*grit)
        +pool*(float3(.68,.78,.83)*glint+float3(.42,.49,.54)*edge+inclusion*float3(.25,.23,.25));
}

float3 waterLight(float3 site,float3 loc,float3 normal,float band,float3 baseInk,float grain,bool shallow)
{
    float t=_Walk.y;
    float3 eye=normalize(loc);
    float depth=max(0,loc.z);
    float2 p=site.xz;
    float scattered=pow(.5+.5*cos(.26*p.x+.18*p.y+.43*sin(.36*p.y)),2);
    float slit=exp(-abs(p.x-.11*p.y+1.8)*.39);
    float sunPool=.18+.82*lerp(slit,scattered,saturate(_Space.w));
    float caustics=caustic(p,t)*sunPool*(1-smoothstep(12,45,depth));
    if(band==10){
        float2 e=float2(.16,0);
        float3 n=normalize(float3((waveHeight(p-e.xy,t)-waveHeight(p+e.xy,t))/.32,1,
                                  (waveHeight(p-e.yx,t)-waveHeight(p+e.yx,t))/.32));
        n+=float3(.027*sin(3*p.y+.74*t),0,.025*sin(3.5*p.x-.66*t))*(1-smoothstep(7,38,depth));
        float3 sun=normalize(float3(-.34,.43,.84));
        float sheen=pow(saturate(dot(reflect(eye,normalize(n)),sun)),88);
        if(shallow){
            float2 bed=p+.29*refract(eye,n,.75).xz;
            float ribs=sin(bed.x*9.1+1.6*sin(bed.y*.75)+bed.y*.88);
            float3 sand=float3(.53,.55,.40)+ribs*.025+grain*.073+caustic(bed,t)*sunPool*.092;
            float2 cell=floor(bed*3.5);
            float seed=frac(sin(dot(cell,float2(17.65,73.19)))*4271.31);
            float bead=length((frac(bed*3.5)-float2(.32+.28*seed,.51))*float2(1,1.66));
            sand-=float3(.17,.16,.11)*step(.89,seed)*(1-smoothstep(.042,.11+fwidth(bead),bead))*(1-smoothstep(3,16,depth));
            float fresnel=.12+.88*pow(1-saturate(-dot(eye,n)),3.8);
            return lerp(sand,float3(.64,.73,.75),fresnel)+sheen*float3(.55,.45,.29);
        }
        float window=smoothstep(.22,.91,eye.y);
        float bars=pow(.5+.5*sin(p.x*.93+p.y*1.28+3.2*waveHeight(p,t)+.49*t),5);
        float rippledWindow=.65*pow(saturate(dot(eye,normalize(float3(-.43,.45,.78)))),19);
        window=saturate(window+rippledWindow);
        return lerp(float3(.10,.33,.36),float3(.60,.84,.74),window*.95+bars*.16)
            +caustic(p*.63,t)*(.045+.15*window)+pow(saturate(dot(eye,sun)),18)*float3(.28,.28,.17);
    }
    float3 bottom=baseInk;
    float3 sunDir=normalize(float3(-.38,.82,.43));
    float diffuse=.51+.49*saturate(dot(normal,sunDir));
    float shaftWave=.5+.5*cos(.49*(site.x+.42*site.y)+.24*site.z+.59*sin(.45*site.z+.22*t));
    float shaft=pow(shaftWave,6)*exp(-abs(site.x+1.6)*.16);
    if(band==3){
        float rock=sin(2.8*site.y+.92*site.z+5.2*grain);
        bottom=lerp(float3(.19,.23,.23),baseInk*(.74+.4*grain),.27+.59*grain);
        bottom*=diffuse*(.79+.20*rock);
    }
    if(band==15){
        float ridge=sin(p.x*7.5+.86*p.y+1.1*sin(p.y*.87)+grain*.66);
        bottom=float3(.55,.55,.39)*(.77+.12*ridge+.17*grain);
    } else if(band==14){
        bottom*=.49+.55*diffuse+.17*sin(site.y*23+grain*3);
    } else if(band==13){
        bottom*=diffuse*(.68+.55*grain);
        bottom+=.10*pow(1-abs(dot(normal,eye)),3);
    }
    bottom*=float3(.72,.95,.91)*(.67+.41*sunPool);
    bottom+=float3(.30,.34,.19)*caustics*(.27+.53*saturate(normal.y+.25));
    bottom+=shaft*float3(.10,.13,.072)*(1-exp(-depth*.27));
    return lerp(bottom,float3(.10,.35,.37),1-exp(-depth*.047));
}
