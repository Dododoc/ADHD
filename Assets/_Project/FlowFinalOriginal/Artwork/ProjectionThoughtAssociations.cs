// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

public sealed partial class UpperProjectionParticles
{
    private ThoughtAssociations marketAssociations;
    private readonly Vector4[] thoughtNodes = new Vector4[BranchCount + 6];
    private readonly Vector4[] thoughtPeers = new Vector4[BranchCount + 6];
    private static readonly int NodesId = Shader.PropertyToID("_ThoughtNodes");
    private static readonly int PeersId = Shader.PropertyToID("_ThoughtPeers");
    private Vector2 uvOrigin, uvRight, uvUp;

    private void BuildAssociations()
    {
        ResetMarketReads();
        if (projectionCamera == null || !ViewportOnPaper(Vector2.zero,out Vector3 origin) ||
            !ViewportOnPaper(Vector2.right,out Vector3 right) ||
            !ViewportOnPaper(Vector2.up,out Vector3 top)) return;
        uvOrigin = origin;
        uvRight = (Vector2)right-uvOrigin;
        uvUp = (Vector2)top-uvOrigin;
        marketAssociations = new ThoughtAssociations(thoughtNodes.Length);
        for (int i = 0; i < thoughtNodes.Length; i++)
        {
            Vector3 center = FieldBounds(i).center;
            center.z = 0;
            Vector2 uv = ThoughtViewport(center);
            uv.y = 1-uv.y;
            Vector2 range = thoughtTravel[i];
            marketAssociations.Place(i, uv, new Vector2(range.x/Mathf.Max(.01f,uvRight.magnitude),
                range.y/Mathf.Max(.01f,uvUp.magnitude)),ThoughtViewportBounds(FieldBounds(i)).size*.5f);
            for (int j = 0; j < i; j++)
                if (BranchForWord(i) == BranchForWord(j)) marketAssociations.Relate(i,j,1);
        }
        // Additional associations between main sentences: grilling/sampling, shopping/list,
        // toy/plush cat, phone/photos and the previous camping trip.
        marketAssociations.Relate(0,4,.87f);
        marketAssociations.Relate(0,7,.83f);
        marketAssociations.Relate(0,1,.68f);
        marketAssociations.Relate(1,3,.85f);
        marketAssociations.Relate(2,6,.70f);
        marketAssociations.Relate(5,6,.85f);
        marketAssociations.Relate(6,7,.71f);
        marketAssociations.Relate(3,4,.63f);
    }

    private Vector2 MarketPaper(Vector2 uv) => uvOrigin + uvRight*uv.x + uvUp*uv.y;

    private void MoveMarketThoughts(float age)
    {
        // The upper-only scene has no lower frame. Keep actual readable word fixations
        // separately from the simulated attention that naturally spreads to its neighbours.
        if (!CompanionMode)
        {
            bool seen=stage==Stage.Main && cursorWasInside && dwellWord>=0 && PlaybackNow-dwellLastSeen<.085f;
            marketWordReads.Observe(seen ? MarketWordMemory(dwellWord) : default,Time.unscaledDeltaTime);
        }
        if (marketAssociations == null) return;
        float arrival = Mathf.SmoothStep(0,1,Mathf.Clamp01(age/3));
        float peak = 0;
        var tails = marketPreview.Active;
        float rise = tails == null ? 0 : Mathf.SmoothStep(0,1,(PlaybackNow-marketPreview.Since)/.36f);
        float emphasis = rise * Mathf.SmoothStep(0,1,(DwellDuration-(PlaybackNow-dwellStart))/ThoughtFringe.ReturnSeconds);
        marketAssociations.Step(Time.unscaledDeltaTime,age,dwellWord,-1,arrival,gazeFlow);
        for (int i = 0; i < thoughtNodes.Length; i++)
        {
            Vector2 offset = marketAssociations.Offset(i);
            Vector2 move = (uvRight*offset.x + uvUp*offset.y)*arrival;
            thoughtOffsets[i] = new Vector4(move.x,move.y,0,0);
            // xyz is also used for hit testing. w < 0 settles the parent, w > 0 dims its neighbours.
            if (i == marketPreview.Word) thoughtOffsets[i].w = -rise;
            else if (emphasis > 0)
            {
                Rect area = ThoughtViewportBounds(DriftingBounds(i));
                float shade = tails.Covers(area) ? .035f : i < BranchCount ? .60f : .51f;
                thoughtOffsets[i].w = (1-shade)*emphasis;
            }
            Vector2 center = (Vector2)FieldBounds(i).center + move;
            Vector2 peer = MarketPaper(marketAssociations.Peer(i));
            float memory = marketAssociations.Memory(i), received = marketAssociations.Signal(i);
            peak = Mathf.Max(peak,memory);
            thoughtNodes[i] = new Vector4(center.x,center.y,memory,received);
            float strength = marketAssociations.Affinity(i,marketAssociations.Neighbour(i));
            thoughtPeers[i] = new Vector4(peer.x,peer.y,strength,arrival);
        }
        properties.SetVectorArray("_ThoughtOffsets",thoughtOffsets);
        properties.SetFloat("_FocusPeak",peak);
        properties.SetVectorArray(NodesId,thoughtNodes);
        properties.SetVectorArray(PeersId,thoughtPeers);
    }
}

internal sealed partial class CampChapter
{
    private ThoughtAssociations campAssociations;
    private const int CampStreamCount = 3;
    private readonly Vector4[] campStreamA = new Vector4[CampStreamCount];
    private readonly Vector4[] campStreamB = new Vector4[CampStreamCount];
    private readonly int[] streamOrigin = { -1,-1,-1 };
    private readonly int[] streamTarget = { -1,-1,-1 };

    private static Vector2 CampUV(Vector2 topOrigin) => new(topOrigin.x,1-topOrigin.y);

    private void BuildCampAssociations()
    {
        campAssociations = new ThoughtAssociations(CampThoughts.Main.Length);
        for (int i = 0; i < CampThoughts.Main.Length; i++)
        {
            campAssociations.Place(i,CampUV(CampThoughts.MainPositions[i]),driftTravel[i],mainHitSizes[i]*.45f);
            for (int j = 0; j < i; j++)
            {
                int shared = 0;
                foreach (int tail in CampThoughts.Main[i].Connections)
                    if (System.Array.IndexOf(CampThoughts.Main[j].Connections,tail) >= 0) shared++;
                if (shared > 0) campAssociations.Relate(i,j,Mathf.Min(1,.64f+.18f*shared));
            }
        }
    }

    private void MoveCampThoughts(float now)
    {
        // Pin both the word under the eye and the parent whose grains have opened into tails.
        campAssociations.Step(Time.unscaledDeltaTime,now-began,focus,mainIndex,1,gazeFlow);
        for (int i = 0; i < driftOffsets.Length; i++)
        {
            Vector2 displacement = campAssociations.Offset(i);
            driftOffsets[i] = new Vector2(displacement.x,-displacement.y);
        }
    }

    private void BindCampStreams(Material material)
    {
        if (campAssociations == null) return;
        float visible = phase == Phase.Looking ? 1 :
            phase == Phase.Gathering ? 1-Ease((PlaybackTime-phaseStarted)/GatherSeconds) : 0;
        // Keep three lanes alive independently. A looked-away-from thought leaves
        // its current in place as newer lanes emerge, rather than reconnecting lines.
        int parent = focus >= 0 ? focus : mainIndex;
        int slot = -1;
        if (parent >= 0)
        {
            for (int i = 0; i < CampStreamCount; i++)
                if (streamOrigin[i] == parent) { slot = i; break; }
            if (slot < 0)
            {
                slot = 0;
                for (int i = 1; i < CampStreamCount; i++)
                    if (campStreamA[i].z < campStreamA[slot].z) slot = i;
                streamOrigin[slot] = parent;
                streamTarget[slot] = campAssociations.Neighbour(parent);
                campStreamA[slot].z = 0;
            }
        }
        for (int i = 0; i < CampStreamCount; i++)
        {
            int a = streamOrigin[i], b = streamTarget[i];
            if (a < 0 || b < 0) continue;
            Vector2 from = CampUV(MainPosition(a)), to = CampUV(MainPosition(b));
            float activity = Mathf.Max(campAssociations.Memory(a),.52f*campAssociations.Signal(a));
            float opacity = Mathf.Lerp(campStreamA[i].z,visible*activity,1-Mathf.Exp(-Time.unscaledDeltaTime*2));
            campStreamA[i] = new Vector4(from.x,from.y,opacity,a);
            campStreamB[i] = new Vector4(to.x,to.y,campAssociations.Signal(b),b);
        }
        material.SetVectorArray("_CampStreamA",campStreamA);
        material.SetVectorArray("_CampStreamB",campStreamB);
    }
}
}
