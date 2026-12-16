using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 12/16 필름 영사 (Docs/FILM_PROJECTION_1216.md): 아래 영상을 "생각 공간 위에 쏜 필름 영화"처럼.
    /// LowerScreen이 Awake에서 이 컴포넌트를 붙인다 (씬에 미리 붙어 있으면 그것을 씀 → 팀원이 씬에서 값을 저장해 둘 수 있음).
    /// 모든 요소는 각자 켜고 끄는 스위치가 있고, 맨 위 filmOn이 전체 스위치. 실행 중 P 키 = 전체 켜기/끄기.
    /// flow.json에 "film": { "filmOn": false, "beamOn": false, ... } 를 넣으면 같은 이름의 값을 덮어씀 (JsonUtility).
    /// 그림 위 효과는 아래 화면 영상 셰이더(ADHD/LowerLook)의 필름 단계, 둘레 빛은 ADHD/LowerFilmLight, 소리는 Assets/_Project/Audio/SFX/film_*.wav.
    [DisallowMultipleComponent]
    public sealed class LowerScreenFilm : MonoBehaviour
    {
        [Header("전체 (12/16)")]
        [Tooltip("필름 영사 전체 스위치. 끄면 아래 모든 요소가 꺼지고 원래 화면 그대로. 실행 중 P 키로도 켜고 끔")]
        [SerializeField] bool filmOn = false;   // 12/16 밤 사용자: 필름 효과는 버림 (되돌리기: true)
        [Tooltip("P 키로 전체 켜기/끄기 (메모 창이 열려 있을 때는 안 받음)")]
        [SerializeField] bool toggleKey = true;
        [Tooltip("딸깍 · 시작 · 끝을 콘솔에 적기 (점검용)")]
        [SerializeField] bool logEvents = false;

        [Header("1. 그림 위 필름 (영상 셰이더 안)")]
        [SerializeField] bool grainOn = true;
        [Range(0f, 0.4f)] [SerializeField] float grain = 0.12f;
        [Tooltip("알갱이 크기 (기준 폭 1664 화소)")]
        [Range(0.6f, 3f)] [SerializeField] float grainSize = 1.4f;
        [SerializeField] bool dustOn = true;
        [Range(0f, 1f)] [SerializeField] float dust = 0.85f;
        [Tooltip("한 프레임에 먼지가 보일 확률 (프레임마다 다른 먼지)")]
        [Range(0f, 1f)] [SerializeField] float dustChance = 0.45f;
        [SerializeField] bool scratchOn = true;
        [Range(0f, 1f)] [SerializeField] float scratch = 0.32f;
        [Tooltip("1분에 세로 긁힘이 생기는 횟수")]
        [Range(0f, 60f)] [SerializeField] float scratchPerMinute = 9f;
        [Tooltip("프레임 흔들림(gate weave): 1920 폭 기준 화소")]
        [SerializeField] bool weaveOn = true;
        [Range(0f, 4f)] [SerializeField] float weavePx = 1.3f;
        [Tooltip("밝기 깜빡임 (영사기 램프 · 셔터)")]
        [SerializeField] bool flickerOn = true;
        [Range(0f, 0.15f)] [SerializeField] float flicker = 0.035f;
        [Tooltip("램프 빛 모양: 가운데가 조금 밝고(hot spot) 가장자리로 떨어짐")]
        [SerializeField] bool lampShapeOn = true;
        [Range(0f, 1f)] [SerializeField] float vignette = 0.55f;
        [Range(0f, 1f)] [SerializeField] float hotSpot = 0.6f;
        [Tooltip("할레이션: 밝은 곳 둘레가 붉게 번짐")]
        [SerializeField] bool halationOn = true;
        [Range(0f, 1f)] [SerializeField] float halation = 0.35f;
        [Range(1f, 16f)] [SerializeField] float halationRadius = 7f;
        [Tooltip("인화 필름 색: 따뜻하고 조금 바랜 색, 검정이 살짝 들뜸")]
        [SerializeField] bool printColorOn = true;
        [Range(0f, 1f)] [SerializeField] float printColor = 0.6f;
        [Tooltip("영사창 모양: 둥근 모서리로 가장자리가 어두워짐")]
        [SerializeField] bool gateEdgeOn = true;
        [Range(0f, 1f)] [SerializeField] float gateEdge = 1f;
        [Range(0f, 0.3f)] [SerializeField] float gateRound = 0.06f;

        [Header("2. 장면 바뀜 (딸깍)")]
        [Tooltip("장면이 바뀌는 순간 '딸깍' 소리")]
        [SerializeField] bool clickOn = true;
        [Range(0f, 1f)] [SerializeField] float clickVolume = 0.45f;
        [Tooltip("눈 깜빡임으로 넘어가는 컷(지금 거의 전부)에도 딸깍. 감은 눈 사이, 화면이 바뀌는 바로 그 순간에 남")]
        [SerializeField] bool clickOnBlinkCuts = true;
        [Tooltip("눈 깜빡임 컷의 딸깍 크기 (보통 딸깍에 곱함)")]
        [Range(0f, 1f)] [SerializeField] float blinkClickScale = 0.7f;
        [Tooltip("장면이 바뀔 때 2~4프레임 필름 바뀜 그림 (노출 튐 · 이음매 띠 · 프레임 미끄러짐)")]
        [SerializeField] bool changeFxOn = true;
        [Tooltip("눈 깜빡임 컷에서는 눈꺼풀이 열리기 시작할 때 바뀜 그림을 보여 줌 (감은 동안은 안 보이므로)")]
        [SerializeField] bool changeFxOnBlinkCuts = true;
        [SerializeField] bool changeFlash = true;
        [SerializeField] bool changeSplice = true;
        [SerializeField] bool changeSlip = true;
        [Tooltip("따로 뽑은 영상이 이어지는 컷 쌍(flow.json seams, 깜빡임 없음 = 한 장면)은 딸깍 · 바뀜 그림을 안 함")]
        [SerializeField] bool skipContinuousSeams = true;

        [Header("3. 영사기 돌아가는 소리")]
        [SerializeField] bool whirOn = true;
        [Range(0f, 0.5f)] [SerializeField] float whirVolume = 0.07f;

        [Header("4. 영상 둘레의 빛 (생각 공간과 잇기)")]
        [Tooltip("빛 번짐: 영상 가장자리 색이 둘레(생각 공간)로 은은하게 번짐")]
        [SerializeField] bool spillOn = true;
        [Range(0f, 1f)] [SerializeField] float spill = 0.2f;
        [Tooltip("빛 번짐이 줄어드는 거리 (프레임 높이 비율)")]
        [Range(0.02f, 0.5f)] [SerializeField] float spillFalloff = 0.12f;
        [Range(0.05f, 0.6f)] [SerializeField] float spillMargin = 0.3f;
        [Tooltip("빛줄기: 위 생각 공간에서 영상으로 내려오는 영사 빛 + 빛 속 먼지")]
        [SerializeField] bool beamOn = true;
        [Range(0f, 0.4f)] [SerializeField] float beam = 0.035f;
        [Tooltip("빛줄기 높이 (프레임 높이 비율, 영상 위로)")]
        [Range(0.2f, 1.2f)] [SerializeField] float beamHeight = 0.95f;
        [Tooltip("빛줄기 아래쪽 폭 (프레임 폭 비율)")]
        [Range(0.3f, 1.4f)] [SerializeField] float beamWidth = 1.0f;
        [Tooltip("빛줄기가 시작되는 높이 (프레임 안, 0~1). 영상 위쪽은 어둡게 녹아드는 띠라 그 아래에서 만남")]
        [Range(0.5f, 1f)] [SerializeField] float beamBottom = 0.72f;
        [SerializeField] Color lightColor = new Color(1f, 0.92f, 0.78f, 1f);

        [Header("5. 시작 · 끝")]
        [Tooltip("지운 뒤 첫 컷(전시 시작 · 되감기): 램프가 켜지며 번쩍 + 영사기가 돌기 시작 (소리 점점 빨라짐)")]
        [SerializeField] bool startOn = true;
        [Tooltip("시작 때 카운트다운 리더 판 (3 · 2 · 1). 첫 컷 앞부분 위에 겹쳐 나옴 (흐름 시간은 그대로)")]
        [SerializeField] bool leaderOn = false;   // 12/16 밤 사용자: 3 · 2 · 1 숫자판 없앰 (켜려면 true)
        [Range(0.6f, 4f)] [SerializeField] float leaderSeconds = 1.35f;
        [Tooltip("일기(끝 장면)가 다 적힌 뒤: 필름 꼬리가 릴에 치는 소리 + 영사기가 멈춤")]
        [SerializeField] bool runOutOn = true;
        [Tooltip("일기 질문이 뜬 뒤 몇 초에 시작 (흐름은 6초 뒤 다음 관람으로)")]
        [Range(0f, 10f)] [SerializeField] float runOutDelay = 3.3f;
        [Tooltip("끝에서 필름이 빠져 빈 빛(램프)만 남았다가 꺼짐. 끄면 소리 · 깜빡임만")]
        [SerializeField] bool runOutBlank = true;
        [Range(0f, 1f)] [SerializeField] float flapVolume = 0.5f;

        public bool On { get => filmOn; set => filmOn = value; }

        const string ClickFile = "Assets/_Project/Audio/SFX/film_click.wav";
        const string WhirFile = "Assets/_Project/Audio/SFX/film_whir_loop.wav";
        const string FlapFile = "Assets/_Project/Audio/SFX/film_runout_flap.wav";
        static readonly int FilmOnId = Shader.PropertyToID("_FilmOn");

        LowerScreen lower;
        Material look;
        Texture2D dustTex;
        RawImage spillImg, beamImg, leaderImg, lampImg;
        Material spillMat, beamMat, leaderMat, lampMat;
        Image darkImg;
        Text leaderNum;
        RenderTexture spillA, spillB, spillC;
        AudioSource whirSrc, clickSrc, flapSrc;
        readonly List<Object> owned = new();
        bool built;

        // 프레임 단위(초당 24) 값
        float frameClock; int filmFrame;
        float seed, flick = 1f, flickSlow = 1f;
        Vector2 weave, weaveTarget;
        float dustAmt, dustSign; Vector4 dustST;
        readonly float[] scrX = new float[2], scrLife = new float[2], scrAmt = new float[2], scrDrift = new float[2];
        float runAmt;                    // 필름이 돌고 있는 정도 (그림이 보이면 1, 천천히)
        // 장면 바뀜
        float changeT = -1f; int changeStyle; float spliceY;
        bool changeOnOpen, startOnOpen; float changeOnOpenUntil, startOnOpenUntil;
        string lastCut; bool needStart = true;
        // 시작 · 끝
        float startT = -1f, runOutAt = -1f, runOutT = -1f, darkHoldUntil = -1f;
        float spinPitch = 1f;
        internal readonly List<(float t, string what)> DevEvents = new();   // 점검 모드 녹화에 시각을 적음 (FlowTestMode)

        internal void Init(LowerScreen owner)
        {
            lower = owner;
            look = owner.FilmLook;
            var frame = owner.FilmFrame;
            dustTex = MakeDust(); owned.Add(dustTex);
            var sh = Resources.Load<Shader>("LowerFilmLight");
            if (sh != null)
            {
                spillImg = Layer("FilmSpill", frame, sh, 0, out spillMat);
                spillImg.transform.SetSiblingIndex(0);     // 맨 아래 (프레임 안은 바탕 판이 덮음 → 둘레로만 보임)
                int edge = owner.FilmEdgeIndex;
                leaderImg = Layer("FilmLeader", frame, sh, 2, out leaderMat);
                lampImg = Layer("FilmLamp", frame, sh, 3, out lampMat);
                darkImg = UiKit.Fill("FilmDark", frame, new Color(0.02f, 0.012f, 0.01f, 0f));
                // 눈꺼풀(CutFx) 바로 아래 = 폰 화면 · 일기 글씨 · 가장자리 녹임 위, 눈꺼풀 · 자막 아래 (12/16 점검: 가장자리 아래에 두니 끝에 어두워질 때 일기 글씨가 남았음)
                int top = owner.FilmCoverIndex;
                if (top >= 0) { leaderImg.transform.SetSiblingIndex(top); lampImg.transform.SetSiblingIndex(top + 1); darkImg.transform.SetSiblingIndex(top + 2); }
                leaderNum = UiKit.Label("Num", leaderImg.transform, 300, TextAnchor.MiddleCenter, new Color(0.08f, 0.07f, 0.06f, 0.9f));
                leaderNum.resizeTextForBestFit = true; leaderNum.resizeTextMaxSize = 600; leaderNum.resizeTextMinSize = 40;
                ((RectTransform)leaderNum.transform).anchorMin = new Vector2(0.3f, 0.12f); ((RectTransform)leaderNum.transform).anchorMax = new Vector2(0.7f, 0.88f);
                beamImg = Layer("FilmBeam", frame, sh, 1, out beamMat);
                beamImg.transform.SetSiblingIndex(owner.FilmEdgeIndex + 1);
                spillC = new RenderTexture(8, 5, 0) { name = "FilmSpillC", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; owned.Add(spillC);     // 가장자리 어둡게 하기 위에 (빛은 어두운 띠 위로도 내려옴)
                spillA = new RenderTexture(240, 135, 0) { name = "FilmSpillA", filterMode = FilterMode.Bilinear }; owned.Add(spillA);
                spillB = new RenderTexture(32, 18, 0) { name = "FilmSpillB", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; owned.Add(spillB);
                spillImg.texture = spillC;
                leaderImg.enabled = lampImg.enabled = false; darkImg.enabled = false;
            }
            else Debug.LogWarning("[Film] Resources/LowerFilmLight 셰이더가 없어 둘레 빛 · 리더를 안 만듦");
            whirSrc = Src(true); clickSrc = Src(false); flapSrc = Src(false);
            built = true;
            Layout();
        }

        RawImage Layer(string n, RectTransform frame, Shader sh, int kind, out Material m)
        {
            var img = UiKit.Rect(n, frame, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; owned.Add(m);
            m.SetFloat("_Kind", kind); m.SetFloat("_Amt", 0f);
            img.material = m;
            return img;
        }

        AudioSource Src(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.volume = 0f;
            return s;
        }

        /// 둘레 빛 판의 자리 (값을 바꾸면 다음 프레임에 맞춤)
        void Layout()
        {
            if (spillImg != null)
            {
                var r = lower.FilmFrame.rect; float aspect = r.height > 1f ? r.width / r.height : 16f / 9f;
                float mx = spillMargin / aspect, my = spillMargin;
                var rt = spillImg.rectTransform; rt.anchorMin = new Vector2(-mx, -my); rt.anchorMax = new Vector2(1 + mx, 1 + my);
                spillMat.SetVector("_Margin", new Vector4(spillMargin, spillMargin, 0, 0));
                spillMat.SetFloat("_Aspect", aspect);
                var bt = beamImg.rectTransform; bt.anchorMin = new Vector2(0.5f - beamWidth / 2f, beamBottom); bt.anchorMax = new Vector2(0.5f + beamWidth / 2f, 1f + beamHeight);
                beamMat.SetFloat("_Aspect", r.height > 1f ? r.width * beamWidth / (r.height * (1f + beamHeight - beamBottom)) : 1f);
                leaderMat.SetFloat("_Aspect", aspect); lampMat.SetFloat("_Aspect", aspect);
            }
        }

        /// 먼지 · 머리카락 그림 (1024², 흰 = 먼지). 작은 점 40개 · 가는 머리카락 6개
        Texture2D MakeDust()
        {
            const int S = 1024;
            var px = new byte[S * S];
            var r = new System.Random(1216);
            float R() => (float)r.NextDouble();
            void Dot(float cx, float cy, float rad, float a)
            {
                int x0 = Mathf.FloorToInt(cx - rad - 2), x1 = Mathf.CeilToInt(cx + rad + 2), y0 = Mathf.FloorToInt(cy - rad - 2), y1 = Mathf.CeilToInt(cy + rad + 2);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int xx = (x % S + S) % S, yy = (y % S + S) % S;
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float v = Mathf.Clamp01(rad + 0.7f - d) * a;
                        int i = yy * S + xx; px[i] = (byte)Mathf.Max(px[i], v * 255);
                    }
            }
            for (int k = 0; k < 40; k++) { float rad = 0.6f + Mathf.Pow(R(), 3f) * 3.2f; Dot(R() * S, R() * S, rad, 0.6f + 0.4f * R()); }
            for (int k = 0; k < 6; k++)
            {
                float x = R() * S, y = R() * S, ang = R() * 6.28f, len = 25 + R() * 70, bend = (R() - 0.5f) * 0.08f;
                for (float s = 0; s < len; s += 0.5f) { ang += bend; x += Mathf.Cos(ang) * 0.5f; y += Mathf.Sin(ang) * 0.5f; Dot(x, y, 0.35f, 0.85f); }
            }
            var tex = new Texture2D(S, S, TextureFormat.R8, false) { name = "FilmDust", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tex.LoadRawTextureData(px); tex.Apply(false, true);
            return tex;
        }

        // ───────── LowerScreen이 부름 ─────────

        /// 새 컷 그림이 화면에 붙은 순간 (영상 첫 프레임 · 콘티 그림 · 멈춤 화면이 바뀔 때)
        internal void OnCut(string cutId)
        {
            string prev = lastCut; lastCut = cutId;
            if (!filmOn || !built) return;
            if (needStart)
            {
                needStart = false;
                if (startOn)
                {
                    if (lower.FilmLid > 0.6f) { startOnOpen = true; startOnOpenUntil = Time.time + 4f; Click(clickVolume * blinkClickScale, $"시작 대기 (눈 감은 사이) {cutId}"); }   // 12/16 점검: 눈 감은 채 시작하면 리더 '3'이 눈꺼풀에 가려짐
                    else BeginStart(cutId, true);
                }
                return;
            }
            bool blink = lower.FilmLid > 0.6f;
            bool continuous = !blink && prev != null && lower.FilmIsSeam(prev, cutId);
            if (continuous && skipContinuousSeams) { Note($"이어지는 컷 {prev}>{cutId} (딸깍 없음)"); return; }
            if (clickOn && (!blink || clickOnBlinkCuts)) Click(blink ? clickVolume * blinkClickScale : clickVolume, $"딸깍 {prev}>{cutId}{(blink ? " (눈 감은 사이)" : "")}");
            if (changeFxOn)
            {
                if (!blink) BeginChange();
                else if (changeFxOnBlinkCuts) { changeOnOpen = true; changeOnOpenUntil = Time.time + 4f; }
            }
        }

        /// 화면을 지움 (전시 처음 · 되감기 · 점검 단계마다). 다음 컷은 '시작'으로
        internal void OnClear()
        {
            needStart = true; lastCut = null;
            changeT = -1f; changeOnOpen = startOnOpen = false; startT = -1f; runOutAt = -1f; runOutT = -1f; darkHoldUntil = -1f;
            if (built)
            {
                SetCover(0f, 0f, 0f);
                if (flapSrc != null) flapSrc.Stop();
            }
            spinPitch = 1f;
        }

        /// 일기(끝 장면)가 다 적힘 → runOutDelay초 뒤 필름 꼬리
        internal void OnDiaryDone() { if (runOutOn) runOutAt = Time.time + runOutDelay; }

        /// flow.json "film": {...} 로 값 덮어쓰기
        internal void ReadConfig(JObject root)
        {
            if (root?["film"] is not JObject o) return;
            try { JsonUtility.FromJsonOverwrite(o.ToString(), this); Debug.Log("[Film] flow.json film 값으로 덮어씀: " + o.ToString(Newtonsoft.Json.Formatting.None)); }
            catch (System.Exception e) { Debug.LogWarning("[Film] flow.json film을 못 읽음: " + e.Message); }
        }

        // ───────── 매 프레임 ─────────

        void Update()
        {
            if (!built) return;
            var k = Keyboard.current;
            if (toggleKey && k != null && !LowerScreen.MemoOpen && k.pKey.wasPressedThisFrame)
            {
                filmOn = !filmOn;
                lower.FilmToast("필름 효과 " + (filmOn ? "켬" : "끔") + "  (P)");
                Debug.Log("[Film] 필름 효과 " + (filmOn ? "켬" : "끔") + " (P)");
                if (!filmOn) OnClearVisualsOnly();
            }
            if (lower.FilmPaused) { if (whirSrc.isPlaying) whirSrc.Pause(); return; }
            Layout();
            float dt = Time.deltaTime;
            bool showing = lower.FilmPictureShown;
            runAmt = Mathf.MoveTowards(runAmt, filmOn && showing ? 1f : 0f, dt / 0.5f);

            // 초당 24번 바뀌는 값
            frameClock += dt;
            while (frameClock >= 1f / 24f) { frameClock -= 1f / 24f; NextFrame(); }

            if (startOnOpen && (lower.FilmLid < 0.9f || Time.time > startOnOpenUntil)) { startOnOpen = false; BeginStart(lastCut, false); }
            if (changeOnOpen && (lower.FilmLid < 0.9f || Time.time > changeOnOpenUntil)) { changeOnOpen = false; if (lower.FilmLid < 0.9f) BeginChange(); }
            if (runOutAt > 0f && Time.time >= runOutAt) { runOutAt = -1f; if (filmOn && showing) BeginRunOut(); }

            float boost = 1f, scrBoost = 0f, dustBoost = 1f;
            float flash = 0f, slip = 0f, splice = 0f;
            float lamp = 0f, leader = 0f, dark = 0f; string num = "";
            // 시작: 램프가 켜지며 번쩍 → (리더 3 · 2 · 1) → 그림이 자리 잡으며 미끄러짐
            if (startT >= 0f)
            {
                startT += dt;
                float lead = leaderOn ? leaderSeconds : 0f;
                if (startT < 0.09f) lamp = 0.95f;
                else if (startT < 0.16f) lamp = 0.4f;
                if (leaderOn && startT < lead)
                {
                    leader = startT < lead - 0.12f ? 1f : Mathf.Clamp01((lead - startT) / 0.12f);
                    float per = lead / 3f; int idx = Mathf.Min(2, Mathf.FloorToInt(startT / per));
                    num = (3 - idx).ToString();
                    leaderMat.SetFloat("_LeaderT", startT / per - idx);
                }
                if (leaderOn && startT >= lead && startT - dt < lead) BeginChange(2);
                boost = Mathf.Lerp(4f, 1f, Mathf.Clamp01((startT - lead) / 1.2f));
                spinPitch = Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0f, 1f, startT / 0.9f));
                if (startT > lead + 1.3f) { startT = -1f; spinPitch = 1f; }
            }
            // 끝: 필름 꼬리가 치고(소리) 깜빡임 · 긁힘이 늘고 → 빈 빛 → 꺼짐, 영사기가 멈춤
            if (runOutT >= 0f)
            {
                runOutT += dt;
                boost = Mathf.Lerp(1f, 3.5f, Mathf.Clamp01(runOutT / 1.2f)); scrBoost = 1f; dustBoost = 1.6f;
                spinPitch = Mathf.Lerp(1f, 0.3f, Mathf.Clamp01((runOutT - 0.4f) / 2.0f));
                if (runOutBlank)
                {
                    if (runOutT > 1.35f && runOutT < 1.9f) lamp = 0.85f;
                    else if (runOutT >= 1.9f) { lamp = Mathf.Lerp(0.85f, 0f, Mathf.Clamp01((runOutT - 1.9f) / 0.6f)); dark = 1f; }
                    if (runOutT > 1.3f && runOutT < 1.42f) flash = 0.6f;
                }
                if (runOutT > 2.6f) { runOutT = -1f; if (runOutBlank) darkHoldUntil = Time.time + 6f; }
            }
            if (darkHoldUntil > 0f)
            {
                float left = darkHoldUntil - Time.time;      // 다음 관람으로 안 넘어가면 6초 뒤 다시 보이게 (흐름이 멈춰 있는 경우)
                dark = Mathf.Clamp01(left / 1f); lamp = 0f;
                if (left <= 0f) darkHoldUntil = -1f;
            }
            // 장면 바뀜: 2~4프레임
            if (changeT >= 0f)
            {
                changeT += dt;
                int f = Mathf.FloorToInt(changeT * 24f);
                if (changeStyle == 0)       // 이음매 띠 + 노출 튐
                {
                    if (changeFlash) flash = Mathf.Max(flash, f == 0 ? 0.5f : f == 1 ? 0.2f : f == 2 ? 0.06f : 0f);
                    if (changeSplice && f <= 1) splice = 1f;
                }
                else if (changeStyle == 1)  // 프레임이 미끄러져 걸림 (프레임 사이 검은 줄이 지나감)
                {
                    if (changeSlip) slip = f == 0 ? 0.16f : f == 1 ? 0.05f : f == 2 ? 0.012f : 0f;
                    if (changeFlash) flash = Mathf.Max(flash, f == 0 ? 0.18f : 0f);
                }
                else                        // 시작 뒤 자리 잡기: 크게 미끄러짐 → 작게
                {
                    if (changeSlip) slip = f == 0 ? 0.35f : f == 1 ? 0.12f : f == 2 ? 0.03f : 0f;
                }
                if (f >= 4) changeT = -1f;
            }

            // 셰이더 값
            bool on = filmOn;
            if (look != null)
            {
                look.SetFloat(FilmOnId, on ? 1f : 0f);
                if (on)
                {
                    float fl = flickerOn ? 1f + (flick - 1f) * boost : 1f;     // 시작 · 끝에는 깜빡임이 boost배
                    look.SetFloat("_FilmSeed", seed);
                    look.SetFloat("_FilmFlicker", fl);
                    look.SetFloat("_FilmZoom", 1f);
                    var sh = weaveOn ? weave * (weavePx / 1920f) : Vector2.zero;
                    look.SetVector("_FShift", new Vector4(sh.x, sh.y, 0, 0));
                    look.SetFloat("_FGrain", grainOn ? grain : 0f); look.SetFloat("_FGrainSize", grainSize);
                    look.SetTexture("_DustTex", dustTex);
                    look.SetFloat("_FDust", dustOn ? dustAmt * Mathf.Min(1f, dust * dustBoost) : 0f); look.SetFloat("_FDustSign", dustSign); look.SetVector("_FDustST", dustST);
                    look.SetFloat("_FHal", halationOn ? halation : 0f); look.SetFloat("_FHalRadius", halationRadius);
                    look.SetFloat("_FPrint", printColorOn ? printColor : 0f);
                    look.SetFloat("_FVig", lampShapeOn ? vignette : 0f); look.SetFloat("_FHot", lampShapeOn ? hotSpot : 0f);
                    look.SetFloat("_FGate", gateEdgeOn ? gateEdge : 0f); look.SetFloat("_FGateRound", gateRound);
                    float s0 = scratchOn ? Mathf.Max(scrAmt[0], scrBoost * 0.8f) * scratch : 0f, s1 = scratchOn ? scrAmt[1] * scratch : 0f;
                    look.SetVector("_FScratch", new Vector4(scrX[0], scrX[1], s0, s1));
                    look.SetFloat("_FFlash", flash); look.SetFloat("_FSlip", slip); look.SetFloat("_FSplice", splice); look.SetFloat("_FSplicePos", spliceY);
                    // 영상 위에 얹은 폰 화면 · 일기 글씨도 프레임과 같이 흔들리고 미끄러지게
                    var size = lower.FilmFrame.rect.size;
                    lower.FilmOffsetOverlays(new Vector2(-sh.x * size.x, -(sh.y + slip) * size.y));
                }
                else lower.FilmOffsetOverlays(Vector2.zero);
            }

            // 둘레 빛
            float fl2 = flickerOn ? 1f + (flick - 1f) * boost : 1f;
            if (spillImg != null)
            {
                float sa = on && spillOn ? spill * runAmt * (1f - lower.FilmLid) * (1f - lower.FilmDim) * (1f - dark) : 0f;   // 눈을 감거나 생각 고르기로 어두우면 번짐도 같이
                spillImg.enabled = sa > 0.001f;
                if (spillImg.enabled)
                {
                    var src = lower.FilmShownTexture;
                    if (src != null) { Graphics.Blit(src, spillA); Graphics.Blit(spillA, spillB); Graphics.Blit(spillB, spillC); }
                    spillMat.SetFloat("_Amt", sa); spillMat.SetFloat("_Flicker", fl2); spillMat.SetFloat("_Falloff", spillFalloff);
                }
                float ba = on && beamOn ? beam * runAmt * (darkHoldUntil > 0f ? 0f : 1f - dark) * (1f - 0.5f * lower.FilmDim) : 0f;
                beamImg.enabled = ba > 0.001f;
                if (beamImg.enabled) { beamMat.SetFloat("_Amt", ba); beamMat.SetFloat("_Flicker", fl2); beamMat.SetColor("_Col", lightColor); }
                if (!on) { lamp = leader = dark = 0f; }
                SetCover(lamp, leader, dark);
                if (leaderImg.enabled) { leaderMat.SetFloat("_Flicker", fl2); leaderMat.SetFloat("_Seed", seed); leaderNum.text = num; }
                if (lampImg.enabled) { lampMat.SetFloat("_Flicker", fl2); lampMat.SetFloat("_Seed", seed); lampMat.SetColor("_Col", lightColor); }
            }

            // 영사기 소리
            var whirClip = lower.FilmClip(WhirFile);
            if (whirClip != null && whirSrc.clip != whirClip) whirSrc.clip = whirClip;
            float wv = on && whirOn ? whirVolume * runAmt * lower.FilmAudioGain : 0f;
            if (runOutT >= 0f) wv *= Mathf.Clamp01(1f - (runOutT - 0.6f) / 2.0f);
            if (darkHoldUntil > 0f) wv = 0f;
            whirSrc.volume = Mathf.MoveTowards(whirSrc.volume, wv, dt / 0.3f * Mathf.Max(0.01f, whirVolume));
            whirSrc.pitch = spinPitch;
            if (whirSrc.clip != null)
            {
                if (whirSrc.volume > 0.0001f && !whirSrc.isPlaying) whirSrc.Play();
                else if (whirSrc.volume <= 0.0001f && whirSrc.isPlaying) whirSrc.Stop();
            }
            if (clickSrc != null) lower.FilmClip(ClickFile);
            if (runOutOn) lower.FilmClip(FlapFile);
        }

        void SetCover(float lamp, float leader, float dark)
        {
            if (lampImg == null) return;
            lampImg.enabled = lamp > 0.001f; lampMat.SetFloat("_Amt", lamp);
            leaderImg.enabled = leader > 0.001f; leaderMat.SetFloat("_Amt", leader);
            if (leaderNum != null) { var c = leaderNum.color; c.a = 0.9f * leader; leaderNum.color = c; }
            darkImg.enabled = dark > 0.001f; darkImg.color = new Color(0.02f, 0.012f, 0.01f, dark);
        }

        void OnClearVisualsOnly()
        {
            changeT = -1f; changeOnOpen = false; startT = -1f; runOutT = -1f; darkHoldUntil = -1f; spinPitch = 1f;
            SetCover(0f, 0f, 0f);
        }

        void NextFrame()
        {
            filmFrame++;
            seed = Random.value * 100f;
            // 깜빡임: 빠른 떨림 + 느린 출렁임
            flickSlow = Mathf.Lerp(flickSlow, 1f + (Random.value - 0.5f) * 2f * flicker, 0.15f);
            flick = flickSlow + (Random.value - 0.5f) * flicker * 0.8f;
            // 흔들림: 목표를 천천히 따라가며 가끔 크게
            if (Random.value < 0.25f) weaveTarget = new Vector2((Random.value - 0.5f) * 1.2f, (Random.value - 0.5f) * 2f);
            weave = Vector2.Lerp(weave, weaveTarget, 0.45f) + new Vector2((Random.value - 0.5f) * 0.25f, (Random.value - 0.5f) * 0.4f);
            // 먼지: 프레임마다 새로
            if (Random.value < dustChance)
            {
                dustAmt = 0.55f + 0.45f * Random.value;
                dustSign = Random.value < 0.18f ? 1f : -1f;
                float k = 0.75f + Random.value * 0.6f;
                dustST = new Vector4(k, k * 0.5625f, Random.value, Random.value);
            }
            else dustAmt = 0f;
            // 긁힘: 생겼다가 0.3~1.5초 뒤 사라짐, 조금씩 옆으로
            for (int i = 0; i < 2; i++)
            {
                if (scrLife[i] > 0f)
                {
                    scrLife[i] -= 1f / 24f; scrX[i] += scrDrift[i];
                    scrAmt[i] = scrLife[i] > 0f ? 0.5f + 0.5f * Random.value : 0f;
                }
                else if (Random.value < scratchPerMinute / 60f / 24f / 2f)
                {
                    scrLife[i] = 0.3f + Random.value * 1.2f; scrX[i] = 0.08f + Random.value * 0.84f; scrDrift[i] = (Random.value - 0.5f) * 0.0008f;
                }
                else scrAmt[i] = 0f;
            }
        }

        void BeginChange(int style = -1)
        {
            changeT = 0f;
            Note("바뀜 그림");
            changeStyle = style >= 0 ? style : (Random.value < 0.5f ? 0 : 1);
            spliceY = 0.15f + Random.value * 0.7f;
        }

        void BeginStart(string cutId, bool click)
        {
            startT = 0f; spinPitch = 0.45f;
            if (!leaderOn) BeginChange(2);
            if (click) Click(clickVolume, $"시작 (램프 켜짐 + {(leaderOn ? "리더" : "미끄러짐")}) {cutId}");
            else Note($"시작 그림 (눈 뜸) {cutId}");
        }

        void BeginRunOut()
        {
            runOutT = 0f;
            var clip = lower.FilmClip(FlapFile);
            if (clip != null) flapSrc.PlayOneShot(clip, flapVolume * lower.FilmAudioGain);
            Note("끝 (필름 꼬리)");
        }

        void Click(float vol, string what)
        {
            var clip = lower.FilmClip(ClickFile);
            if (clip != null) clickSrc.PlayOneShot(clip, vol * lower.FilmAudioGain);
            Note(what + (clip == null ? " [소리 파일 아직 안 읽힘]" : ""));
        }

        void Note(string what)
        {
            DevEvents.Add((Time.realtimeSinceStartup, what));
            if (DevEvents.Count > 200) DevEvents.RemoveAt(0);
            if (logEvents) Debug.Log("[Film] " + what);
        }

        void OnDestroy()
        {
            if (look != null) look.SetFloat(FilmOnId, 0f);
            foreach (var o in owned) if (o != null) Destroy(o);
        }
    }

    /// LowerScreen 쪽 연결 (필름이 읽는 값 · 부르는 곳)
    public partial class LowerScreen
    {
        LowerScreenFilm film;
        public LowerScreenFilm Film => film;

        void BuildFilm()
        {
            film = GetComponent<LowerScreenFilm>();
            if (film == null) film = gameObject.AddComponent<LowerScreenFilm>();
            film.Init(this);
        }

        internal Material FilmLook => look;
        internal RectTransform FilmFrame => frame;
        internal int FilmEdgeIndex => edgeImg != null ? edgeImg.transform.GetSiblingIndex() : (curtain != null ? curtain.transform.GetSiblingIndex() : -1);
        internal float FilmLid => lidNow;
        internal float FilmDim => dim != null ? dim.color.a : 0f;
        internal int FilmCoverIndex => lidTop != null ? lidTop.parent.GetSiblingIndex() : curtain != null ? curtain.transform.GetSiblingIndex() : -1;   // 눈꺼풀(CutFx) 바로 아래
        internal bool FilmPaused => calibrationPaused || MemoOpen;
        internal bool FilmPictureShown => imgStart != null && imgStart.color.a > 0.5f && imgStart.texture != null && (curtain == null || curtain.color.a < 0.5f);
        internal Texture FilmShownTexture => imgFade != null && imgFade.texture != null && imgFade.color.a > 0.5f ? imgFade.texture : imgStart.texture;
        internal float FilmAudioGain => (soundOn ? soundMaster : 0f) * duckGain * voiceDuckGain;
        internal bool FilmIsSeam(string prev, string cut) => seams.Contains(prev + ">" + cut);
        internal void FilmToast(string text)
        {
            if (hideDevelopmentLabels || modeToast == null) return;
            modeToast.text = text; toastUntil = Time.unscaledTime + 1.6f;
        }

        /// 소리 파일 (저장소 경로). 처음 부르면 읽기 시작하고 다 읽힐 때까지 null
        internal AudioClip FilmClip(string rel)
        {
            if (clipCache.TryGetValue(rel, out var c)) return c;
            RequestClip(rel);
            return null;
        }

        Vector2 filmOffsetNow;
        /// 영상 위에 얹은 것(폰 화면 · 일기 글씨)을 필름 흔들림과 같이 옮김
        internal void FilmOffsetOverlays(Vector2 offset)
        {
            if (offset == filmOffsetNow) return;
            filmOffsetNow = offset;
            if (callRoot != null) callRoot.anchoredPosition = offset;
            if (diaryScaleRt != null) diaryScaleRt.anchoredPosition = offset;
        }

        void FilmCut(string cutId) { if (film != null) film.OnCut(cutId); }
        void FilmClear() { if (film != null) film.OnClear(); }
        void FilmDiaryDone() { if (film != null) film.OnDiaryDone(); }
        void FilmReadConfig(JObject root) { if (film != null) film.ReadConfig(root); }
    }
}
