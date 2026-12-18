using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ADHD.Flow
{
    /// 아래 화면(1인칭 영상 자리). Art/Video/play/{컷}.mp4 가 있으면 그 영상을 틀고,
    /// 없으면 콘티의 시작 프레임 → 끝 프레임을 교차 페이드로 보여 준다.
    /// 그림과 영상 위에는 후처리(ADHD/LowerLook: 흑백 톤 또는 픽셀화)를 얹는다. 영상에 굽지 않으므로 실행 중에 바꿀 수 있다.
    public partial class LowerScreen : MonoBehaviour
    {
        bool calibrationPaused, resumeVideo;

        internal void SetCalibrationPaused(bool paused)
        {
            if (calibrationPaused == paused) return;
            calibrationPaused = paused;
            if (paused)
            {
                resumeVideo = video != null && video.isPlaying;
                if (resumeVideo) video.Pause();
            }
            else if (resumeVideo)
            {
                resumeVideo = false;
                if (video != null && video.isPrepared) video.Play();
            }
        }
        [Header("화면 (16:9 영역)")]
        [SerializeField] RectTransform frame;

        [Header("컷 재생")]
        [Tooltip("컷 정보에 길이(sec)가 없을 때 쓰는 길이(초)")]
        [SerializeField] float defaultCutSeconds = 4f;
        [Tooltip("시작 프레임을 보여 주는 비율 → 교차 페이드 → 끝 프레임")]
        [Range(0f, 0.5f)] [SerializeField] float holdStart = 0.25f;
        [Range(0f, 0.5f)] [SerializeField] float holdEnd = 0.25f;
        [Tooltip("움직임 느낌을 주는 느린 확대 (1 = 끔)")]
        [SerializeField] float pushIn = 1.03f;

        [Header("컷 이음새")]
        [Tooltip("컷이 바뀔 때 앞 화면을 몇 프레임 겹쳐 넘길지 (24fps 기준, 0 = 끔 = 딱 끊어 붙임). 영상의 마지막 프레임과 다음 컷의 첫 그림이 조금 달라 튀어 보이는 것을 줄인다. F12로 켜고 끔")]
        [Range(0, 12)] [SerializeField] int crossFrames = 5;

        [Header("생각 모드")]
        // 12/15: 분기(생각 고르기) 때 아래 화면 덮개. 예전 덮개 값(씬마다 0.3 · 0.66, 눈으로 약 25~33% 어두워짐)을 대신함.
        // 덮개는 선형 색 공간에서 섞여 0.9 ≈ 밝기 약 60% 낮춤 (12/15 측정: 0.66 → 33%, 0.85 → 50%, 0.92 → 64%). 씬에 저장된 예전 값에 안 묶이게 새 이름
        [Range(0f, 1f)] [SerializeField] float branchDimAlpha = 0.9f;
        [SerializeField] float dimFadeSeconds = 0.6f;

        [Header("대사 자막")]
        [Tooltip("12/14 사용자: 1인칭이라 대사는 목소리로 듣고 자막은 뺌. 끄면 자막 상자는 안 보이고, 대사 시각(통화 중으로 바뀌는 때)은 그대로 쓴다")]
        [SerializeField] bool showSubtitles = false;
        [Tooltip("12/15 사용자: 아래 화면 위에 뜨는 글(자막 · 고른 생각 · 컷 라벨 · 사진 표시)을 모두 끔. 일기장 손글씨 · 폰 화면 · 계산대 가격은 영상 속 물건이라 그대로. 위 화면으로 가는 이벤트도 그대로")]
        [SerializeField] bool lowerTexts = false;

        [Header("친구 전화 화면")]
        [Tooltip("이 컷이 나오는 동안 그림 속 폰 화면(비어 있음) 위에 통화 화면을 그린다. 수신 화면으로 시작해 그 컷의 대사 자막이 뜰 때 통화 중으로 바뀐다")]
        [SerializeField] string callCut = "K0-1";
        [SerializeField] string callName = "민수";
        [Tooltip("폰 화면 시계. 매장 시계가 15:39인 순간 (12/9: 매장 15:02 → 15:39, 계산대 15:42, 약속은 3시 반). 울리는 동안은 크게")]
        [SerializeField] string callClock = "3:39";
        [Tooltip("울리는 동안 이름 아래에 뜨는 글 (12/9 사용자 승인: 이미 전화가 왔었는데 몰랐음 = 시간이 흐름)")]
        [SerializeField] string callMissed = "부재중 전화 2통";
        [Tooltip("그림 안에서 폰 화면이 있는 자리 (왼쪽 아래 0,0 · 오른쪽 위 1,1 기준의 x, y, 너비, 높이). 꾸민 그림 M46_K0-1 기준")]
        [SerializeField] Rect callScreen = new Rect(0.4067f, 0.2582f, 0.1866f, 0.6377f);

        [Header("후처리: 흑백 톤 (위 화면과 맞추기)")]
        [SerializeField] Shader lookShader;
        [Tooltip("F5로 컬러 톤 → 흑백 톤 → 픽셀화 → 끔(원본) 순서로 바꿈. 바꿀 때 왼쪽 위에 이름이 잠깐 뜬다")]
        [SerializeField] LookMode lookMode = LookMode.Off;   // 12/14 사용자: 기본은 원본(톤 처리 없음), 전체 영상. F5로 바꿔 볼 수는 있음
        [Range(0.5f, 2.5f)] [SerializeField] float contrast = 1.3f;   // v07 한 프레임으로 맞춤: 대비 1.3 · 밝기 1.1이면 평균 밝기 0.51 (코믹 시안 그림 0.49)
        [Range(0.3f, 1.5f)] [SerializeField] float brightness = 1.1f;
        [Tooltip("밝기를 몇 단계로 끊는지 (3~4가 만화 풍)")]
        [Range(2, 8)] [SerializeField] int toneSteps = 4;
        [Tooltip("단계 경계의 알갱이")]
        [Range(0f, 0.4f)] [SerializeField] float grain = 0.12f;
        [Tooltip("윤곽의 잉크 선")]
        [Range(0f, 1f)] [SerializeField] float line = 1f;
        [Tooltip("잉크 선의 굵기")]
        [Range(0.5f, 4f)] [SerializeField] float lineWidth = 1.6f;
        [Tooltip("따뜻한 색(주황 · 살구)을 얼마나 남길지. 0 = 완전 흑백")]
        [Range(0f, 1f)] [SerializeField] float accent = 0f;

        [Header("후처리: 픽셀화 (비교용)")]
        [Tooltip("가로 칸 수 (세로는 화면 비율대로)")]
        [Range(120, 480)] [SerializeField] int pixelCols = 320;
        [Tooltip("밝기를 몇 단계로 끊는지")]
        [Range(3, 12)] [SerializeField] int pixelSteps = 5;
        [Tooltip("색을 몇 단계로 끊는지. 2 = 색 수가 적음(분홍 · 초록이 흐려짐), 3 = 기본, 4 = 원래 색에 가까움. S1-1 한 프레임에서 밝기 5단계일 때 2 → 31색, 3 → 54색")]
        [Range(2, 4)] [SerializeField] int pixelChroma = 3;
        [Tooltip("칸 사이 색이 크게 다른 곳에 어두운 선")]
        [SerializeField] bool pixelLine = false;

        [Tooltip("개발용 키: H 아래쪽 개발용 글자 숨기기, F5 방식 바꾸기 (흑백 톤 → 픽셀화 → 끔), F10 생각 중 어둡게, F6 시험 영상 반복, F12 컷 이음새 겹치기.\n컬러 · 흑백 톤일 때: F1·F2 대비, F3·F4 밝기, F7·F8 알갱이, F9 톤 단계, F11 선 굵기.\n픽셀화일 때: F1·F2 칸 수, F3·F4 밝기 단계, F7·F8 색 단계, F11 윤곽선")]
        [SerializeField] bool lookKeys = true;

        [Header("시연 (영상이 다 나오기 전)")]
        [Tooltip("영상(Art/Video/play/{컷}.mp4)이 없어 콘티 그림으로 대신하는 컷에 오른쪽 위 작은 표시를 띄운다")]
        [SerializeField] bool markPhotoCuts = true;
        [SerializeField] string photoMark = "콘티 · 영상 제작 중";
        [Tooltip("콘티 그림 컷만 이 배속으로 (영상 컷은 그대로). 2 = 절반 시간")]
        [Range(0.5f, 4f)] [SerializeField] float photoSpeed = 1f;
        [Tooltip("N 또는 PageDown: 지금 컷 하나만 넘기기 (영상은 마지막 프레임으로, 콘티는 끝 그림으로). B 또는 PageUp: 앞 컷을 다시 틀고 지금 컷으로 돌아옴 (여러 번 누르면 더 앞으로). ← → · 스페이스는 위 화면 단계 이동(OriginalMediaArtFlow)")]
        [SerializeField] bool nextCutKey = true;

        [Header("개발용")]
        [SerializeField] bool showCutLabel = true;
        bool hideDevelopmentLabels;

        internal void HideDevelopmentLabels()
        {
            hideDevelopmentLabels = true;
            showCutLabel = markPhotoCuts = false;
            if (label) label.text = "";
            if (photoBadge) photoBadge.text = "";
            if (modeToast) modeToast.text = "";
        }
        [Tooltip("시험: 컷 그림 대신 이 영상을 계속 반복해서 보여 준다 (저장소 기준 경로). F6으로 켜고 끔")]
        [SerializeField] string testVideo = "Art/Video/play/S1-1.mp4";
        [SerializeField] bool testVideoLoop = false;

        enum LookMode { Off = 0, Mono = 1, Pixel = 2, Color = 3 }   // 셰이더의 _Mode 값과 같다. Color는 흑백 톤과 같은 길(_Mode 1)에 색만 얹음 (_ColorAmt)

        Image backImg;   // 12/17: 가운데 영상(Centred)일 때는 투명 — 눈 감을 때 뒤 생각 공간이 보이게
        RawImage imgStart, imgEnd, imgFade;   // imgFade = 컷이 바뀔 때 잠깐 위에 남는 앞 화면
        RenderTexture fadeTex;                // 앞 화면이 영상일 때 그 마지막 모습을 옮겨 둔 것
        bool fading;
        Image dim, curtain;
        CanvasGroup diary;
        Text diaryText, diaryQuestion;
        Coroutine curtainRoutine;
        Text landed, label;
        RectTransform landRect;
        bool dimOn;
        Material look;
        VideoPlayer video;
        RenderTexture videoTex;
        string videoCut;     // 지금 화면에 남아 있는 영상의 컷 (같은 컷에서 멈출 때 마지막 프레임을 그대로 둠)
        string labelText = "";
        bool loopShown;      // 시험 영상 반복이 화면에 떠 있는지
        Coroutine loopRoutine;

        // 대사 자막 (flow.json의 lines)
        JObject lines;
        readonly List<Coroutine> lineWaits = new();
        CanvasGroup subtitle;
        Text subWho, subText;
        Coroutine subRoutine;

        // 친구 전화 화면
        RectTransform callRoot;
        CanvasGroup callGroup;
        Text callStatus;                       // 이름 위의 작은 글: 수신 때 "휴대전화", 통화 중에는 흐른 시간
        Image callBack, callGreen;
        readonly List<Image> callRed = new();
        GameObject callRing, callTalk;         // 수신 때의 버튼들 / 통화 중의 버튼들
        Sprite circle, gradColor, gradMono;
        Font iconFont;
        readonly List<Object> owned = new();   // 코드로 만든 텍스처 · 스프라이트 (끝날 때 지움)
        bool callOn, callTalking;
        float callTalkStart;
        int callShownSecond = -2;
        RectTransform callPhone;               // 폰 화면 판 (callScreen 자리, 또는 phone_track을 따라 움직임)
        Text callClockSmall, callClockBig, callMissedText;
        float phWakeSeen;                      // 12/15 지난 프레임의 phWake (꺼지는 중인지)
        JObject phoneTrack;                    // flow.json phone_track: 컷 → [[t, cx, cy, w, h, rot], ...] (Tools/blender_phone_track.py)

        /// 떨어진 생각이 내려앉는 자리 (위쪽 1/4). ThoughtScreen이 떨어뜨릴 목표로 씀
        public RectTransform LandTarget => landRect;
        public float FrameBlend => imgEnd.color.a;
        public float FrameScale => imgStart.rectTransform.localScale.x;
        public float Speed { get; set; } = 1f;
        public bool SkipRequested { get; set; }
        /// 지금 컷을 그 자리에서 끊는다 (앞 컷으로 돌아갈 때). 넘기기와 달리 영상을 끝까지 보내지 않음
        public bool StopRequested { get; set; }
        /// 컷 이름표 뒤에 붙는 글 (다시 보는 중 표시)
        public string Note { get; set; } = "";

        void Awake()
        {
            if (frame == null) frame = (RectTransform)transform;
            if (!lowerTexts) { showCutLabel = false; markPhotoCuts = false; }   // 개발용 라벨도 기본 끔 (H로 잠깐 켤 수 있음)
            backImg = UiKit.Fill("Back", frame, new Color(0.02f, 0.012f, 0.01f, 1f));   // 12/15: 위 화면 바탕색 — 꺼져 있을 때 경계선 안 보이게
            if (lookShader == null) lookShader = Shader.Find("ADHD/LowerLook");
            // 12/18: 이름으로만 찾던 셰이더가 빌드에서 빠져(look 없음) 눈 감을 때 예전 검은 판이 영상 창 모양으로 보였음 → Resources로 옮기고 거기서도 읽음
            if (lookShader == null) lookShader = Resources.Load<Shader>("LowerLook");
            if (lookShader != null) look = new Material(lookShader) { hideFlags = HideFlags.HideAndDontSave };
            else Debug.LogError("[Lower] ADHD/LowerLook 셰이더가 없음 — 투명 눈꺼풀이 꺼지고 검은 판이 보일 수 있음");
            imgStart = MakeRaw("Start"); imgEnd = MakeRaw("End"); imgFade = MakeRaw("Fade");
            BuildCall();
            BuildPhone();      // 12/14: 아이폰처럼 그린 폰 화면 (LowerScreenPhone.cs)
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false; video.isLooping = false; video.waitForFirstFrame = true; video.skipOnDrop = true;
            video.audioOutputMode = VideoAudioOutputMode.None; video.renderMode = VideoRenderMode.RenderTexture;
            dim = UiKit.Fill("Dim", frame, new Color(0.02f, 0.012f, 0.01f, 0f));
            BuildEdge();       // 12/14: 사람 시야 비네팅 + 위쪽 흐림 (LowerScreenEdge.cs)
            // 일기장 (끝 장면). 지금은 자리 표시: 어두운 책상 위 종이 한 장. 일기장 그림이 나오면 배경을 그 그림으로 바꾼다
            var desk = UiKit.Fill("Diary", frame, new Color32(24, 20, 18, 255));
            diary = desk.gameObject.AddComponent<CanvasGroup>(); diary.alpha = 0; diary.blocksRaycasts = false;
            var page = UiKit.Rect("Page", desk.transform, new Vector2(0.2f, 0.17f), new Vector2(0.8f, 0.96f));
            page.gameObject.AddComponent<Image>().color = new Color32(238, 230, 212, 255);
            page.localRotation = Quaternion.Euler(0, 0, -1.5f);
            diaryText = UiKit.Label("DiaryText", UiKit.Rect("TextBox", page, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f)), 40, TextAnchor.UpperLeft, new Color32(40, 36, 46, 255));
            diaryText.lineSpacing = 1.5f; diaryText.supportRichText = true;
            // 일기 아래, 책상 위에 뜨는 질문 한 줄 (일기가 다 적힌 뒤)
            diaryQuestion = UiKit.Label("DiaryQuestion", UiKit.Rect("QuestionBox", desk.transform, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.14f)), 38, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.85f, 0f));
            BuildDiaryInk();   // 12/14 일기장 영상 위 손글씨 (LowerScreenDiary.cs)
            curtain = UiKit.Fill("Curtain", frame, new Color(0.02f, 0.012f, 0.01f, 0f));
            landRect = UiKit.Rect("Land", frame, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.98f));
            landed = UiKit.Label("LandText", landRect, 44, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.85f, 0f));
            BuildSubtitle();
            label = UiKit.Label("CutLabel", UiKit.Rect("CutLabelBox", frame, new Vector2(0.01f, 0.01f), new Vector2(0.6f, 0.07f)),
                                22, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.6f));
            photoBadge = UiKit.Label("PhotoMark", UiKit.Rect("PhotoMarkBox", frame, new Vector2(0.6f, 0.93f), new Vector2(0.99f, 0.99f)),
                                     22, TextAnchor.UpperRight, new Color(1, 1, 1, 0.55f));
            photoBadge.text = "";
            modeToast = UiKit.Label("LookName", UiKit.Rect("LookNameBox", frame, new Vector2(0.01f, 0.92f), new Vector2(0.5f, 0.99f)),
                                    26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0));
            modeToast.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            var badgeEdge = photoBadge.gameObject.AddComponent<Outline>();      // 흰 그림 위에서도 읽히게
            badgeEdge.effectColor = new Color(0, 0, 0, 0.85f); badgeEdge.effectDistance = new Vector2(1.5f, -1.5f);
            BuildCutFx();      // 눈 깜빡임 · 암전 · 가격 숫자 (LowerScreenCutFx.cs)
            BuildFilm();       // 12/16 필름 영사 (LowerScreenFilm.cs, 끄기: filmOn · P 키)
        }

        Text photoBadge, modeToast;
        float toastUntil;
        static string LookName(LookMode m) => m == LookMode.Color ? "컬러 톤" : m == LookMode.Mono ? "흑백 톤" : m == LookMode.Pixel ? "픽셀화" : "원본 (후처리 끔)";
        /// 영상이 있는 컷인지 (Art/Video/play/{컷}.mp4). 실행 중에 넣어도 다음에 그 컷이 나올 때 바로 쓴다
        public static bool HasVideo(string cutId) => File.Exists(VideoPath(cutId));
        void SetPhotoMark(bool on) { if (photoBadge != null) photoBadge.text = on && markPhotoCuts ? photoMark : ""; }

        /// 대사 자막: 아래쪽 가운데, 말하는 사람은 작게 · 대사는 크게, 글 길이에 맞는 어두운 바탕. 후처리가 걸리지 않는 보통 UI (착지 문장은 위쪽이라 안 겹침)
        void BuildSubtitle()
        {
            var box = UiKit.Rect("Subtitle", frame, new Vector2(0.5f, 0.045f), new Vector2(0.5f, 0.045f));   // 두 줄 대사여도 전화 컷의 폰 아래에 들어가는 높이
            box.pivot = new Vector2(0.5f, 0f);
            var back = box.gameObject.AddComponent<Image>(); back.color = new Color(0.03f, 0.04f, 0.06f, 0.78f); back.raycastTarget = false;
            var lay = box.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(44, 44, 14, 20); lay.spacing = 2; lay.childAlignment = TextAnchor.MiddleCenter;
            lay.childControlWidth = lay.childControlHeight = true; lay.childForceExpandWidth = lay.childForceExpandHeight = false;
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            subWho = UiKit.Label("Who", box, 28, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.55f, 1f));
            subText = UiKit.Label("Text", box, 48, TextAnchor.MiddleCenter, new Color(1f, 0.97f, 0.9f, 1f));
            subWho.horizontalOverflow = subText.horizontalOverflow = HorizontalWrapMode.Overflow;
            subtitle = box.gameObject.AddComponent<CanvasGroup>(); subtitle.alpha = 0; subtitle.blocksRaycasts = false;
        }

        /// 친구 전화 화면 (12/7 사용자 레퍼런스: 폰의 기본 통화 화면 구성). 그림 속 폰 화면 자리에 맞춘 판 위에 시계 · 작은 글(휴대전화 → 통화 시간) · 큰 이름,
        /// 수신 때는 메시지 · 음성 사서함과 거절 · 응답, 통화 중에는 버튼 여섯 개. 그림이 천천히 커질 때 같이 커지도록 화면 크기의 틀 안에 둔다.
        /// 아이콘은 윈도우 기본 아이콘 글꼴(Segoe MDL2 Assets)의 글자. 그 글꼴이 없는 PC에서는 동그라미만 보인다
        void BuildCall()
        {
            callRoot = UiKit.Rect("Call", frame, Vector2.zero, Vector2.one);
            callGroup = callRoot.gameObject.AddComponent<CanvasGroup>(); callGroup.alpha = 0; callGroup.blocksRaycasts = false;
            var phone = callPhone = UiKit.Rect("Phone", callRoot, callScreen.min, callScreen.max);
            callBack = phone.gameObject.AddComponent<Image>(); callBack.raycastTarget = false;
            gradColor = Gradient(new Color32(112, 68, 110, 255), new Color32(38, 38, 50, 255));
            gradMono = Gradient(new Color32(92, 92, 96, 255), new Color32(30, 30, 34, 255));
            iconFont = Font.CreateDynamicFontFromOSFont("Segoe MDL2 Assets", 32);
            var white = new Color32(245, 245, 248, 255); var soft = new Color(1f, 1f, 1f, 0.62f);

            callClockSmall = CallText("Clock", phone, 0.968f, 15, white, 0.165f); callClockSmall.text = callClock;
            callClockBig = CallText("ClockBig", phone, 0.918f, 30, white); callClockBig.text = callClock;     // 울리는 동안: 크게 (시간이 흐른 것이 읽히게)
            callMissedText = CallText("Missed", phone, 0.772f, 15, new Color32(255, 140, 128, 255)); callMissedText.text = callMissed;
            for (int i = 0; i < 4; i++) Bar("Signal" + i, phone, 0.735f + i * 0.02f, 0.9625f, 0.013f, 0.004f + i * 0.003f, white);
            Bar("Battery", phone, 0.845f, 0.9625f, 0.07f, 0.012f, white);
            callStatus = CallText("Status", phone, 0.869f, 17, soft);
            var name = CallText("Name", phone, 0.822f, 30, white); name.text = callName; name.fontStyle = FontStyle.Bold;

            callRing = UiKit.Rect("Ring", phone, Vector2.zero, Vector2.one).gameObject;
            Button(callRing.transform, 0.2f, 0.286f, false, 0xE8BD, "메시지 보내기");
            Button(callRing.transform, 0.8f, 0.286f, false, 0xE77C, "음성 사서함");
            callRed.Add(Button(callRing.transform, 0.2f, 0.134f, true, 0xE717, "거절", 135f));
            callGreen = Button(callRing.transform, 0.8f, 0.134f, true, 0xE717, "응답");

            callTalk = UiKit.Rect("Talk", phone, Vector2.zero, Vector2.one).gameObject;
            Button(callTalk.transform, 0.2f, 0.281f, true, 0xE767, "스피커");
            Button(callTalk.transform, 0.5f, 0.281f, true, 0xE714, "영상 통화");
            Button(callTalk.transform, 0.8f, 0.281f, true, 0xEC54, "소리 끔");
            Button(callTalk.transform, 0.2f, 0.134f, true, 0xE712, "더 보기");
            callRed.Add(Button(callTalk.transform, 0.5f, 0.134f, true, 0xE717, "종료", 135f));
            Button(callTalk.transform, 0.8f, 0.134f, true, 0xE75F, "키패드");
            callTalk.SetActive(false);
        }

        /// 폰 화면의 동그란 버튼: 반투명 동그라미 + 아이콘 글자 + 아래 이름. big = 큰 버튼(거절 · 응답 · 통화 중 여섯 개), turn = 아이콘을 돌리는 각도
        Image Button(Transform parent, float x, float y, bool big, int icon, string caption, float turn = 0f)
        {
            float width = big ? 0.197f : 0.111f;
            float phonePx = (frame.rect.width > 1f ? frame.rect.width : 1920f) * callScreen.width;      // 폰 화면의 너비 (캔버스 단위)
            var dot = Dot(caption, parent, x, y, width); dot.color = new Color(1f, 1f, 1f, 0.16f);
            var glyph = UiKit.Label("Icon", dot.transform, Mathf.RoundToInt(phonePx * width * 0.46f), TextAnchor.MiddleCenter, Color.white);
            glyph.font = iconFont; glyph.text = ((char)icon).ToString();
            glyph.horizontalOverflow = HorizontalWrapMode.Overflow;
            glyph.rectTransform.localRotation = Quaternion.Euler(0, 0, -turn);
            CallText(caption + "Label", parent, y - (big ? 0.0625f : 0.0435f), 12, Color.white, x).text = caption;
            return dot;
        }

        /// 폰 화면 안의 작은 네모 (신호 막대 · 배터리). x, y = 왼쪽 아래 자리, w, h = 폰 화면에 대한 비율
        void Bar(string n, Transform parent, float x, float y, float w, float h, Color c)
        {
            var img = UiKit.Rect(n, parent, new Vector2(x, y), new Vector2(x + w, y + h)).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
        }

        /// 위에서 아래로 색이 바뀌는 바탕
        Sprite Gradient(Color top, Color bottom)
        {
            const int n = 256;
            var tex = new Texture2D(1, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int j = 0; j < n; j++) tex.SetPixel(0, j, Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, j / (n - 1f))));
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f)); sp.hideFlags = HideFlags.HideAndDontSave;
            owned.Add(tex); owned.Add(sp);
            return sp;
        }

        /// 폰 화면 안의 동그라미 (x, y = 가운데 자리, width = 폰 화면 너비에 대한 비율)
        Image Dot(string n, Transform parent, float x, float y, float width)
        {
            if (circle == null)
            {
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[size * size];
                for (int j = 0; j < size; j++)
                    for (int i = 0; i < size; i++)
                    {
                        float d = Vector2.Distance(new Vector2(i + 0.5f, j + 0.5f), new Vector2(size / 2f, size / 2f));
                        px[j * size + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(size / 2f - d)));
                    }
                tex.SetPixels32(px); tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                circle.hideFlags = HideFlags.HideAndDontSave;
                owned.Add(tex); owned.Add(circle);
            }
            var rt = UiKit.Rect(n, parent, new Vector2(x - width / 2f, y), new Vector2(x + width / 2f, y));
            var fit = rt.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; fit.aspectRatio = 1f;
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = circle; img.raycastTarget = false;
            return img;
        }

        /// 폰 화면 안의 글 한 줄 (y = 세로 자리, x = 가운데 자리)
        Text CallText(string n, Transform parent, float y, int size, Color c, float x = 0.5f)
        {
            var t = UiKit.Label(n, UiKit.Rect(n + "Box", parent, new Vector2(x - 0.5f, y), new Vector2(x + 0.5f, y)), size, TextAnchor.MiddleCenter, c);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        void SetCall(bool on)
        {
            if (on && !callOn) { callTalking = false; callShownSecond = -2; }      // 전화가 시작될 때 수신 화면부터. 통화하며 다음 컷으로 이어지면 그대로 (12/9)
            callOn = on;
        }

        void UpdateCall()
        {
            float rate = crossFrames > 0 ? Time.deltaTime * Mathf.Max(0.05f, Speed) * 24f / crossFrames : 1f;   // 컷 이음새와 같은 빠르기로 나타나고 사라짐
            // 12/15: 폰 컷 다음에 폰 없는 컷이 화면에 나오면 바로 끔. 천천히 사라지는 동안 새 컷에는 폰 자리 표가 없어 화면 가운데 기본 자리에 폰 화면이 떴음
            if (!callOn && shownCut != null && !IsCallCut(shownCut)) callGroup.alpha = 0f;
            callGroup.alpha = Mathf.MoveTowards(callGroup.alpha, callOn ? 1f : 0f, rate);
            if (callGroup.alpha <= 0f) { if (phCam != null) phCam.enabled = false; if (phLoop != null && phLoop.isPlaying) phLoop.Stop(); return; }
            callRoot.localScale = imgStart.rectTransform.localScale;
            bool ring = !callTalking;
            if (callRing.activeSelf != ring) { callRing.SetActive(ring); callTalk.SetActive(!ring); }
            callClockBig.gameObject.SetActive(ring); callMissedText.gameObject.SetActive(ring); callClockSmall.gameObject.SetActive(!ring);
            PlacePhone();
            UpdatePhone();
            bool mono = lookMode == LookMode.Mono;      // 흑백 톤일 때는 바탕과 버튼도 색 없이
            callBack.sprite = mono ? gradMono : gradColor;
            callGreen.color = mono ? new Color32(226, 228, 234, 255) : new Color32(62, 140, 66, 255);
            var icon = callGreen.GetComponentInChildren<Text>(); icon.color = mono ? new Color32(30, 30, 34, 255) : Color.white;
            foreach (var r in callRed) r.color = mono ? new Color32(120, 122, 130, 255) : new Color32(192, 44, 34, 255);
            int sec = ring ? -1 : Mathf.FloorToInt(Time.time - callTalkStart);
            if (sec == callShownSecond && callStatus.text != "") return;
            callShownSecond = sec;
            callStatus.text = ring ? "휴대전화" : $"{sec / 60:00}:{sec % 60:00}";
        }

        /// 전화 컷에서 손에 든 폰 화면의 자리 표를 받아 둔다 (flow.json phone_track). 이 표에 있는 컷이 나오는 동안 통화 화면이 폰을 따라 움직인다
        public void SetPhoneTrack(JObject table) => phoneTrack = table;

        bool IsCallCut(string cutId) => cutId == callCut || phoneTrack?[cutId] is JArray;

        /// 폰 화면 판을 지금 컷 위치(CutTime01)의 폰 자리로 옮김. 표가 없는 컷(K0-1 정지 그림)은 callScreen 자리. 폰이 안 보이는 순간은 숨김
        void PlacePhone()
        {
            if (shownCut == null || phoneTrack?[shownCut] is not JArray tr || tr.Count == 0)
            {
                callPhone.anchorMin = callScreen.min; callPhone.anchorMax = callScreen.max;
                callPhone.sizeDelta = Vector2.zero; callPhone.anchoredPosition = Vector2.zero;
                callPhone.localScale = Vector3.one; callPhone.localRotation = Quaternion.identity; callPhone.gameObject.SetActive(true);
                return;
            }
            float t = CutTime01; int ia = -1;
            for (int j = 0; j < tr.Count; j++) { if ((float)tr[j][0] <= t) ia = j; else break; }
            JArray a = ia >= 0 ? (JArray)tr[ia] : null, b = ia >= 0 && ia + 1 < tr.Count ? (JArray)tr[ia + 1] : null;
            bool seen = a != null && (b == null ? t - (float)a[0] < 0.03f : (float)b[0] - (float)a[0] < 0.05f);   // 표본 사이가 벌어지면 폰이 안 보이던 구간
            if (seen && phWake < 0.09f && PhoneExiting(shownCut)) seen = false;   // 12/15 S0-2: 내리는 중 다 꺼진 판(검은 판)은 숨김 — 영상 속 폰도 검은 화면이라 티 안 남, 판이 영상보다 늦게 내려가 아래로 삐져나가지 않게
            callPhone.gameObject.SetActive(seen);
            if (!seen) return;
            float k = b == null ? 0f : Mathf.InverseLerp((float)a[0], (float)b[0], t);
            // 12/15: 표본 사이를 직선으로 이으면 표본마다 꺾여 떨려 보였음 → 같은 구간 안의 앞뒤 표본까지 보는 Catmull-Rom (표는 Tools/phone_track_smooth.py로 미리 부드럽게 함)
            JArray a0 = ia > 0 && (float)a[0] - (float)tr[ia - 1][0] < 0.05f ? (JArray)tr[ia - 1] : a;
            JArray b1 = b != null && ia + 2 < tr.Count && (float)tr[ia + 2][0] - (float)b[0] < 0.05f ? (JArray)tr[ia + 2] : (b ?? a);
            float V(int i)
            {
                float p0 = (float)a0[i], p1 = (float)a[i], p2 = (float)(b ?? a)[i], p3 = (float)b1[i];
                return 0.5f * (2f * p1 + (-p0 + p2) * k + (2f * p0 - 5f * p1 + 4f * p2 - p3) * k * k + (-p0 + 3f * p1 - 3f * p2 + p3) * k * k * k);
            }
            var c = new Vector2(V(1), V(2));
            callPhone.anchorMin = callPhone.anchorMax = c; callPhone.anchoredPosition = Vector2.zero;
            var size = frame.rect.size; var fr0 = size;
            callPhone.sizeDelta = new Vector2(size.x * callScreen.width, size.y * callScreen.height);          // 꾸민 화면 크기 그대로 두고 비율로 줄임 (글자 크기가 같이 줄도록)
            // 12/15: 잰 자리는 테두리 포함 → 한쪽씩 폭의 phoneBezel만큼 안으로 (세로는 같은 픽셀 수 = 화면 비율로 바꿈)
            // 12/15 점검: 폰이 올라오거나 움직이는 동안은 잰 자리와 영상이 조금 어긋나 테두리 안쪽에 영상의 하얀 화면이 가는 선으로 보였음(S0-1) →
            // 움직이는 동안은 안쪽 여백을 거의 0으로(검은 판이 하얀 화면 끝까지 덮음), 멈추면 원래 여백으로 천천히
            // 12/15: 예전엔 PhoneSteady가 깜빡일 때마다 여백 목표가 바뀌어 켜진 화면이 천천히 커졌다 작아졌다 함 →
            // 켜져 있는 동안은 늘 같은 여백, 꺼지며 어두워지는 동안만 넓게 덮고, 다 꺼지면(판이 안 보일 때) 원래 여백으로 바로 돌림
            bool fading = phWake < phWakeSeen - 1e-5f; phWakeSeen = phWake;
            float wantBezel = fading ? phoneBezelMoving : phoneBezel;
            bezelNow = bezelNow < 0f || phWake <= 0.001f ? phoneBezel : Mathf.MoveTowards(bezelNow, wantBezel, Time.deltaTime * 0.08f);
            float bw = V(3) * bezelNow, bh = bw * (fr0.x / Mathf.Max(1f, fr0.y));
            callPhone.localScale = new Vector3(Mathf.Max(0.001f, V(3) - 2f * bw) / callScreen.width, Mathf.Max(0.001f, V(4) - 2f * bh) / callScreen.height, 1f);
            callPhone.localRotation = Quaternion.Euler(0f, 0f, V(5));
        }

        /// 대사 표를 받아 둔다 (flow.json의 lines: 컷 ID → [{at, sec, who, text}]). 컷이 재생될 때 PlayCut이 알아서 띄운다
        public void SetLines(JObject table) { lines = table; ReadBlinkSeams(table?.Root as JObject); FilmReadConfig(table?.Root as JObject); diaryData = (table?.Root as JObject)?["diary"] as JObject; WarmDiaryFont(); }   // 12/14: 같은 flow.json의 seams · blink_seams도 읽음 (SetSeams를 안 부르는 FlowFinal용)

        void StartLines(string cutId)
        {
            StopLineWaits();
            if (lines == null || lines[cutId] is not JArray list) return;
            foreach (var l in list.OfType<JObject>()) lineWaits.Add(StartCoroutine(LineAt(cutId, l)));   // 12/9: 초가 아니라 컷 안의 비율로 (영상 길이가 프리비즈와 달라도 맞게)
        }

        void StopLineWaits()
        {
            foreach (var w in lineWaits) if (w != null) StopCoroutine(w);
            lineWaits.Clear();
        }

        IEnumerator LineAt(string cutId, JObject l)
        {
            bool still = false;
            yield return WaitCut01(cutId, (float)l["at"], ok => still = ok);
            if (!still) yield break;
            Subtitle((string)l["who"], (string)l["text"], (float)l["sec"] / Mathf.Max(1f, Speed));
        }

        /// 자막 한 번: 0.2초에 걸쳐 나타나 seconds 동안 떠 있다가 사라진다. 떠 있는 중에 새 자막이 오면 바꿔 끼운다. " / "는 줄 바꿈
        public void Subtitle(string who, string text, float seconds)
        {
            if (subRoutine != null) StopCoroutine(subRoutine);
            subWho.text = who ?? ""; subWho.gameObject.SetActive(!string.IsNullOrEmpty(who));
            subText.text = (text ?? "").Replace(" / ", "\n");
            if (callOn && !callTalking) { callTalking = true; callTalkStart = Time.time; }   // 전화 컷: 상대 목소리가 들리면 받은 것
            if (!showSubtitles || !lowerTexts) { subtitle.alpha = 0; return; }
            subRoutine = StartCoroutine(ShowSubtitle(seconds));
        }

        IEnumerator ShowSubtitle(float seconds)
        {
            while (subtitle.alpha < 1f) { subtitle.alpha = Mathf.MoveTowards(subtitle.alpha, 1f, Time.deltaTime / 0.2f); yield return null; }
            yield return new WaitForSeconds(seconds);
            while (subtitle.alpha > 0f) { subtitle.alpha = Mathf.MoveTowards(subtitle.alpha, 0f, Time.deltaTime / 0.2f); yield return null; }
            subRoutine = null;
        }

        void ClearSubtitle()
        {
            StopLineWaits();
            if (subRoutine != null) { StopCoroutine(subRoutine); subRoutine = null; }
            subtitle.alpha = 0;
        }

        /// 일기 다섯 문장: 첫 줄 · 마트 결과 · 탄 고기 · 엔딩 · 마지막 줄. 엔딩 문장은 diary.ending_alt[엔딩][마트 결과의 extra]가 있으면 그것 (예: E5 × 맥주)
        public static string[] DiaryLines(JObject diary, string martResult, string extra, string endingId)
        {
            string ending = extra != null && diary["ending_alt"]?[endingId] is JObject alt && alt[extra] != null ? (string)alt[extra] : (string)diary["ending"][endingId];
            return new[] { (string)diary["first"], (string)diary["mart"][martResult], (string)diary["burnt"], ending, (string)diary["last"] };
        }

        RawImage MakeRaw(string n)
        {
            var rt = UiKit.Rect(n, frame, Vector2.zero, Vector2.one);
            var r = rt.gameObject.AddComponent<RawImage>(); r.raycastTarget = false; r.color = new Color(1, 1, 1, 0);
            r.material = look;
            return r;
        }

        void Update()
        {
            if (backImg) backImg.canvasRenderer.SetAlpha(lidTransparent && Centred ? 0f : 1f);
            LidWatchdog();   // 12/17: 가운데 배치에선 영상 뒤 판 투명 (눈 감을 때 · 영상 사이에 까만 판 안 보이게)
            UpdateMemo();      // 12/15 플레이 중 메모 (LowerScreenMemo.cs). 메모 중엔 멈춘 상태라 맨 앞에서 부름
            if (calibrationPaused) return;
            var c = dim.color;
            c.a = Mathf.MoveTowards(c.a, dimOn ? branchDimAlpha : 0f, Time.deltaTime / Mathf.Max(0.01f, dimFadeSeconds) * Mathf.Max(0.1f, branchDimAlpha));
            dim.color = c;
            if (fading)
            {
                var f = imgFade.color;
                f.a = crossFrames <= 0 ? 0f : Mathf.MoveTowards(f.a, 0f, Time.deltaTime * Mathf.Max(0.05f, Speed) * 24f / crossFrames);
                imgFade.color = f;
                if (f.a <= 0f) { fading = false; imgFade.texture = null; }
            }
            UpdateCall();
            UpdateDiaryZoom();
            UpdateLook();
            UpdateEdge();
            UpdateSound();
            if (MemoOpen) return;
            var kb = Keyboard.current;
            if (nextCutKey && kb != null && (kb.nKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame)) SkipRequested = true;
            if (nextCutKey && kb != null && (kb.bKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame)) { StopRequested = true; backPending = true; }
        }

        void UpdateLook()
        {
            if (look == null) return;
            var k = Keyboard.current;
            if (lookKeys && k != null && !MemoOpen)
            {
                if (k.f5Key.wasPressedThisFrame)
                {
                    lookMode = lookMode == LookMode.Color ? LookMode.Mono : lookMode == LookMode.Mono ? LookMode.Pixel : lookMode == LookMode.Pixel ? LookMode.Off : LookMode.Color;
                    if (!hideDevelopmentLabels && modeToast != null) { modeToast.text = "디자인: " + LookName(lookMode) + "  (F5)"; toastUntil = Time.unscaledTime + 1.6f; }
                }
                if (k.f6Key.wasPressedThisFrame) SetTestLoop(!testVideoLoop);
                if (!hideDevelopmentLabels && k.hKey.wasPressedThisFrame) { showCutLabel = !showCutLabel; if (!showCutLabel) label.text = ""; }
                if (k.f12Key.wasPressedThisFrame) crossFrames = crossFrames > 0 ? 0 : 5;
                if (k.f10Key.wasPressedThisFrame) branchDimAlpha = branchDimAlpha > 0.7f ? 0.5f : branchDimAlpha > 0.4f ? 0.3f : branchDimAlpha > 0.05f ? 0f : 0.9f;
                if (lookMode == LookMode.Mono || lookMode == LookMode.Color)
                {
                    if (k.f1Key.wasPressedThisFrame) contrast = Mathf.Max(0.5f, contrast - 0.05f);
                    if (k.f2Key.wasPressedThisFrame) contrast = Mathf.Min(2.5f, contrast + 0.05f);
                    if (k.f3Key.wasPressedThisFrame) brightness = Mathf.Max(0.3f, brightness - 0.05f);
                    if (k.f4Key.wasPressedThisFrame) brightness = Mathf.Min(1.5f, brightness + 0.05f);
                    if (k.f7Key.wasPressedThisFrame) grain = Mathf.Max(0f, grain - 0.02f);
                    if (k.f8Key.wasPressedThisFrame) grain = Mathf.Min(0.4f, grain + 0.02f);
                    if (k.f9Key.wasPressedThisFrame) toneSteps = toneSteps >= 6 ? 3 : toneSteps + 1;
                    if (k.f11Key.wasPressedThisFrame) lineWidth = lineWidth >= 3f ? 0.8f : lineWidth + 0.4f;
                }
                else if (lookMode == LookMode.Pixel)
                {
                    if (k.f1Key.wasPressedThisFrame) pixelCols = Mathf.Max(120, pixelCols - 40);
                    if (k.f2Key.wasPressedThisFrame) pixelCols = Mathf.Min(480, pixelCols + 40);
                    if (k.f3Key.wasPressedThisFrame) pixelSteps = Mathf.Max(3, pixelSteps - 1);
                    if (k.f4Key.wasPressedThisFrame) pixelSteps = Mathf.Min(12, pixelSteps + 1);
                    if (k.f7Key.wasPressedThisFrame) pixelChroma = Mathf.Max(2, pixelChroma - 1);
                    if (k.f8Key.wasPressedThisFrame) pixelChroma = Mathf.Min(4, pixelChroma + 1);
                    if (k.f11Key.wasPressedThisFrame) pixelLine = !pixelLine;
                }
            }
            if (modeToast != null) { var tc = modeToast.color; tc.a = Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.4f); modeToast.color = tc; }
            look.SetFloat("_Mode", lookMode == LookMode.Color ? 1f : (float)lookMode); look.SetFloat("_ColorAmt", lookMode == LookMode.Color ? 1f : 0f);
            look.SetFloat("_Contrast", contrast); look.SetFloat("_Brightness", brightness);
            look.SetFloat("_Steps", toneSteps); look.SetFloat("_Grain", grain); look.SetFloat("_Line", line); look.SetFloat("_LineWidth", lineWidth); look.SetFloat("_Accent", accent);
            look.SetFloat("_PixelCols", pixelCols); look.SetFloat("_PixelSteps", pixelSteps); look.SetFloat("_PixelChroma", pixelChroma); look.SetFloat("_PixelLine", pixelLine ? 1f : 0f);
            if (testVideoLoop && !loopShown && loopRoutine == null) loopRoutine = StartCoroutine(StartLoop());
            if (!showCutLabel) return;
            string values = lookMode == LookMode.Mono || lookMode == LookMode.Color ? $"{(lookMode == LookMode.Color ? "컬러 톤" : "흑백 톤")} (F5) · 대비 {contrast:0.00} (F1·F2) · 밝기 {brightness:0.00} (F3·F4) · 알갱이 {grain:0.00} (F7·F8) · 톤 {toneSteps}단계 (F9) · 생각 중 어둡게 {branchDimAlpha:0.00} (F10) · 선 굵기 {lineWidth:0.0} (F11)"
                : lookMode == LookMode.Pixel ? $"픽셀화 (F5) · 가로 {pixelCols}칸 (F1·F2) · 밝기 {pixelSteps}단계 (F3·F4) · 색 {pixelChroma}단계 (F7·F8) · 윤곽선 {(pixelLine ? "켬" : "끔")} (F11) · 생각 중 어둡게 {branchDimAlpha:0.00} (F10)"
                : "후처리 끔 = 원본 (F5)";
            label.text = $"{labelText}{Note}{(loopShown ? "  [시험 영상 반복, F6으로 끔]" : "")}   {values} · 이음새 {(crossFrames > 0 ? crossFrames + "프레임" : "끔")} (F12)";
        }

        void OnDestroy()
        {
            if (look != null) Destroy(look);
            if (videoTex != null) { video.targetTexture = null; videoTex.Release(); Destroy(videoTex); }
            if (fadeTex != null) { fadeTex.Release(); Destroy(fadeTex); }
            OnDestroyPhone();
            foreach (var o in owned) if (o != null) Destroy(o);
        }

        /// 컷 이음새 1: 지금 화면을 맨 위에 그대로 붙잡아 둔다 (그 아래에서 다음 컷을 준비하는 동안 화면이 안 바뀜)
        void KeepScreen()
        {
            if (crossFrames <= 0 || imgStart.texture == null || imgStart.color.a < 0.5f) return;
            if (imgFade.color.a >= 1f && !fading) return;      // 이미 붙잡아 둔 화면이 있음 (영상 열기에 실패해 콘티 그림으로 넘어온 경우)
            Texture shown = imgStart.texture;
            if (shown == videoTex)      // 영상 텍스처는 다음 영상이 덮어쓰므로 옮겨 둠
            {
                if (fadeTex == null || fadeTex.width != videoTex.width || fadeTex.height != videoTex.height)
                {
                    if (fadeTex != null) { fadeTex.Release(); Destroy(fadeTex); }
                    fadeTex = new RenderTexture(videoTex.width, videoTex.height, 0) { name = "LowerFade" };
                }
                Graphics.Blit(videoTex, fadeTex);
                shown = fadeTex;
            }
            imgFade.texture = shown; imgFade.color = Color.white; fading = false;
            imgFade.rectTransform.localScale = imgStart.rectTransform.localScale;
        }

        /// 컷 이음새 2: 붙잡아 둔 앞 화면을 crossFrames 프레임에 걸쳐 걷어 낸다 (다음 컷이 화면에 붙은 뒤에 부름)
        void ReleaseScreen() { if (imgFade.color.a > 0f) fading = true; }

        static string VideoPath(string cutId) => Path.Combine(ContiLibrary.RepoRoot, "Art", "Video", "play", cutId + ".mp4");

        public void SetDim(bool on) => dimOn = on;

        /// 막: 전시의 맨 처음에는 아래 화면이 꺼져 있다가(검정), 첫 생각을 고르면 천천히 열린다
        public void Curtain(bool closed, float seconds)
        {
            if (curtainRoutine != null) StopCoroutine(curtainRoutine);
            curtainRoutine = StartCoroutine(FadeCurtain(closed ? 1f : 0f, seconds));
        }

        IEnumerator FadeCurtain(float to, float sec)
        {
            float from = curtain.color.a;
            for (float t = 0; t < sec; t += Time.deltaTime)
            {
                curtain.color = new Color(0.02f, 0.012f, 0.01f, Mathf.SmoothStep(from, to, t / sec)); yield return null;
            }
            curtain.color = new Color(0.02f, 0.012f, 0.01f, to);
            curtainRoutine = null;
        }

        /// 컷의 끝 프레임에서 멈춘 화면 (허브, 꼬리 생각 고르기)
        public void Hold(string cutId)
        {
            SetPhotoMark(!HasVideo(cutId));
            restingOnEndFrame = true;
            SetCall(false);
            if (loopShown) { SetLabel(cutId, "멈춤"); return; }
            if (videoCut == cutId) { SetLabel(cutId, "멈춤 (영상 끝)"); return; }
            videoCut = null;
            // 12/15: 화살표로 넘기거나 이어 보기로 들어오면 허브 컷 영상이 안 틀어진 채 Hold가 불려 콘티(렌더) 그림이 떴음.
            // 영상이 있는 컷은 그 영상의 마지막 프레임을 열어 멈춰 둔다 (콘티 그림은 영상이 없거나 열기에 실패할 때만)
            if (HasVideo(cutId)) { StopHoldVideo(); holdRoutine = StartCoroutine(HoldVideo(cutId)); SetLabel(cutId, "멈춤 (영상 끝 프레임)"); return; }
            HoldStill(cutId);
        }

        Coroutine holdRoutine;
        void StopHoldVideo() { if (holdRoutine != null) { StopCoroutine(holdRoutine); holdRoutine = null; } }

        IEnumerator HoldVideo(string cutId)
        {
            KeepScreen();
            bool ok = false;
            yield return OpenVideo(VideoPath(cutId), false, r => ok = r);
            if (ok)
            {
                bool sought = false;
                VideoPlayer.EventHandler onSeek = _ => sought = true;
                video.seekCompleted += onSeek;
                video.Pause();
                video.frame = (long)video.frameCount - 1;
                for (float t = 0; !sought && t < 2f; t += Time.unscaledDeltaTime) yield return null;
                video.seekCompleted -= onSeek;
                yield return null;      // 찾은 프레임이 텍스처에 그려질 한 프레임
                ShowVideo();
                FilmCut(cutId);     // 12/16 필름: 멈춤 화면이 다른 컷으로 바뀜
                imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one;
                videoCut = cutId;
                SetPhotoMark(false);
                ReleaseScreen();
            }
            else HoldStill(cutId);
            holdRoutine = null;
        }

        void HoldStill(string cutId)
        {
            var still = ContiLibrary.Frame(cutId, true);
            bool same = imgStart.texture == still && imgStart.color.a > 0.5f;   // 방금 끝난 컷의 끝 그림 그대로면 겹칠 것이 없음
            if (!same) KeepScreen();
            imgStart.texture = still; imgStart.color = Color.white;
            imgEnd.color = new Color(1, 1, 1, 0);
            imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one * pushIn;
            if (!same) { ReleaseScreen(); FilmCut(cutId); }
            SetLabel(cutId, "멈춤");
        }

        /// 지금 속도에서 이 컷이 재생되는 시간(초)
        public float CutSeconds(string cutId)
        {
            var info = ContiLibrary.Info(cutId);
            return (info.sec > 0 ? info.sec : defaultCutSeconds) / Mathf.Max(0.05f, Speed);
        }

        // 이전 컷 (B · PageUp): 끝까지 본 컷을 적어 두고, 누르면 지금 컷을 멈춘 뒤 앞 컷부터 다시 틀어 지금 컷으로 돌아온다.
        // 흐름 코드(OriginalMediaArtFlow · FlowRunner)는 PlayCut 한 번이 끝나기만 기다리므로 손대지 않아도 된다
        readonly List<string> seenCuts = new();
        bool backPending;
        public IEnumerator PlayCut(string cutId)
        {
            var queue = new List<string> { cutId };
            while (queue.Count > 0)
            {
                string c = queue[0];
                backPending = false;
                yield return PlayOne(c);
                if (backPending)
                {
                    backPending = false;
                    if (seenCuts.Count > 0) { queue.Insert(0, seenCuts[seenCuts.Count - 1]); seenCuts.RemoveAt(seenCuts.Count - 1); }
                    continue;
                }
                seenCuts.Add(c); queue.RemoveAt(0);
            }
        }

        IEnumerator PlayOne(string cutId)
        {
            StopHoldVideo();
            DiaryInkOnCut(cutId);   // 일기 손글씨: 시작 일기장(D-0)에서 미리 보기, 다른 컷에서는 지움
            yield return BeginCutFx(cutId);     // 이 컷 앞의 암전 (K3-1b)
            StartLines(cutId);      // 이 컷의 대사 자막
            StartCutFx(cutId);      // 깜빡임 · 가격 숫자 · 암전 풀기 (시험 영상 반복 · 영상 · 콘티 그림 어느 쪽이든)
            restingOnEndFrame = false;
            var info = ContiLibrary.Info(cutId);
            float dur = (info.sec > 0 ? info.sec : defaultCutSeconds) / Mathf.Max(0.05f, Speed);
            if (loopShown)      // 시험 영상이 도는 동안: 그림은 바꾸지 않고 컷 길이만큼만 기다림 (흐름은 그대로 진행)
            {
                SetLabel(cutId, info.title != "" ? info.title : info.note); SoundCutStart(cutId);
                LinkBegin(cutId);
                SkipRequested = StopRequested = false;
                for (float t = 0; t < dur && !SkipRequested && !StopRequested && loopShown; t += Time.deltaTime) { linkPhoto01 = t / dur; yield return null; }
                bool stoppedLoop = StopRequested;
                if (SkipRequested || StopRequested) ClearSubtitle();
                SkipRequested = StopRequested = false;
                LinkEnd(cutId, !stoppedLoop);
                yield break;
            }
            if (File.Exists(VideoPath(cutId)))
            {
                bool played = false;
                yield return PlayVideo(cutId, info, ok => played = ok);
                if (played) yield break;
            }
            videoCut = null;
            yield return QuickClose();      // 12/15 짧은 깜빡임 (콘티 그림 컷 · 영상 열기 실패)
            SetPhotoMark(true);
            dur /= Mathf.Max(0.1f, photoSpeed);
            KeepScreen();
            imgStart.texture = ContiLibrary.Frame(cutId, false);
            imgEnd.texture = ContiLibrary.Frame(cutId, true);
            imgStart.color = Color.white; imgEnd.color = new Color(1, 1, 1, 0);
            imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one;
            SetCall(IsCallCut(cutId));
            ReleaseScreen();
            FilmCut(cutId);     // 12/16 필름: 장면이 바뀐 순간 (딸깍)
            SetLabel(cutId, info.title != "" ? info.title : info.note); SoundCutStart(cutId);
            LinkBegin(cutId);
            SkipRequested = StopRequested = false;
            bool stoppedPhoto = false;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (SkipRequested || StopRequested) { stoppedPhoto = StopRequested; ClearSubtitle(); break; }      // 넘긴 컷의 대사는 지움 (아직 안 뜬 것도)
                float u = t / dur;
                linkPhoto01 = u;
                float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(holdStart, 1f - holdEnd, u));
                imgEnd.color = new Color(1, 1, 1, a);
                float s = Mathf.Lerp(1f, pushIn, u);
                imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
            SkipRequested = StopRequested = false;
            // 끝 프레임으로 고정 (다음 컷의 시작이나 멈춤 화면과 이어짐)
            restingOnEndFrame = true;
            imgStart.texture = imgEnd.texture; imgStart.color = Color.white; imgEnd.color = new Color(1, 1, 1, 0);
            LinkEnd(cutId, !stoppedPhoto);
        }

        /// 영상 파일을 열어 첫 프레임까지 준비한다 (화면에 붙이는 것은 부르는 쪽에서)
        IEnumerator OpenVideo(string path, bool loop, System.Action<bool> done)
        {
            video.Stop();
            video.source = VideoSource.Url; video.url = path; video.isLooping = loop;
            string error = null;
            VideoPlayer.ErrorEventHandler onError = (_, msg) => error = msg;
            video.errorReceived += onError;
            video.Prepare();
            for (float t = 0; !video.isPrepared && error == null && t < 5f; t += Time.unscaledDeltaTime) yield return null;
            while (calibrationPaused) yield return null;
            if (video.isPrepared)
            {
                if (videoTex == null || videoTex.width != (int)video.width || videoTex.height != (int)video.height)
                {
                    if (videoTex != null) { video.targetTexture = null; videoTex.Release(); Destroy(videoTex); }
                    videoTex = new RenderTexture((int)video.width, (int)video.height, 0) { name = "LowerVideo" };
                }
                video.targetTexture = videoTex;
                video.playbackSpeed = 1f;
                video.Play();
                for (float t = 0; video.frame < 0 && error == null && t < 5f;)
                {
                    yield return null;
                    if (!calibrationPaused) t += Time.unscaledDeltaTime;
                }   // 첫 프레임이 그려진 뒤에 화면을 바꿈
                if (eyeHold && video.frame >= 0) { video.Pause(); video.frame = 0; }   // 12/15: 눈을 감은 사이엔 첫 프레임에 멈춤 (PlayVideo가 다 뜬 뒤 재생)
            }
            while (calibrationPaused) yield return null;
            video.errorReceived -= onError;
            bool ok = video.isPrepared && error == null && video.frame >= 0;
            if (!ok) Debug.LogWarning($"[Lower] 영상을 열지 못함: {path} {error}");
            done(ok);
        }

        void ShowVideo()
        {
            imgStart.texture = videoTex; imgStart.color = Color.white; imgEnd.color = new Color(1, 1, 1, 0);
            imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one;
        }

        /// 영상 한 컷. 끝나면 마지막 프레임이 화면에 남는다. 준비에 실패하면 done(false) → 콘티 그림으로 대신 보여 줌
        IEnumerator PlayVideo(string cutId, ContiLibrary.CutInfo info, System.Action<bool> done)
        {
            bool ok = false;
            KeepScreen();      // 영상을 여는 동안에도 앞 화면이 그대로 보이게 (열기에 실패하면 콘티 그림 쪽에서 다시 잡음)
            yield return OpenVideo(VideoPath(cutId), false, r => ok = r);
            if (!ok) { done(false); yield break; }
            yield return QuickClose();      // 12/15 짧은 깜빡임: 새 영상이 첫 프레임에 멈춰 준비된 뒤, 앞 화면 위에서 빨리 감고 바꿈
            bool ended = false;
            VideoPlayer.EventHandler onEnd = _ => ended = true;
            video.loopPointReached += onEnd;
            ShowVideo();
            FilmCut(cutId);     // 12/16 필름: 새 영상 첫 프레임이 화면에 붙은 순간 (딸깍). 눈 깜빡임 컷이면 감은 사이
            SetCall(IsCallCut(cutId));
            ReleaseScreen();
            videoCut = cutId;
            SetPhotoMark(false);
            SetLabel(cutId, "영상 · " + (info.title != "" ? info.title : info.note)); SoundCutStart(cutId);
            LinkBegin(cutId);
            SkipRequested = StopRequested = false;
            bool skipped = false, stoppedVideo = false;
            bool heldForEyes = false;
            while (!ended && !loopShown)
            {
                if (calibrationPaused) { yield return null; continue; }
                if (eyeHold && !StopRequested && !SkipRequested)      // 12/15: 눈을 다 뜰 때까지 첫 프레임(이음 뒤 첫 프레임)에서 멈춤
                {
                    if (video.isPlaying) video.Pause();
                    heldForEyes = true; yield return null; continue;
                }
                if (heldForEyes) { heldForEyes = false; eyeHold = false; video.Play(); }
                if (StopRequested) { eyeHold = false; ClearSubtitle(); videoCut = null; stoppedVideo = true; break; }      // 돌아가기: 보던 프레임에서 끊고 앞 컷과 겹쳐 넘어감
                if (SkipRequested && !skipped)      // 한 번만 (넘기기 신호가 매 프레임 다시 들어와도 끝 프레임으로 가는 것을 방해하지 않게)
                {
                    video.Pause(); video.frame = (long)video.frameCount - 1; video.Play();   // 건너뛰어도 마지막 프레임에서 끝나게
                    skipped = true;
                    ClearSubtitle();
                }
                SkipRequested = false;
                video.playbackSpeed = Mathf.Clamp(Speed, 0.1f, 8f);
                yield return null;
            }
            if (!loopShown) video.Pause();
            SkipRequested = StopRequested = false;
            video.loopPointReached -= onEnd;
            LinkEnd(cutId, !stoppedVideo);
            done(true);
        }

        /// 시험: 영상 하나를 계속 반복 (후처리와 위 화면을 함께 보며 맞추는 용도)
        IEnumerator StartLoop()
        {
            string path = Path.Combine(ContiLibrary.RepoRoot, testVideo);
            bool ok = false;
            if (File.Exists(path)) yield return OpenVideo(path, true, r => ok = r);
            else Debug.LogWarning($"[Lower] 시험 영상 없음: {path}");
            if (ok && testVideoLoop) { ShowVideo(); imgFade.color = new Color(1, 1, 1, 0); fading = false; videoCut = null; loopShown = true; }
            else testVideoLoop = false;
            loopRoutine = null;
        }

        public void SetTestLoop(bool on)
        {
            testVideoLoop = on;
            if (!on && loopShown) { loopShown = false; video.Stop(); imgStart.color = new Color(1, 1, 1, 0); }
        }

        public void Land(string text) { if (!lowerTexts) return; landed.text = text; StartCoroutine(FadeLand(1f, 0.25f)); }
        public void ClearLand() { if (landed.color.a > 0) StartCoroutine(FadeLand(0f, 0.6f)); }

        IEnumerator FadeLand(float to, float sec)
        {
            float from = landed.color.a;
            for (float t = 0; t < sec; t += Time.deltaTime)
            {
                var c = landed.color; c.a = Mathf.Lerp(from, to, t / sec); landed.color = c; yield return null;
            }
            var e = landed.color; e.a = to; landed.color = e;
        }

        /// 끝 장면: 일기장이 나타나고 문장이 한 줄씩 적힌다 (lineSeconds = 한 줄에 걸리는 시간). question이 있으면 다 적힌 뒤 아래에 뜬다
        public IEnumerator Diary(string[] lines, float lineSeconds, string question = null)
        {
            if (!string.IsNullOrEmpty(diaryClip) && HasVideo(diaryClip)) { yield return DiaryInk(lines, lineSeconds, question); FilmDiaryDone(); yield break; }
            labelText = "일기장 (자리 표시)"; label.text = showCutLabel ? labelText : "";
            ClearSubtitle(); SetCall(false); SetPhotoMark(false);
            diaryText.text = ""; diaryQuestion.text = question ?? "";
            var qc = diaryQuestion.color; qc.a = 0; diaryQuestion.color = qc;
            for (float t = 0; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, lineSeconds * 0.6f)) { diary.alpha = t; yield return null; }
            diary.alpha = 1;
            var done = "";
            foreach (var line in lines)
            {
                for (float t = 0; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, lineSeconds))
                {
                    int n = Mathf.Clamp(Mathf.CeilToInt(line.Length * Mathf.Clamp01(t / 0.7f)), 0, line.Length);   // 앞 70% 동안 글자가 적히고 나머지는 쉼
                    diaryText.text = done + line.Substring(0, n);
                    yield return null;
                }
                done += line + "\n";
                diaryText.text = done;
            }
            if (string.IsNullOrEmpty(question)) { FilmDiaryDone(); yield break; }
            yield return new WaitForSeconds(lineSeconds * 0.5f);
            for (float t = 0; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, lineSeconds * 0.6f)) { qc.a = t; diaryQuestion.color = qc; yield return null; }
            qc.a = 1; diaryQuestion.color = qc;
            FilmDiaryDone();
        }

        public void Clear()
        {
            StopHoldVideo();
            seenCuts.Clear(); backPending = false;
            StopCutFx(); dipped = false; prevFxCut = null;   // 12/15: 지운 뒤 첫 컷이 예전 컷과의 이음새 연출(cue)을 잘못 받지 않게
            if (dipCover != null) SetDip(0f);   // 12/17: 이 줄이 주석 안에 들어가 있어 지워도 페이드가 남았음
            SetPhotoMark(false);
            diary.alpha = 0;
            HideDiaryInk();
            SoundStop();
            FilmClear();        // 12/16 필름: 다음 첫 컷은 '시작'(램프 · 리더)
            shownCut = null;
            if (memoryCue) memoryCue.enabled = false;
            ClearSubtitle(); callOn = false; callGroup.alpha = 0;
            if (!loopShown)
            {
                imgStart.color = imgEnd.color = imgFade.color = new Color(1, 1, 1, 0); fading = false;
                if (video != null) video.Stop();
            }
            videoCut = null;
            var c = landed.color; c.a = 0; landed.color = c;
            labelText = ""; label.text = "";
        }

        void SetLabel(string id, string note)
        {
            if (id != shownCut) cutBeforeShown = shownCut;   // 12/16 바로 앞에 보인 컷 (지우면 null부터) — 폰 화면이 꼬리별로 다를 때 (LowerScreenPhone m_catcamp)
            shownCut = id; labelText = $"{id}  {note}"; label.text = showCutLabel ? labelText : "";
            if (!callOn && callGroup != null && !IsCallCut(id)) callGroup.alpha = 0f;     // 12/15: 폰 없는 컷이 뜨는 그 프레임부터 폰 화면 끔 (한 프레임 남던 것)
        }
    }
}
