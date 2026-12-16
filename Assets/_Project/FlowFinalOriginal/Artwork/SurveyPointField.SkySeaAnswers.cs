// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    void SkySeaAnswers(Place place, int variant, float spread)
    {
        if (place == Place.Sky)
        {
            CloudAnswerRims(variant);
        }
        else if (place == Place.Sea)
        {
            // The authored undersea volume contains the dispersed rays of a fan.
            // Keep their fine structure intact when multiple openings are selected.
            if (variant == 0)
                for (int i = 0; i < grains.Count; i++)
                    if (grains[i].behaviour.x == (int)Motion.Shaft)
                        grains[i] = WithReach(grains[i], ReachLayer.Branch);
            UnderseaLight(variant != 0,Mathf.Lerp(.74f,1.31f,spread));
        }
    }

    void CloudAnswerRims(int variant)
    {
        // Light falls on individual fibres already present in the bank. Each
        // highlight uses the same position, tangent, wind and depth as that
        // particular fibre. A break in the cloud remains an actual gap.
        int originalCount = grains.Count;
        bool lit = variant != 0;
        Color tint = variant == 1 ? RGB(0xffebca) : variant == 2 ? RGB(0xbbd7f0) : RGB(0xfff6e3);
        for (int i = 0; i < originalCount; i++)
        {
            Grain fibre = grains[i];
            // Only enhance grains on the cumulus skin. The larger mist
            // splats and the solar wisps already carry their own exposure.
            if (fibre.behaviour.x != (int)Motion.Cloud || fibre.behaviour.y != .125f ||
                fibre.ellipse.x > .02f || fibre.ink.w < .105f)
                continue;
            float pigment = Mathf.Max(fibre.ink.x, Mathf.Max(fibre.ink.y,fibre.ink.z));
            if (pigment < .16f || fibre.behaviour.z > .63f) continue;
            Vector3 p = fibre.position;
            float section = (p.z-SurveyFlightPath.StartZ) * .113f;
            float x = p.x-SurveyFlightPath.At(Place.Sky,p.z).x;
            float crosswind = 1.8f*S(section + .62f*C(.62f*section))+.57f*C(2.13f*section+.32f*p.y);
            float edge = .60f*S(.89f*p.x+.24f*p.z)+.38f*S(.43f*p.x-.38f*p.z+.55f*p.y);
            float patch = .5f+.5f*S(1.78f*section+.64f*S(section-.19f*p.x)+.17f*p.x);
            float width = 2.55f+.83f*S(1.35f*section)+.43f*edge;
            float local = Mathf.Exp(-.55f*Mathf.Pow((x+2.9f-crosswind*.58f)/(width+.75f),2));
            local *= (.15f+.85f*patch*patch)*(.83f+.17f*edge);
            // A bright silver edge needs less additional energy than a
            // midtone, particularly when two banks line up in projection.
            float headroom=1-.58f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,.82f,fibre.ink.w));
            LiftFibreLight(fibre,pigment,tint,local,headroom*(lit ? .56f : .97f),ReachLayer.Loop);
            if (lit) continue;
            // In layered clouds the moving highlight follows a band of connected
            // crests. Two flanking currents can catch the neighbouring banks.
            float along = Mathf.Exp(-.70f*Mathf.Pow((x-crosswind)/width,2));
            float divergence = 4.65f+1.85f*C(.91f*section);
            float flank = Mathf.Abs(x-crosswind)-divergence;
            float extra = Mathf.Exp(-.72f*Mathf.Pow(flank/(width+.57f),2));
            float pores = (.72f+.28f*patch)*(.87f+.13f*edge);
            LiftFibreLight(fibre,pigment,tint,along*pores,1.06f*headroom,ReachLayer.Connected);
            LiftFibreLight(fibre,pigment,tint,extra*pores,.99f*headroom,ReachLayer.Branch);
        }
    }

    void LiftFibreLight(Grain source,float pigment,Color tint,float exposure,float gain,ReachLayer layer)
    {
        if (exposure < .17f) return;
        // Fade continuously down to zero at the sampling cutoff. Keep the
        // relative brightness of shadow and rim from the authored volume.
        float weight = Mathf.InverseLerp(.17f,1f,exposure);
        Color ink = new Color(source.ink.x,source.ink.y,source.ink.z);
        ink = Color.Lerp(ink,tint*pigment,.32f);
        source.ink = new Vector4(ink.r,ink.g,ink.b,source.ink.w*weight*gain);
        grains.Add(WithReach(source,layer));
    }

    static Vector3 UnderseaFoot(int shoal,int beam,bool reef,float opening)
    {
        float lane = beam == 2 ? -1 : beam == 3 ? 1 : 0;
        float z = 12.3f+16.7f*shoal+1.8f*S(1.32f*shoal)+lane*(2.26f+1.14f*C(shoal));
        float x = .31f+1.03f*S(1.85f*shoal)+lane*(3.15f+.83f*C(1.72f*shoal+.74f*lane));
        return SurveyFlightPath.At(Place.Sea,z)+new Vector3(x,reef ? ReefDepth(x,z,opening) : -3.2f,0);
    }

    void UnderseaLight(bool reef,float opening)
    {
        Color azure = reef ? RGB(0x8bafaa) : RGB(0x7fb5c1);
        Color pale = reef ? RGB(0xd1d8bb) : RGB(0xc2e0dc);
        // Use the actual seabed and reef surfaces as receivers. The caustic is
        // interrupted by existing gaps, sand ridges and the edges of the coral.
        const int stations=5;
        var feet = new Vector3[stations,4];
        for (int i=0;i<stations;i++)
            for (int beam=0;beam<4;beam++)
                feet[i,beam]=UnderseaFoot(i,beam,reef,opening);

        int originalCount = grains.Count;
        for (int i=0;i<originalCount;i++)
        {
            Grain grain=grains[i];
            int motion=(int)grain.behaviour.x;
            if (motion!=(int)Motion.Ground && motion!=(int)Motion.Coral) continue;
            if (grain.ellipse.x<=0 || grain.behaviour.z>.73f) continue;
            Vector3 p=grain.position;
            int station=Mathf.Clamp(Mathf.RoundToInt((p.z-12.3f)/16.7f),0,stations-1);
            float pigment=Mathf.Max(grain.ink.x,Mathf.Max(grain.ink.y,grain.ink.z));
            float lens=.5f+.5f*C(1.9f*p.x+.65f*p.z+1.17f*S(.72f*p.z-.47f*p.x));
            float grainLight=.43f+.57f*lens*lens;
            for (int beam=0;beam<4;beam++)
            {
                bool pool=beam==0;
                Vector3 delta=p-feet[station,beam];
                float dx=delta.x + .36f*delta.z + .54f*S(.78f*p.z+station);
                float dz=delta.z+.63f*S(.72f*p.x-.31f*p.z);
                float footprint=Mathf.Exp(-dx*dx/(pool ? 7.8f : 3.3f)-dz*dz/(pool ? 9.5f : 5.0f));
                LiftFibreLight(grain,pigment,pale,footprint*grainLight,pool ? 1.05f : .92f,
                    pool ? ReachLayer.Loop : beam==1 ? ReachLayer.Connected : ReachLayer.Branch);
            }
        }
        // Parallel sunlight enters through separate moving gaps on the surface.
        // Broad, uneven curtains fade out before reaching the coral; only the
        // pools above describe where the light meets the ground.
        for (int shoal=0;shoal<stations;shoal++)
        {
            for (int beam=1;beam<=3;beam++)
            {
                int start=grains.Count;
                Vector3 foot=feet[shoal,beam];
                float phase=.71f+1.53f*shoal+2.36f*beam;
                Vector3 source=foot+new Vector3(3.8f+.61f*S(phase),11.2f+C(phase),4.45f+.84f*C(1.4f*phase));
                for (int i=0;i<1900;i++)
                {
                    float u=R(),cross=Bell(), thickness=Bell();
                    float width=.31f+.53f*u+.14f*S(8.1f*u+phase);
                    Vector3 p=Vector3.Lerp(source,foot,u);
                    p.x+=cross*width;
                    p.z+=.35f*cross+thickness*(.61f+.71f*u);
                    float seam=.5f+.5f*C(3.7f*cross+phase+.64f*S(p.z*.93f+u*4.0f));
                    float fog=.5f+.5f*S(.76f*p.y+.43f*p.z+.8f*C(p.x*.71f+.21f*p.z)+phase);
                    float falloff=Mathf.Sin(Mathf.PI*u)*(.35f+.65f*fog);
                    float light=(.08f+.19f*seam*seam)*falloff;
                    float size=Range(.011f,.025f);
                    SkyMote(p,Color.Lerp(azure,pale,.24f+.5f*seam),light,size,size*.82f,.58f,
                        Motion.Shaft,phase,.8f);
                }
                MarkReach(start,beam==1 ? ReachLayer.Connected : ReachLayer.Branch);
            }
        }
    }
}
}
