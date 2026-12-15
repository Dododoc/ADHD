// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;

internal enum MarketMemoryKind { Meat, Memo, Bricks, Sale, Ramen, Phone, Photos, Chat, Tent, Beer, Basket, Checkout, Cat, Sample,
    Music, Crowd, Outing, Baby, Character, CoolerBag, Marshmallow, CampItem,
    ParkedCar, Cabbage, WaterBottle, Clock, Chiller, ShoppingBag, Rabbit,
    Campfire, Firewood, StringLights, Constellation, Smoke, CampTable, CampChair, CharredMeat, Grill,
    Tongs, Lantern, Tarp, Plates, PaperCup, Lettuce, Pine,
    MeatCounter, TastingStand, ToyShelf, BottleShelf, NoodleBoxes, PlushCat, CatCan, Shopper,
    Family, Friends, Camper, Sunset, CampPrint, Knees, Spill, Speaker, NoodlePot, Alert, MeatPack }

internal readonly struct MarketMemory
{
    internal readonly string Text;
    internal readonly MarketMemoryKind Kind;
    internal readonly int Word;
    internal readonly float Attention;

    internal MarketMemory(string text, MarketMemoryKind kind, int word = -1, float attention = 0)
    {
        Text = text;
        Kind = kind;
        Word = word;
        Attention = attention;
    }
}

internal sealed class MarketMemoryTrail
{
    const float ReadSeconds = .30f;
    readonly List<MarketMemory> readings = new();
    string candidate;
    MarketMemoryKind candidateKind;
    float held;

    internal bool Observe(MarketMemory hit, float dt)
    {
        if (hit.Text != candidate || hit.Kind != candidateKind)
        {
            candidate = hit.Text;
            candidateKind = hit.Kind;
            held = 0;
        }
        if (candidate == null) return false;
        float before = held;
        held += Mathf.Clamp(dt,0,.085f);
        if (held < ReadSeconds) return false;
        // Count the first fixation only after it has actually crossed the dwell threshold.
        float increment = before < ReadSeconds ? held : held-before;
        for (int i = 0; i < readings.Count; i++)
        {
            var old = readings[i];
            if (old.Kind != hit.Kind || old.Text != hit.Text) continue;
            readings[i] = new MarketMemory(hit.Text,hit.Kind,hit.Word,old.Attention+increment);
            return before < ReadSeconds;
        }
        readings.Add(new MarketMemory(hit.Text,hit.Kind,hit.Word,increment));
        return true;
    }

    internal void BreakFixation() { candidate = null; held = 0; }
    internal void Clear() { readings.Clear(); BreakFixation(); }
    internal IReadOnlyList<MarketMemory> Readings => readings;
}

public sealed partial class UpperProjectionParticles
{
    // The arrival plays inside MarketFilm, the later camping cuts share the ending sky.
    // Neither list is a market keepsake or a source for a narrative choice.
    internal MarketWordGathering CampArrivalFilm => branchFilm;
    internal MarketWordGathering OpeningFilm => wordGathering;
    internal MarketWordGathering StartCampReadings() => new(projectionCamera,lettering);
    readonly MarketMemoryTrail marketWordReads = new();
    readonly MarketMemoryTrail lowerBeforeChoice = new();
    readonly MarketMemoryTrail lowerAfterChoice = new();

    static readonly MarketMemoryKind[] WordKinds = {
        MarketMemoryKind.Meat,MarketMemoryKind.Memo,MarketMemoryKind.Bricks,MarketMemoryKind.Sale,
        MarketMemoryKind.Ramen,MarketMemoryKind.Phone,MarketMemoryKind.Photos,MarketMemoryKind.Tent,
        MarketMemoryKind.Music,MarketMemoryKind.Crowd,MarketMemoryKind.Outing,MarketMemoryKind.Checkout,
        MarketMemoryKind.Baby,MarketMemoryKind.Beer
    };

    internal MarketMemory MarketWordMemory(int word) =>
        new(CompanionMainText(word),WordKinds[word],word);

    internal MarketMemory MarketStoryMemory(int word)
    {
        // A keepsake follows the selected sentence, even when several parents share it.
        var kind=SelectedMarketTail switch {
            "m_color" or "m_plenty" or "m_howmuch" => MarketMemoryKind.Meat,
            "m_list" => MarketMemoryKind.Memo,
            "m_pricey" or "m_kids" or "m_s2" => MarketMemoryKind.Bricks,
            "m_catdoll" or "m_catdoll_q" => MarketMemoryKind.Cat,
            "m_bag" => MarketMemoryKind.Beer,   // 12/15 밤 문구가 "1+1이면 두 캔 사야지"로 (보냉백이 화면에 없음, Dododoc, Docs/COLLAB.md). 예전 CoolerBag
            "m_cute" or "m_dmart" => MarketMemoryKind.Beer,
            "m_smell" or "m_put" => MarketMemoryKind.Ramen,
            "m_taste" or "m_yum" => MarketMemoryKind.Sample,
            "m_shop" => MarketMemoryKind.Basket,
            "m_katalk" or "m_team" or "m_homework" or "m_notice" or "m_katalk_memo" or "m_notice_memo" => MarketMemoryKind.Chat,   // 12/15 밤 _memo = 폰 메모 쪽 문구 (Dododoc)
            "m_where" or "m_longtime" or "m_longtime_n" => MarketMemoryKind.Photos,
            "m_mallow" => MarketMemoryKind.Marshmallow,
            "m_catbeer_q" => MarketMemoryKind.Beer, "m_catcamp" => MarketMemoryKind.Photos, "m_catsend" => MarketMemoryKind.Chat,   // 12/15 고양이 사진 쪽 새 꼬리 (Dododoc, Docs/COLLAB.md)
            _ => WordKinds[word]
        };
        return new MarketMemory(CompanionStory(word),kind,word);
    }

    internal bool ObserveLower(MarketMemory hit, bool afterChoice)
    {
        var current = afterChoice ? lowerAfterChoice : lowerBeforeChoice;
        (afterChoice ? lowerBeforeChoice : lowerAfterChoice).BreakFixation();
        return current.Observe(hit,Time.unscaledDeltaTime);
    }

    internal void ResetMarketReads()
    {
        marketWordReads.Clear();
        lowerBeforeChoice.Clear();
        lowerAfterChoice.Clear();
    }

    internal void ForgetLowerBranch() => lowerAfterChoice.Clear();

    internal MarketMemory[] VisitMemories()
    {
        if (!CompanionMode)
            return new List<MarketMemory>(marketWordReads.Readings).ToArray();
        var merged = new List<MarketMemory>();
        FillVisitMemories(merged);
        return merged.ToArray();
    }

    private void FillVisitMemories(List<MarketMemory> merged)
    {
        merged.Clear();
        merged.AddRange(lowerBeforeChoice.Readings);
        foreach (var memory in lowerAfterChoice.Readings)
        {
            int match=-1;
            for (int i=0; i<merged.Count; i++)
                if (merged[i].Kind==memory.Kind && merged[i].Text==memory.Text) { match=i; break; }
            if (match<0) merged.Add(memory);
            else merged[match] = new MarketMemory(memory.Text,memory.Kind,memory.Word,merged[match].Attention+memory.Attention);
        }
    }
}
}
