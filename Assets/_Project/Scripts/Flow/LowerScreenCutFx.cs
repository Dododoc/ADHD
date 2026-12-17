using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 컷에 얹는 짧은 연출 (12/9). 영상 · 콘티 그림 어느 쪽이든 같은 자리 · 같은 비율 시각에 나온다.
    /// - 눈 깜빡임: 폰을 보다가 고개를 드는 컷(M3-2 · M4-2 계열) 앞부분에서 위아래 눈꺼풀이 한 번 닫혔다 열림
    /// - 암전: 계산이 끝나고 매장을 나가는 컷(K3-1b) 앞에서 화면이 잠깐 까매졌다가 열림 (계산한 시간을 건너뜀)
    /// - 가격 숫자: 장난감 섬 컷(M5-1) 끝부분에 블록 상자 가격 카드 위로 숫자를 얹음 (영상 · 그림에는 숫자 없음)
    /// - 이음새 깜빡임 (12/11): 두 컷 사이("앞>뒤")를 따로 뽑은 영상으로 넘길 때, 앞 컷 끝에서 눈을 감고
    ///   감은 사이에 영상을 바꾼 뒤 새 컷에서 눈을 뜬다 (톤 · 사람이 조금 달라도 깜빡임으로 넘어감)
    /// 12/14 눈꺼풀 다시 만듦 (12/9 사용자 메모): 끝이 둥글고(가운데가 더 열림) 가장자리가 흐린 눈꺼풀, 감기 직전 · 뜬 직후 화면 흐림,
    /// 감기는 조금 느리게 · 감은 채는 아주 짧게 · 뜨기는 더 느리게. 이음새 깜빡임은 고른 이음새(화면이 끊기는 곳)에만 건다.
    /// 깜빡임 전체는 blinkEnabled로 켜고 끈다 (사용자 결정: 지금은 끔).
    public partial class LowerScreen
    {
        [Header("컷 연출 (12/9)")]
        [Tooltip("눈 깜빡임 전체(고개 드는 컷 + 이음새) 켜기. 12/9 사용자 결정: 생성 영상이 다 나올 때까지 끔. 12/14: 켤 때의 모양(둥근 눈꺼풀 · 가장자리 흐림 · 흐림 · 천천히 뜨기)은 만들어 둠")]
        [SerializeField] bool blinkEnabled = false;
        [Tooltip("이 이름으로 시작하는 컷에서 눈을 한 번 깜빡인다 (폰을 보다 고개를 드는 컷)")]
        [SerializeField] string[] blinkCuts = { "M3-2", "M4-2" };
        [Tooltip("컷 길이에 대한 비율: 이 시각에 눈을 감기 시작한다 (흐려지기는 그보다 조금 먼저)")]
        [Range(0f, 0.9f)] [SerializeField] float blinkAt = 0.08f;
        [Tooltip("고개 드는 컷의 깜빡임: 감기 · 감은 채 · 뜨기 (초). 12/14: 감기는 조금 느리게 · 감은 채는 아주 짧게 · 뜨기는 더 느리게")]
        [SerializeField] Vector3 blinkTimes = new Vector3(0.13f, 0.05f, 0.34f);
        [Tooltip("이 컷이 시작되기 전에 잠깐 암전 (계산을 마친 시간을 건너뜀)")]
        [SerializeField] string[] dipBeforeCuts = { "K3-1b" };
        [Tooltip("어두워지기 · 까만 채 · 밝아지기 (초)")]
        [SerializeField] Vector3 dipSeconds = new Vector3(0.25f, 0.35f, 0.4f);
        [Tooltip("가격 숫자를 얹는 컷")]
        [SerializeField] string priceCut = "M5-1";
        [SerializeField] string priceText = "";   // 12/15 사용자: M5-2 시작에 아래로 보이던 "129,000원" 없앰 (새 영상에선 카드 자리가 안 맞음). 다시 쓰려면 "129,000원"
        [Tooltip("컷 길이에 대한 비율: 이 시각부터 숫자가 나타난다. 카드는 걷는 동안 움직이다 98%쯤 멈추므로 멈춘 뒤에 띄움 (13.5초 컷 기준)")]
        [Range(0f, 1f)] [SerializeField] float priceFrom = 0.97f;
        [Tooltip("그림 안에서 숫자 자리 (왼쪽 아래 0,0 · 오른쪽 위 1,1 기준의 x, y, 너비, 높이). 끝 프레임의 카드(0.399, 0.305, 0.085×0.088, Blender 카메라 투영 12/9) 중 주황 띠(아래 30%)를 뺀 흰 부분. 영상이 들어오면 다시 맞춤")]
        [SerializeField] Rect priceCard = new Rect(0.399f, 0.3314f, 0.085f, 0.0616f);
        [SerializeField] Color priceColor = new Color32(40, 34, 30, 255);

        [Header("이음새 깜빡임 (12/11 · 12/14)")]
        [Tooltip("이음새 깜빡임 켜기. 눈 깜빡임 전체(blinkEnabled)가 켜져 있을 때만 걸린다")]
        [SerializeField] bool seamBlinkEnabled = true;
        [Tooltip("켜면 flow.json seams의 모든 쌍(따로 뽑은 영상의 이음새 전부)에 깜빡임 = 12/11 방식. 끄면 화면이 끊기는 이음새로 고른 쌍(아래 목록 + flow.json blink_seams)에만")]
        [SerializeField] bool blinkAllSeams = false;
        [Tooltip("깜빡임을 걸 이음새 \"앞>뒤\" (화면이 끊기는 곳). flow.json에 blink_seams가 있으면 그것도 더함")]
        [SerializeField] string[] blinkSeams = { };
        [Tooltip("이음새 깜빡임: 감기 (앞 컷 끝 화면 위) · 감은 채 · 뜨기 (새 컷 위) 초")]
        [SerializeField] Vector3 seamBlinkSeconds = new Vector3(0.24f, 0.14f, 0.62f);   // 12/14 사용자 "딱딱함" → 느리게 감고 · 잠깐 감은 채 · 천천히 뜸
        [Tooltip("12/15 짧은 깜빡임(cue_before의 quick): 흐려지기 · 감기 · 감은 채 · 뜨기 (초). 그림이 조금만 튀는 이음새용 (사용자: 길다)")]
        [SerializeField] Vector4 quickBlinkSeconds = new Vector4(0.05f, 0.09f, 0.03f, 0.17f);
        [Tooltip("짧은 깜빡임: 뜬 뒤 흐림이 걷히는 초")]
        [SerializeField] float quickBlurAfter = 0.22f;
        [Tooltip("12/16 컷 안 이음(flow.json mid_blink)도 짧은 깜빡임으로")]
        [SerializeField] bool midBlinkQuick = true;

        [Header("눈꺼풀 모양 (12/14)")]
        [Tooltip("눈꺼풀 끝이 둥근 정도: 가운데가 양 끝보다 이만큼(화면 높이 비율) 더 열려 있음. 0 = 일자")]
        [Range(0f, 0.4f)] [SerializeField] float lidArc = 0.16f;
        [Tooltip("눈꺼풀 끝의 흐린 폭 (화면 높이 비율)")]
        [Range(0.01f, 0.4f)] [SerializeField] float lidFeather = 0.22f;   // 12/14: 눈꺼풀 끝을 더 흐리게
        [Tooltip("눈을 감는 동안 화면을 이만큼 어둡게 (0 = 안 어두움)")]
        [Range(0f, 1f)] [SerializeField] float blinkDarken = 0.35f;
        [Tooltip("12/17 사용자: 눈 감을 때 까맣게 말고 투명하게 — 감기는 부분에 뒤 생각 공간이 보임. 끄면 예전 까만 눈꺼풀")]
        [SerializeField] bool lidTransparent = true;
        [Tooltip("감기 직전 · 뜬 직후 화면 흐림 세기 (0 = 흐림 없음)")]
        [Range(0f, 1f)] [SerializeField] float blinkBlur = 1f;
        [Tooltip("흐려지기 시작 (감기 전) · 흐림이 걷히는 시간 (뜬 뒤) 초")]
        [SerializeField] Vector2 blurSeconds = new Vector2(0.22f, 0.8f);   // 12/14: 감기 전 흐려짐 · 뜬 뒤 초점이 천천히 돌아옴

        RectTransform lidTop, lidBottom;
        Image lidTopImg, lidBottomImg;
        RawImage blurImg, blurHeavyImg;      // 12/14: 흐림 두 단계 (약하게 · 세게) — 한 장을 크게 늘리던 때는 네모가 보여 딱딱했음
        RenderTexture blurA, blurB, blurC, blurD, blurUp1, blurUp2;
        Image dipCover;
        Text priceLabel;
        Coroutine fxRoutine;
        bool dipped, lidsClosed;
        float shutExtra;        // 12/15 cue_before의 shut: 감은 채 더 있는 초 (잠드는 이음새 K3-2s>K3-3)
        bool quickPending, blinkQuick;      // 12/15 짧은 깜빡임: 새 영상이 준비된 뒤(앞 컷 끝 화면 위)에 빨리 감고 → 바꾸고 → 빨리 뜸 (감은 채 영상 여는 시간을 기다리지 않게)
        string prevFxCut;
        float lidNow, blurNow;          // 지금 눈꺼풀이 닫힌 정도 · 흐림 정도 (0~1, 확인용)
        const int LidRows = 128;        // 눈꺼풀 끝 띠 그림의 세로 픽셀 (띠만 그리고 나머지는 까만 판을 늘림)
        readonly HashSet<string> seams = new();
        readonly HashSet<string> flowBlinkSeams = new();
        JObject cueBefore;
        internal bool eyeHold;      // 12/15: 눈을 감은 동안 · 뜨는 동안 새 영상을 첫 프레임(이음 뒤 첫 프레임)에 멈춰 둠. 다 뜬 순간 재생 (영상 · 자막 · 위 생각 · 폰 자리 · 소리 시계 모두 이때부터)
        JObject midBlink;       // 12/15 flow.json mid_blink: 컷 안에서 잘라 붙인 자리(영상 초)에 눈 깜빡임 (K0a-1 카트 돌리기를 뺀 이음)      // 12/14 flow.json cue_before: 컷 앞에서 앞 화면을 멈춘 채 자막 · 눈 깜빡임 (탄 고기 앞 "야, 고기 타!")

        /// 화면이 이어지는 컷 쌍 표를 받아 둔다 (flow.json seams: "앞>뒤"). 같은 파일에 blink_seams가 있으면 그것도 읽음
        public void SetSeams(JArray list)
        {
            seams.Clear();
            if (list != null) foreach (var t in list) seams.Add((string)t);
            ReadBlinkSeams(list?.Root as JObject);
        }

        /// flow.json 전체에서 이음새 표를 읽는다. 흐름 코드가 SetSeams를 부르지 않는 씬(FlowFinal)에서도 SetLines로 받은 표의 뿌리에서 읽음
        void ReadBlinkSeams(JObject root)
        {
            if (root == null) return;
            if (seams.Count == 0 && root["seams"] is JArray all) foreach (var t in all) seams.Add((string)t);
            flowBlinkSeams.Clear();
            if (root["blink_seams"] is JArray pick) foreach (var t in pick) flowBlinkSeams.Add((string)t);
            cueBefore = root["cue_before"] as JObject;
            midBlink = root["mid_blink"] as JObject;
        }

        bool IsSeam(string cutId)
        {
            if (!blinkEnabled || !seamBlinkEnabled || prevFxCut == null) return false;
            string key = prevFxCut + ">" + cutId;
            return blinkAllSeams ? seams.Contains(key) : flowBlinkSeams.Contains(key) || (blinkSeams != null && blinkSeams.Contains(key));
        }

        void BuildCutFx()
        {
            var root = UiKit.Rect("CutFx", frame, Vector2.zero, Vector2.one);
            root.SetSiblingIndex(curtain.transform.GetSiblingIndex());      // 그림 · 영상 위, 자막 · 막 아래
            var priceBox = UiKit.Rect("PriceBox", root, priceCard.min, priceCard.max);
            priceLabel = UiKit.Label("Price", priceBox, 22, TextAnchor.MiddleCenter, priceColor);
            priceLabel.resizeTextForBestFit = true; priceLabel.resizeTextMinSize = 8; priceLabel.resizeTextMaxSize = 60;
            priceLabel.fontStyle = FontStyle.Bold; priceLabel.text = "";
            // 흐림: 그림 · 영상 바로 위 (통화 화면 · 자막 아래). 지금 화면을 작게 줄였다 늘린 그림을 겹친다
            var blurRt = UiKit.Rect("BlinkBlur", frame, Vector2.zero, Vector2.one);
            blurRt.SetSiblingIndex(imgFade.transform.GetSiblingIndex() + 1);
            blurImg = blurRt.gameObject.AddComponent<RawImage>(); blurImg.raycastTarget = false; blurImg.color = new Color(1, 1, 1, 0);
            blurImg.material = look;
            var heavyRt = UiKit.Rect("BlinkBlurHeavy", frame, Vector2.zero, Vector2.one);
            heavyRt.SetSiblingIndex(blurRt.GetSiblingIndex() + 1);
            blurHeavyImg = heavyRt.gameObject.AddComponent<RawImage>(); blurHeavyImg.raycastTarget = false; blurHeavyImg.color = new Color(1, 1, 1, 0);
            blurHeavyImg.material = look;
            lidTop = Lid("LidTop", root, true, out lidTopImg); lidBottom = Lid("LidBottom", root, false, out lidBottomImg);
            dipCover = UiKit.Fill("Dip", root, new Color(0, 0, 0, 0));
            dipCover.raycastTarget = false;
        }

        RectTransform Lid(string n, Transform parent, bool top, out Image img)
        {
            float y = top ? 1f : 0f;
            var rt = UiKit.Rect(n, parent, new Vector2(0, y), new Vector2(1, y));
            rt.pivot = new Vector2(0.5f, y); rt.sizeDelta = Vector2.zero;
            img = rt.gameObject.AddComponent<Image>(); img.color = Color.black; img.raycastTarget = false;
            img.sprite = LidSprite(top); img.type = Image.Type.Sliced; img.fillCenter = true;
            return rt;
        }

        /// 눈꺼풀 끝 띠 그림 (12/14): 가운데가 더 열린 둥근 끝 + 흐린 가장자리. 위 눈꺼풀은 띠 아래쪽이 화면 가운데 쪽 끝.
        /// 9칸 늘림(Sliced)으로 띠 높이는 그대로 두고 그 바깥의 까만 부분만 늘린다 (닫히는 정도와 상관없이 끝 모양이 같음)
        Sprite LidSprite(bool top)
        {
            const int W = 256, H = LidRows + 4;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[W * H];
            float total = lidArc + lidFeather, arc = lidArc / total, fe = lidFeather / total;   // 띠 높이를 1로 둔 비율
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = Mathf.Clamp01((top ? y : H - 1 - y) / (float)LidRows);     // 0 = 안쪽 끝(화면 가운데 쪽), 1 = 띠 바깥
                    float u = x / (W - 1f) * 2f - 1f;
                    float edge = arc * (1f - u * u);                                     // 가운데일수록 끝이 바깥으로 물러남 (더 열림)
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - edge) / fe));
                    px[y * W + x] = new Color32(0, 0, 0, (byte)(255 * a));
                }
            tex.SetPixels32(px); tex.Apply();
            var border = top ? new Vector4(0, LidRows, 0, 0) : new Vector4(0, 0, 0, LidRows);   // 띠(안쪽)는 늘리지 않음
            var sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, top ? 1f : 0f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.hideFlags = HideFlags.HideAndDontSave;
            owned.Add(tex); owned.Add(sp);
            return sp;
        }

        static bool Starts(string[] list, string cutId) => list != null && list.Any(p => !string.IsNullOrEmpty(p) && cutId.StartsWith(p));

        /// PlayOne 맨 앞: 앞 컷의 연출을 지우고, 이 컷 앞에 암전이 있으면 앞 화면 위로 어두워질 때까지 기다린다
        IEnumerator BeginCutFx(string cutId)
        {
            var cue = (prevFxCut != null ? cueBefore?[prevFxCut + ">" + cutId] : null) as JObject ?? cueBefore?[cutId] as JObject;
            bool seam = IsSeam(cutId);
            prevFxCut = cutId;
            eyeHold = false;
            StopCutFx(keepLids: seam || cue != null);
            if (cue != null && lidTop != null)      // 12/14: 앞 컷 끝 화면에서 멈춘 채 자막 → (눈 감기) → 감은 사이에 이 컷으로. blinkEnabled와 상관없는 이야기 연출
            {
                float csp = Mathf.Max(1f, Speed), hold = ((float?)cue["hold"] ?? 0f) / csp;
                if (cue["text"] != null)
                {
                    Subtitle((string)cue["who"], (string)cue["text"], Mathf.Max(0.6f, hold + 0.4f / csp));     // 자막은 꺼져 있음(showSubtitles) — 목소리는 아래 알림으로
                    CutMarker?.Invoke(cutId, "cue");      // 대사 목소리 시점: 컷 ID = 곧 나올 컷 (Docs/SOUND_LIST.md)
                    SoundCue("cue>" + cutId);              // 12/15 sound_cues.json의 cut "cue>T-3" 같은 대사 (Docs/VOICE_LINES.md 4장)
                }
                for (float t = 0; t < hold && !SkipRequested; t += Time.deltaTime) yield return null;
                if (((bool?)cue["blink"] ?? false) && ((bool?)cue["quick"] ?? false) && !lidsClosed)
                {
                    // 12/15 짧은 깜빡임: 여기서는 감지 않고, 새 영상의 첫 프레임이 준비되면(PlayVideo · 콘티 그림 쪽) QuickClose로 감음.
                    // eyeHold는 지금 켜서 새 영상이 첫 프레임에 멈춘 채 열리게 함 (다 뜬 순간 재생 = 12/15 규칙 그대로)
                    quickPending = true; blinkQuick = true; eyeHold = true;
                    yield break;
                }
                if ((bool?)cue["blink"] ?? false)
                {
                    shutExtra = ((float?)cue["shut"] ?? 0f) / csp;
                    if (!lidsClosed) yield return CloseEyes(seamBlinkSeconds.x * (shutExtra > 0 ? 3f : 1.3f));
                    lidsClosed = true; eyeHold = true;
                }
                yield break;
            }
            if (seam && lidTop != null)     // 앞 컷의 마지막 화면 위에서 흐려지며 눈을 감음 → 감은 사이에 새 영상으로 바뀜
            {
                yield return CloseEyes(seamBlinkSeconds.x);
                lidsClosed = true; eyeHold = true;
            }
            if (!Starts(dipBeforeCuts, cutId) || dipCover == null) yield break;
            float sp = Mathf.Max(1f, Speed);
            for (float t = 0; t < dipSeconds.x; t += Time.deltaTime * sp) { SetDip(t / dipSeconds.x); yield return null; }
            SetDip(1f);
            for (float t = 0; t < dipSeconds.y; t += Time.deltaTime * sp) yield return null;
            dipped = true;
        }

        /// 컷 그림이 화면에 붙은 뒤의 연출 (암전 풀기 · 깜빡임 · 가격)
        void StartCutFx(string cutId)
        {
            if (dipCover == null) { eyeHold = false; return; }
            fxRoutine = StartCoroutine(CutFx(cutId));
        }

        IEnumerator CutFx(string cutId)
        {
            for (float w = 0; shownCut != cutId && w < 6f; w += Time.deltaTime) yield return null;      // 영상을 여는 동안은 기다림
            float dur = CutSeconds(cutId) / (HasVideo(cutId) ? 1f : Mathf.Max(0.1f, photoSpeed));
            float sp = Mathf.Max(1f, Speed);
            float start = Time.time;
            if (lidsClosed)     // 이음새: 새 컷이 화면에 붙은 뒤 잠깐 감은 채 있다가 천천히 뜨고 흐림이 걷힘
            {
                float shut = shutExtra; shutExtra = 0f;
                if (blinkQuick) { blinkQuick = false; yield return OpenEyes(quickBlinkSeconds.z, quickBlinkSeconds.w, quickBlurAfter, true); }   // 12/15 짧은 깜빡임
                else yield return OpenEyes(seamBlinkSeconds.y + shut, seamBlinkSeconds.z * (shut > 0 ? 1.8f : 1f));
                lidsClosed = false; eyeHold = false;
            }
            if (dipped)
            {
                dipped = false;
                for (float t = 0; t < dipSeconds.z; t += Time.deltaTime * sp) { SetDip(1f - t / dipSeconds.z); yield return null; }
                SetDip(0f);
            }
            if (midBlink?[cutId] is JArray mids && lidTop != null && HasVideo(cutId))     // blinkEnabled와 상관없는 편집 이음 (다 감긴 순간 = 잘라 붙인 초)
            {
                // 12/16 사용자: "모든 깜빡임을 큰 장면 전환 아니면 짧은 깜빡임으로" → 컷 안 이음은 짧은 깜빡임 (midBlinkQuick)
                float lead = midBlinkQuick ? quickBlinkSeconds.x + quickBlinkSeconds.y : blurSeconds.x + seamBlinkSeconds.x;     // 영상도 Speed배로 돌아서 영상 초로 같음
                foreach (var m in mids)
                {
                    float at = (float)m;
                    while (shownCut == cutId && (videoCut != cutId || video.time < at - lead)) yield return null;
                    if (shownCut != cutId) break;
                    if (midBlinkQuick) yield return CloseEyes(quickBlinkSeconds.y, quickBlinkSeconds.x);
                    else yield return CloseEyes(seamBlinkSeconds.x);
                    eyeHold = true;      // 이음 뒤 첫 프레임에서 멈춘 채 뜨고, 다 뜨면 이어서 재생
                    if (videoCut == cutId) { video.Pause(); video.time = at; }
                    if (midBlinkQuick) yield return OpenEyes(quickBlinkSeconds.z, quickBlinkSeconds.w, quickBlurAfter, true);
                    else yield return OpenEyes(seamBlinkSeconds.y, seamBlinkSeconds.z);
                    eyeHold = false;
                }
            }
            bool blink = blinkEnabled && Starts(blinkCuts, cutId), price = cutId == priceCut && !string.IsNullOrEmpty(priceText);
            if (blink)
            {
                float lead = blurSeconds.x / sp;      // 흐려지기는 감기보다 먼저 시작
                while (Time.time - start < dur * blinkAt - lead) yield return null;
                yield return CloseEyes(blinkTimes.x);
                yield return OpenEyes(blinkTimes.y, blinkTimes.z);
            }
            if (price)
            {
                while (Time.time - start < dur * priceFrom) yield return null;
                priceLabel.text = priceText;
                for (float t = 0; t < 0.4f; t += Time.deltaTime) { SetPrice(t / 0.4f); yield return null; }
                SetPrice(1f);
            }
            fxRoutine = null;
        }

        /// 12/15 짧은 깜빡임: 새 영상 첫 프레임이 준비된 뒤 부름 (PlayVideo · 콘티 그림). 앞 컷 끝 화면 위에서 빨리 감음
        IEnumerator QuickClose()
        {
            if (!quickPending) yield break;
            quickPending = false;
            if (lidTop == null) { blinkQuick = false; eyeHold = false; yield break; }
            yield return CloseEyes(quickBlinkSeconds.y, quickBlinkSeconds.x);
            lidsClosed = true;
        }

        /// 눈 감기: 먼저 살짝 흐려지고(blurSeconds.x, preBlur를 주면 그 초) → 흐림이 짙어지며 둥근 눈꺼풀이 닫힘(close초)
        IEnumerator CloseEyes(float close, float preBlur = -1f)
        {
            float sp = Mathf.Max(1f, Speed), pre = (preBlur >= 0f ? preBlur : blurSeconds.x) / sp;
            close /= sp;
            for (float t = 0; t < pre; t += Time.deltaTime) { SetBlur(0.5f * t / pre); yield return null; }
            for (float t = 0; t < close; t += Time.deltaTime)
            {
                float k = t / close;
                SetLids(Mathf.SmoothStep(0f, 1f, k)); SetBlur(Mathf.Lerp(0.5f, 1f, k));
                yield return null;
            }
            SetLids(1f); SetBlur(1f);
        }

        /// 눈 뜨기: 감은 채 hold초 → open초에 걸쳐 천천히 뜨고 → 흐림이 blurSeconds.y초(postBlur를 주면 그 초)에 걸쳐 걷힘.
        /// quick = 짧은 깜빡임: 반쯤 떴다 다시 내려오는 모양 없이 한 번에 뜸
        IEnumerator OpenEyes(float hold, float open, float postBlur = -1f, bool quick = false)
        {
            float sp = Mathf.Max(1f, Speed), post = (postBlur >= 0f ? postBlur : blurSeconds.y) / sp;
            hold /= sp; open /= sp;
            for (float t = 0; t < hold; t += Time.deltaTime) { SetBlur(1f); yield return null; }
            for (float t = 0; t < open; t += Time.deltaTime)
            {
                float k = t / open;
                SetLids(quick ? 1f - Mathf.SmoothStep(0f, 1f, k) : OpenCurve(k)); SetBlur(Mathf.Lerp(1f, 0.55f, Mathf.SmoothStep(0f, 1f, k)));
                yield return null;
            }
            SetLids(0f);
            eyeHold = false;     // 12/15: 눈꺼풀이 다 열린 순간부터 영상 재생 (흐림이 걷히는 동안은 이미 재생)
            for (float t = 0; t < post; t += Time.deltaTime) { SetBlur(0.55f * (1f - Mathf.SmoothStep(0f, 1f, t / post))); yield return null; }
            SetBlur(0f);
        }

        /// 12/14: 뜨는 모양 (1 = 감음 → 0 = 다 뜸). 앞 45%에 반쯤 뜨고, 잠깐 살짝 다시 내려왔다가, 끝까지 부드럽게 뜸
        static float OpenCurve(float k)
        {
            if (k < 0.45f) return Mathf.Lerp(1f, 0.42f, Mathf.SmoothStep(0f, 1f, k / 0.45f));
            if (k < 0.6f) return Mathf.Lerp(0.42f, 0.55f, Mathf.SmoothStep(0f, 1f, (k - 0.45f) / 0.15f));
            return Mathf.Lerp(0.55f, 0f, Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f));
        }

        /// 12/17: 페이드(dip)로 영상이 투명해진 정도. 합성(FilmAperture)이 이만큼 영상 자리를 비우지 않고 생각 공간으로 채움 (안 그러면 카메라 모양 검은 구멍)
        internal float FilmDip { get; private set; }
        float dipSetAt;
        void SetDip(float a)
        {
            a = Mathf.Clamp01(a);
            dipSetAt = Time.unscaledTime;
            FilmDip = lidTransparent && Centred && look != null ? a : 0f;
            if (lidTransparent && Centred && look != null)
            {   // 12/17: 가운데 배치에서는 까맣게 덮지 않고 영상이 투명해짐 (뒤 생각 공간이 보임)
                dipCover.color = new Color(0, 0, 0, 0);
                look.SetFloat("_Dip", a);
                if (phView) phView.canvasRenderer.SetAlpha(1f - a);
                return;
            }
            if (look != null) look.SetFloat("_Dip", 0f);
            dipCover.color = new Color(0, 0, 0, a);
        }

        /// 눈꺼풀: closed 0 = 다 뜸, 1 = 다 감음. 띠(둥근 끝 + 흐린 폭) 높이는 늘 같고, 띠가 화면 밖에서 들어와 가운데에서 만난다
        float lidSetAt;
        /// 12/17 사용자: "어느 순간부터 이상한 카메라 모양으로 가려진 채 계속" — 깜빡이던 중 컷이 바뀌어 여는 동작이 끊기면 눈꺼풀이 반쯤 감긴 채 남음.
        /// 깜빡임 동작이 0.6초 넘게 눈꺼풀을 안 건드렸는데 반쯤 감겨 있으면 부드럽게 뜸. 다 감긴 채 4초 넘으면(영상도 멈춰 있음) 뜨고 재생.
        // 12/17 진단: 빌드에서만 눈 감을 때 검은 네모가 보임 → 전시 모드에서 눈이 다 감기거나 페이드가 걸린 순간을 20초에 한 번(최대 10장)
        // persistentDataPath/blink_시각.png로 찍고, 그때 상태를 Player.log에 한 줄. 사진에도 검으면 Unity 안, 깨끗하면 Unity 밖(매핑 · 전송)
        float nextBlinkShot; int blinkShots;
        void BlinkSnapshot()
        {
            if (!ADHD.Ops.ExhibitOps.ExhibitMode || blinkShots >= 10 || Time.unscaledTime < nextBlinkShot) return;
            if (lidNow < .9f && FilmDip < .9f) return;
            nextBlinkShot = Time.unscaledTime + 20f; blinkShots++;
            string name = $"blink_{System.DateTime.Now:HHmmss}.png";
            try { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath, name)); } catch (System.Exception e) { Debug.LogWarning("[검은판 진단] 사진 실패: " + e.Message); }
            Debug.Log($"[검은판 진단] {name} cut={shownCut} centred={Centred} lidT={lidTransparent} look={(look != null)} lid={lidNow:0.00} dip={FilmDip:0.00} dipped={dipped} " +
                $"back={(backImg ? backImg.canvasRenderer.GetAlpha() : -1):0.00} dim={(dim ? dim.canvasRenderer.GetAlpha() : -1):0.00}/{(dim ? dim.color.a : -1):0.00} " +
                $"edge={(edgeImg ? edgeImg.canvasRenderer.GetAlpha() : -1):0.00} dipCover={(dipCover ? dipCover.color.a : -1):0.00} curtain={(curtain ? curtain.color.a : -1):0.00} " +
                $"lidImg={(lidTopImg && lidTopImg.enabled)}/{(lidBottomImg && lidBottomImg.enabled)} img={(imgStart ? imgStart.color.a : -1):0.00} fade={(imgFade ? imgFade.color.a : -1):0.00} " +
                $"paint={FlowFinalOriginal.OriginalMediaArtFlow.DiagPaint} screen={Screen.width}x{Screen.height} displays={Display.displays.Length} api={SystemInfo.graphicsDeviceType}");
        }

        void LidWatchdog()
        {
            BlinkSnapshot();
            // 12/17 사용자: "돌리다 보면 영상이 사라질 때마다 검은 네모가 생기고 안 사라짐" — 가운데(합성) 배치가 아닌 순간에 깜빡이면
            // 예전 방식의 검은 판(dipCover) · 검은 눈꺼풀이 켜지고, 합성 배치로 돌아와도 아무도 끄지 않았음. 합성 배치에선 둘 다 쓰지 않으므로 늘 끔
            if (lidTransparent && Centred && look != null)
            {
                if (dipCover != null && dipCover.color.a > 0f) dipCover.color = new Color(0, 0, 0, 0);
                if (lidTopImg != null && lidTopImg.enabled) lidTopImg.enabled = false;
                if (lidBottomImg != null && lidBottomImg.enabled) lidBottomImg.enabled = false;
                // 12/17 사용자: 전시 화면에 검은 판이 남음 → 합성 배치에서는 영상 뒤 · 덮개 검은 판을 모두 매 프레임 투명으로
                if (backImg) backImg.canvasRenderer.SetAlpha(0f);
                if (dim) dim.canvasRenderer.SetAlpha(0f);
                if (edgeImg) edgeImg.canvasRenderer.SetAlpha(0f);
                if (curtain != null && curtain.color.a > 0f) { var cc = curtain.color; cc.a = 0f; curtain.color = cc; }
                // 페이드가 끊겨(중간에 장면이 바뀌는 등) 6초 넘게 걸려 있으면 풂
                if (FilmDip > 0f && Time.unscaledTime - dipSetAt > 6f) { Debug.LogWarning($"[깜빡임] 페이드가 걸린 채 멈춰 있어 풂 (컷 {shownCut})"); dipped = false; SetDip(0f); }
            }
            if (lidTop == null || lidNow <= 0f) return;
            float idle = Time.unscaledTime - lidSetAt;
            if (!lidsClosed && idle > 0.6f) { SetLids(Mathf.MoveTowards(lidNow, 0f, Time.unscaledDeltaTime * 3f), true); if (lidNow <= 0f) SetBlur(0f); }
            else if (lidsClosed && idle > 4f) { Debug.LogWarning($"[깜빡임] 눈이 감긴 채 멈춰 있어 엶 (컷 {shownCut})"); lidsClosed = false; eyeHold = false; SetLids(0f); SetBlur(0f); }
        }

        void SetLids(float closed, bool watchdog = false)
        {
            if (!watchdog) lidSetAt = Time.unscaledTime;
            closed = Mathf.Clamp01(closed); lidNow = closed;
            float full = frame.rect.height, band = (lidArc + lidFeather) * full;
            float h = closed <= 0f ? 0f : (full * 0.5f + band) * closed;      // 다 감으면 두 눈꺼풀의 까만 부분이 가운데에서 만남
            if (backImg) backImg.canvasRenderer.SetAlpha(lidTransparent && Centred ? 0f : 1f);
            if (lidTransparent && look != null && imgStart != null)
            {   // 12/17: 까만 눈꺼풀 · 어둡게 덮기 대신 영상(흐림 판 포함, 같은 재질)의 감기는 부분을 투명하게
                // UI 정점은 묶여 그려질 때 캔버스(맨 위) 공간 좌표 → 영상 네 귀퉁이를 그 공간으로 바꿔 넘김
                var wc = new Vector3[4]; imgStart.rectTransform.GetWorldCorners(wc);
                var cv = imgStart.canvas ? imgStart.canvas.rootCanvas.transform : imgStart.transform;
                Vector3 lo = cv.InverseTransformPoint(wc[0]), hi = cv.InverseTransformPoint(wc[2]);
                look.SetVector("_LidRect", new Vector4(lo.x, lo.y, hi.x, hi.y));
                look.SetFloat("_LidOn", closed > 0f ? 1f : 0f); look.SetFloat("_LidH", h / Mathf.Max(1f, full));
                look.SetFloat("_LidArc", lidArc); look.SetFloat("_LidFe", lidFeather);
                lidTopImg.enabled = lidBottomImg.enabled = false;
                if (phView) phView.canvasRenderer.SetAlpha(1f - Mathf.SmoothStep(0f, 1f, closed));
                if (!dipped && dipCover != null) SetDip(0f);
                return;
            }
            lidTopImg.enabled = lidBottomImg.enabled = true;
            if (look != null) look.SetFloat("_LidOn", 0f);
            foreach (var (rt, img, dir) in new[] { (lidTop, lidTopImg, 1f), (lidBottom, lidBottomImg, -1f) })
            {
                rt.sizeDelta = new Vector2(0, closed <= 0f ? 0f : h + band);
                rt.anchoredPosition = new Vector2(0, dir * band);               // 띠만큼 화면 밖에서 시작
                float refPpu = img.canvas != null ? img.canvas.referencePixelsPerUnit : 100f;
                img.pixelsPerUnitMultiplier = LidRows / Mathf.Max(1f, band * img.sprite.pixelsPerUnit / refPpu);   // 띠 그림 128줄 = band 높이
            }
            if (!dipped && dipCover != null) SetDip(blinkDarken * closed);
        }

        /// 흐림: 지금 화면(그림 · 영상)을 1/16로 줄였다가 늘린 그림을 a만큼 겹침
        void SetBlur(float a)
        {
            blurNow = Mathf.Clamp01(a);
            if (phRT != null) phRT.mipMapBias = blurNow * blinkBlur * 5.5f;   // 12/14: 폰 화면 판은 흐림 위에 있어 혼자 또렷했음 → 폰 화면 그림의 밉맵을 흐리게 읽음
            if (blurImg == null) return;
            var src = imgStart.texture;
            // 12/15 짧은 깜빡임은 새 영상을 연 뒤(앞 화면을 imgFade에 붙잡아 둔 채) 감음 → 그동안은 붙잡아 둔 앞 화면을 흐림 (새 화면이 흐림으로 먼저 비치지 않게)
            if (imgFade != null && imgFade.texture != null && imgFade.color.a >= 0.99f && !fading) src = imgFade.texture;
            if (blurNow * blinkBlur <= 0.001f || src == null || imgStart.color.a <= 0f) { blurImg.color = blurHeavyImg.color = new Color(1, 1, 1, 0); return; }
            if (blurA == null)
            {
                RenderTexture R(string n, int w, int h) { var r = new RenderTexture(w, h, 0) { name = n, filterMode = FilterMode.Bilinear }; owned.Add(r); return r; }
                blurA = R("BlinkBlurA", 480, 270); blurB = R("BlinkBlurB", 240, 135); blurC = R("BlinkBlurC", 120, 68); blurD = R("BlinkBlurD", 60, 34);
                blurUp1 = R("BlinkBlurUp1", 120, 68); blurUp2 = R("BlinkBlurUp2", 240, 135);
            }
            // 반씩 줄이며 내려가고(약한 흐림 = 240), 60까지 줄인 것을 다시 반씩 키움(센 흐림, 계단 없이 부드러움)
            Graphics.Blit(src, blurA); Graphics.Blit(blurA, blurB); Graphics.Blit(blurB, blurC); Graphics.Blit(blurC, blurD);
            Graphics.Blit(blurD, blurUp1); Graphics.Blit(blurUp1, blurUp2);
            blurImg.texture = blurB; blurHeavyImg.texture = blurUp2;
            blurImg.rectTransform.localScale = blurHeavyImg.rectTransform.localScale = imgStart.rectTransform.localScale;
            float s = blurNow * blinkBlur;
            blurImg.color = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s * 2f)));
            blurHeavyImg.color = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s * 2f - 1f)));
        }

        void SetPrice(float a) { var c = priceColor; c.a *= Mathf.Clamp01(a); priceLabel.color = c; }

        /// 다음 컷 · 지우기 때: 깜빡임 · 흐림 · 가격을 바로 없앰. 암전 중이면 다음 컷이 풀어 주므로 남겨 둠
        void StopCutFx(bool keepLids = false)
        {
            if (fxRoutine != null) { StopCoroutine(fxRoutine); fxRoutine = null; }
            if (lidTop == null) return;
            if (!keepLids) { SetLids(0f); SetBlur(0f); lidsClosed = false; quickPending = blinkQuick = false; }
            if (priceLabel != null) priceLabel.text = "";
            if (!dipped) SetDip(0f);
        }
    }
}
