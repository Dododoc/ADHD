// Transient white grains on the upper wall. Coordinates use the 2080 x 900
// type grid, relative to its centre, with positive Y down. No interaction targets.
namespace FlowFinalOriginal
{
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal sealed class PassingThoughts : System.IDisposable
{
    readonly Vector4[] cloud = new Vector4[8192];
    int count;
    float t, opacity, dust;
    Material material;
    ComputeBuffer points;
    RenderTexture ink;
    CommandBuffer command;
    MaterialPropertyBlock sheet;
    Texture2D mart, campsite, stride;
    static readonly int Plate = Shader.PropertyToID("_Plate");
    static readonly int Place = Shader.PropertyToID("_Place");
    static readonly int Print = Shader.PropertyToID("_Print");
    static readonly int Motion = Shader.PropertyToID("_Motion");
    static readonly int Footprint = Shader.PropertyToID("_Footprint");
    float sampleScale = 1;
    enum Form { Tin, Run, Glass, Heat, Wool, Basket, Mosquito, Tissue, Fire, Quilt, Bolt, Soap }

    internal const float MarketDuration=3.55f, CampDuration=2.2f;
    // Advance on an actual appearance, never on a repaint or a visit that skips the event.
    // Keep this sequence independent of the random state of the art and the gaze solver.
    static readonly System.Random rotation=new();
    static int nextMarket=rotation.Next(MarketLettering.Interruptions.Length);
    // Keep the last few actual footprints across different motifs and Play sessions.
    // Only positions on the wall are saved, never text, gaze samples or choices.
    [System.Serializable]
    struct Spot
    {
        public Vector2 picture, words;
        public Spot(Vector2 picture,Vector2 words){this.picture=picture;this.words=words;}
        public Vector2 Center => (picture+words)*.5f;
    }
    [System.Serializable]
    sealed class Trail
    {
        const string Key="FlowFinal.PassingThoughts.Layout.1";
        public Spot[] market=new Spot[5], camp=new Spot[5];
        public bool wasCamp;
        public static Trail Load()
        {
            if(!Application.isBatchMode && PlayerPrefs.HasKey(Key)){
                try{
                    var saved=JsonUtility.FromJson<Trail>(PlayerPrefs.GetString(Key));
                    if(saved?.market?.Length==5 && saved.camp?.Length==5)return saved;
                }catch(System.ArgumentException){ /* Start fresh with invalid settings. */ }
            }
            return new Trail();
        }
        public void Record(bool camping,Spot spot)
        {
            var recent=camping?camp:market;
            System.Array.Copy(recent,0,recent,1,recent.Length-1);
            recent[0]=spot;
            wasCamp=camping;
            if(Application.isBatchMode)return;
            try{PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));}
            catch(PlayerPrefsException){ /* Keep the in-memory trail even if storage is full. */ }
        }
    }
    static Trail history;
    static System.Random scatter=new();
    internal static int TakeMarket()
    {
        int index=nextMarket;
        nextMarket=(index+1)%MarketLettering.Interruptions.Length;
        return index;
    }

    // The local bounds include the excursion of the figure, not just the first pose.
    // Sparse dust is allowed beyond these bounds, but stays inside the upper render target.
    static readonly Rect[] paths={
        new(-951,-393,1030,755), new(-836,-198,1640,598),
        new(-849,-454,622,758), new(306,-334,654,678),
        new(-972,-320,716,664), new(-944,-401,622,767),
        new(-958,-308,854,649), new(223,-383,778,786),
        new(-702,-346,1414,739), new(249,-307,620,623)
    };
    static readonly Spot[] previousPlace=new Spot[paths.Length];
    // Distances use the art grid so a vertical step has the same weight as
    // a horizontal one. Moving just the caption must not count as a new spot.
    static float Near(Vector2 a, Vector2 b,float radius)
    {
        float d=Max(0,1-(a-b).sqrMagnitude/(radius*radius));
        return d*d;
    }
    static float Reuse(Spot p,Spot old,float radius,bool avoidRepeat=true)
    {
        if(old.picture.x==0)return 0;
        const float separation=220; // about one tenth of the upper wall width
        float nearest=Min((p.picture-old.picture).sqrMagnitude,(p.words-old.words).sqrMagnitude);
        float repeat=avoidRepeat && nearest<separation*separation ? 8 : 0;
        return repeat+1.4f*Near(p.picture,old.picture,radius)+Near(p.words,old.words,radius*.9f)
             + .8f*Near(p.Center,old.Center,radius)
             + .32f*(Near(p.picture,old.words,radius*.66f)+Near(p.words,old.picture,radius*.66f));
    }
    CampDotType.Label caption;
    Vector2 origin, captionCenter, approach;
    float pictureY;
    float scale;
    int cue;
    internal static string CampCaption(int row) => row==0
        ? CampThoughts.Interruptions[row].Replace("왜 ","왜\n")
        : CampThoughts.Interruptions[row];

    internal void Arrange(bool camp,int row,CampDotType font,Rect[] occupied)
    {
        cue=row+(camp?6:0);
        string phrase=camp?CampCaption(row):MarketLettering.Interruptions[row];
        caption=font.Get(phrase,42,466);
        Vector2 sheetSize=ThoughtFringe.CanvasSize;
        history??=Trail.Load();
        Spot[] recent=camp?history.camp:history.market;
        Spot last=(history.wasCamp?history.camp:history.market)[0];
        Vector2 target=new((float)scatter.NextDouble(),(float)scatter.NextDouble());
        // All tests are in the same 2080 x 900 type grid. Freeze the winning pair for
        // the entire gesture so a breathing line of type cannot make the picture jump.
        for(int i=0;i<occupied.Length;i++)
        {
            Rect r=occupied[i];
            occupied[i]=new Rect(Vector2.Scale(r.position,sheetSize),Vector2.Scale(r.size,sheetSize));
        }
        Rect travel=paths[cue];
        float natural=camp ? .36f : (cue==2||cue==3||cue==4) ? .34f : .31f;
        float best=float.PositiveInfinity;
        Vector2 label=caption.Size;
        Spot chosen=default;
        for(int pass=0;pass<3;pass++)
        {
            float zoom=natural*(1-.115f*pass);
            Vector2 body=travel.size*zoom;
            Vector2 margin=new(54,35);
            Vector2 edge=.5f*body+margin;
            Vector2 wordEdge=.5f*label+margin;
            int columns=Max(1,CeilToInt((sheetSize.x-2*edge.x)/36));
            int rows=Max(1,CeilToInt((sheetSize.y-2*edge.y)/24));
            for(int j=0;j<=rows;j++)
            for(int i=0;i<=columns;i++)
            {
                Vector2 picture=new(Lerp(edge.x,sheetSize.x-edge.x,i/(float)columns),
                                    Lerp(edge.y,sheetSize.y-edge.y,j/(float)rows));
                float baseCost=(picture/sheetSize-target).sqrMagnitude*.18f+pass*.036f;
                Rect image=new(picture-.5f*body,body);
                foreach(Rect phraseBox in occupied)
                {
                    baseCost+=Clearance(image,phraseBox,24);
                    if(baseCost>=best)break;
                }
                if(baseCost>=best)continue;
                // Slide along the side of the drawing to fit an irregular gap.
                // The caption remains attached even for long horizontal gestures.
                for(int layout=0;layout<4;layout++)
                {
                    bool stacked=layout>=2;
                    Vector2 direction=stacked?Vector2.up:Vector2.right;
                    if((layout&1)!=0)direction=-direction;
                    Vector2 offset=Vector2.Scale(direction,.5f*(label+body)+Vector2.one*(stacked?23:31));
                    Vector2 slide=stacked ? new Vector2(.35f*body.x,0) : new Vector2(0,.35f*body.y);
                    for(int step=0;step<3;step++)
                    {
                        Vector2 word=picture+offset+(step==0?0:step==1?1:-1)*slide;
                        if(word.x<wordEdge.x || word.y<wordEdge.y ||
                           word.x>sheetSize.x-wordEdge.x || word.y>sheetSize.y-wordEdge.y)continue;
                        float cost=baseCost+(step==0?0:.012f);
                        Rect letters=new(word-.5f*label,label);
                        foreach(Rect phraseBox in occupied)
                        {
                            cost+=Clearance(letters,phraseBox,38)*2;
                            if(cost>=best)break;
                        }
                        if(cost>=best)continue;
                        Spot place=new(picture,word);
                        // Keep clear of the last three, then taper off for older spots.
                        // Covering existing text costs more than reusing a position.
                        cost+=Reuse(place,recent[0],655)+Reuse(place,recent[1],465)
                             +Reuse(place,recent[2],385)+.42f*Reuse(place,recent[3],305,false)
                             +.25f*Reuse(place,recent[4],285,false)+Reuse(place,previousPlace[cue],490);
                        if(history.wasCamp!=camp)cost+=Reuse(place,last,540);
                        if(cost>=best)continue;
                        best=cost;
                        chosen=place;
                        origin=picture-sheetSize*.5f-travel.center*zoom;
                        pictureY=picture.y;
                        captionCenter=word;
                        approach=-direction*(camp?10:14);
                        scale=zoom;
                    }
                }
            }
        }
        previousPlace[cue]=chosen;
        history.Record(camp,chosen);
    }

    static float Clearance(Rect a,Rect b,float gap)
    {
        float dx=Max(a.xMin-b.xMax,b.xMin-a.xMax);
        float dy=Max(a.yMin-b.yMax,b.yMin-a.yMax);
        float space=Max(dx,dy);
        if(space>=gap)return 0;
        if(space<0)return 100+(-space)*.07f;
        float near=1-space/gap;
        return near*near*.12f;
    }

    internal void Paint(float age,bool wall=false)
    {
        bool camp=cue>=6;
        float duration=camp?CampDuration:MarketDuration;
        if(caption==null||age<=0||age>=duration)return;
        PaintImage(age,camp,duration,wall);
        float onset=cue==0?.73f:camp?.12f:.08f;
        float fade=S((age-onset)/.45f)*S((duration-age)/(camp?.67f:1.04f));
        if(fade<=.001f)return;
        Vector2 size=caption.Size;
        if(wall)size.y*=.5f;
        Rect image=new(captionCenter+approach*(1-fade)-size*.5f,size);
        if(caption.PaintFloating(image,.73f+.27f*fade,fade,0,0,camp?.60f:.92f))return;
        Color saved=GUI.color;
        GUI.color=new Color(1,1,1,fade);
        GUI.DrawTexture(image,caption.Texture);
        GUI.color=saved;
    }

    void PaintImage(float age,bool camp,float duration,bool wall)
    {
        if(command==null)
        {
            var shader=Resources.Load<Shader>("FlowFinalPassingThoughts");
            if(!shader || !shader.isSupported)return;
            sheet=new MaterialPropertyBlock();
            mart=Resources.Load<Texture2D>("ThoughtDetailsMarket");
            campsite=Resources.Load<Texture2D>("ThoughtDetailsCamp");
            stride=Resources.Load<Texture2D>("ThoughtDetailsStride");
            material=new Material(shader){hideFlags=HideFlags.DontSave};
            points=new ComputeBuffer(cloud.Length,16);
            material.SetBuffer("_Sparks",points);
            ink=new RenderTexture(2496,1080,0,RenderTextureFormat.ARGB32)
                {name="돌발 생각",wrapMode=TextureWrapMode.Clamp};
            ink.Create();
            command=new CommandBuffer{name="돌발 생각 입자"};
        }
        count=0; t=age;
        opacity=S(t/(camp?.40f:.45f))*S((duration-t)/(camp?.55f:.86f));
        dust=1-opacity;
        sampleScale=Sqrt(scale);
        material.SetVector(Footprint,new Vector4(origin.x,origin.y,scale,sampleScale));
        command.Clear();
        command.SetRenderTarget(ink);
        command.ClearRenderTarget(false,true,Color.clear);
        switch(cue)
        {
            case 0: Collapse(); break;
            case 1: Crossing(); break;
            case 2: Bulb(); break;
            case 3: Boiler(); break;
            case 4: Thread(); break;
            case 5: Search(); break;
            case 6: Swarm(); break;
            case 7: Paper(); break;
            case 8: Embers(); break;
            case 9: Latch(); break;
        }
        if(count>0)
        {
            points.SetData(cloud,0,0,count);
            command.DrawProcedural(Matrix4x4.identity,material,0,MeshTopology.Triangles,6,count);
        }
        Graphics.ExecuteCommandBuffer(command);
        Color saved=GUI.color;
        GUI.color=Color.white;
        var page=new Rect(Vector2.zero,ThoughtFringe.CanvasSize);
        if(wall){page.y=pictureY*.5f;page.height*=.5f;}
        GUI.DrawTexture(page,ink);
        GUI.color=saved;
    }

    // A draw call lays down individual grains in 3D. Tile coordinates never
    // change with the destination, so grains follow their object frame to frame.
    void Body(Form form,Vector2 at,float size,float angle=0,float light=1,float action=0,float fray=0,float flip=1)
    {
        if(light<=.01f)return;
        // Keep open space between grains at the 2496 px projection width.
        // Thin glass, handles and legs need more samples than broad cloth.
        int id=(int)form;
        float density=form switch {
            Form.Mosquito => .395f,
            Form.Basket or Form.Glass or Form.Bolt => .38f,
            Form.Tin => .41f,
            Form.Tissue or Form.Wool => .306f,
            Form.Run => .326f,
            _ => .347f
        };
        int grid=Clamp(RoundToInt(size*density*sampleScale),40,240);
        sheet.SetTexture(Plate,form==Form.Run?stride:id<6?mart:campsite);
        sheet.SetVector(Place,new Vector4(at.x,at.y,size,angle));
        sheet.SetVector(Print,new Vector4(id,grid,light*opacity,flip));
        sheet.SetVector(Motion,new Vector4(t,action,fray,dust));
        command.DrawProcedural(Matrix4x4.identity,material,1,MeshTopology.Triangles,6,grid*grid,sheet);
    }
    public void Dispose()
    {
        caption=null;
        command?.Release(); command=null;
        points?.Release(); points=null;
        if(ink){ink.Release();Object.Destroy(ink);}
        if(material)Object.Destroy(material);
        sheet=null; mart=null; campsite=null;stride=null;
    }
    static float H(int i)
    {
        uint n=unchecked((uint)i*0x9e3779b9u+0x193a4427u);
        n=unchecked((n^(n>>16))*0x7feb352du);
        return ((n^(n>>15))&65535u)/65535f;
    }
    static float S(float x)=>SmoothStep(0,1,x);
    static Vector2 Arc(float a)=>new(Cos(a),Sin(a));
    void Dot(Vector2 p,float r,float a)
    {
        if(count==cloud.Length)return;
        float h=H(count), g=H(count+7253);
        p+=new Vector2(h-.5f,g-.5f)*(3.4f+dust*(28+92*h));
        cloud[count++]=new Vector4(p.x,p.y,r*(.84f+.96f*g),opacity*a*(.74f+.26f*h));
    }
    void Spray(Vector2 origin,float age,float speed,int seed,int n,float gravity=350)
    {
        if(age<=0||age>=1.2f)return;
        for(int j=0;j<n;j++){
            float a=age-.10f*H(j+seed),r=H(247+j+seed);
            Vector2 d=Arc(PI*(1+H(171+j+seed)))*speed*(.09f+r*r);
            Dot(origin+d*a+Vector2.up*(a*a*gravity),1.1f+r,S(a/.05f)*S(1.4f-age*1.4f));
        }
    }
    void Collapse()
    {
        // The stack tips in sequence. Follow through each strike with a shorter rebound.
        for(int i=0;i<6;i++){
            int level=i<3?0:i<5?1:2;
            float x=-573+(i<3?i-1:i<5?i-3.5f:0)*150;
            float a=t-.31f-i*.094f;
            float sign=(i==0||i==3)?-1:1;
            float fall=.55f+.155f*level, u=Clamp01(a/fall), post=Max(0,a-fall);
            float move=i switch {0=>-101,1=>-37,2=>45,3=>-25,4=>137,_=>523};
            float ground=240+16*Sin(i*3.7f);
            float y=Lerp(109-level*192,ground,u*u)-42*Sin(u*PI)-Abs(Sin(10*post))*104*Exp(-3.8f*post);
            float turn=sign*(.85f+.82f*H(23+i))*(S(u)+.22f*Sin(10*post)*Exp(-3*post));
            float land=x+move;
            float dissolve=S((post-(level==0?.16f:.55f))/(level==0?.43f:.77f));
            Body(Form.Tin,new Vector2(land+move*(u-1)+sign*36*(1-Exp(-3*post)),y),
                 247,turn,1-.88f*dissolve,0,dissolve*.83f);
            Spray(new(land,327),post,358,43*i,370);
        }
    }
    void Crossing()
    {
        // Successive particle impressions linger behind the instant of surprise.
        for(int j=0;j<6;j++){
            float age=t-.12f-.292f*j;
            float run=j/5f;
            float x=Lerp(-682,412,run)+82*Clamp01(age*1.3f);
            float y=55+88*run*run+(j==3||j==5?-12:0);
            float fray=S((age-(j==5?.52f:.21f))/(j==5?1.14f:.93f));
            float light=S(age/.16f)*(1-Sqrt(fray)*.97f);
            Body(Form.Run,new(x,y),371+224*run,0,light,j,fray);
        }
        Spray(new(256,270),t-1.41f,367,26,610);
    }
    void Bulb()
    {
        float turn=.23f*Sin(4*t-.68f)*Exp(-.66f*t);
        Vector2 axis=Arc(PI*.5f+turn), top=new(-535,-454);
        Vector2 at=top+axis*422;
        float glow=1-S((t-1.15f)/.13f)+.83f*S((t-1.65f)/.14f)-.83f*S((t-2.49f)/.16f);
        for(int i=0;i<42;i++)Dot(top+axis*(i*2.8f),1.94f,.63f);
        Body(Form.Glass,at,620,turn,.88f,glow);
        for(int i=0;i<1900;i++){
            float h=H(i);
            Dot(at+axis*104+Arc(6.28f*H(i+41)+t*.14f)*(166+160*h),1.3f,(1-h)*glow*.39f);
        }
    }
    void Boiler()
    {
        Body(Form.Heat,new(664,8),632,.022f*Sin(t*2),1,t);
        for(int i=0;i<8;i++)for(int j=0;j<154;j++){
            float u=Repeat(j/154f+t*.41f,1);
            float x=754-424*S(1.61f*u)+(i-4)*18+Sin(8*u-4*t+i*.45f)*(17+53*u);
            float y=309-630*u+21*Sin(u*12+i);
            Dot(new(x,y),1.60f,Sin(PI*u)*(.29f+H(14*j+i)*.49f));
        }
    }
    void Thread()
    {
        float pull=S((t-.32f)/2.15f);
        Vector2 at=new(-597-38*pull,6+6*Sin(4*t));
        Body(Form.Wool,at,628,0,.96f,pull);
        Vector2 start=at+new Vector2(229,233);
        for(int j=0;j<1270;j++){
            float u=j/1270f,k=u*(.23f+.77f*pull);
            float theta=17*k+.88f*Sin(3*t+k);
            float x=k*307+Sin(theta)*76*Sin(PI*u);
            float y=Sin(k*9+3*t)*42*u+(Cos(theta)-1)*63*Sin(PI*u)+45*u;
            float fibre=Sin(176*u)*1.2f+(H(j)-.5f)*(4+53*Pow(H(j+3),7));
            Dot(start+new Vector2(x,y+fibre),1.88f,(1-.48f*u)*(.64f+.35f*Sin(71*u)));
        }
    }
    void Search()
    {
        Vector2 at=new(-624+34*Sin(t*2),138);
        Body(Form.Basket,at,503,.078f*Sin(2*t));
        for(int j=0;j<3;j++){
            float u=Clamp01((t-.46f*j)/1.56f);
            Vector2 p=Vector2.Lerp(new(-840+j*199,-339),at,u*u);
            p.x+=Sin(u*PI)*(j==0?86:-53);
            Body(j==1?Form.Tin:Form.Soap,p,166,Sin(4*u+j*3)*.49f,
                S(u*4)*S((1-u)*4),0,S((u-.56f)/.45f));
        }
    }
    void Swarm()
    {
        for(int i=0;i<4;i++){
            Vector2 Path(float a){
                if(i==0)return new(-543+103*Cos(3.7f*a)-90*Max(0,a-1.15f),-4+61*Sin(5*a)-121*S((a-1.5f)*2));
                return new(-535+303*Cos(i*4+3*a), (i==2?1:-1)*(202+32*Sin(a*5+i*2)));
            }
            for(int j=0;j<620;j++){
                float u=j/620f;
                Dot(Path(t-u*.87f)+Arc(j*1.8f)*(6+26*u)*H(j),1.5f,.44f*(1-u));
            }
            Body(Form.Mosquito,Path(t),i==0?535:121+i*20,.25f*Sin(t*5+i),i==0?1:.79f,t+i,0,i%2==0?-1:1);
        }
    }
    static Vector2 Wind(float a)=>new(720-181*S(a/.82f)+146*S((a-1.26f)*1.52f),
            128-251*S((a-.08f)/2.1f)+36*Sin(6*a));
    void Paper()
    {
        for(int i=0;i<5;i++)for(int j=0;j<423;j++){
            float u=j/423f;
            Vector2 p=Wind(t-.79f*u);
            p.x-=u*502;
            p.y=Lerp(p.y,241+78*Sin(7*u+3*t),S(3.2f*u))+(i-2)*(11+19*Sin(6*u+t))+(H(j+i)-.5f)*32;
            Dot(p,1.35f,(1-u)*(.25f+.53f*H(i+j)));
        }
        Body(Form.Tissue,Wind(t),489,.44f*Sin(t*4.4f)+1.73f*(t-1),1,t);
    }
    void Embers()
    {
        Vector2 sleeve=new(420,48);
        Vector2 target=sleeve+new Vector2(20,-31);
        Body(Form.Fire,new(-420,91),523,0,1,t);
        Body(Form.Quilt,sleeve,558,0,.9f,S((t-.89f)/.2f));
        for(int i=0;i<225;i++){
            float side=H(i+91)*2-1;
            for(int j=0;j<11;j++){
                float u=(t-.10f-.61f*H(i+11)-j*.0058f)/.91f;
                Vector2 start=new(-416+87*side,74);
                Vector2 p=Vector2.Lerp(start,target,Clamp01(u));
                p.y+=Sin(PI*u)*(153+82*side)+27*Sin(11*u+side*7)*Sin(PI*u);
                if(i%4==0)p=new(-423+side*176*u,146-u*624+100*u*u);
                else if(i%3!=0)p+=new Vector2(-329*H(i)*u*u,81*side*u*u);
                Dot(p,2.7f-j*.14f,(1-j/11f)*S(u*6)*S((1-u)*8));
            }
        }
        Spray(target,t-.99f,265,22,790,125);
        for(int i=0;i<810;i++){
            float life=(t-.96f-.41f*H(i))/.75f;
            float flicker=S(life*7)*S((1-life)*2);
            float x=21*Sin(9*life+t*5)+(H(i+67)-.5f)*(24+76*life);
            Dot(target+new Vector2(x,-154*life),1.31f,.54f*flicker);
        }
    }
    void Latch()
    {
        float hit=Max(0,t-1.04f);
        float turn=S((t-.54f)/.50f)+.055f*Exp(-8*hit)*Sin(37*hit);
        Body(Form.Bolt,new(552+Exp(-13*hit)*Sin(42*hit)*9,0),588,0,1,turn);
        Spray(new(793,0),hit,182,2241,398,255);
    }
}
}

