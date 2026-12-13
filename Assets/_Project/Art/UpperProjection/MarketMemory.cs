using System.Collections.Generic;
using UnityEngine;

internal enum MarketMemoryKind { Meat, Memo, Bricks, Sale, Ramen, Phone, Photos, Chat, Tent, Beer, Basket, Checkout, Cat, Sample,
    Music, Crowd, Outing, Baby, Character, CoolerBag, Marshmallow }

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
    int observations;
    double lastCapture = double.NaN;
    internal const double MaxCaptureGap = .22;

    internal bool Observe(MarketMemory hit, float dt)
    {
        lastCapture = double.NaN;
        if (hit.Text != candidate || hit.Kind != candidateKind)
        {
            candidate = hit.Text;
            candidateKind = hit.Kind;
            held = 0;
        }
        return Credit(hit, Mathf.Clamp(dt,0,.085f));
    }

    internal bool ObserveGaze(MarketMemory hit, double capturedAt)
    {
        if (hit.Text == null || !double.IsFinite(capturedAt))
        {
            BreakFixation();
            return false;
        }
        if (capturedAt <= lastCapture) return false;
        double interval = capturedAt - lastCapture;
        lastCapture = capturedAt;
        if (hit.Text != candidate || hit.Kind != candidateKind || !double.IsFinite(interval) || interval > MaxCaptureGap)
        {
            candidate = hit.Text;
            candidateKind = hit.Kind;
            observations = 1;
            held = 0;
            return false;
        }
        observations++;
        return Credit(hit, (float)interval, observations >= 4);
    }

    bool credited;
    bool Credit(MarketMemory hit, float interval, bool enoughSamples = true)
    {
        if (held == 0f) credited = false;
        if (candidate == null) return false;
        float before = held;
        held += interval;
        if (held < ReadSeconds || !enoughSamples) return false;
        bool first = !credited;
        credited = true;
        float increment = first ? held : held-before;
        for (int i = 0; i < readings.Count; i++)
        {
            var old = readings[i];
            if (old.Kind != hit.Kind || old.Text != hit.Text) continue;
            readings[i] = new MarketMemory(hit.Text,hit.Kind,hit.Word,old.Attention+increment);
            return first;
        }
        readings.Add(new MarketMemory(hit.Text,hit.Kind,hit.Word,increment));
        return true;
    }

    internal void BreakFixation()
    {
        candidate = null;
        held = 0;
        observations = 0;
        lastCapture = double.NaN;
        credited = false;
    }
    internal void Clear() { readings.Clear(); BreakFixation(); }
    internal IReadOnlyList<MarketMemory> Readings => readings;
}

public sealed partial class UpperProjectionParticles
{
    readonly MarketMemoryTrail marketWordReads = new();
    readonly MarketMemoryTrail lowerBeforeChoice = new();
    readonly MarketMemoryTrail lowerAfterChoice = new();

    static readonly MarketMemoryKind[] WordKinds = {
        MarketMemoryKind.Meat,MarketMemoryKind.Memo,MarketMemoryKind.Bricks,MarketMemoryKind.Sale,
        MarketMemoryKind.Ramen,MarketMemoryKind.Phone,MarketMemoryKind.Photos,MarketMemoryKind.Tent,
        MarketMemoryKind.Music,MarketMemoryKind.Crowd,MarketMemoryKind.Outing,MarketMemoryKind.Checkout,
        MarketMemoryKind.Baby,MarketMemoryKind.Character
    };

    internal MarketMemory MarketWordMemory(int word) =>
        new(CompanionMainText(word),WordKinds[word],word);

    internal MarketMemory MarketStoryMemory(int word, int branch)
    {
        // The caption here is the exact phrase that LowerScreen.Land is displaying.
        MarketMemoryKind kind = branch switch {
            0 => MarketMemoryKind.Meat, 1 => MarketMemoryKind.Memo,
            2 => word==13 ? MarketMemoryKind.Character : MarketMemoryKind.Bricks,
            3 => MarketMemoryKind.CoolerBag, 4 => MarketMemoryKind.Sample,
            5 => MarketMemoryKind.Chat, 6 => MarketMemoryKind.Photos,
            7 => MarketMemoryKind.Marshmallow,
            _ => throw new System.ArgumentOutOfRangeException(nameof(branch))
        };
        return new MarketMemory(CompanionStory(branch),kind,word);
    }

    internal bool ObserveLower(MarketMemory hit, bool afterChoice)
    {
        var current = afterChoice ? lowerAfterChoice : lowerBeforeChoice;
        (afterChoice ? lowerBeforeChoice : lowerAfterChoice).BreakFixation();
        return current.Observe(hit,Time.unscaledDeltaTime);
    }

    internal bool ObserveLowerGaze(MarketMemory hit, bool afterChoice, double capturedAt)
    {
        (afterChoice ? lowerBeforeChoice : lowerAfterChoice).BreakFixation();
        return (afterChoice ? lowerAfterChoice : lowerBeforeChoice).ObserveGaze(hit, capturedAt);
    }

    internal void BreakLowerReadings()
    {
        lowerBeforeChoice.BreakFixation();
        lowerAfterChoice.BreakFixation();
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

