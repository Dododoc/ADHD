// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Grain = FlowFinalOriginal.CampThoughtPuzzle.Grain;

// A study uses the same coloured grains as its full-screen formation. Only the
// subject is present. Its face, turned edges and back each have a surface normal.
internal static class GalleryReliefs
{
    private struct Section { internal int Start, Count; internal byte[] Source; }
    private static readonly Dictionary<string, Section> sections = new();
    private static readonly Dictionary<MarketMemoryKind, List<Grain>> clouds = new();
    private static bool loaded;
    private const int RecordSize = 12;

    internal static bool TryGet(MarketMemoryKind kind, out List<Grain> cloud)
    {
        if (clouds.TryGetValue(kind, out cloud)) return true;
        if (!loaded)
        {
            Open("MarketMemoryReliefs");
            Open("FlowFinalObjectStudies");
            loaded = true;
        }
        string subject = kind switch {
            MarketMemoryKind.Cat => "Feline", MarketMemoryKind.Meat => "Meat",
            MarketMemoryKind.Bricks => "Bricks", MarketMemoryKind.Memo => "Memo",
            MarketMemoryKind.Sale => "Sale", MarketMemoryKind.Phone => "Phone",
            MarketMemoryKind.Ramen => "Ramen", MarketMemoryKind.Beer => "Beer",
            MarketMemoryKind.Tent => "Tent", MarketMemoryKind.Music => "Music",
            _ => kind.ToString()
        };
        if (!sections.TryGetValue(subject, out var entry)) return false;
        var result = new List<Grain>(entry.Count);
        using var reader = new BinaryReader(new MemoryStream(entry.Source, false));
        reader.BaseStream.Position = entry.Start;
        for (int i = 0; i < entry.Count; i++)
        {
            var position = new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) / 12000f;
            var colour = new Vector3(reader.ReadByte(), reader.ReadByte(), reader.ReadByte()) / 255f;
            ushort normal = reader.ReadUInt16();
            float radius = .010f * reader.ReadByte() / 130f;
            result.Add(new Grain(position, radius, normal) { destination = colour });
        }
        clouds.Add(kind, result);
        cloud = result;
        return true;
    }

    private static void Open(string resource)
    {
        var asset = Resources.Load<TextAsset>(resource);
        var packed = asset ? asset.bytes : Array.Empty<byte>();
        if (packed.Length < 8) return;
        using var reader = new BinaryReader(new MemoryStream(packed, false));
        if (reader.ReadUInt32() != 0x3147524D) throw new InvalidDataException("Unknown market relief format");
        int subjects = reader.ReadInt32();
        for (int i = 0; i < subjects; i++)
        {
            string name = reader.ReadString();
            int count = reader.ReadInt32();
            var start = (int)reader.BaseStream.Position;
            long end = start + (long)count * RecordSize;
            if (count < 1 || end > packed.Length) throw new InvalidDataException(name);
            sections.Add(name, new Section { Start = start, Count = count, Source = packed });
            reader.BaseStream.Position = end;
        }
    }
}
}
