using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ADHD.Flow
{
    /// 콘티 프레임(Art/Renders/conti/{컷}_start|end.png)과 컷 정보(Art/Blender/layout/*_cuts.json)를
    /// 저장소에서 바로 읽는다. 에셋으로 복사하지 않으므로 Blender에서 다시 렌더하면 바로 반영된다.
    /// 프로토타입 전용(에디터·개발 PC). 영상이 나오면 LowerScreen이 VideoClip을 쓰도록 바꾼다.
    public static class ContiLibrary
    {
        public struct CutInfo { public float sec; public string note; public string title; }

        static readonly Dictionary<string, Texture2D> texCache = new();
        static Dictionary<string, CutInfo> cuts;

        public static string RepoRoot => Directory.GetParent(Application.dataPath).FullName;

        static string StoryboardRoot => !Application.isEditor && Directory.Exists(Path.Combine(Application.streamingAssetsPath, "Passage"))
            ? Path.Combine(Application.streamingAssetsPath, "Passage") : RepoRoot;

        // Play 때 도메인 리로드를 끄고 있어 static 캐시가 남는다. 지난 Play의 텍스처는 파괴되어 있으므로 시작할 때 비운다
        // (다시 렌더한 콘티와 고친 컷 정보도 이때 새로 읽힘).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { texCache.Clear(); cuts = null; }

        public static Texture2D Frame(string cutId, bool end)
        {
            string key = cutId + (end ? "_end" : "_start");
            if (texCache.TryGetValue(key, out var t)) return t;
            string path = Path.Combine(StoryboardRoot, "Art", "Renders", "conti", key + ".png");
            t = null;
            if (File.Exists(path))
            {
                t = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = key, wrapMode = TextureWrapMode.Clamp };
                if (!t.LoadImage(File.ReadAllBytes(path), true)) { Object.Destroy(t); t = null; }
            }
            if (t == null)
            {
                // 카트 내용별로 나눈 컷(K1-1a · K1-1m 등)의 그림이 아직 없으면 같은 움직임의 기본 컷(K1-1) 그림을 대신 씀
                string baseId = System.Text.RegularExpressions.Regex.Replace(cutId, "(?<=\\d)[a-z]+$", "");
                if (baseId != cutId) { Debug.Log($"[Conti] {key} 없음 → {baseId} 그림으로 대신"); t = Frame(baseId, end); }
                else Debug.LogWarning($"[Conti] 프레임 없음: {path}");
            }
            texCache[key] = t;
            return t;
        }

        public static CutInfo Info(string cutId)
        {
            if (cuts == null) LoadCuts();
            return cuts.TryGetValue(cutId, out var c) ? c : default;
        }

        static void LoadCuts()
        {
            cuts = new Dictionary<string, CutInfo>();
            foreach (var scene in new[] { "mart", "camp" })
            {
                string path = Path.Combine(StoryboardRoot, "Art", "Blender", "layout", scene + "_cuts.json");
                if (!File.Exists(path)) { Debug.LogWarning($"[Conti] 컷 파일 없음: {path}"); continue; }
                foreach (var c in (JArray)JObject.Parse(File.ReadAllText(path))["cuts"])
                {
                    cuts[(string)c["id"]] = new CutInfo
                    {
                        sec = c["sec"] != null && c["sec"].Type != JTokenType.Null ? (float)c["sec"] : 0f,
                        note = (string)c["note"] ?? "",
                        title = (string)c["title"] ?? "",
                    };
                }
            }
        }
    }
}

