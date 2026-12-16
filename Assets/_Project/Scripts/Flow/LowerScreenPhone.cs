using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 폰 화면 (12/14, 사용자: "아이폰 화면처럼 최대한, 소리도 아이폰처럼").
    /// 영상 속 폰 화면은 늘 꺼진 검은 화면이고, 여기서 아이폰 화면(393×852pt, iOS 26/27 모양)을 따로 그려 그 위에 붙인다.
    /// - 그리기: 멀리 둔 카메라 + 캔버스(1pt = 2px)로 렌더 텍스처(786×1704, 밉맵)에 그림 → 폰 자리(callPhone, phone_track)에
    ///   둥근 모서리 · 살짝 흐림 · 알갱이 셰이더(Resources/PhoneScreen.shader)로 붙임. 작은 폰에서도 읽히게 꼭 읽혀야 할 글만 1.3~1.6배.
    /// - 규격 · 색 · 움직임: Docs/PHONE_UI_RESEARCH.md, 컷별 화면: Docs/PHONE_SCREENS_PLAN.md
    /// - 글꼴 Pretendard(OFL), 아이콘 Phosphor(MIT). Apple 글꼴 · SF Symbols · Apple 소리는 쓰지 않는다 (라이선스).
    /// - 소리: Resources/PhoneSounds/{이름} (직접 합성한 소리 + CC0 진동, Docs/CREDITS.md)
    public partial class LowerScreen
    {
        [Header("폰 화면 (12/14, 아이폰처럼)")]
        [Tooltip("잠금 화면 날짜 (이야기 속 캠핑 날)")]
        [SerializeField] string phoneDate = "10월 24일 토요일";
        [Tooltip("폰 위쪽 시계: 차 안 · 마트 처음 · 폰을 오래 본 뒤 · 캠핑장")]
        [SerializeField] string phoneTimeCar = "9:12", phoneTimeMart = "2:47", phoneTimeShop = "3:02", phoneTimeLate = "4:03", phoneTimeCamp = "6:47";
        [Range(0f, 0.15f)] [SerializeField] float phoneGrain = 0.035f;
        [Tooltip("폰 화면 흐림 (밉 바이어스). 영상의 부드러움과 맞춤")]
        [Range(0f, 2f)] [SerializeField] float phoneSoft = 0.5f;
        [Tooltip("폰 화면 모서리 반지름 (화면 폭 비율). 아이폰 55pt / 393pt ≈ 0.14")]
        [SerializeField] float phoneCorner = 0.06f;   // 12/14 점검: 영상 속 폰 모서리는 폭의 0.03~0.09 → 0.12는 위 두 모서리에 검은 삼각형이 남음
        [Range(0f, 1f)] [SerializeField] float phoneVolume = 0.8f;

        [Header("폰 화면 켜고 끄기 (12/14 사용자)")]
        [Tooltip("폰을 올리고 내리는 동안은 화면이 못 따라가므로 꺼 둠(검은 폰). 폰 자리가 1초에 화면의 이 비율보다 덜 움직일 때만 켬")]
        [SerializeField] float phoneSteadySpeed = 0.12f;
        [Tooltip("지금부터 이만큼 앞뒤(초)까지 멈춰 있어야 켬. 뒤쪽을 미리 봐서 내리기 직전에 먼저 꺼짐")]
        [SerializeField] Vector2 phoneSteadyWindow = new Vector2(0.1f, 0.3f);
        [Tooltip("켜지는 시간 · 꺼지는 시간 (초)")]
        [SerializeField] Vector2 phoneWakeSeconds = new Vector2(0.3f, 0.28f);   // 12/15: 꺼질 때 = 진짜 폰처럼 빛이 빠르게 빠지며 까매짐 (편집 컷처럼 툭 사라지지 않게)
        [Tooltip("통화: 받은 뒤(상대 목소리가 시작된 뒤) 이만큼만 통화 화면을 보이고 끔. 걸으며 통화하는 동안 화면이 흔들려 따로 놀아서")]
        [SerializeField] float callScreenAfterAnswer = 1.5f;
        [Tooltip("12/15: 켜기 전에 이만큼(초) 계속 멈춰 있어야 하고, 켜진 뒤엔 이만큼 계속 움직여야 끔 (깜빡임 막기)")]
        [SerializeField] Vector2 phoneSteadyHold = new Vector2(0.2f, 0.3f);
        [Tooltip("12/15 사용자: 영상에서 잰 폰 자리는 테두리까지 포함 → 화면만 덮게 폭의 이 비율만큼 한쪽씩 안으로 줄임")]
        [Range(0f, 0.15f)] [SerializeField] float phoneBezel = 0.05f;
        [Tooltip("12/15: 폰이 움직이는 동안의 안쪽 여백 (하얀 화면 끝이 안 보이게 작게)")]
        [Range(-0.05f, 0.15f)] [SerializeField] float phoneBezelMoving = -0.02f;   // 음수 = 잰 자리보다 조금 크게 (움직일 때 흐린 하얀 끝까지 덮음)
        [Tooltip("12/15 (S0-2 메모 '폰화면이 아래 화면을 벗어나'): 폰을 내려 화면 밖으로 나가는 컷(자리 표가 컷 끝 전에 끝남)에서 표 끝 이만큼(초) 전부터 화면을 바로 끄고, 다 꺼지면 판을 숨김")]
        [SerializeField] float phoneExitLead = 0.45f;
        float bezelNow = -1f;
        float phWake;       // 0 = 꺼진 화면, 1 = 켜진 화면
        float phSteadyFor, phMovingFor; RectTransform phOut; float phOutT;

        const float PW = 393f, PH = 852f;
        Camera phCam; RenderTexture phRT; RawImage phView; Material phMat; AudioSource phAudio, phLoop;
        RectTransform phRoot;
        Font fReg, fMed, fSemi, fBold, fIco, fIcoF;
        Sprite phRound;
        readonly Dictionary<string, PhScreen> phScreens = new();
        readonly List<Text> phClocks = new();
        PhScreen phCur; float phLocal; string phPlanCut, cutBeforeShown; int phStep = -1; float phLastT; bool phFresh; string phTime = "2:47";

        class PhScreen { public RectTransform root; public System.Action<float> tick; public System.Action enter; }

        static readonly Color PhBlack = new Color32(0, 0, 0, 255), PhWhite = Color.white, PhGray = new Color32(142, 142, 147, 255),
            PhSep = new Color32(198, 198, 200, 255), PhBlue = new Color32(0, 136, 255, 255), PhGreen = new Color32(52, 199, 89, 255),
            PhRed = new Color32(255, 56, 60, 255), PhYellow = new Color32(255, 204, 0, 255), PhBg2 = new Color32(242, 242, 247, 255),
            PhTalk = new Color32(254, 229, 0, 255), PhNaver = new Color32(3, 199, 90, 255);

        // Phosphor 아이콘 (Assets/_Project/Art/Phone/phosphor_codes.txt)
        const int IcWifi = 0xe4ea, IcPhone = 0xe3b8, IcMicOff = 0xe328, IcSpeaker = 0xe44a, IcVideo = 0xe4da, IcKeypad = 0xe1fc,
            IcAddUser = 0xe4ca, IcChat = 0xe168, IcChatDots = 0xe16c, IcVoicemail = 0xe4de, IcPill = 0xe700, IcNote = 0xe34c, IcCamera = 0xe10e,
            IcFlash = 0xe246, IcSearch = 0xe30c, IcHeart = 0xe2a8, IcBookmark = 0xe0ea, IcPlay = 0xe3d0, IcPause = 0xe39e, IcNext = 0xe5a6,
            IcPrev = 0xe5a4, IcShare = 0xe408, IcCart = 0xe41e, IcBack = 0xe138, IcPlus = 0xe3d4, IcCalendar = 0xe10a, IcImage = 0xe2ca,
            IcMegaphone = 0xe324, IcBell = 0xe0ce, IcMusic = 0xe340, IcGear = 0xe270, IcAirplay = 0xe004, IcList = 0xe2f0, IcMore = 0xe1fe,
            IcStar = 0xe46a, IcUser = 0xe4c4, IcSmile = 0xe436, IcX = 0xe4f6, IcCheck = 0xe182, IcGrid = 0xe464, IcSend = 0xe398, IcCompass = 0xe1c8,
            IcTrash = 0xe4a6, IcShuffle = 0xe422, IcRepeat = 0xe3f6;

        /// 컷 → (컷 안 위치 0~1, 화면). "keep" = 앞 화면 그대로. 표에 없는 전화 컷(K0 · K1)은 통화 화면
        static readonly Dictionary<string, (float at, string scr)[]> PhonePlan = new()
        {
            ["O-3"] = new[] { (0f, "lock_pill"), (0.55f, "memo") },     // 12/15: 알림을 가운데에서 4.4초 읽고 → 잠금 풀기(위로 밀림) → 메모     // 12/14 사용자: 메모는 타이핑 말고 이미 써 둔 것을 봄
            ["S0-1"] = new[] { (0f, "memo") }, ["S0-2"] = new[] { (0f, "memo") },
            ["MA-2"] = new[] { (0f, "memo") }, ["MA-2r"] = new[] { (0f, "memo") },
            ["M1-1m"] = new[] { (0f, "memo") }, ["M1-1mr"] = new[] { (0f, "memo") },
            ["MA-5"] = new[] { (0f, "lock_buzz") }, ["MA-5r"] = new[] { (0f, "keep") },
            ["MA-6"] = new[] { (0f, "photo_cat") }, ["MA-6r"] = new[] { (0f, "keep") },
            ["M3-0sp"] = new[] { (0f, "shop") }, ["M3-1sp"] = new[] { (0f, "shop") }, ["M3-1s"] = new[] { (0f, "shop") },
            ["M3-1c"] = new[] { (0f, "chats") }, ["M3-1g"] = new[] { (0f, "group") }, ["M3-1n"] = new[] { (0f, "notice") },
            ["M3-1"] = new[] { (0f, "lock_homework") },
            ["M4-0gt"] = new[] { (0f, "grid") }, ["M4-0gp"] = new[] { (0f, "grid") },
            ["M4-1gt"] = new[] { (0f, "grid"), (0.5f, "photo_browse") }, ["M4-1gp"] = new[] { (0f, "grid"), (0.5f, "photo_browse") },
            ["M4-1g"] = new[] { (0f, "grid"), (0.5f, "photo_browse") },
            ["M4-0p"] = new[] { (0f, "photo_mallow") }, ["M4-1p"] = new[] { (0f, "photo_mallow") }, ["M4-1t"] = new[] { (0f, "photo_mallow") },
            ["M4-1"] = new[] { (0f, "photo_mallow") },
            ["CA-4"] = new[] { (0f, "lock_day") }, ["CA-4r"] = new[] { (0f, "keep") },
            ["C5-1m"] = new[] { (0f, "music") }, ["C5-1i"] = new[] { (0f, "saved") }, ["C5-1s"] = new[] { (0f, "search") },
            ["CA-5"] = new[] { (0f, "lock_table") }, ["E2-2"] = new[] { (0f, "lock_table") }, ["E2-2b"] = new[] { (0f, "lock_table") },
        };

        static readonly (float at, string scr)[] PhonePlanCatCamp = { (0f, "photo_catcamp") };

        (float at, string scr)[] PlanFor(string cut)
        {
            if (cut == null) return null;
            // 12/16 고양이 사진 분기의 꼬리 "저번 캠핑 때도 고양이 왔었는데"(m_catcamp)만: 고양이 사진(MA-6)에서 바로 M4-1로 옴
            //       → 고양이 사진에서 시작해 지난 캠핑 사진으로 넘김 (다른 꼬리의 M4-1은 그대로 마시멜로 사진 묶음)
            if (cut == "M4-1" && (cutBeforeShown == "MA-6" || cutBeforeShown == "MA-6r")) return PhonePlanCatCamp;
            if (PhonePlan.TryGetValue(cut, out var p)) return p;
            if (cut.StartsWith("M3-2") || cut.StartsWith("M4-2")) return new[] { (0f, "keep") };
            if (cut.StartsWith("K0") || cut.StartsWith("K1")) return new[] { (0f, "call") };
            return new[] { (0f, "keep") };
        }

        string TimeFor(string cut)
        {
            if (cut.StartsWith("O-")) return phoneTimeCar;
            if (cut.StartsWith("C") || cut.StartsWith("E") || cut.StartsWith("T")) return phoneTimeCamp;
            if (cut.StartsWith("M3") || cut.StartsWith("M4")) return phoneTimeShop;
            if (cut.StartsWith("K0f") || cut.StartsWith("K0g") || cut.StartsWith("K0h") || cut.StartsWith("K0i") || cut.StartsWith("K0j")) return phoneTimeLate;
            if (cut.StartsWith("K0")) return callClock;
            if (cut.StartsWith("K1")) return null;   // 통화가 이어지는 컷은 그대로
            return phoneTimeMart;
        }

        // ───────────────────────── 틀 ─────────────────────────

        void BuildPhone()
        {
            fReg = Resources.Load<Font>("PhoneFonts/Pretendard-Regular"); fMed = Resources.Load<Font>("PhoneFonts/Pretendard-Medium");
            fSemi = Resources.Load<Font>("PhoneFonts/Pretendard-SemiBold"); fBold = Resources.Load<Font>("PhoneFonts/Pretendard-Bold");
            fIco = Resources.Load<Font>("PhoneFonts/Phosphor"); fIcoF = Resources.Load<Font>("PhoneFonts/PhosphorFill");
            if (fReg == null) fReg = fMed = fSemi = fBold = UiKit.KoreanFont;
            if (fMed == null) fMed = fReg; if (fSemi == null) fSemi = fReg; if (fBold == null) fBold = fSemi;
            if (fIcoF == null) fIcoF = fIco;

            // 예전 통화 화면(동그라미 버튼)은 숨기고 그 자리에 새 화면을 붙인다
            var old = UiKit.Rect("OldCall", callPhone, Vector2.zero, Vector2.one);
            for (int i = callPhone.childCount - 1; i >= 0; i--) { var ch = callPhone.GetChild(i); if (ch != old) ch.SetParent(old, true); }
            old.gameObject.SetActive(false);
            callBack.enabled = false;

            phRT = new RenderTexture(786, 1704, 24, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "PhoneScreenRT" };
            phRT.Create();
            var rig = new GameObject("PhoneScreenRig") { hideFlags = HideFlags.DontSave };
            rig.transform.position = new Vector3(0f, -5000f, 0f);
            owned.Add(rig);
            phCam = rig.AddComponent<Camera>();
            phCam.orthographic = true; phCam.orthographicSize = 5f; phCam.nearClipPlane = 0.1f; phCam.farClipPlane = 20f;
            phCam.clearFlags = CameraClearFlags.SolidColor; phCam.backgroundColor = Color.black; phCam.cullingMask = 1 << 5;
            phCam.targetTexture = phRT; phCam.depth = -50; phCam.allowHDR = false; phCam.allowMSAA = false; phCam.enabled = false;
            var cgo = new GameObject("PhoneCanvas", typeof(RectTransform)) { layer = 5, hideFlags = HideFlags.DontSave };
            cgo.transform.SetParent(rig.transform, false);
            var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = phCam; canvas.planeDistance = 5f;
            var scaler = cgo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 2f;
            phRoot = PFull(cgo.transform, "Screens");

            var shader = Resources.Load<Shader>("PhoneScreen");
            if (shader != null) { phMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave }; owned.Add(phMat); }
            phView = UiKit.Rect("iPhone", callPhone, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            phView.texture = phRT; phView.material = phMat; phView.raycastTarget = false;

            phAudio = gameObject.AddComponent<AudioSource>(); phAudio.playOnAwake = false; phAudio.spatialBlend = 0f;
            phLoop = gameObject.AddComponent<AudioSource>(); phLoop.playOnAwake = false; phLoop.loop = true; phLoop.spatialBlend = 0f;

            phRound = RoundSprite();
            BuildLock("lock_pill"); BuildLock("lock_buzz"); BuildLock("lock_homework"); BuildLock("lock_day"); BuildLock("lock_table");
            BuildMemo("memo", false); BuildMemo("memo_write", true);
            BuildChats(); BuildGroup(); BuildNotice(); BuildShop();
            BuildGrid(); BuildPhoto("photo_cat", new[] { "cat" }, 0); BuildPhoto("photo_mallow", new[] { "tent", "fire", "mallow" }, 2.2f);
            BuildPhoto("photo_browse", new[] { "fire", "mallow", "friends", "tent" }, 1.1f);
            BuildPhoto("photo_catcamp", new[] { "cat", "tent", "fire" }, 1.2f);   // 12/16 m_catcamp: 고양이 사진 → 지난 캠핑 사진
            BuildMusic(); BuildSaved(); BuildSearch(); BuildCallScreen();
            foreach (var s in phScreens.Values) s.root.gameObject.SetActive(false);
        }

        [Tooltip("12/14: 영상 속 손가락(살색)이 폰 화면 위에 있으면 화면을 그 자리만 비움 (0 = 끔)")]
        [Range(0f, 1f)] [SerializeField] float phoneSkinMask = 1f;

        static readonly string[] PhFilmProps = { "_FilmOn", "_FGate", "_FGateRound", "_FVig", "_FilmFlicker" };
        void OnDestroyPhone()
        {
            if (phCam != null) phCam.targetTexture = null;
            if (phRT != null) { phRT.Release(); Destroy(phRT); }
        }

        /// UpdateCall에서 폰이 보일 때마다 부름
        void UpdatePhone()
        {
            if (phView == null) return;
            bool on = callGroup.alpha > 0f && callPhone.gameObject.activeInHierarchy;
            phCam.enabled = on;
            if (phMat != null)
            {
                var sz = callPhone.rect.size; var sc = callPhone.localScale;
                float aspect = Mathf.Abs(sz.y * sc.y) / Mathf.Max(1f, Mathf.Abs(sz.x * sc.x));
                phMat.SetFloat("_Aspect", aspect); phMat.SetFloat("_Radius", phoneCorner); phMat.SetFloat("_Soft", phoneSoft);
                phMat.SetFloat("_Grain", phoneGrain); phMat.SetFloat("_Sat", lookMode == LookMode.Mono ? 0f : 1f);
                // 12/14 손가락 가리기: 영상 그림과 그 그림이 화면에 그려진 자리(픽셀)를 셰이더에 넘김
                phMat.SetTexture("_VideoTex", imgStart.texture);
                var vc = new Vector3[4]; imgStart.rectTransform.GetWorldCorners(vc);
                var cam = phView.canvas != null && phView.canvas.renderMode != RenderMode.ScreenSpaceOverlay ? phView.canvas.worldCamera : null;
                Vector2 p0 = RectTransformUtility.WorldToScreenPoint(cam, vc[0]), p1 = RectTransformUtility.WorldToScreenPoint(cam, vc[2]);
                var ur = imgStart.uvRect; var span = p1 - p0;
                p0 -= new Vector2(span.x * ur.x / ur.width, span.y * ur.y / ur.height);
                p1 = p0 + new Vector2(span.x / ur.width, span.y / ur.height);
                phMat.SetVector("_VideoRect", new Vector4(p0.x, p0.y, p1.x, p1.y));
                phMat.SetFloat("_SkinMask", phoneSkinMask);
                // 12/16 밤: 영상 밖으로 나간 부분은 지우고 필름 가장자리 어둠을 같이 받음 (PhoneScreen.shader)
                phMat.SetVector("_VisUV", new Vector4(ur.xMin, ur.yMin, ur.xMax, ur.yMax));
                bool film = look != null && look.GetFloat("_FilmOn") > 0.5f;   // 꺼져 있으면 나머지 값은 아직 안 들어가 GetFloat 에러
                phMat.SetFloat("_FilmOn", film ? 1f : 0f);
                if (film)
                    foreach (var n in PhFilmProps) phMat.SetFloat(n, look.GetFloat(n));   // _FilmOn 말고는 셰이더 Properties에 없어 HasProperty가 false — 필름이 켜져 있으면 LowerScreenFilm이 매 프레임 넣음
            }
            string cut = shownCut;
            if (cut == null) return;
            // 같은 컷을 처음부터 다시 틂. 12/15: 컷이 넘어가는 순간 위치가 잠깐 0으로 읽혀 O-3 끝에 잠금 화면이 다시 번쩍였음 → 0은 무시
            float ct = CutTime01;
            string planKey = PlanFor(cut) == PhonePlanCatCamp ? cut + "#cat" : cut;   // 12/16 같은 M4-1이라도 꼬리(앞 컷)가 다르면 새 화면
            bool restart = planKey == phPlanCut && ct > 0.001f && ct < phLastT - 0.2f;
            if (ct > 0.001f || planKey != phPlanCut) phLastT = ct;
            if (planKey != phPlanCut || restart)
            {
                phPlanCut = planKey; phStep = -1; phFresh = restart;   // 다음 컷이 같은 화면이면 이어서 (통화 · 쇼핑 · 테이블 알림)
                var tm = TimeFor(cut); if (tm != null) phTime = tm;
            }
            if ((cut.StartsWith("M3-2") || cut.StartsWith("M4-2")) && CutTime01 > 0.3f) phTime = phoneTimeLate;   // 고개를 드는 사이 한 시간이 지남
            var plan = PlanFor(cut);
            float t = CutTime01; int step = 0;
            for (int i = 0; i < plan.Length; i++) if (plan[i].at <= t) step = i;
            if (step != phStep)
            {
                phStep = step;
                var name = plan[step].scr;
                // 같은 컷을 다시 틀면 같은 화면이어도 처음부터 (12/14: O-3을 다시 틀면 약 알림이 이미 밀려 있었음)
                if (name != "keep" && phScreens.TryGetValue(name, out var s) && (s != phCur || phFresh)) ShowPhone(s);
                phFresh = false;
                if (phCur == null && phScreens.TryGetValue("lock_table", out var lk)) ShowPhone(lk);
            }
            phLocal += Time.deltaTime * Mathf.Max(0.05f, Speed);
            foreach (var c in phClocks) if (c.text != phTime) c.text = phTime;
            if (callGroup.alpha > 0f) phCur?.tick?.Invoke(phLocal);   // 폰이 주머니에 있는 동안에도 소리(진동 · 알림)는 남
            // 12/14: 폰이 움직이는 동안은 꺼진 화면(영상 속 검은 폰 그대로), 멈추면 아이폰처럼 켜짐. 통화는 받은 순간만
            bool steadyNow = PhoneSteady(cut);
            if (steadyNow) { phSteadyFor += Time.deltaTime; phMovingFor = 0f; } else { phMovingFor += Time.deltaTime; phSteadyFor = 0f; }
            // 12/15 S0-1: 자리 표의 작은 흔들림에 켜졌다 꺼졌다 깜빡이고, 다 올라오기 전에 켜져 흰 화면이 삐져나옴 → 켜기 · 끄기에 머무름
            bool steady = phWake > 0.5f ? phMovingFor < phoneSteadyHold.y : phSteadyFor >= phoneSteadyHold.x;
            bool want = plan[0].scr == "lock_table" || steady;   // 12/14: 테이블 위에 놓인 폰은 카메라가 움직여도 늘 켜짐(알림이 와서 켜진 화면)
            if (PhoneExiting(cut)) want = false;   // 12/15: 내리는 중엔 머무름(phoneSteadyHold) 없이 바로 끔 — 켜진 판이 영상 속 폰보다 늦게 따라 내려가 아래로 삐져나갔음
            if (plan[step].scr == "call" && callTalking && Time.time - callTalkStart > callScreenAfterAnswer) want = false;
            if (cut.StartsWith("K1") && cut != "K1-1f") want = false;      // 앞 컷에서 이어지는 통화 = 이미 받은 뒤 (K1-1f는 여기서 울리고 받음, 12/14)
            float wk = want ? phoneWakeSeconds.x : phoneWakeSeconds.y;
            phWake = Mathf.MoveTowards(phWake, want ? 1f : 0f, Time.deltaTime * Mathf.Max(1f, Speed) / Mathf.Max(0.01f, wk));
            // 12/15: 꺼질 땐 화면은 그대로 덮은 채 빛만 빨리 빠져 까매지고(검은 판), 다 까매진 뒤에 판을 치움 → 영상 속 꺼진 폰과 이어짐
            float lit = want ? Mathf.SmoothStep(0f, 1f, phWake) : phWake * phWake * phWake;
            phView.color = new Color(lit, lit, lit, Mathf.Clamp01(phWake * 12f));
            if (phOut != null)
            {
                // 12/15 O-3: 잠금 화면이 아래에서 위로 밀려 올라가며 메모가 드러남 (잠금 풀기)
                phOutT += Time.deltaTime * Mathf.Max(1f, Speed);
                float k = Mathf.SmoothStep(0f, 1f, phOutT / 0.55f);
                phOut.anchoredPosition = new Vector2(0f, k * PH * 1.05f);
                if (phOutT >= 0.55f) { phOut.gameObject.SetActive(false); phOut.anchoredPosition = Vector2.zero; phOut = null; }
            }
            if (!on && phLoop.isPlaying) phLoop.Stop();
        }

        /// 12/15: 폰을 내려 화면 밖으로 나가는 구간인지 (자리 표가 컷 끝 전에 끝나고, 지금이 표 끝 phoneExitLead초 전 이후)
        bool PhoneExiting(string cut)
        {
            if (cut == null || phoneTrack?[cut] is not JArray tr || tr.Count < 2) return false;
            float last = (float)tr[tr.Count - 1][0];
            return last < 0.95f && CutTime01 > last - phoneExitLead / Mathf.Max(0.1f, CutLengthSeconds);
        }

        /// 폰 자리 표에서 지금 앞뒤(phoneSteadyWindow초) 동안 폰이 거의 안 움직이는지. 표가 없는 컷은 늘 멈춤으로 봄
        bool PhoneSteady(string cut)
        {
            if (phoneTrack?[cut] is not JArray tr || tr.Count < 2) return true;
            float len = Mathf.Max(0.1f, CutLengthSeconds), t = CutTime01;
            float from = t - phoneSteadyWindow.x / len, to = t + phoneSteadyWindow.y / len;
            float first = (float)tr[0][0], last = (float)tr[tr.Count - 1][0];
            if (first > 0.05f && from < first) return false;     // 폰이 막 화면에 들어오는 중 (아래에서 올라옴)
            if (last < 0.95f && to > last) return false;         // 곧 화면 밖으로 내림
            JArray prev = null;
            foreach (var row in tr.OfType<JArray>())
            {
                float rt = (float)row[0];
                if (prev != null && rt >= from && (float)prev[0] <= to)
                {
                    float dt = (rt - (float)prev[0]) * len;
                    if (dt > 0.005f)
                    {
                        float d = Mathf.Abs((float)row[1] - (float)prev[1]) + Mathf.Abs((float)row[2] - (float)prev[2]) + Mathf.Abs((float)row[4] - (float)prev[4]);
                        if (d / dt > phoneSteadySpeed) return false;
                    }
                }
                if (rt > to) break;
                prev = row;
            }
            return true;
        }

        void ShowPhone(PhScreen s)
        {
            if (phOut != null) { phOut.gameObject.SetActive(false); phOut.anchoredPosition = Vector2.zero; phOut = null; }
            bool unlock = phCur != null && phScreens.TryGetValue("lock_pill", out var lp) && phCur == lp && phScreens.TryGetValue("memo", out var mm) && s == mm;
            if (unlock) { phOut = phCur.root; phOutT = 0f; }   // 12/15: 잠금 화면은 위로 밀려 나가는 동안 메모 위에 남음
            else if (phCur != null) phCur.root.gameObject.SetActive(false);
            phCur = s; phLocal = 0f; s.root.gameObject.SetActive(true); s.root.anchoredPosition = Vector2.zero; s.enter?.Invoke();
            if (phOut != null) phOut.SetAsLastSibling();
            if (phLoop != null && phLoop.isPlaying) phLoop.Stop();
        }

        void PhSfx(string name, float vol = 1f)
        {
            if (phAudio == null || callGroup.alpha <= 0f) return;
            var clip = Resources.Load<AudioClip>("PhoneSounds/" + name);
            if (clip != null) phAudio.PlayOneShot(clip, vol * phoneVolume);
        }

        void PhLoop(string name, float vol = 1f)
        {
            if (phLoop == null || callGroup.alpha <= 0f) return;
            var clip = Resources.Load<AudioClip>("PhoneSounds/" + name);
            if (clip == null) return;
            if (phLoop.clip == clip && phLoop.isPlaying) return;
            phLoop.clip = clip; phLoop.volume = vol * phoneVolume; phLoop.Play();
        }

        PhScreen NewScreen(string name, Color bg)
        {
            var root = PFull(phRoot, name);
            var img = root.gameObject.AddComponent<Image>(); img.color = bg; img.raycastTarget = false;
            var s = new PhScreen { root = root };
            phScreens[name] = s;
            return s;
        }

        // ───────────────────────── 부품 ─────────────────────────

        static RectTransform PR(Transform p, float x, float y, float w, float h, string n = "r")
        {
            var go = new GameObject(n, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform; rt.SetParent(p, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static RectTransform PFull(Transform p, string n)
        {
            var go = new GameObject(n, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform; rt.SetParent(p, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        Image Box(Transform p, float x, float y, float w, float h, Color c, float r = 0f, string n = "box")
        {
            var img = PR(p, x, y, w, h, n).gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            if (r > 0f) { img.sprite = phRound; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 64f / r; }
            return img;
        }

        Image Circle(Transform p, float cx, float cy, float d, Color c)
        {
            var img = Box(p, cx - d / 2f, cy - d / 2f, d, d, c, d / 2f, "circle");
            CenterPivot((RectTransform)img.transform);
            return img;
        }

        /// 가운데를 축으로 (돌리기 · 키우기용). 자리는 그대로
        static void CenterPivot(RectTransform rt)
        {
            var size = rt.sizeDelta; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2(size.x / 2f, -size.y / 2f);
        }

        Text Tx(Transform p, float x, float y, float w, float h, string s, float size, Font f, Color c, TextAnchor a = TextAnchor.UpperLeft, float line = 1f)
        {
            var t = PR(p, x, y, w, h, "t").gameObject.AddComponent<Text>();
            t.font = f; t.fontSize = Mathf.RoundToInt(size); t.color = c; t.alignment = a; t.text = s; t.lineSpacing = line;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        Text Ico(Transform p, float cx, float cy, float size, int code, Color c, bool fill = false)
        {
            var t = Tx(p, cx - size, cy - size, size * 2f, size * 2f, char.ConvertFromUtf32(code), size, fill ? fIcoF : fIco, c, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            CenterPivot((RectTransform)t.transform);
            return t;
        }

        RawImage Pic(Transform p, float x, float y, float w, float h, string photo, float r = 0f)
        {
            Transform host = p;
            if (r > 0f)
            {
                var m = Box(p, x, y, w, h, Color.white, r, "mask"); m.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                host = m.transform; x = 0; y = 0;
            }
            var img = PR(host, x, y, w, h, "pic").gameObject.AddComponent<RawImage>(); img.raycastTarget = false;
            var tex = PhonePhoto(photo);
            img.texture = tex;
            if (tex != null)   // 가운데를 잘라 칸에 꽉 채움
            {
                float ta = (float)tex.width / tex.height, ba = w / h;
                img.uvRect = ta > ba ? new Rect((1f - ba / ta) / 2f, 0f, ba / ta, 1f) : new Rect(0f, (1f - ta / ba) / 2f, 1f, ta / ba);
            }
            return img;
        }

        readonly Dictionary<string, Texture2D> phPhotos = new();
        Texture2D PhonePhoto(string name)
        {
            if (phPhotos.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("PhonePhotos/" + name);
            if (t == null)   // 사진이 아직 없으면 색 띠 (자리 표시)
            {
                int h = name.GetHashCode();
                var a = Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.45f, 0.75f); var b = Color.HSVToRGB(Mathf.Abs((h / 7) % 360) / 360f, 0.5f, 0.35f);
                t = Procedural(32, 32, (u, v) => Color.Lerp(b, a, v));
            }
            phPhotos[name] = t;
            return t;
        }

        Texture2D Procedural(int w, int h, System.Func<float, float, Color> f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) px[j * w + i] = f((i + 0.5f) / w, (j + 0.5f) / h);
            tex.SetPixels(px); tex.Apply(); owned.Add(tex);
            return tex;
        }

        Sprite RoundSprite()
        {
            const int n = 130; const float r = 64f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = i + 0.5f, y = j + 0.5f;
                    float dx = Mathf.Max(r - x, x - (n - r), 0f), dy = Mathf.Max(r - y, y - (n - r), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(r - d + 0.5f)));
                }
            tex.SetPixels32(px); tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(64, 64, 64, 64));
            sp.hideFlags = HideFlags.HideAndDontSave; owned.Add(tex); owned.Add(sp);
            return sp;
        }

        /// 상태 막대: 왼쪽 시간 · 가운데 다이내믹 아일랜드 · 오른쪽 신호 · 와이파이 · 배터리 (light = 흰 글자)
        void StatusBar(Transform p, bool light, bool island = true)
        {
            var c = light ? PhWhite : PhBlack;
            var clock = Tx(p, 16.75f, 16f, 100f, 27f, phTime, 17.5f, fSemi, c, TextAnchor.MiddleCenter);
            phClocks.Add(clock);
            if (island) Box(p, 133.5f, 11f, 126f, 37f, PhBlack, 18.5f, "island");
            float x = 289f;
            for (int i = 0; i < 4; i++) { float bh = 4.5f + i * 2.4f; Box(p, x + i * 4.6f, 35.5f - bh, 3.2f, bh, c, 1f, "signal"); }
            Ico(p, x + 32.5f, 29.6f, 16.5f, IcWifi, c, true);
            float bx = x + 47f;
            Box(p, bx, 23.2f, 27f, 13f, new Color(c.r, c.g, c.b, 0.38f), 4f, "battery");
            Box(p, bx + 2f, 25.2f, 18.5f, 9f, c, 2.3f, "level");
            Box(p, bx + 28f, 27.6f, 1.6f, 4.2f, new Color(c.r, c.g, c.b, 0.4f), 0.8f, "nub");
        }

        void HomeBar(Transform p, bool light) => Box(p, (PW - 134f) / 2f, PH - 13f, 134f, 5f, light ? PhWhite : PhBlack, 2.5f, "home");

        /// 유리 알약 버튼 (iOS 26 위쪽 버튼)
        Image Glass(Transform p, float x, float y, float w, float h, bool dark = false)
        {
            var g = Box(p, x, y, w, h, dark ? new Color(0.2f, 0.2f, 0.22f, 0.7f) : new Color(0.97f, 0.97f, 0.98f, 0.92f), h / 2f, "glass");
            g.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.08f);
            return g;
        }

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        // ───────────────────────── 잠금 화면 ─────────────────────────

        struct Noti { public string app, title, body, time; public Color color; public int icon; public float at; }

        void BuildLock(string name)
        {
            var s = NewScreen(name, PhBlack);
            var wall = PR(s.root, 0, 0, PW, PH, "wall").gameObject.AddComponent<RawImage>(); wall.raycastTarget = false;
            wall.texture = name == "lock_day" || name == "lock_table" ? CampWall() : MartWall();
            StatusBar(s.root, true);
            var date = Tx(s.root, 0, 62f, PW, 32f, phoneDate, name == "lock_day" ? 25f : 21f, fSemi, new Color(1, 1, 1, 0.92f), TextAnchor.MiddleCenter);
            var big = Tx(s.root, 0, 88f, PW, 120f, phTime, 104f, fSemi, PhWhite, TextAnchor.MiddleCenter, 0.9f);
            phClocks.Add(big);
            big.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.15f);
            Circle(s.root, 46f + 25f, PH - 34f - 16f - 25f, 50f, new Color(0.1f, 0.1f, 0.12f, 0.45f));
            Ico(s.root, 71f, PH - 75f, 22f, IcFlash, PhWhite, true);
            Circle(s.root, PW - 71f, PH - 75f, 50f, new Color(0.1f, 0.1f, 0.12f, 0.45f));
            Ico(s.root, PW - 71f, PH - 75f, 22f, IcCamera, PhWhite, true);
            HomeBar(s.root, true);

            var list = new List<Noti>();
            Color talk = PhTalk, school = new Color32(46, 92, 170, 255), remind = PhWhite;
            switch (name)
            {
                case "lock_pill":
                    list.Add(new Noti { app = "미리 알림", title = "아침 약 먹기", body = "오전 9:00 · 식후 30분", time = "12분 전", color = remind, icon = IcPill, at = -1f });
                    break;
                case "lock_buzz":
                    list.Add(new Noti { app = "톡", title = "엄마", body = "장 보면 우유도 하나 사 와", time = "6분 전", color = talk, icon = IcChat, at = -1f });
                    list.Add(new Noti { app = "학교", title = "[학사] 새 공지", body = "2학기 수강 철회 기간 안내", time = "3분 전", color = school, icon = IcMegaphone, at = -1f });
                    list.Add(new Noti { app = "톡", title = "팀플 (전공) · 4", body = "지윤: 발표 자료 다들 봤어?", time = "지금", color = talk, icon = IcChat, at = 2.75f });
                    list.Add(new Noti { app = "톡", title = "캠핑 가는 사람들 · 5", body = "민수: 장 다 봤어??", time = "지금", color = talk, icon = IcChat, at = 3.3f });
                    break;
                case "lock_homework":
                    list.Add(new Noti { app = "톡", title = "팀플 (전공) · 4", body = "서연: 오늘까지 올려 줘!!", time = "8분 전", color = talk, icon = IcChat, at = -1f });
                    list.Add(new Noti { app = "e-클래스", title = "과제 마감 하루 전", body = "[전공] 3주차 보고서 · 내일 23:59", time = "지금", color = new Color32(232, 92, 58, 255), icon = IcCalendar, at = 0.7f });
                    break;
                case "lock_day":
                    list.Add(new Noti { app = "웹툰", title = "토요 웹툰 업데이트", body = "보던 작품의 새 회차가 올라왔어요", time = "1시간 전", color = new Color32(0, 200, 110, 255), icon = IcBell, at = -1f });
                    break;
                case "lock_table":
                    list.Add(new Noti { app = "톡", title = "캠핑 가는 사람들 · 5", body = "민수: 고기 굽는다~ 빨리 와", time = "지금", color = talk, icon = IcChat, at = 0.6f });
                    break;
            }
            const float H = 84f, gap = 8f, bottom = PH - 34f - 16f - 50f - 14f;
            var cards = new List<(RectTransform rt, CanvasGroup g, Noti n)>();
            foreach (var n in list)
            {
                var card = PR(s.root, 8f, 0f, PW - 16f, H, "noti"); card.pivot = new Vector2(0.5f, 0.5f);
                var bg = card.gameObject.AddComponent<Image>(); bg.sprite = phRound; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 64f / 24f;
                bg.color = new Color(0.95f, 0.95f, 0.97f, 0.86f); bg.raycastTarget = false;
                var ic = Box(card, 13f, 14f, 40f, 40f, n.color, 9.5f);
                Ico(ic.transform, 20f, 20f, 22f, n.icon, n.color == PhWhite ? new Color32(255, 149, 0, 255) : n.color == PhTalk ? new Color32(60, 30, 30, 255) : PhWhite, true);
                Tx(card, 64f, 11f, 230f, 28f, n.title, 20f, fSemi, PhBlack);
                Tx(card, 64f, 13f, PW - 16f - 64f - 14f, 26f, n.time, 14.5f, fReg, new Color(0.24f, 0.24f, 0.26f, 0.6f), TextAnchor.UpperRight);
                Tx(card, 64f, 41f, PW - 16f - 64f - 14f, 30f, n.body, 19f, fReg, new Color(0.05f, 0.05f, 0.06f, 1f));
                cards.Add((card, card.gameObject.AddComponent<CanvasGroup>(), n));
            }
            var fired = new bool[cards.Count];
            // 주머니 속 진동 + 알림음 (MA-5: 폰은 컷 62%쯤 올라옴 = 2.5초). E2-2 · CA-5는 테이블 위 폰이 한 번 울림
            float[] buzzAt = name == "lock_buzz" ? new[] { 0.15f, 1.2f } : name == "lock_table" ? new[] { 0.5f } : new float[0];
            var buzzed = new bool[buzzAt.Length];
            float swipeAt = -1f;   // 12/15 사용자: O-3 약 알림은 옆으로 밀려 사라지지 않고 가운데 남았다가 잠금 풀기로 넘어감   // 12/14 O-3이 8초 그림 컷이 되어 약 알림을 읽을 시간을 늘림 (메모는 3.4초)
            s.enter = () => { for (int i = 0; i < fired.Length; i++) fired[i] = cards[i].n.at < 0f; for (int i = 0; i < buzzed.Length; i++) buzzed[i] = false; };
            s.tick = sec =>
            {
                for (int i = 0; i < buzzAt.Length; i++)
                    if (!buzzed[i] && sec >= buzzAt[i]) { buzzed[i] = true; PhSfx("buzz", 0.35f); PhSfx("message", 0.8f); }
                float below = 0f;
                for (int i = cards.Count - 1; i >= 0; i--)
                {
                    var (rt, g, n) = cards[i];
                    float p = n.at < 0f ? 1f : Smooth(n.at, n.at + 0.42f, sec);
                    if (!fired[i] && sec >= n.at) { fired[i] = true; PhSfx(n.app == "톡" ? "message" : "notify"); }
                    float y = (name == "lock_pill" ? PH * 0.5f + H / 2f : bottom) - H - below + (1f - p) * 26f;   // 12/15: 약 알림은 화면 가운데
                    float sx = swipeAt > 0f ? -Smooth(swipeAt, swipeAt + 0.35f, sec) * 420f : 0f;
                    rt.anchoredPosition = new Vector2(PW / 2f + sx, -(y + H / 2f));
                    rt.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, p);
                    g.alpha = p;
                    below += p * (H + gap);
                }
            };
        }

        Texture2D phMartWall, phCampWall;
        Texture2D MartWall() => phMartWall ??= Procedural(64, 140, (u, v) =>
        {
            var a = new Color(0.07f, 0.09f, 0.2f); var b = new Color(0.3f, 0.2f, 0.5f); var c = new Color(0.85f, 0.45f, 0.42f);
            var col = v > 0.5f ? Color.Lerp(b, a, (v - 0.5f) * 2f) : Color.Lerp(c, b, v * 2f);
            float blob = Mathf.Exp(-((u - 0.75f) * (u - 0.75f) + (v - 0.35f) * (v - 0.35f)) * 14f);
            return Color.Lerp(col, new Color(0.95f, 0.65f, 0.5f), blob * 0.35f) * 0.82f;
        });
        Texture2D CampWall() => phCampWall ??= Procedural(64, 140, (u, v) =>
        {
            var a = new Color(0.05f, 0.12f, 0.12f); var b = new Color(0.12f, 0.32f, 0.3f); var c = new Color(0.75f, 0.6f, 0.35f);
            var col = v > 0.45f ? Color.Lerp(b, a, (v - 0.45f) / 0.55f) : Color.Lerp(c, b, v / 0.45f);
            return col * 0.85f;
        });

        // ───────────────────────── 메모 ─────────────────────────

        void BuildMemo(string name, bool write)
        {
            var s = NewScreen(name, PhWhite);
            StatusBar(s.root, false);
            Glass(s.root, 16f, 58f, 44f, 44f); Ico(s.root, 38f, 80f, 22f, IcBack, PhBlack);
            Glass(s.root, PW - 16f - 96f, 58f, 96f, 44f); Ico(s.root, PW - 16f - 70f, 80f, 21f, IcShare, PhBlack); Ico(s.root, PW - 16f - 26f, 80f, 22f, IcMore, PhBlack);
            if (write) { Box(s.root, PW - 16f - 96f - 10f - 44f, 58f, 44f, 44f, new Color32(255, 196, 0, 255), 22f); Ico(s.root, PW - 16f - 96f - 10f - 22f, 80f, 22f, IcCheck, PhWhite); }
            Tx(s.root, 0, 114f, PW, 20f, "2026년 10월 24일 오전 9:12", 14f, fReg, PhGray, TextAnchor.MiddleCenter);
            Tx(s.root, 22f, 140f, PW - 44f, 44f, "캠핑 장보기", 32f, fBold, PhBlack);
            string[] items = { "고기 (삼겹살 · 목살)", "쌈 (상추 · 깻잎 · 쌈장)", "음료" };
            var texts = new List<Text>(); var rings = new List<GameObject>();
            float y = 200f;
            foreach (var it in items)
            {
                var ring = Circle(s.root, 36f, y + 17f, 26f, new Color32(190, 190, 195, 255)); Circle(ring.transform, 13f, 13f, 22.5f, PhWhite);
                rings.Add(ring.gameObject);
                texts.Add(Tx(s.root, 60f, y, PW - 80f, 36f, it, 25f, fReg, PhBlack));
                y += 50f;
            }
            texts.Add(Tx(s.root, 22f, y + 10f, PW - 44f, 36f, "3시 반까지 계산대!", 25f, fSemi, PhBlack));
            Text cursor = null;
            if (write)
            {
                cursor = Tx(s.root, 0, 0, 6f, 34f, "", 26f, fReg, new Color32(255, 196, 0, 255));
                Box(cursor.transform, 0f, 2f, 2.5f, 30f, new Color32(255, 196, 0, 255), 1f);
                PhoneKeyboard(s.root);
            }
            HomeBar(s.root, false);
            var full = new List<string>(); foreach (var t in texts) full.Add(t.text);
            s.tick = sec =>
            {
                if (!write) return;
                int typed = Mathf.FloorToInt(Mathf.Max(0f, sec - 0.5f) * 8f);
                int left = typed; Text last = texts[0]; int lastLen = 0;
                for (int i = 0; i < texts.Count; i++)
                {
                    int n = Mathf.Clamp(left, 0, full[i].Length); left -= full[i].Length;
                    texts[i].text = full[i].Substring(0, n);
                    if (i < rings.Count) rings[i].SetActive(n > 0 || i == 0);
                    if (n > 0 || i == 0) { last = texts[i]; lastLen = n; }
                }
                float w = last.text.Length > 0 ? last.preferredWidth : 0f;
                var lp = ((RectTransform)last.transform).anchoredPosition;
                ((RectTransform)cursor.transform).anchoredPosition = new Vector2(lp.x + w + 2f, lp.y);
                cursor.gameObject.SetActive(Mathf.Repeat(sec, 1f) < 0.55f || lastLen < full[texts.IndexOf(last)].Length);
                if (typed != lastTyped && typed > 0 && left < 0) PhSfx("key", 0.5f);
                lastTyped = typed;
            };
            s.enter = () => { lastTyped = 0; s.tick?.Invoke(0f); };
        }
        int lastTyped;

        void PhoneKeyboard(Transform p)
        {
            float top = PH - 300f;
            Box(p, 0, top, PW, 300f, new Color32(209, 211, 217, 255));
            Tx(p, 0, top + 10f, PW / 3f, 26f, "고기", 17f, fReg, PhBlack, TextAnchor.MiddleCenter);
            Tx(p, PW / 3f, top + 10f, PW / 3f, 26f, "음료", 17f, fReg, PhBlack, TextAnchor.MiddleCenter);
            Tx(p, PW * 2f / 3f, top + 10f, PW / 3f, 26f, "쌈장", 17f, fReg, PhBlack, TextAnchor.MiddleCenter);
            string[][] rows = { new[] { "ㅂ", "ㅈ", "ㄷ", "ㄱ", "ㅅ", "ㅛ", "ㅕ", "ㅑ", "ㅐ", "ㅔ" }, new[] { "ㅁ", "ㄴ", "ㅇ", "ㄹ", "ㅎ", "ㅗ", "ㅓ", "ㅏ", "ㅣ" }, new[] { "ㅋ", "ㅌ", "ㅊ", "ㅍ", "ㅠ", "ㅜ", "ㅡ" } };
            float kw = (PW - 6f - 9f * 6f) / 10f, kh = 42f; var key = PhWhite; var dark = new Color32(171, 176, 186, 255);
            for (int r = 0; r < 3; r++)
            {
                float y = top + 46f + r * 54f;
                float x0 = r == 0 ? 3f : r == 1 ? 3f + (kw + 6f) / 2f : 3f + (kw + 6f) * 1.5f;
                for (int i = 0; i < rows[r].Length; i++)
                {
                    var k = Box(p, x0 + i * (kw + 6f), y, kw, kh, key, 6f); k.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.3f);
                    Tx(k.transform, 0, 0, kw, kh, rows[r][i], 23f, fReg, PhBlack, TextAnchor.MiddleCenter);
                }
            }
            float y3 = top + 46f + 2 * 54f;
            Box(p, 3f, y3, kw * 1.3f, kh, dark, 6f); Ico(p, 3f + kw * 0.65f, y3 + kh / 2f, 19f, IcArrowUp, PhBlack);
            Box(p, PW - 3f - kw * 1.3f, y3, kw * 1.3f, kh, dark, 6f); Ico(p, PW - 3f - kw * 0.65f, y3 + kh / 2f, 19f, IcX, PhBlack);
            float y4 = top + 46f + 3 * 54f;
            var k123 = Box(p, 3f, y4, 44f, kh, dark, 6f); Tx(k123.transform, 0, 0, 44f, kh, "123", 17f, fReg, PhBlack, TextAnchor.MiddleCenter);
            Box(p, 53f, y4, 44f, kh, dark, 6f); Ico(p, 75f, y4 + kh / 2f, 20f, IcSmile, PhBlack);
            var sp = Box(p, 103f, y4, 191f, kh, key, 6f); Tx(sp.transform, 0, 0, 191f, kh, "스페이스", 17f, fReg, PhBlack, TextAnchor.MiddleCenter);
            var en = Box(p, 300f, y4, PW - 303f, kh, dark, 6f); Tx(en.transform, 0, 0, PW - 303f, kh, "엔터", 17f, fReg, PhBlack, TextAnchor.MiddleCenter);
        }
        const int IcArrowUp = 0xe08e;

        // ───────────────────────── 메신저 ─────────────────────────

        void BuildChats()
        {
            var s = NewScreen("chats", PhWhite);
            var list = PR(s.root, 0, 0, PW, PH * 2f, "list");
            (string name, string n, string msg, string time, string badge, Color c)[] rows =
            {
                ("팀플 (전공)", "4", "지윤: 다들 자료 확인했어? 오늘까지 올려 줘", "오후 3:01", "32", new Color32(120, 150, 220, 255)),
                ("캠핑 가는 사람들", "5", "민수: 장 다 봤어??", "오후 2:58", "8", new Color32(110, 180, 120, 255)),
                ("엄마", "", "장 보면 우유도 하나 사 와", "오후 2:41", "2", new Color32(230, 150, 150, 255)),
                ("동아리 공지방", "48", "[공지] 이번 주 정기 모임 장소 변경", "오후 2:30", "99+", new Color32(160, 120, 200, 255)),
                ("과대표", "", "시험 범위 공지 확인해 주세요!", "오후 1:15", "1", new Color32(220, 180, 90, 255)),
                ("택배 알림", "", "주문하신 상품이 발송되었어요", "오전 11:20", "3", new Color32(150, 150, 160, 255)),
                ("서연", "", "어제 찍은 사진 보내 줘~", "어제", "", new Color32(240, 170, 120, 255)),
                ("현우", "", "ㅇㅋㅇㅋ 내일 봐", "어제", "", new Color32(100, 170, 190, 255)),
            };
            float y = 132f;
            foreach (var r in rows)
            {
                var pf = Box(list, 16f, y + 12f, 56f, 56f, r.c, 21f); Ico(pf.transform, 28f, 30f, 30f, IcUser, new Color(1, 1, 1, 0.9f), true);
                var nm = Tx(list, 84f, y + 12f, 200f, 28f, r.name, 20f, fSemi, PhBlack);
                if (r.n != "") Tx(list, 84f + nm.preferredWidth + 6f, y + 13f, 40f, 28f, r.n, 18f, fReg, PhGray);
                Tx(list, 84f, y + 41f, 230f, 26f, r.msg, 17.5f, fReg, new Color32(110, 110, 115, 255)).horizontalOverflow = HorizontalWrapMode.Overflow;
                Box(list, 300f, y + 40f, 100f, 30f, PhWhite);   // 긴 글 끝을 가림
                Tx(list, PW - 16f - 100f, y + 14f, 100f, 22f, r.time, 14f, fReg, PhGray, TextAnchor.UpperRight);
                if (r.badge != "")
                {
                    float bw = Mathf.Max(24f, 12f + r.badge.Length * 10f);
                    var b = Box(list, PW - 16f - bw, y + 42f, bw, 24f, new Color32(255, 75, 62, 255), 12f);
                    Tx(b.transform, 0, 0, bw, 24f, r.badge, 14.5f, fBold, PhWhite, TextAnchor.MiddleCenter);
                }
                y += 82f;
            }
            var head = Box(s.root, 0, 0, PW, 128f, PhWhite);
            StatusBar(s.root, false);
            Tx(s.root, 20f, 62f, 200f, 44f, "채팅", 28f, fBold, PhBlack);
            Ico(s.root, PW - 120f, 84f, 23f, IcSearch, PhBlack); Ico(s.root, PW - 76f, 84f, 23f, IcChatDots, PhBlack); Ico(s.root, PW - 32f, 84f, 23f, IcGear, PhBlack);
            Box(s.root, 0, PH - 84f, PW, 84f, new Color(0.98f, 0.98f, 0.98f, 0.97f)); Box(s.root, 0, PH - 84f, PW, 0.7f, PhSep);
            int[] tabs = { IcUser, IcChat, IcCompass, IcCart, IcMore };
            for (int i = 0; i < tabs.Length; i++) Ico(s.root, PW / 10f * (2 * i + 1), PH - 58f, 25f, tabs[i], i == 1 ? PhBlack : new Color32(170, 170, 175, 255), i == 1);
            HomeBar(s.root, false);
            s.tick = sec => list.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 90f, Smooth(0.6f, 3.4f, sec)));
            s.enter = () => s.tick(0f);
        }

        void BuildGroup()
        {
            var s = NewScreen("group", new Color32(178, 199, 217, 255));
            var msgs = PR(s.root, 0, 0, PW, PH, "msgs");
            float y = 132f;
            var pill = Box(msgs, (PW - 250f) / 2f, y, 250f, 26f, new Color(0, 0, 0, 0.18f), 13f);
            Tx(pill.transform, 0, 0, 250f, 26f, "2026년 10월 24일 토요일", 13.5f, fReg, PhWhite, TextAnchor.MiddleCenter);
            y += 42f;
            y = Bubble(msgs, y, "지윤", new Color32(240, 160, 180, 255), "발표 자료 다들 봤어?", true, "");
            y = Bubble(msgs, y, null, default, "3페이지 내용 좀 바꿔야 할 것 같아", false, "오후 2:51");
            y = Bubble(msgs, y, "현우", new Color32(100, 170, 190, 255), "나 내 파트 올렸어", true, "오후 2:55");
            y = Bubble(msgs, y, "서연", new Color32(240, 170, 120, 255), "오늘 저녁까지 올려 줘야 내일 합칠 수 있어!!", true, "오후 2:58");
            var lastY = y;
            var news = PR(s.root, 0, 0, PW, PH, "new"); var ng = news.gameObject.AddComponent<CanvasGroup>();
            Bubble(news, lastY, "지윤", new Color32(240, 160, 180, 255), "혹시 지금 바빠? 답장 좀 ㅠㅠ", true, "오후 3:02");
            var bar = Box(s.root, 0, 0, PW, 128f, new Color32(178, 199, 217, 245));
            StatusBar(s.root, false);
            Ico(s.root, 30f, 84f, 24f, IcBack, PhBlack);
            var t = Tx(s.root, 52f, 70f, 220f, 30f, "팀플 (전공)", 20f, fSemi, PhBlack);
            Tx(s.root, 52f + t.preferredWidth + 6f, 71f, 40f, 30f, "4", 19f, fReg, new Color(0, 0, 0, 0.45f));
            Ico(s.root, PW - 70f, 84f, 23f, IcSearch, PhBlack); Ico(s.root, PW - 30f, 84f, 23f, IcList, PhBlack);
            Box(s.root, 0, PH - 88f, PW, 88f, PhWhite);
            Ico(s.root, 28f, PH - 62f, 24f, IcPlus, new Color32(120, 120, 125, 255));
            Box(s.root, 52f, PH - 80f, PW - 104f, 38f, new Color32(240, 240, 242, 255), 19f);
            Ico(s.root, PW - 82f, PH - 61f, 21f, IcSmile, new Color32(120, 120, 125, 255));
            Ico(s.root, PW - 28f, PH - 62f, 22f, IcSend, new Color32(150, 150, 155, 255));
            HomeBar(s.root, false);
            bool dinged = false;
            s.enter = () => { dinged = false; };
            s.tick = sec =>
            {
                float p = Smooth(1.6f, 1.85f, sec);
                if (!dinged && sec >= 1.6f) { dinged = true; PhSfx("message"); }
                ng.alpha = p;
                float rise = p * 70f;
                msgs.anchoredPosition = new Vector2(0f, rise); news.anchoredPosition = new Vector2(0f, rise - (1f - p) * 20f + 0f);
            };
        }

        /// 대화방 말풍선 하나 (who = null이면 이어지는 말). 반환: 다음 말의 y
        float Bubble(Transform p, float y, string who, Color pc, string text, bool first, string time)
        {
            const float maxW = 236f, fs = 20f;
            if (who != null)
            {
                var pf = Box(p, 12f, y, 42f, 42f, pc, 16f); Ico(pf.transform, 21f, 23f, 23f, IcUser, new Color(1, 1, 1, 0.9f), true);
                Tx(p, 62f, y, 200f, 20f, who, 14.5f, fReg, new Color(0, 0, 0, 0.7f));
                y += 22f;
            }
            var probe = Tx(p, 0, 0, maxW, 30f, text, fs, fReg, PhBlack);
            float w = Mathf.Min(maxW, probe.preferredWidth * 1.06f + 6f);   // 글꼴 글자판이 아직 안 찼을 때 폭을 조금 짧게 재서 줄이 넘어갔음 (12/14)
            ((RectTransform)probe.transform).sizeDelta = new Vector2(w, 30f);
            float h = probe.preferredHeight;
            ((RectTransform)probe.transform).sizeDelta = new Vector2(w, h);
            var b = Box(p, 62f, y, w + 24f, h + 16f, PhWhite, 13f);
            probe.transform.SetParent(b.transform, false);
            ((RectTransform)probe.transform).anchoredPosition = new Vector2(12f, -8f);
            if (time != "") Tx(p, 62f + w + 24f + 5f, y + h + 16f - 18f, 80f, 18f, time, 12.5f, fReg, new Color(0, 0, 0, 0.45f));
            return y + h + 16f + 8f;
        }

        // ───────────────────────── 공지 ─────────────────────────

        void BuildNotice()
        {
            var s = NewScreen("notice", PhWhite);
            StatusBar(s.root, false);
            Glass(s.root, 16f, 58f, 44f, 44f); Ico(s.root, 38f, 80f, 22f, IcBack, PhBlack);
            Tx(s.root, 0, 66f, PW, 28f, "공지사항", 19f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            var tag = Box(s.root, 20f, 126f, 54f, 26f, new Color(1f, 0.22f, 0.24f, 0.12f), 7f);
            Tx(tag.transform, 0, 0, 54f, 26f, "학사", 15f, fSemi, PhRed, TextAnchor.MiddleCenter);
            Tx(s.root, 20f, 162f, PW - 40f, 80f, "2학기 수강 철회 기간 안내", 27f, fBold, PhBlack, TextAnchor.UpperLeft, 1.1f);
            Tx(s.root, 20f, 206f, PW - 40f, 22f, "2026.10.24 · 학사지원팀 · 조회 1,284", 14.5f, fReg, PhGray);
            Box(s.root, 20f, 240f, PW - 40f, 0.8f, PhSep);
            Tx(s.root, 20f, 258f, PW - 40f, 420f,
                "2학기 수강 철회 기간을 아래와 같이 안내합니다.\n\n<b>· 기간: 10월 26일(월) ~ 10월 28일(수)</b>\n· 방법: 포털 > 학사 > 수강 철회\n· 철회한 과목은 성적표에 W로 표시됩니다.\n\n중간고사 성적은 각 과목 담당 교수님의 일정에 따라 공개됩니다.",
                19.5f, fReg, new Color(0.1f, 0.1f, 0.12f), TextAnchor.UpperLeft, 1.35f);
            HomeBar(s.root, false);
        }

        // ───────────────────────── 쇼핑 앱 ─────────────────────────

        void BuildShop()
        {
            var s = NewScreen("shop", PhWhite);
            var page = PR(s.root, 0, 0, PW, PH * 1.5f, "page");
            Pic(page, 0, 0, PW, PW, "ramen");
            for (int i = 0; i < 4; i++) Circle(page, PW / 2f - 18f + i * 12f, PW - 18f, 7f, i == 0 ? PhWhite : new Color(1, 1, 1, 0.5f));
            float y = PW + 16f;
            Tx(page, 20f, y, 300f, 22f, "코팡 로켓배송", 15f, fSemi, new Color32(47, 107, 255, 255));
            Tx(page, 20f, y + 26f, PW - 40f, 60f, "얼큰 라면 5개입 × 2 (1+1 행사)", 21f, fReg, PhBlack, TextAnchor.UpperLeft, 1.1f);
            Tx(page, 20f, y + 60f, 300f, 22f, "★★★★★ <color=#8E8E93>4.8 (12,431)</color>", 15f, fReg, new Color32(255, 170, 0, 255));
            Tx(page, 20f, y + 94f, 90f, 36f, "32%", 27f, fBold, PhRed);
            Tx(page, 88f, y + 94f, 200f, 36f, "4,480원", 27f, fBold, PhBlack);
            var was = Tx(page, 210f, y + 103f, 100f, 22f, "6,600원", 16f, fReg, PhGray);
            Box(page, 210f, y + 113f, was.preferredWidth, 1.2f, PhGray);
            Tx(page, 20f, y + 140f, 330f, 24f, "내일(일) 새벽 도착 보장 · 무료배송", 16.5f, fSemi, new Color32(0, 160, 120, 255));
            Box(page, 0, y + 180f, PW, 10f, PhBg2);
            Tx(page, 20f, y + 204f, 330f, 24f, "상품평 12,431", 18f, fSemi, PhBlack);
            StatusBar(s.root, true);
            Glass(s.root, 16f, 58f, 44f, 44f); Ico(s.root, 38f, 80f, 22f, IcBack, PhBlack);
            Glass(s.root, PW - 16f - 96f, 58f, 96f, 44f); Ico(s.root, PW - 16f - 70f, 80f, 21f, IcShare, PhBlack); Ico(s.root, PW - 16f - 26f, 80f, 22f, IcCart, PhBlack);
            Box(s.root, 0, PH - 96f, PW, 96f, PhWhite); Box(s.root, 0, PH - 96f, PW, 0.7f, PhSep);
            Ico(s.root, 38f, PH - 66f, 26f, IcHeart, PhGray);
            var cart = Box(s.root, 70f, PH - 88f, 148f, 48f, PhWhite, 12f); cart.gameObject.AddComponent<Outline>().effectColor = new Color32(47, 107, 255, 255);
            Tx(cart.transform, 0, 0, 148f, 48f, "장바구니 담기", 17f, fSemi, new Color32(47, 107, 255, 255), TextAnchor.MiddleCenter);
            var buy = Box(s.root, 226f, PH - 88f, PW - 242f, 48f, new Color32(47, 107, 255, 255), 12f);
            Tx(buy.transform, 0, 0, PW - 242f, 48f, "바로구매", 17f, fBold, PhWhite, TextAnchor.MiddleCenter);
            HomeBar(s.root, false);
            s.tick = sec => page.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 60f, Smooth(1.2f, 3.5f, sec)));
            s.enter = () => s.tick(0f);
        }

        // ───────────────────────── 사진 ─────────────────────────

        static readonly string[] GridPhotos = { "sky", "tent", "fire", "friends", "mallow", "grill", "table", "fire2", "tent2", "cat", "ramen", "mart", "lake", "fire", "sky2" };

        void BuildGrid()
        {
            var s = NewScreen("grid", PhWhite);
            var grid = PR(s.root, 0, 0, PW, PH * 2f, "grid");
            float cw = (PW - 4f) / 3f; int n = 0;
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 3; c++, n++)
                {
                    var pic = Pic(grid, c * (cw + 2f), 112f + r * (cw + 2f), cw, cw, GridPhotos[n % GridPhotos.Length]);
                    if (n >= GridPhotos.Length) pic.color = new Color(0.92f, 0.92f, 0.95f);
                }
            var fade = PR(s.root, 0, 0, PW, 150f, "fade").gameObject.AddComponent<RawImage>(); fade.raycastTarget = false;
            fade.texture = Procedural(2, 32, (u, v) => new Color(1, 1, 1, Mathf.SmoothStep(0f, 0.95f, v)));
            StatusBar(s.root, false);
            Tx(s.root, 18f, 64f, 200f, 44f, "사진", 32f, fBold, PhBlack);
            Glass(s.root, PW - 16f - 132f, 64f, 76f, 40f); Tx(s.root, PW - 16f - 132f, 64f, 76f, 40f, "선택", 16.5f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            Glass(s.root, PW - 16f - 46f, 64f, 46f, 40f); Ico(s.root, PW - 16f - 23f, 84f, 20f, IcSearch, PhBlack);
            var seg = Glass(s.root, (PW - 230f) / 2f, PH - 84f, 230f, 48f);
            Box(seg.transform, 154f, 4f, 72f, 40f, new Color(0.85f, 0.85f, 0.88f, 1f), 20f);
            Tx(seg.transform, 0, 0, 77f, 48f, "연", 16f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            Tx(seg.transform, 77f, 0, 77f, 48f, "월", 16f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            Tx(seg.transform, 154f, 0, 72f, 48f, "전체", 16f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            HomeBar(s.root, false);
            s.tick = sec => grid.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 300f, Smooth(0.4f, 2.6f, sec)));
            s.enter = () => s.tick(0f);
        }

        /// 사진 한 장 보기 + 옆으로 넘김. swipeEvery > 0이면 그 간격으로 다음 사진, 마지막 사진에서 멈춤
        void BuildPhoto(string name, string[] photos, float swipeEvery)
        {
            var s = NewScreen(name, PhWhite);
            var strip = PR(s.root, 0, 0, PW * photos.Length, PH, "strip");
            const float gap = 20f, ph = PW * 4f / 3f;
            for (int i = 0; i < photos.Length; i++) Pic(strip, i * (PW + gap), (PH - ph) / 2f + 10f, PW, ph, photos[i]);
            Box(s.root, 0, 0, PW, 110f, PhWhite);
            StatusBar(s.root, false);
            Glass(s.root, 16f, 60f, 44f, 44f); Ico(s.root, 38f, 82f, 22f, IcBack, PhBlack);
            var date = Tx(s.root, 0, 58f, PW, 26f, "", 18f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            var tm = Tx(s.root, 0, 82f, PW, 20f, "", 14f, fReg, PhGray, TextAnchor.MiddleCenter);
            Box(s.root, 0, PH - 92f, PW, 92f, PhWhite);
            var bar = Glass(s.root, 16f, PH - 84f, PW - 32f, 50f);
            int[] icons = { IcShare, IcHeart, IcStar, IcTrash };
            for (int i = 0; i < icons.Length; i++) Ico(bar.transform, (PW - 32f) / 8f * (2 * i + 1), 25f, 22f, icons[i], PhBlack);
            HomeBar(s.root, false);
            string[] dates = { "10월 3일", "10월 3일", "10월 4일", "10월 4일" };
            string[] times = { "오후 7:42", "오후 8:15", "오전 10:03", "오전 11:30" };
            s.tick = sec =>
            {
                float pos = 0f;
                if (swipeEvery > 0f)
                    for (int i = 1; i < photos.Length; i++) pos += Smooth(i * swipeEvery - 0.35f, i * swipeEvery, sec);
                strip.anchoredPosition = new Vector2(-pos * (PW + gap), 0f);
                int k = Mathf.Clamp(Mathf.RoundToInt(pos), 0, photos.Length - 1);
                bool cat = photos[k] == "cat";
                date.text = cat ? "오늘" : dates[k % dates.Length]; tm.text = cat ? "오전 9:31" : times[k % times.Length];
            };
            s.enter = () => s.tick(0f);
        }

        // ───────────────────────── 음악 · 저장 · 검색 ─────────────────────────

        void BuildMusic()
        {
            var s = NewScreen("music", PhBlack);
            var bg = PR(s.root, 0, 0, PW, PH, "bg").gameObject.AddComponent<RawImage>(); bg.raycastTarget = false;
            bg.texture = Procedural(32, 64, (u, v) => Color.Lerp(new Color(0.55f, 0.25f, 0.22f), new Color(0.2f, 0.12f, 0.28f), v) * (0.85f + 0.15f * Mathf.Sin(u * 3f)));
            StatusBar(s.root, true);
            Box(s.root, (PW - 36f) / 2f, 62f, 36f, 5f, new Color(1, 1, 1, 0.4f), 2.5f);
            var art = Box(s.root, 30f, 110f, PW - 60f, PW - 60f, Color.white, 12f, "art"); CenterPivot((RectTransform)art.transform);
            art.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var artImg = PR(art.transform, 0, 0, PW - 60f, PW - 60f, "cover").gameObject.AddComponent<RawImage>();
            artImg.texture = Procedural(96, 96, (u, v) =>
            {
                var c = Color.Lerp(new Color(0.98f, 0.55f, 0.35f), new Color(0.45f, 0.2f, 0.45f), v);
                float sun = Mathf.Clamp01((0.18f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.42f))) * 60f);
                c = Color.Lerp(c, new Color(1f, 0.88f, 0.6f), sun);
                if (v < 0.3f) c = Color.Lerp(c, new Color(0.15f, 0.1f, 0.25f), 0.85f + 0.1f * Mathf.Sin(u * 30f));
                return c;
            });
            var album = Resources.Load<Texture2D>("PhonePhotos/album");   // ChatGPT 앨범 표지가 있으면 그것 (12/14 카드 D)
            if (album != null) artImg.texture = album;
            else Tx(art.transform, 20f, PW - 60f - 50f, 300f, 30f, "SUNDAY DRIVE", 18f, fBold, new Color(1, 1, 1, 0.85f));
            Tx(s.root, 30f, 470f, 280f, 30f, "Golden Hour Drive", 23f, fSemi, PhWhite);
            Tx(s.root, 30f, 500f, 280f, 28f, "Mellow Bay", 21f, fReg, new Color(1, 1, 1, 0.6f));
            Circle(s.root, PW - 50f, 498f, 32f, new Color(1, 1, 1, 0.15f)); Ico(s.root, PW - 50f, 498f, 18f, IcMore, PhWhite);
            Box(s.root, 30f, 552f, PW - 60f, 7f, new Color(1, 1, 1, 0.25f), 3.5f);
            var prog = Box(s.root, 30f, 552f, 10f, 7f, new Color(1, 1, 1, 0.9f), 3.5f);
            var t0 = Tx(s.root, 30f, 566f, 80f, 18f, "0:00", 13f, fMed, new Color(1, 1, 1, 0.6f));
            var t1 = Tx(s.root, PW - 110f, 566f, 80f, 18f, "-3:12", 13f, fMed, new Color(1, 1, 1, 0.6f), TextAnchor.UpperRight);
            Ico(s.root, PW / 2f - 92f, 640f, 34f, IcPrev, PhWhite, true);
            var play = Ico(s.root, PW / 2f, 640f, 46f, IcPlay, PhWhite, true);
            Ico(s.root, PW / 2f + 92f, 640f, 34f, IcNext, PhWhite, true);
            Box(s.root, 50f, 716f, PW - 100f, 6f, new Color(1, 1, 1, 0.25f), 3f); Box(s.root, 50f, 716f, (PW - 100f) * 0.6f, 6f, new Color(1, 1, 1, 0.85f), 3f);
            Ico(s.root, PW / 2f - 90f, 778f, 21f, IcChat, new Color(1, 1, 1, 0.7f)); Ico(s.root, PW / 2f, 778f, 21f, IcAirplay, new Color(1, 1, 1, 0.7f)); Ico(s.root, PW / 2f + 90f, 778f, 21f, IcList, new Color(1, 1, 1, 0.7f));
            HomeBar(s.root, true);
            s.tick = sec =>
            {
                bool playing = sec > 1.2f;   // 들고 본 뒤 재생 버튼을 누름
                play.text = char.ConvertFromUtf32(playing ? IcPause : IcPlay);
                float el = playing ? sec - 1.2f : 0f, total = 192f;
                ((RectTransform)prog.transform).sizeDelta = new Vector2(Mathf.Max(7f, (PW - 60f) * el / total), 7f);
                int e = Mathf.FloorToInt(el), r = Mathf.CeilToInt(total - el);
                t0.text = $"{e / 60}:{e % 60:00}"; t1.text = $"-{r / 60}:{r % 60:00}";
                art.transform.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, Smooth(1.2f, 1.6f, sec));
            };
            s.enter = () => s.tick(0f);
        }

        static readonly string[] SavedPhotos = { "s_lamp", "s_food", "s_chair", "s_coffee", "s_cake", "s_tent", "s_ramen", "s_trail", "s_table", "s_grill", "s_coffee", "s_tent" };   // 12/14 ChatGPT 인별 저장 9장 (카드 C) + 예전 것

        void BuildSaved()
        {
            var s = NewScreen("saved", PhWhite);
            var grid = PR(s.root, 0, 0, PW, PH * 2f, "grid");
            float cw = (PW - 2f) / 3f, chh = cw * 4f / 3f;
            for (int i = 0; i < 15; i++)
            {
                int r = i / 3, c = i % 3;
                Pic(grid, c * (cw + 1f), 162f + r * (chh + 1f), cw, chh, SavedPhotos[i % SavedPhotos.Length]);
                if (i % 4 == 1) Ico(grid, c * (cw + 1f) + cw - 16f, 162f + r * (chh + 1f) + 16f, 15f, IcGrid, PhWhite, true);
            }
            Box(s.root, 0, 0, PW, 160f, PhWhite);
            StatusBar(s.root, false);
            Ico(s.root, 28f, 84f, 24f, IcBack, PhBlack);
            Tx(s.root, 0, 70f, PW, 30f, "저장됨", 19f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            Tx(s.root, 0, 120f, PW / 2f, 30f, "모든 게시물", 16f, fSemi, PhBlack, TextAnchor.MiddleCenter);
            Tx(s.root, PW / 2f, 120f, PW / 2f, 30f, "컬렉션", 16f, fReg, PhGray, TextAnchor.MiddleCenter);
            Box(s.root, 0, 156f, PW / 2f, 2f, PhBlack);
            HomeBar(s.root, false);
            s.tick = sec => grid.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 220f, Smooth(0.8f, 3.2f, sec)));
            s.enter = () => s.tick(0f);
        }

        void BuildSearch()
        {
            var s = NewScreen("search", PhWhite);
            StatusBar(s.root, false);
            var box = Box(s.root, 14f, 60f, PW - 28f, 50f, PhNaver, 25f);
            Box(box.transform, 2.5f, 2.5f, PW - 33f, 45f, PhWhite, 22.5f);
            var q = Tx(box.transform, 22f, 0f, 260f, 50f, "", 20f, fMed, PhBlack, TextAnchor.MiddleLeft);
            Ico(box.transform, PW - 28f - 66f, 25f, 18f, IcX, PhGray); Ico(box.transform, PW - 28f - 28f, 25f, 22f, IcSearch, PhNaver);
            string[] tabs = { "통합", "쇼핑", "이미지", "블로그", "카페", "지식iN" };
            float tx = 16f;
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = Tx(s.root, tx, 124f, 80f, 30f, tabs[i], 16.5f, i == 1 ? fBold : fReg, i == 1 ? PhBlack : new Color32(100, 100, 105, 255));
                float w = t.preferredWidth;
                if (i == 1) Box(s.root, tx, 152f, w, 2.5f, PhBlack);
                tx += w + 22f;
            }
            Box(s.root, 0, 156f, PW, 0.7f, PhSep);
            var res = PR(s.root, 0, 0, PW, PH, "results"); var rg = res.gameObject.AddComponent<CanvasGroup>();
            Tx(res, 16f, 172f, 300f, 28f, "캠핑 테이블 <color=#03C75A>쇼핑</color>", 20f, fBold, PhBlack);
            (string img, string name, string price, string rev)[] items =
            {
                ("camptable", "롤 타입 접이식 캠핑 테이블 알루미늄", "39,900원", "리뷰 2,341"),
                ("table", "우드 캠핑 테이블 IGT 확장형", "89,000원", "리뷰 875"),
                ("s_chair", "경량 미니 테이블 원터치", "24,900원", "리뷰 5,102"),
            };
            for (int i = 0; i < items.Length; i++)
            {
                float x = 16f + i * 158f;
                Pic(res, x, 212f, 146f, 146f, items[i].img, 8f);
                Tx(res, x, 364f, 146f, 44f, items[i].name, 15f, fReg, PhBlack, TextAnchor.UpperLeft, 1.05f);
                Tx(res, x, 408f, 146f, 24f, items[i].price, 18f, fBold, PhBlack);
                Tx(res, x, 432f, 146f, 20f, items[i].rev, 13f, fReg, PhGray);
            }
            Box(res, 0, 468f, PW, 10f, PhBg2);
            Tx(res, 16f, 494f, 300f, 28f, "블로그", 20f, fBold, PhBlack);
            Tx(res, 16f, 532f, 250f, 50f, "캠핑 테이블 추천, 1년 써 보고 남기는 솔직 후기", 17.5f, fSemi, new Color32(0, 104, 195, 255), TextAnchor.UpperLeft, 1.1f);
            Tx(res, 16f, 584f, 250f, 60f, "가볍고 접기 쉬운 테이블을 찾다가 결국 롤 타입으로 정착했어요. 높이 조절이…", 15f, fReg, new Color32(100, 100, 105, 255), TextAnchor.UpperLeft, 1.15f);
            Pic(res, PW - 16f - 92f, 534f, 92f, 92f, "fire", 8f);
            HomeBar(s.root, false);
            const string query = "캠핑 테이블";
            s.tick = sec =>
            {
                int n = Mathf.Clamp(Mathf.FloorToInt((sec - 0.3f) * 7f), 0, query.Length);
                if (q.text.Length != n && n > 0) PhSfx("key", 0.5f);
                q.text = query.Substring(0, n);
                rg.alpha = Smooth(1.9f, 2.2f, sec);
            };
            s.enter = () => s.tick(0f);
        }

        // ───────────────────────── 전화 ─────────────────────────

        void BuildCallScreen()
        {
            var s = NewScreen("call", PhBlack);
            var bg = PR(s.root, 0, 0, PW, PH, "bg").gameObject.AddComponent<RawImage>(); bg.raycastTarget = false;
            bg.texture = Procedural(32, 70, (u, v) => Color.Lerp(new Color(0.16f, 0.17f, 0.2f), new Color(0.32f, 0.3f, 0.36f), v));
            StatusBar(s.root, true);
            var sub = Tx(s.root, 0, 118f, PW, 26f, "휴대전화", 18f, fReg, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
            Tx(s.root, 0, 146f, PW, 60f, callName, 44f, fSemi, PhWhite, TextAnchor.MiddleCenter);
            var missed = Tx(s.root, 0, 210f, PW, 24f, callMissed, 17f, fMed, new Color32(255, 140, 128, 255), TextAnchor.MiddleCenter);

            var ring = PR(s.root, 0, 0, PW, PH, "ring");
            CallBtn(ring, 92f, 600f, 64f, new Color(1, 1, 1, 0.18f), IcBell, "나중에 알림", PhWhite, 26f);
            CallBtn(ring, PW - 92f, 600f, 64f, new Color(1, 1, 1, 0.18f), IcChat, "메시지", PhWhite, 26f);
            var decline = CallBtn(ring, 92f, 720f, 78f, PhRed, IcPhone, "거절", PhWhite, 34f);
            decline.transform.Find("t").localRotation = Quaternion.Euler(0, 0, 135f);
            var accept = CallBtn(ring, PW - 92f, 720f, 78f, PhGreen, IcPhone, "응답", PhWhite, 34f);

            var talk = PR(s.root, 0, 0, PW, PH, "talk");
            (int ic, string cap)[] b = { (IcSpeaker, "스피커"), (IcVideo, "FaceTime"), (IcMicOff, "소리 끔"), (IcAddUser, "통화 추가"), (IcPhone, "종료"), (IcKeypad, "키패드") };
            for (int i = 0; i < 6; i++)
            {
                float cx = PW / 2f + (i % 3 - 1) * 112f, cy = 520f + (i / 3) * 128f;
                var btn = CallBtn(talk, cx, cy, 78f, i == 4 ? PhRed : new Color(1, 1, 1, 0.18f), b[i].ic, b[i].cap, PhWhite, 32f);
                if (i == 4) btn.transform.Find("t").localRotation = Quaternion.Euler(0, 0, 135f);
            }
            HomeBar(s.root, true);
            float lastRing = -9f;
            s.enter = () => { lastRing = -9f; };
            s.tick = sec =>
            {
                bool ringing = !callTalking;
                ring.gameObject.SetActive(ringing); talk.gameObject.SetActive(!ringing);
                missed.gameObject.SetActive(ringing);
                if (ringing)
                {
                    sub.text = "휴대전화";
                    float pulse = 1f + 0.06f * Mathf.Max(0f, Mathf.Sin(sec * 6f));
                    accept.transform.localScale = Vector3.one * pulse;
                    PhLoop("ring", 0.9f);
                    if (sec - lastRing >= 2f) { lastRing = sec; PhSfx("buzz", 0.4f); }   // 전화 진동: 1초 켜짐 / 1초 꺼짐
                }
                else
                {
                    if (phLoop.isPlaying) phLoop.Stop();
                    int t = Mathf.Max(0, Mathf.FloorToInt(Time.time - callTalkStart));
                    sub.text = $"{t / 60:00}:{t % 60:00}";
                }
            };
        }

        Image CallBtn(Transform p, float cx, float cy, float d, Color c, int icon, string cap, Color ic, float isz)
        {
            var dot = Circle(p, cx, cy, d, c);
            var t = Ico(dot.transform, d / 2f, d / 2f, isz, icon, ic, true); t.name = "t";
            Tx(p, cx - 60f, cy + d / 2f + 8f, 120f, 22f, cap, 15f, fMed, PhWhite, TextAnchor.UpperCenter);
            return dot;
        }
    }
}
