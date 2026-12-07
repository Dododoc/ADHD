// Coordinates are in metres along the walk. The volume repeats without reseeding as the visitor moves.
sampler3D _Vapor;
#ifndef WEATHER_GRAINS
float4 _Flight, _EyeOffset;
float4x4 _ToHabitat;
float _Shafts;
#endif

// Each repeating bank has a shoulder, a rising turret and a lower secondary lobe.
float cloudTower(float3 p,float span,float flank,float offset){
    float cell=floor((p.z+offset)/span);
    float depth=(frac((p.z+offset)/span)-.5)*span;
    float seed=frac(sin(cell*48.7+offset)*1782.431);
    float side=flank*(5.3+5.1*seed);
    float3 q=float3(p.x-side,p.y-.9-1.7*seed,depth);
    float crown=1-length(q/float3(5.3+1.3*seed,3.8+1.6*seed,7.2));
    float ledge=1-length((q-float3(-flank*2.4,-1.7,2.9))/float3(4.7,3.1,5.3));
    float turret=1-length((q-float3(flank*1.45,2.1,-2.0))/float3(3.25,3.2,4.3));
    return max(crown,max(ledge,turret))*3.3;
}
float vaporDensity(float3 p)
{
    float3 uv=p*float3(.014,.022,.015)+float3(.16+_Flight.y*.0008,.31,.46);
    float billow=tex3Dlod(_Vapor,float4(uv,0)).r;
    float detail=tex3Dlod(_Vapor,float4(uv*2.73+float3(.23,.46,.32),0)).r;
    float across=p.x-1.9*sin(.14*p.z); float lane=exp(-.035*across*across);
    float top=-1.6+6.8*(billow-.40)+1.35*sin(.13*p.x+.08*p.z)-1.9*lane;
    float towers=max(cloudTower(p,25,-1,3),cloudTower(p,29,1,13));
    float wisps=tex3Dlod(_Vapor,float4(uv*6.8+float3(.61,.22,.81),0)).r;
    float folds=abs(detail-.51)*3.0+.55*abs(wisps-.53);
    float erosion=3.2*(detail-.50)+1.8*(wisps-.52)-1.7*folds;
    erosion+=.65*sin(p.y*1.5+5.6*detail)*cos(p.z*.96+p.x*.44+3*wisps);
    float bank=max((top-p.y)*.84,towers+2.5*(billow-.5))+erosion+.52*(_Flight.z-1);
    return smoothstep(-.26,1.45,bank)*smoothstep(-9,-5.5,p.y)*saturate(.27+.91*billow);
}

#ifndef WEATHER_GRAINS
float3 cloudFlight(float3 ray,float2 pixel)
{
    ray=normalize(ray);
    float3 eye=float3(_EyeOffset.x,1.55+_EyeOffset.y,_Flight.x);
    float3 sun=normalize(float3(lerp(-.51,.22,_Shafts*.5),.33,.82));
    float glint=saturate(dot(ray,sun));
    float3 sky=lerp(float3(.23,.29,.40),float3(.046,.075,.15),smoothstep(-.09,.78,ray.y));
    sky+=float3(.20,.16,.12)*pow(glint,24);
    float trans=1;
    float3 sum=0;float firstDepth=0,firstWeight=0;
    float jitter=frac(52.9829189*frac(dot(floor(pixel),float2(.06711056,.00583715))));
    float distance=.29+jitter*.05;
    [loop] for(int k=0;k<32;k++){
        float stepLength=.46+distance*.098;
        float3 site=eye+ray*distance;
        if(site.y>9 && ray.y>=0)break;
        float d=vaporDensity(site)*smoothstep(.06,.64,_Flight.w+.12*saturate(distance/36));
        if(d>.013){
            float shade=vaporDensity(site+sun*(1.25+.015*distance));
            float shadow=vaporDensity(site+sun*3.2);
            float facing=saturate(.49+1.7*(d-shade)-.38*shadow+.055*site.y);
            float key=smoothstep(.22,.94,facing+.04*glint);
            float3 pigment=lerp(float3(.050,.078,.14),float3(.76,.77,.75),key);
            pigment+=pow(glint,12)*saturate(1.1-2*shade)*float3(.23,.17,.12);
            // A turbulent silver edge and a cooler shadow give each bank a light-facing shoulder.
            float fine=tex3Dlod(_Vapor,float4(site*.37,0)).r;
            float edge=smoothstep(.04,.34,d)*(1-smoothstep(.42,.82,d));
            pigment+=float3(.14,.15,.16)*edge*(.32+fine)*saturate(1-1.8*shade);
            float alpha=1-exp(-d*stepLength*.75);
            float weight=trans*alpha;
            firstDepth+=weight*distance;firstWeight+=weight;
            sum+=weight*pigment;
            trans*=1-alpha;
            if(trans<.025)break;
        }
        distance+=stepLength;
    }
    // This print is fixed to the optically visible bank, including the fine specks along the rim.
    float3 surface=eye+ray*(firstDepth/max(.001,firstWeight));
    float3 curl=float3(sin(surface.y*.78+.21*surface.z),sin(.52*surface.z+.49*surface.x),cos(.64*surface.x));
    float rough=tex3Dlod(_Vapor,float4(surface*.20+.045*curl,0)).r;
    float fine=tex3Dlod(_Vapor,float4(surface*.81+.15*curl,0)).r;
    float lamina=abs(frac(surface.y*2.1+rough*5+.45*curl.x+.41*fine)-.5);
    float ridge=1-smoothstep(.021,.18,lamina);
    float fleck=tex3Dlod(_Vapor,float4(surface*float3(2.7,3.3,2.4)+.22*curl,0)).r;
    float sparkle=smoothstep(.54,.74,fleck);
    float light=saturate(dot(sum,float3(.24,.59,.17))/max(firstWeight,.035));
    sum*=.64+.48*smoothstep(.20,.79,rough)+.12*ridge;
    sum+=firstWeight*(.09+.48*light)*sparkle*(.45+.55*ridge)*float3(.91,.92,.97);
    return sum+trans*sky;
}

float3 aquaticSky(float3 dir,bool shallow)
{
    float glow=dot(dir,normalize(float3(-.32,.40,.87)));
    if(shallow){
        float3 sky=lerp(float3(.73,.76,.78),float3(.20,.33,.47),smoothstep(-.02,.74,dir.y));
        return sky+pow(saturate(glow),34)*float3(.30,.20,.11);
    }
    float3 sun=normalize(float3(-.35,.43,.85));
    float window=pow(saturate(dot(dir,sun)),9);
    float3 depth=lerp(float3(.022,.105,.17),float3(.065,.30,.405),saturate(.47+.63*dir.y));
    float3 scatter=0;
    // Sample light transported from the wave surface, in the water between the eye and the reef.
    for(int k=0;k<8;k++){
        float dist=1.1+k*2.5;
        float3 p=float3(_EyeOffset.x,1.55+_EyeOffset.y,_Flight.x)+dir*dist;
        float2 mask=p.xz+sun.xz*(4.3-p.y)/sun.y;
        float n=tex3Dlod(_Vapor,float4(mask*.073,.37+_Flight.y*.003,0)).r;
        float fan=pow(saturate(.62+.51*sin(1.92*mask.x+.48*mask.y+4*n+.14*_Flight.y)),6);
        scatter+=fan*window*exp(-dist*.054)*float3(.022,.043,.054);
    }
    return depth+window*float3(.12,.24,.27)+scatter;
}

float3 deepSky(float3 ray){
    float3 c=float3(.020,.024,.047);
    float3 eye=float3(_EyeOffset.x,_EyeOffset.y,_Flight.x*.17);
    for(int i=0;i<9;i++){
        float dist=17+5*i;float3 p=eye+ray*dist;
        float bh=tex3Dlod(_Vapor,float4(p*.028,0)).r;
        float ins=tex3Dlod(_Vapor,float4(p*.081+.23,0)).r;
        float shelf=p.y-(4.6*sin(p.x*.13+.053*p.z)+.20*p.x+1.4);
        float arch=exp(-abs(shelf+4.2*bh)*.30);
        float lobes=smoothstep(.31,.76,bh+.25*(ins-.45));
        float darkLane=smoothstep(.19,.64,ins);
        float3 dust=lerp(float3(.12,.29,.49),float3(.47,.21,.32),smoothstep(-7,13,p.x+9*ins));
        c+=dust*arch*lobes*darkLane*.24;
    }
    return c;
}

#endif
