using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ADHD.Flow
{
    /// 전시 한 회차의 흐름. flow.json(Tools/build_flow.py가 만듦)을 그대로 따른다. 클릭 콘티(Docs/conti_play.html)와 같은 규칙:
    /// 시작 장면(차 안, 생각이 차례로 뜸) → [마트] 허브 멈춤 · 초기 생각 → 다가가는 컷 → 그 자리 멈춤 · 꼬리 생각 → 결과 컷(필요하면 돌아오는 컷 먼저)
    /// (초기 생각의 routes에 그 꼬리 생각이 있으면 그 컷들) → 계산대 · 결과별 카트 → 캠핑장으로 → [캠핑] 같은 두 단계 → 탄 고기 → 엔딩(캠핑 계열 × 마트 유형) → 일기장 → 처음으로.
    /// 개발 키: → 지금 컷 넘기기, R 처음부터, [ ] 속도 조절.
    public class FlowRunner : MonoBehaviour
    {
        [SerializeField] TextAsset flowJson;
        [SerializeField] ThoughtView thoughts;
        [SerializeField] LowerScreen lower;

        [Header("진행")]
        [Tooltip("콘티 재생 속도 (1 = 컷 길이 그대로). 영상이 들어오면 1로 둠")]
        [SerializeField] float speed = 1f;
        [Tooltip("엔딩이 끝나고 처음으로 돌아가기까지(초)")]
        [SerializeField] float endHoldSeconds = 6f;

        [Header("자동 진행 (시연·테스트, A 키로 켜고 끔)")]
        [SerializeField] bool autoPilot;
        [Tooltip("이 문구가 들어간 생각을 차례로 고름. 다 쓰면 아무거나. 기본 = 추천 경로 M3 → C4 → E4")]
        [SerializeField] string[] autoRoute = { "(진동)", "카톡이 이렇게", "연기 엄청", "별 많다" };
        [SerializeField] float autoPickSeconds = 1.5f;
        int routeAt;

        public bool AutoPilot { get => autoPilot; set => autoPilot = value; }
        public float Speed { get => speed; set => speed = value; }
        /// 마지막으로 찍힌 진행 기록 (테스트에서 읽음)
        public IReadOnlyList<string> Log => log;

        JObject F;
        readonly List<string> log = new();
        Coroutine run;

        void Start()
        {
            F = JObject.Parse(flowJson.text);
            lower.SetLines(F["lines"] as JObject);
            lower.SetPhoneTrack(F["phone_track"] as JObject);   // 12/9: 걸으며 든 폰 위에 통화 화면
            lower.SetSeams(F["seams"] as JArray);   // 12/11: 이어지는 컷 사이 이음새 깜빡임
            Restart();
        }

        void Restart()
        {
            if (run != null) StopCoroutine(run);
            thoughts.ResetView();
            run = StartCoroutine(Run());
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || LowerScreen.MemoOpen) return;
            if (k.rightArrowKey.wasPressedThisFrame) lower.SkipRequested = true;
            if (k.rKey.wasPressedThisFrame) Restart();
            if (k.aKey.wasPressedThisFrame) autoPilot = !autoPilot;
            if (k.rightBracketKey.wasPressedThisFrame) speed = Mathf.Min(8f, speed * 2f);
            if (k.leftBracketKey.wasPressedThisFrame) speed = Mathf.Max(0.25f, speed / 2f);
            lower.Speed = speed;
        }

        IEnumerator Run()
        {
            log.Clear(); routeAt = 0;
            lower.Clear(); lower.SetDim(true);
            lower.Curtain(true, 0f);
            // 0. 시작 (12/5): 고르는 연습 생각 없이 아래 화면이 열리며 차 안 컷이 바로 나온다. 생각은 flowing으로 차례로 뜸 (재밌겠다, 약을 못 먹었네 …)
            //    이 앞에 들어갈 장면(시선 맞추기 → 일기장 → 사진 속으로)은 그림이 나오면 넣는다
            thoughts.SetHint("");
            lower.Curtain(false, 1.8f / Mathf.Max(1f, speed));
            yield return Play(Arr(F["tutorial"]["approach"]).Concat(Seq("opening")).ToList());

            // 1. 마트
            JObject martTail = null; List<string> martClips = null;
            yield return Think("mart", (t, clips) => { martTail = t; martClips = clips; });
            var M = (JObject)F["mart"]["results"][(string)martTail["result"]];
            Say($"마트 결과: {martTail["result"]} {M["name"]} ({M["type"]}형{(M["extra"]?.Type == JTokenType.String ? ", +" + M["extra"] : "")})");
            yield return Play(martClips
                .Concat(Seq("to_checkout")).Concat(Arr(martTail["cart"] ?? M["cart"])).Concat(Seq("to_camp")).ToList());   // 꼬리 생각에 cart가 있으면 그것을 씀 (고기 두 팩)

            // 2. 캠핑장
            JObject campTail = null; List<string> campClips = null;
            yield return Think("camp", (t, clips) => { campTail = t; campClips = clips; });
            var C = (JObject)F["camp"]["results"][(string)campTail["result"]];
            Say($"캠핑 결과: {campTail["result"]} {C["name"]} ({C["family"]})");
            yield return Play(campClips.Concat(campTail["burnt"] != null ? Arr(campTail["burnt"]) : Seq("burnt")).ToList());   // 조리대에 가 있던 결과는 그 자리에서 그릴을 돌아봄

            // 3. 엔딩: 캠핑 계열 × 마트 유형. 맥주(더함형 M6) / 음료만 산 빠뜨림형은 변형 컷
            string id = (string)F["ending_rule"][(string)C["family"]][(string)M["type"]];
            var E = (JObject)F["endings"][id];
            var clips = Arr(E["clips"]);
            if ((string)M["extra"] == "맥주" && E["맥주"] != null) clips = Arr(E["맥주"]);
            else if ((string)M["type"] == "빠뜨림" && (bool)M["drink"] && E["drink"] != null) clips = Arr(E["drink"]);
            Say($"엔딩: {C["family"]} × {M["type"]}형 → {id} \"{E["name"]}\"");
            lower.ClearLand();
            yield return Play(clips);

            // 4. 일기장으로 돌아옴 (12/5): 겪은 경로대로 문장이 한 줄씩 적히고, 마지막에 질문
            if (F["diary"] is JObject D)
            {
                var lines = LowerScreen.DiaryLines(D, (string)martTail["result"], (string)M["extra"], id);
                Say("일기: " + string.Join(" ", lines));
                thoughts.SetHint("");
                yield return lower.Diary(lines, 1.8f / Mathf.Max(1f, speed));
                thoughts.SetHint((string)D["question"]);
            }
            else { lower.SetDim(true); thoughts.SetHint($"끝 · {id} \"{E["name"]}\""); }
            yield return new WaitForSeconds(endHoldSeconds / Mathf.Max(1f, speed));
            Restart();
        }

        delegate void TailPicked(JObject tail, List<string> resultClips);

        /// 허브에서 멈춤 → 초기 생각 → 다가가는 컷 → 그 끝 화면에서 멈춤 → 꼬리 생각
        IEnumerator Think(string scene, TailPicked done)
        {
            var S = (JObject)F[scene];
            lower.ClearLand();
            lower.Hold((string)S["hub"]); lower.SetDim(true);
            thoughts.SetMood(scene);
            var initial = ((JArray)S["initial"]).Cast<JObject>().ToList();
            thoughts.SetHint(scene == "mart" ? "마트 · 떠오른 생각 하나를 바라보세요" : "캠핑장 · 떠오른 생각 하나를 바라보세요");
            int pick = -1;
            thoughts.SetContext(null);
            yield return Choose(initial.Select(x => (string)x["text"]).ToList(), i => pick = i, ThoughtView.ChooseMode.Paper);
            var x0 = initial[pick];
            Say($"{scene} 초기 생각: {x0["text"]}");
            lower.Land(Shown((string)x0["text"]));
            thoughts.SetContext((string)x0["text"]);   // 꼬리 생각 문구가 이 초기 생각에 따라 달라질 수 있음
            var ap = Arr(x0["approach"]).ToArray();
            thoughts.BeginFragments((string)x0["text"], ap.Sum(c => lower.CutSeconds(c)));   // 다가가는 동안 위 화면에 연상의 파편
            yield return Play(ap.ToList());

            lower.SetDim(true);
            var tailIds = Arr(x0["tails"]);
            var tails = tailIds.Select(k => (JObject)S["tails"][k]).ToList();
            thoughts.SetHint("이어지는 생각 하나를 바라보세요");
            int tp = -1;
            yield return Choose(tails.Select(t => (string)t["text"]).ToList(), i => tp = i, ThoughtView.ChooseMode.Tail);
            Say($"{scene} 꼬리 생각: {tails[tp]["text"]}");
            lower.Land(Shown((string)tails[tp]["text"]));
            // 결과 컷: 이 초기 생각 × 꼬리 생각의 routes가 있으면 그것 (다가간 자리에서 이어지는 컷), 없으면 clips 중 다가가는 컷에 없는 것
            var route = (x0["routes"] as JObject)?[tailIds[tp]];
            done(tails[tp], route != null ? Arr(route)
                : WithReturn(Clips(tails[tp]).Except(ap).ToList(), x0["return"]?.Type == JTokenType.String ? (string)x0["return"] : null));
        }

        /// 아래 화면에 내려앉는 문구는 위 화면에서 고른 문구와 같아야 함 (화면용 문구, 한 줄로)
        string Shown(string original) => thoughts.Display(original).Replace(" / ", " ");

        IEnumerator Choose(IList<string> options, System.Action<int> onChosen, ThoughtView.ChooseMode mode)
        {
            lower.SetDim(true);
            var auto = StartCoroutine(AutoPick(options));
            yield return thoughts.Choose(options, onChosen, mode);
            if (auto != null) StopCoroutine(auto);
            thoughts.SetHint("");
        }

        IEnumerator AutoPick(IList<string> options)
        {
            float t = 0;
            yield return null;   // 한 프레임 뒤부터: 같은 프레임에 고르면 thoughts.Choose가 시작하며 지워 버림
            while (true)
            {
                if (!autoPilot) { t = 0; yield return null; continue; }
                t += Time.deltaTime;
                if (t >= autoPickSeconds / Mathf.Max(1f, speed))
                {
                    int pick = -1;
                    // 남은 경로 문구 중 지금 보기에 있는 첫 번째 (없어진 문구는 건너뜀)
                    for (int r = routeAt; r < autoRoute.Length && pick < 0; r++)
                        for (int i = 0; i < options.Count; i++)
                            if (options[i].Contains(autoRoute[r])) { pick = i; routeAt = r + 1; break; }
                    if (pick < 0) pick = Random.Range(0, options.Count);
                    thoughts.ForcePick(pick);
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator Play(List<string> clips)
        {
            lower.SetDim(false);
            Say("컷: " + string.Join(" → ", clips));
            foreach (var c in clips)
            {
                var fw = F["flowing"]?[c];   // 한 컷에 하나(객체) 또는 여러 개(목록)
                if (fw is JObject one) StartCoroutine(FlowAt(one, lower.CutSeconds(c)));
                else if (fw is JArray many) foreach (var f1 in many.OfType<JObject>()) StartCoroutine(FlowAt(f1, lower.CutSeconds(c)));
                yield return lower.PlayCut(c);
            }
        }

        /// 흐르는 생각: 컷의 정해진 순간에 위 화면에 잠깐 뜸 (flow.json의 flowing)
        IEnumerator FlowAt(JObject fl, float cutSeconds)
        {
            yield return new WaitForSeconds(cutSeconds * (float)fl["at"]);
            Say("흐르는 생각: " + fl["text"]);
            thoughts.Flow((string)fl["text"], (float)fl["sec"] / Mathf.Max(1f, speed));
        }

        /// 폰을 든 자세로 끝난 다가가는 컷 뒤에 결과가 허브 화면에서 시작하면, 폰을 내리는 컷을 먼저 (flow.json의 return · hub_start)
        List<string> WithReturn(List<string> clips, string ret)
        {
            var hubStart = Arr(F["hub_start"]);
            if (ret != null && clips.Count > 0 && hubStart.Contains(clips[0])) clips.Insert(0, ret);
            return clips;
        }

        List<string> Clips(JObject tail) => Arr(tail["clips"]);
        List<string> Seq(string name) => Arr(F["sequences"][name]);
        static List<string> Arr(JToken t) => t == null || t.Type == JTokenType.Null ? new List<string>() : t.Select(v => (string)v).ToList();

        void Say(string s) { log.Add(s); Debug.Log("[Flow] " + s); }
    }
}
