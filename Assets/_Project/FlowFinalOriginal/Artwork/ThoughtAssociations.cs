// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

// Coordinates are lower-left viewport UV. Narrative links transmit attention before
// geometry moves; the current settles on a phrase while it is actually being read.
internal sealed class ThoughtAssociations
{
    private readonly Vector2[] home, travel, offset, velocity, peer, extent;
    private readonly float[] memory, signal, arriving;
    private readonly float[,] affinity;
    private readonly int[] neighbour;
    private readonly int count;
    private int previousFocus = -1;
    private float focusTime;
    private bool sentPulse;
    // Two waves can cross when attention moves between sentences.
    private readonly float[,] travelSeconds;
    private readonly int[] waveSource = { -1, -1 };
    private readonly float[] waveStart = new float[2];
    private int nextWave;
    private int lastRead = -1;
    private float lastReadAt;
    internal int ThreadFrom { get; private set; } = -1;
    internal int ThreadTo { get; private set; } = -1;
    internal float ThreadStarted { get; private set; }

    private bool routesReady;

    internal ThoughtAssociations(int count)
    {
        this.count = count;
        extent = new Vector2[count];
        home = new Vector2[count];
        travel = new Vector2[count];
        offset = new Vector2[count];
        velocity = new Vector2[count];
        peer = new Vector2[count];
        memory = new float[count];
        signal = new float[count];
        arriving = new float[count];
        affinity = new float[count,count];
        travelSeconds = new float[count,count];
        neighbour = new int[count];
        for (int i = 0; i < count; ++i) neighbour[i] = i;
    }

    internal void Place(int index, Vector2 position, Vector2 maxTravel,Vector2 halfSize)
    {
        home[index] = peer[index] = position;
        travel[index] = maxTravel;
        extent[index] = halfSize;
    }

    internal void Relate(int a, int b, float strength)
    {
        if (a == b) return;
        routesReady = false;
        affinity[a,b] = affinity[b,a] = Mathf.Max(affinity[a,b],strength);
    }

    internal float Affinity(int a, int b) => affinity[a,b];
    internal Vector2 Position(int i) => home[i] + offset[i];
    internal Vector2 HalfSize(int i) => extent[i];
    internal Vector2 Offset(int i) => offset[i];
    internal Vector2 Peer(int i) => peer[i];
    internal float Memory(int i) => memory[i];
    internal float Signal(int i) => signal[i];
    internal int Neighbour(int i) => neighbour[i];

    private void SendWave(int source)
    {
        if (!routesReady)
        {
            for (int a=0;a<count;a++)
            for (int b=0;b<count;b++)
                travelSeconds[a,b]=a==b ? 0 : affinity[a,b]>0 ? Crossing(a,b) : float.PositiveInfinity;
            for (int via=0;via<count;via++)
            for (int a=0;a<count;a++)
            for (int b=0;b<count;b++)
                travelSeconds[a,b]=Mathf.Min(travelSeconds[a,b],travelSeconds[a,via]+travelSeconds[via,b]);
            routesReady=true;
        }
        float now = Time.unscaledTime;
        if (lastRead >= 0 && lastRead != source && now - lastReadAt < 5.5f)
        {
            ThreadFrom = lastRead;
            ThreadTo = source;
            ThreadStarted = now;
        }
        lastRead = source;
        lastReadAt = now;
        waveSource[nextWave]=source;
        waveStart[nextWave]=Time.unscaledTime;
        nextWave=1-nextWave;
    }

    private float Crossing(int a,int b) =>
        .22f+Vector2.Distance(home[a],home[b])*(1.08f+.55f*(1-affinity[a,b]));

    internal float WaveFront(int a,int b,int wave,float now)
    {
        int source=waveSource[wave];
        if (source<0) return -2;
        float ta=travelSeconds[source,a], tb=travelSeconds[source,b];
        float progress=(now-waveStart[wave]-Mathf.Min(ta,tb))/Crossing(a,b);
        if (progress<-.16f || progress>1.16f) return -2;
        return ta<=tb ? progress : 1-progress;
    }

    private float ArrivingWave(int node)
    {
        float value=0;
        for (int w=0;w<2;w++)
        {
            int source=waveSource[w];
            if(source<0) continue;
            float age=Time.unscaledTime-waveStart[w]-travelSeconds[source,node];
            if(age>=0 && age<.9f) value=Mathf.Max(value,Mathf.Sin(age/.9f*Mathf.PI)*(1-age/.9f));
        }
        return value;
    }

    internal void Step(float dt, float time, int focus, int locked, float emission, UpperProjectionFlowField field)
    {
        dt = Mathf.Clamp(dt,0,.085f);
        if (focus != previousFocus)
        {
            previousFocus = focus;
            focusTime = 0;
            sentPulse = false;
        }
        if (focus >= 0)
        {
            focusTime += dt;
            if (lastRead == focus) lastReadAt = Time.unscaledTime;
            if (!sentPulse && focusTime >= .28f)
            {
                field?.Pulse(Position(focus), .34f*emission);
                SendWave(focus);
                sentPulse = true;
            }
        }
        for (int i = 0; i < count; i++)
        {
            float rate = i == focus ? 1.16f : .33f;
            memory[i] = Mathf.Lerp(memory[i], i == focus ? 1 : 0, 1-Mathf.Exp(-dt*rate));
        }
        for (int i = 0; i < count; i++)
        {
            int bestPeer = neighbour[i];
            float bestScore = -1;
            float pressure = ArrivingWave(i);
            Vector2 attraction = Vector2.zero;
            for (int j = 0; j < count; j++)
            {
                float link = affinity[i,j];
                Vector2 delta = home[j]-home[i];
                float distance = Mathf.Max(.052f,delta.magnitude);
                if (i != j && memory[j] > .002f)
                    attraction += delta/distance * memory[j] * (link > 0 ? .044f*link : -.015f/(1+3*distance));
                if (link <= 0) continue;
                float transfer = Mathf.Max(memory[j],signal[j]*.39f)*link;
                pressure = Mathf.Max(pressure,transfer);
                float score = link*(.13f + .14f/(.2f+distance) + .84f*memory[j] + .36f*signal[j]);
                if (j == neighbour[i]) score += .09f;
                if (score <= bestScore) continue;
                bestPeer = j;
                bestScore = score;
            }
            neighbour[i] = bestPeer;
            // Two coupled relaxation stages delay the peak at the receiving phrase.
            float reach = Vector2.Distance(home[i],home[bestPeer]);
            arriving[i] = Mathf.Lerp(arriving[i],pressure,1-Mathf.Exp(-dt/(.19f+.52f*reach)));
            signal[i] = Mathf.Lerp(signal[i],arriving[i],1-Mathf.Exp(-dt/(.31f+.48f*reach)));
            peer[i] = Vector2.Lerp(peer[i],Position(bestPeer),1-Mathf.Exp(-dt*2.4f));
            if (i == focus || i == locked)
            {
                velocity[i] = Vector2.zero;
                continue;
            }
            Vector4 current = field == null ? Vector4.zero : field.Sample(Position(i));
            Vector2 localCurrent = new Vector2(current.x,current.y);
            Vector2 free = Vector2.Scale(ThoughtFringe.AirDrift(i,time),travel[i])*.47f;
            Vector2 destination = free + attraction*emission + localCurrent*(.16f+.13f*((i*7)%4));
            destination.x = Mathf.Clamp(destination.x,-travel[i].x,travel[i].x);
            destination.y = Mathf.Clamp(destination.y,-travel[i].y,travel[i].y);
            float response = 2.8f+.25f*(i%4);
            velocity[i] += dt*(response*response*(destination-offset[i])-2*response*velocity[i]);
            offset[i] += velocity[i]*dt;
        }
    }
}
}
