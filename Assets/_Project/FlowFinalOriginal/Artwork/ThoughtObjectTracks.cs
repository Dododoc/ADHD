namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using K = MarketMemoryKind;

// Project the reviewed video annotations onto the existing collection layer.
// Only physical objects have a reading. The thought text and its narrative
// cue are deliberately independent of the time the object is on screen.
internal static class ThoughtObjectTracks
{
    internal const string FileName = "thought_objects.json";
    internal static string ReviewPath => Path.GetFullPath(Path.Combine(Application.dataPath,
        "..", "Art", "Review", "thought_objects_1215", FileName));

#pragma warning disable CS0649 // Serialized fields in the team's review JSON
    [Serializable] sealed class Review { public int[] frame; public Item[] items; }
    [Serializable] class Shot { public string cut; public float[] visible_sec; public Key[] keys; }
    [Serializable] sealed class Item : Shot { public string id; public Shot[] also_in; }
    [Serializable] sealed class Key { public float t; public float[] box; }
#pragma warning restore CS0649
    readonly struct Sample
    {
        internal readonly float time;
        internal readonly Vector4 box;
        internal Sample(float t, Vector4 bounds) { time=t; box=bounds; }
        internal Sample(Key key) : this(key.t, new Vector4(key.box[0], key.box[1], key.box[2], key.box[3])) {}
    }

    sealed class Track
    {
        internal MarketMemory memory;
        internal float start, end;
        internal Sample[] keys;
        internal Rect Bounds(float t)
        {
            Vector4 b = keys[0].box;
            for (int i=1; i<keys.Length && keys[i-1].time<t; ++i)
                b = Vector4.Lerp(keys[i-1].box, keys[i].box, Mathf.InverseLerp(keys[i-1].time,keys[i].time,t));
            // Some phone keys are partially below frame.
            return Rect.MinMaxRect(Mathf.Max(0,b.x), Mathf.Max(0,b.y), Mathf.Min(1920,b.x+b.z), Mathf.Min(1080,b.y+b.w));
        }
    }

    static Dictionary<string,List<Track>> tracks;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => tracks = null;

    internal static void Load()
    {
        if (tracks != null) return;
        string path = Application.isEditor ? ReviewPath : Path.Combine(Application.streamingAssetsPath,FileName);
        tracks = new Dictionary<string,List<Track>>(StringComparer.Ordinal);
        try
        {
            var review = JsonUtility.FromJson<Review>(File.ReadAllText(path));
            if (review?.frame?.Length != 2 || review.frame[0] != 1920 || review.frame[1] != 1080 || review.items == null)
                throw new InvalidDataException("Expected a 1920 x 1080 object review.");
            foreach (var item in review.items)
            {
                AddShot(item.id, item);
                if (item.also_in != null)
                    foreach (var shot in item.also_in) AddShot(item.id, shot);
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                  e is ArgumentException || e is InvalidDataException)
        {
            tracks.Clear();
            Debug.LogWarning("물건 좌표를 읽지 못해 기존 수집 위치를 사용합니다. " + e.Message);
        }
    }

    // The review is in pre-edit 24 fps footage. Undo only the trims affecting
    // reviewed props (Tools/opening_memo_1216.py and Tools/pace_1216.py).
    // The player, subtitles, phone overlay and sounds already use the new cut.
    static float ReviewFrame(string cut, float f) => cut switch
    {
        "S0-1" => f + 36,
        "S0-2" => f + Mathf.Clamp(f - 30, 0, 12),
        "M6-2" => f + 120,
        "M2-2" or "M2-2m" or "M2-2s" => f >= 24 ? f + 86 : f,
        "K0a-1" => f >= 139 ? f + 221 : f >= 6 ? f + 54 : f,
        "K0b-1" => f >= 84 ? f + 72 : f,
        "C0-1" => f >= 142 ? f + 84 : f,
        _ => f
    };

    // Only the old fallback regions and the aisle mask use review ratios.
    internal static float ReviewProgress(string cut, float progress) => cut switch
    {
        "S0-1" => ReviewFrame(cut, 61 * progress) / 97,
        "S0-2" => ReviewFrame(cut, 72 * progress) / 84,
        "O-3" => progress * (120f / 192),
        "M6-2" => ReviewFrame(cut, 168 * progress) / 288,
        "M2-2" => ReviewFrame(cut, 250 * progress) / 336,
        "K3-1c" => progress * (150f / 204),
        "C0-1" => ReviewFrame(cut, 182 * progress) / 266,
        _ => progress
    };

    // The diary has a new camera path, not just a shorter running time.
    // Project the original photo box through the same crop as the handwriting.
    internal static void BindDiaryZoom(JToken zoom)
    {
        if (zoom?["D-0"] is not JArray path || path.Count<2 ||
            zoom["crop"] is not JArray crop || crop.Count<4) return;
        Load();
        if (!tracks.TryGetValue("D-0",out var shots)) return;
        foreach(var shot in shots)
        {
            if (shot.memory.Kind!=K.CampPrint) continue;
            Vector4 photo=shot.keys[0].box;
            var keys=new Sample[path.Count];
            for(int i=0;i<keys.Length;i++)
            {
                float e=(float)path[i];
                float x=(float)crop[0]*e, y=(float)crop[1]*e;
                float scale=1920f/Mathf.Max(1f,Mathf.Lerp(1920f,(float)crop[2],e)-x);
                keys[i]=new Sample(i/24f,(photo-new Vector4(x,y,0,0))*scale);
            }
            shot.keys=keys;
            // Once the incoming car dominates the dissolve the photo is gone.
            if (zoom["D-0_fade"] is JArray fade && fade.Count==2)
                shot.end=keys.Length/24f*Mathf.Lerp((float)fade[0],(float)fade[1],.5f);
        }
    }

    static void AddShot(string id, Shot shot)
    {
        if (string.IsNullOrEmpty(shot?.cut) || shot.visible_sec?.Length != 2 || shot.keys == null ||
            shot.keys.Length == 0 || Array.Exists(shot.keys,k => k?.box?.Length != 4)) return;
        var cut = shot.cut;
        var keys = Array.ConvertAll(shot.keys,k => new Sample(k));
        float lo = shot.visible_sec[0], hi = shot.visible_sec[1];
        void Add(string text, K kind = K.CampItem, float from = 0, float to = float.MaxValue, Sample[] samples = null)
        {
            if (!tracks.TryGetValue(cut,out var list)) tracks.Add(cut,list = new List<Track>());
            list.Add(new Track { memory = new MarketMemory(text,kind), start = Mathf.Max(from,lo),
                end = Mathf.Min(to,hi), keys = samples ?? keys });
        }
        // Extra keys measured in the source MP4, converted to review pixels.
        // The 2.6s sample on its own would land on the chair during the pan.
        Sample Frame(int f, int x, int y, int w, int h) =>
            new Sample(f/24f,1.5f*new Vector4(x,y,w,h));
        // Multiple thoughts often share the same prop. Use the best sampled
        // track per prop, including later shots of an initially absent object.
        switch (id)
        {
            case "T001": Add("정육 코너", K.MeatCounter); break;
            case "T002": case "T077": Add("장보기 메모",K.Memo); break;
            case "T003": Add("행사표",K.Sale); break;
            case "T004": Add("시식 코너",K.TastingStand,to:cut=="M2-1" ? 5.8f : hi); break;
            case "T005": Add("휴대폰",K.Phone); break;
            case "T006": case "T083": Add("사진첩",K.Photos); break;
            case "T007": Add("장난감 코너",K.ToyShelf); break;
            case "T008": Add("음료 진열대",K.BottleShelf); break;
            case "T009": Add("맥주 냉장고",K.Chiller); break;
            case "T011": break;   // 12/17 사용자: 이상한 예전 이름표 "지나가는 손님" 뺌
            case "T015": Add("고기 팩",K.MeatPack); break;
            case "T018" when cut=="M1-1m": Add("장보기 메모",K.Memo); break;
            case "T019" when cut=="M2-1": Add("라면 냄비",K.NoodlePot,from:5.8f); break;
            case "T022": Add("라면 상자",K.NoodleBoxes); break;
            case "T036" when cut=="M5-1": Add("고양이 인형",K.PlushCat); break;
            case "T036" when cut=="M5-3" && keys.Length==3:
                // The second review of the same shot (T084) adds an earlier sighting.
                Add("고양이 인형",K.PlushCat,from:3.4f); break;
            case "T037": Add("보냉백",K.CoolerBag); break;
            case "T040" when cut=="C0-2":
                Add("옆자리 가족",samples:new[]{Frame(36,1045,25,155,191), Frame(55,1040,162,162,188)}); break;
            case "T040" when cut=="C1c-1":
                Add("옆자리 가족",from:1.25f,samples:new[]{keys[0],new Sample(2.6f,new Vector4(1040,421,285,172))}); break;
            case "T041" when cut=="C0-2":
                Add("모닥불",samples:new[]{Frame(36,755,190,111,110),Frame(54,768,312,111,106)}); break;
            case "T041" when cut=="C1-1":
                Add("모닥불",samples:new[]{Frame(24,766,318,110,102),Frame(44,606,324,116,112),Frame(63,573,333,116,106)}); break;
            case "T042": Add("연기"); break;
            case "T043" when cut=="C0-2":
                Add("휴대폰",samples:new[]{Frame(36,304,404,56,36),new Sample(2.25f,keys[0].box)}); break;
            case "T043": Add("휴대폰"); break;
            case "T045" when cut=="C0-2":
                Add("캠핑 테이블",samples:new[]{Frame(36,214,305,498,132),new Sample(2.25f,keys[0].box)}); break;
            case "T045": Add("캠핑 테이블",from:2f); break;
            case "T048" when cut=="C1-1":
                Add("장작",samples:new[]{Frame(24,930,345,219,122),Frame(44,777,346,201,119),Frame(63,738,351,210,120)}); break;
            case "T048": Add("장작"); break;
            case "T057": Add("별자리"); break;
            case "T062": Add("친구들"); break;
            case "T063": Add("민수"); break;
            case "T064": Add("스피커"); break;
            case "T073": Add("캠핑 사진",K.CampPrint); break;
            case "T074": Add("아침 약 알림",K.Alert,to:3.6f); break;
            case "T075": Add("휴대폰",K.Phone,from:3.6f); break;
            case "T076" when keys.Length==3:
                // The cat enters after the whip pan, holds, then moves left.
                Add("주차장의 고양이",K.Cat,from:1.84f,samples:new[]{keys[1],
                    new Sample(2.70f, keys[1].box),new Sample(3.4f,keys[2].box)}); break;
            case "T078" when keys.Length==2:
                // Two objects in the same frame. Never interpolate between them.
                Add("정육 코너",K.MeatCounter,samples:new[]{keys[0]});
                Add("행사표",K.Sale,samples:new[]{keys[1]}); break;
            case "T080": Add("정육 코너",K.MeatCounter); break;
            case "T081" when keys.Length==3:
                Add("시식 컵",K.Sample,to:3.1f,samples:new[]{keys[0],keys[1]});
                Add("라면 냄비",K.NoodlePot,from:3.1f,samples:new[]{keys[2]}); break;
            case "T082": Add("휴대폰",K.Phone); break;
            case "T084": Add("고양이 인형",K.PlushCat,from:1.7f,to:3.4f); break;
            case "T085": Add("장난감 코너",K.ToyShelf); break;
            case "T086": Add("블록 상자",K.Bricks,from:3.1f,to:5.2f); break;
            case "T087": Add("고양이 캔맥주",K.CatCan); break;
            case "T088": Add("시계",K.Clock); break;
            case "T089": case "T090": case "T091": case "T092": case "T093":
            case "T094": case "T095": case "T096": case "T098": case "T099":
            case "T100": case "T101": case "T102": case "T103": Add("휴대폰",K.Phone); break;
            case "T104": Add("장바구니",K.Basket); break;
            case "T105":
                // The two review crops straddle a whip pan. Re-anchor both
                // still views of the cart and follow the blue shirt separately.
                Add("장바구니", K.Basket, to:7.55f, samples:new[]{
                    Frame(168,498,172,365,390),Frame(181,769,197,388,429)});
                Add("민수", K.Camper, from:8.75f, to:9.4f, samples:new[]{
                    Frame(210,0,190,192,375),Frame(213,190,205,155,354),Frame(216,308,219,160,326),
                    Frame(219,394,240,141,287),Frame(222,471,250,133,272),Frame(225,516,264,132,250)});
                Add("장바구니", K.Basket, from:10.35f, samples:new[]{
                    Frame(249,609,185,361,389),Frame(257,478,161,380,390)});
                break;
            case "T108": Add("노을",K.Sunset); break;
            case "T109": Add("불판",K.Grill); break;
            case "T110": Add("불판",to:5.5f); break;
            case "T111": Add("고기",from:5.5f); break;
            case "T112": Add("탄 고기"); break;
            case "T117": Add("텐트"); break;
            case "T118": Add("모닥불"); break;
            case "T119": Add("무릎"); break;
            case "T120": Add("고양이 캔맥주"); break;
            case "T121": Add("접시"); break;
            case "T127": Add("캠핑 사진"); break;
            case "T128": Add("바닥 얼룩"); break;
        }
    }

    static string Framing(string cut) => cut switch
    {
        "M3-1sp" => "M3-1s",
        "M4-1p" or "M4-1gp" or "M4-1g" => "M4-1",
        "M3-2p" or "M4-2" or "M4-2p" or "M4-2t" => "M3-2",
        "K2h-1m" or "K2h-1n" => "K2h-1",
        "E2-2b" => "E2-2", "E6-1d" => "E6-1", "E6-2d" => "E6-2",
        _ => cut
    };

    // Both mouse and calibrated gaze arrive in film UV (bottom left). Units
    // become full-wall coordinates only when the stroke leaves the lower film.
    internal static MarketMemory Resolve(string cut, float seconds, Vector2 uv, bool eyes,
        MarketMemory fallback, out Vector2 launch)
    {
        launch = uv;
        if (string.IsNullOrEmpty(cut) || !float.IsFinite(seconds) || seconds < 0 ||
            !(uv.x>=0 && uv.x<=1 && uv.y>=0 && uv.y<=1)) return default;
        Load();
        if (!tracks.TryGetValue(Framing(cut),out var candidates)) return fallback;
        seconds=ReviewFrame(cut,seconds*24f)/24f;
        Vector2 p = new(uv.x*1920f,(1-uv.y)*1080f);
        float best=float.PositiveInfinity;
        Rect box = default;
        Track hit=null;
        foreach (var obj in candidates)
        {
            if (seconds<obj.start || seconds>obj.end) continue;
            var b=obj.Bounds(seconds);
            if (b.width<=0 || b.height<=0) continue;
            var distance=Vector2.Max(Vector2.zero, new Vector2(Mathf.Abs(p.x-b.center.x),Mathf.Abs(p.y-b.center.y))-b.size*.5f);
            // Prefer a small prop over the table beneath it. The margin
            // penalizes near misses without turning a large box into a magnet.
            if (distance.x>(eyes?46:0) || distance.y>(eyes?30:0)) continue;
            float score=b.width*b.height + distance.sqrMagnitude*120f;
            if (score >= best) continue;
            hit=obj; box=b; best=score;
        }
        if (hit==null)
        {
            // Old storyboard boxes can stay at the last position for half a
            // cut. Only keep props that are independent of the reviewed track.
            if (fallback.Text == null) return default;
            if ((cut is "MA-2" or "MA-5" or "MA-6" or "M1-1m" or "S0-1") &&
                (fallback.Kind is K.Phone or K.Photos or K.Memo)) return default;
            if ((cut is "M5-1" or "M5-3") && (fallback.Kind is K.Cat or K.Bricks)) return default;
            foreach (var obj in candidates)
                if (obj.memory.Text==fallback.Text || (obj.memory.Kind!=K.CampItem && obj.memory.Kind==fallback.Kind))
                    return default;
            return fallback;
        }
        if (hit.memory.Text=="별자리" && fallback.Text=="연기") return fallback;
        // A broad field (stars or display) emits near the eye. A tiny moving
        // subject emits from its body even when the sample was on its edge.
        Vector2 offset = p-box.center;
        var origin=box.center+new Vector2(
            Mathf.Clamp(offset.x,-.42f*box.width,.42f*box.width)*Mathf.SmoothStep(.12f,1f,box.width/560f),
            Mathf.Clamp(offset.y,-.42f*box.height,.42f*box.height)*Mathf.SmoothStep(.12f,1f,box.height/350f));
        launch=new Vector2(origin.x/1920f,1f-origin.y/1080f);
        return hit.memory;
    }
}

#if UNITY_EDITOR
// Ship the same read-only review used in Play Mode, without the JPEGs.
internal sealed class ThoughtObjectBuild : UnityEditor.Build.BuildPlayerProcessor
{
    public override void PrepareForBuild(UnityEditor.Build.BuildPlayerContext context)
    {
        context.AddAdditionalPathToStreamingAssets(ThoughtObjectTracks.ReviewPath, ThoughtObjectTracks.FileName);
    }
}
#endif
}
