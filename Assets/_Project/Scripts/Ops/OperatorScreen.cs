using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ADHD.Ops
{
    /// 운영자 화면 (2번 모니터). 관객 화면 미리보기 + 지금 단계 · 체험 시간 · 시선 상태 · 경고 + 버튼.
    /// 미리보기를 클릭하면 그 자리를 관객 화면에서 마우스로 고른 것처럼 넘긴다 (ExhibitInputGuard가 마우스 이벤트를 바꿈).
    /// 모니터가 하나면 켜지지 않고, 관객 화면 마우스는 예전처럼 그대로 쓴다. O 키로 숨기기/보이기.
    /// 이 화면의 코드가 에러를 내도 전시 흐름에는 영향이 없게 Update 전체를 감싼다.
    /// 설계: Docs/superpowers/specs/2026-12-16-exhibit-ops-design.md 4-5, 6-3
    public sealed class OperatorScreen : MonoBehaviour
    {
        /// 에디터 시험용: 2번 모니터 대신 관객 화면(0번) 위에 덮어 그림
        public static bool EditorPreviewOnMain;
        public static OperatorScreen Instance { get; private set; }
        /// 운영 화면이 떠 있어 관객 화면 마우스를 미리보기 클릭으로만 받는 중인지
        public static bool Active => Instance && Instance.shown;

        const float RefW = 1920f, RefH = 1080f;
        const float NoGazeWarn = 30f, ChooseWarn = 120f, LowFps = 40f;

        int display = 1;
        bool shown = true;
        Canvas canvas;
        RectTransform previewRt;
        RawImage preview;
        RenderTexture shot;
        Text title, status, warn, footer;
        const int ButtonCount = 10;
        const int BtnNext = 0, BtnGaze = 1, BtnMouse = 2, BtnMode = 3, BtnVolDown = 6, BtnVolUp = 7;
        static readonly Color Card = new Color(.11f, .115f, .13f), Dim = new Color(.6f, .61f, .66f),
            BtnBase = new Color(.18f, .19f, .22f), BtnHover = new Color(.27f, .29f, .34f), BtnDanger = new Color(.32f, .12f, .12f),
            BtnPrimary = new Color(.13f, .25f, .38f), BtnOn = new Color(.52f, .36f, .08f),
            WarnBg = new Color(.36f, .1f, .08f), GoodText = new Color(.55f, .85f, .6f), Amber = new Color(1f, .72f, .3f);
        Text chipInput, chipMode; Image chipInputBg, chipModeBg, warnBg;
        Color BaseColor(int i) => buttonDefs[i].hold > 0f && i != BtnNext ? BtnDanger : i == BtnNext ? BtnPrimary : BtnBase;
        /// hold: 0이면 누르자마자, 아니면 그 초만큼 누르고 있어야 함
        readonly (string label, Action act, float hold)[] buttonDefs = new (string, Action, float)[ButtonCount];
        RectTransform[] buttons = new RectTransform[ButtonCount];
        Image[] buttonFill = new Image[ButtonCount];
        Text[] buttonTexts = new Text[ButtonCount];   // 12/17: 판정 모드 버튼 글자를 상태에 맞게
        Font font;

        // 운영 화면 쪽 실제 커서 (ExhibitInputGuard가 채움)
        public static int RawDisplay { get; private set; } = -1;
        public static Vector2 RawPos { get; private set; }
        static bool rawLeft;
        int heldButton = -1; float heldTime; bool prevLeft;

        float visitStart = -1, lastGaze, chooseSince = -1, fps = 60f, nextShot;
        int errors; string lastError = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance || !ExhibitOps.ExhibitMode) return;
            bool second = !Application.isEditor && Display.displays.Length > 1;
            if (!second && !(Application.isEditor && EditorPreviewOnMain))
            {
                Debug.Log($"[Ops] 운영 화면 없음 (디스플레이 {Display.displays.Length}개) — 관객 화면 마우스 그대로");
                return;
            }
            var go = new GameObject("Operator Screen");
            DontDestroyOnLoad(go);
            go.AddComponent<OperatorScreen>();
        }

        void Awake()
        {
            Instance = this;
            display = Application.isEditor && EditorPreviewOnMain ? 0 : 1;
            if (display == 1) Display.displays[1].Activate();
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 28);
            Build();
            Application.logMessageReceived += OnLog;
            SceneManager.activeSceneChanged += (_, s) => { if (s.name == "FlowFinal") visitStart = Time.unscaledTime; else visitStart = -1; chooseSince = -1; };
            Debug.Log($"[Ops] 운영 화면 켬 (디스플레이 {display}, {Display.displays.Length}개)");
        }

        void OnDestroy() { Application.logMessageReceived -= OnLog; RenderPipelineManager.endCameraRendering -= OnEndCamera; Camera.onPostRender -= OnPostCamera; if (shot) shot.Release(); if (Instance == this) Instance = null; }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception) return;
            errors++; lastError = msg.Length > 80 ? msg.Substring(0, 80) : msg;
        }

        // ---------- UI ----------
        void Build()
        {
            if (display == 1)
            {
                var cam = new GameObject("Operator Camera").AddComponent<Camera>();
                cam.transform.SetParent(transform);
                cam.targetDisplay = 1; cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.06f, .06f, .07f); cam.cullingMask = 0; cam.depth = 100;
            }
            canvas = new GameObject("Operator Canvas").AddComponent<Canvas>();
            canvas.transform.SetParent(transform);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.targetDisplay = display; canvas.sortingOrder = 32000;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 어떤 모니터 비율이든 1920×1080 배치가 통째로 들어감
            var root = (RectTransform)canvas.transform;
            Box(root, new Rect(0, 0, RefW, RefH), new Color(.06f, .06f, .07f, display == 0 ? .92f : 1f));

            // 왼쪽: 관객 화면 미리보기 (2496×2160 비율 그대로)
            float ph = RefH - 80, pw = ph * ExhibitionWallAspect;
            previewRt = Box(root, new Rect(20, 60, pw, ph), Color.black).rectTransform;
            preview = new GameObject("Preview").AddComponent<RawImage>();
            preview.transform.SetParent(previewRt, false);
            Fill((RectTransform)preview.transform);
            preview.raycastTarget = false;
            // 12/17 사용자: 관객이 어디를 보는지 미리보기 위에 동그라미로 (시선 추적이 쓰는 값을 그대로 읽음)
            gazeDot = new GameObject("GazeDot").AddComponent<RawImage>();
            gazeDot.transform.SetParent(previewRt, false);
            var gr = (RectTransform)gazeDot.transform; gr.anchorMin = gr.anchorMax = Vector2.zero; gr.pivot = new Vector2(.5f, .5f); gr.sizeDelta = new Vector2(46, 46);
            gazeDot.texture = RingTexture(); gazeDot.raycastTarget = false; gazeDot.enabled = false;
            // 미리보기 아래 한 줄 (넘치면 글자가 줄어듦 — 미리보기를 덮지 않음)
            var hint = Label(root, new Rect(20, 14, pw, 40), 20, TextAnchor.MiddleLeft);
            hint.text = "↑ 마우스 모드: 미리보기에서 생각을 클릭하면 관객 화면에서 골라져요 (올려만 두면 아무 일 없음)";
            if (FlowFinalOriginal.BranchAssist.Enabled)
                hint.text += "  ·  분기 QWE/ASD/ZXC · Enter 이어서 · Backspace 취소";
            hint.color = Dim;

            // 12/17 사용자: 운영 화면 다듬기 — 오른쪽 열을 위에서부터 '지금 무엇이 · 문제가 · 숫자 · 조작 · 키'로, 칸끼리 겹치지 않게 고정 칸 + 글자 자동 줄임
            float x = 40 + pw, w = RefW - x - 20;
            const float CamW = 320, CamH = 180;
            // ① 맨 위: 지금 단계 + 입력 · 판정 표시 (왼쪽) / 웹캠 (오른쪽)
            float tw = w - CamW - 20;
            title = Label(root, new Rect(x, RefH - 20 - 76, tw, 76), 32, TextAnchor.UpperLeft);
            title.fontStyle = FontStyle.Bold;
            chipInputBg = Box(root, new Rect(x, RefH - 20 - 76 - 10 - 44, tw, 44), Card);
            chipInput = Label(chipInputBg.rectTransform, new Rect(14, 0, tw - 28, 44), 22, TextAnchor.MiddleLeft);
            chipModeBg = Box(root, new Rect(x, RefH - 20 - 76 - 10 - 44 - 8 - 44, tw, 44), Card);
            chipMode = Label(chipModeBg.rectTransform, new Rect(14, 0, tw - 28, 44), 22, TextAnchor.MiddleLeft);
            var camBox = Box(root, new Rect(x + w - CamW, RefH - 20 - CamH, CamW, CamH), Color.black).rectTransform;
            camView = new GameObject("Webcam").AddComponent<RawImage>();
            camView.transform.SetParent(camBox, false);
            Fill((RectTransform)camView.transform);
            camView.raycastTarget = false; camView.enabled = false;
            var camShader = Resources.Load<Shader>("OpsWebcam");   // 12/17: Linear 색 공간에서 웹캠이 뿌옇게 보이던 것 바로잡음
            if (camShader != null && camShader.isSupported) camView.material = new Material(camShader) { hideFlags = HideFlags.HideAndDontSave };
            camNote = Label(camBox, new Rect(10, 0, CamW - 20, CamH), 18, TextAnchor.MiddleCenter);
            camNote.color = Dim; camNote.text = "웹캠 영상 없음";
            float topBottom = RefH - 20 - CamH;   // 880

            // ② 경고 (있을 때만 붉은 칸, 없으면 '문제 없음')
            warnBg = Box(root, new Rect(x, topBottom - 14 - 150, w, 150), Card);
            warn = Label(warnBg.rectTransform, new Rect(16, 8, w - 32, 134), 22, TextAnchor.UpperLeft);
            // ③ 상태 숫자
            var stBg = Box(root, new Rect(x, topBottom - 14 - 150 - 12 - 186, w, 186), Card);
            status = Label(stBg.rectTransform, new Rect(16, 8, w - 32, 170), 20, TextAnchor.UpperLeft);
            status.color = new Color(.82f, .83f, .86f);
            float statusBottom = topBottom - 14 - 150 - 12 - 186;   // 518

            // ④ 버튼 5줄 × 2: 자주 쓰는 것이 위, 길게 눌러야 하는(위험) 것은 맨 아래 줄
            buttonDefs[BtnNext] = ("다음 관객  (R · 1초 누르기)", ExhibitOps.RequestNextVisitor, ExhibitInputGuard.NextVisitorHold);
            buttonDefs[BtnGaze] = ("시선 다시 맞추기  (1)", () => TapKey(Key.Digit1), 0f);
            buttonDefs[BtnMouse] = ("마우스로 고르기  (2)", () => TapKey(Key.Digit2), 0f);
            buttonDefs[BtnMode] = ("판정 후함으로  (K)", FlowFinalOriginal.FlowRehearsal.ToggleGenerous, 0f);   // 12/17 사용자
            buttonDefs[4] = ("자세 맞추기  (3)", () => TapKey(Key.Digit3), 0f);
            buttonDefs[5] = ("화면 격자  (G)", () => { var o = ADHD.Output.ExhibitionOutput.Instance; if (o) o.SetGrid(!o.GridVisible); }, 0f);
            buttonDefs[BtnVolDown] = ("소리 −", () => Volume(-.1f), 0f);
            buttonDefs[BtnVolUp] = ("소리 +", () => Volume(+.1f), 0f);
            buttonDefs[8] = ("오늘 관객 기록 초기화  (2초)", VisitLog.ResetToday, 2f);   // 12/17 사용자
            buttonDefs[9] = ("프로그램 다시 켜기  (2초)", ExhibitOps.RestartProgram, 2f);
            float bw = (w - 12) / 2, bh = 58, gap = 10, by = statusBottom - 14 - bh;   // 맨 윗줄 아래 끝
            for (int i = 0; i < ButtonCount; i++)
            {
                var r = new Rect(x + (i % 2) * (bw + 12), by - (i / 2) * (bh + gap), bw, bh);
                var bg = Box(root, r, BaseColor(i));
                buttons[i] = bg.rectTransform;
                buttonFill[i] = Box(bg.rectTransform, new Rect(0, 0, 0, bh), i == BtnNext ? new Color(.35f, .65f, 1f, .55f) : new Color(.9f, .3f, .25f, .8f));
                var t = Label(bg.rectTransform, new Rect(10, 0, bw - 20, bh), 22, TextAnchor.MiddleCenter);
                t.text = buttonDefs[i].label;
                buttonTexts[i] = t;
            }
            float buttonsBottom = by - 4 * (bh + gap);   // 172

            // ⑤ 키 안내 (오른쪽 열 맨 아래, 버튼과 14px 띄움)
            footer = Label(root, new Rect(x, 14, w, buttonsBottom - 14 - 14), 17, TextAnchor.LowerLeft);
            footer.color = Dim;

            // 12/17: O로 숨겼을 때 운영 모니터에 다시 켜는 법만 작게
            hiddenHint = new GameObject("Operator Hidden Hint").AddComponent<Canvas>();
            hiddenHint.transform.SetParent(transform);
            hiddenHint.renderMode = RenderMode.ScreenSpaceOverlay; hiddenHint.targetDisplay = display; hiddenHint.sortingOrder = 32001;
            var hs = hiddenHint.gameObject.AddComponent<CanvasScaler>();
            hs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; hs.referenceResolution = new Vector2(RefW, RefH); hs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var hl = Label((RectTransform)hiddenHint.transform, new Rect(20, 20, 900, 40), 24, TextAnchor.LowerLeft);
            hl.text = "운영 화면 숨김 · O 키로 다시 보이기"; hl.color = Dim;
            hiddenHint.enabled = false;
        }

        const float ExhibitionWallAspect = ADHD.Output.ExhibitionOutput.WallWidth / (float)ADHD.Output.ExhibitionOutput.WallHeight;

        Image Box(RectTransform parent, Rect r, Color c)
        {
            var img = new GameObject("Box").AddComponent<Image>();
            img.transform.SetParent(parent, false);
            Place((RectTransform)img.transform, r);
            img.color = c; img.raycastTarget = false;
            return img;
        }

        Text Label(RectTransform parent, Rect r, int size, TextAnchor a)
        {
            var t = new GameObject("Text").AddComponent<Text>();
            t.transform.SetParent(parent, false);
            Place((RectTransform)t.transform, r);
            t.font = font; t.fontSize = size; t.alignment = a; t.color = new Color(.92f, .92f, .94f);
            // 12/17: 칸을 넘치면 글자가 줄어들고(최소 60%) 그래도 넘치면 잘림 — 옆 칸 · 미리보기를 덮지 않음
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = Mathf.Max(12, Mathf.RoundToInt(size * .6f));
            t.raycastTarget = false;
            return t;
        }

        static void Place(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = r.position; rt.sizeDelta = r.size;
        }

        static void Fill(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        // ---------- 좌표 ----------
        /// 운영 화면 픽셀 → 기준 1920×1080 좌표 (왼쪽 아래 원점)
        Vector2 ToRef(Vector2 px) => px / Mathf.Max(.0001f, canvas.scaleFactor);

        Rect RefRect(RectTransform rt) => new Rect(rt.anchoredPosition, rt.sizeDelta);

        /// 운영 화면 위 커서를 관객 화면 좌표로. 미리보기 밖이면 false
        public bool MapToVisitor(Vector2 operatorPx, out Vector2 visitorPx)
        {
            var p = ToRef(operatorPx);
            var r = RefRect(previewRt);
            visitorPx = default;
            if (!r.Contains(p)) return false;
            var uv = new Vector2((p.x - r.x) / r.width, (p.y - r.y) / r.height);
            visitorPx = new Vector2(uv.x * Screen.width, uv.y * Screen.height);
            return true;
        }

        /// ExhibitInputGuard → 운영 화면 커서 (어느 디스플레이인지 정한 뒤)
        public static void SetRaw(int disp, Vector2 pos, bool left) { RawDisplay = disp; RawPos = pos; rawLeft = left; if (left) pressLatch = true; }
        static bool pressLatch;   // 한 프레임 안에 눌렀다 뗀 짧은 클릭도 잡기
        public int OperatorDisplay => display;

        // ---------- 동작 ----------
        static void TapKey(Key key)
        {
            var kb = Keyboard.current; if (kb == null) return;
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            InputSystem.QueueStateEvent(kb, new KeyboardState(), InputState.currentTime + .05);
        }

        static void Volume(float d)
        {
            AudioListener.volume = Mathf.Clamp01(Mathf.Round((AudioListener.volume + d) * 10f) / 10f);
            PlayerPrefs.SetFloat("ops.volume", AudioListener.volume); PlayerPrefs.Save();
        }

        void Update()
        {
            try { Tick(); }
            catch (Exception e) { if (Time.frameCount % 300 == 0) Debug.LogWarning("[Ops] 운영 화면: " + e.Message); }
        }

        void Tick()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.oKey.wasPressedThisFrame) { shown = !shown; canvas.enabled = shown; if (hiddenHint) hiddenHint.enabled = !shown; }
            if (kb != null && kb.kKey.wasPressedThisFrame) FlowFinalOriginal.FlowRehearsal.ToggleGenerous();   // 12/17 안경 관객(관대한 판정) 켜고 끄기
            if (!shown) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0) fps = Mathf.Lerp(fps, 1f / dt, .05f);

            // 버튼 (운영 화면 위 커서만)
            bool onOp = RawDisplay == display;
            int over = -1;
            if (onOp)
            {
                var p = ToRef(RawPos);
                for (int i = 0; i < buttons.Length; i++) if (RefRect(buttons[i]).Contains(p)) over = i;
            }
            bool down = onOp && (rawLeft || pressLatch);
            pressLatch = false;
            if (down && !prevLeft && over >= 0) { heldButton = over; heldTime = 0; if (buttonDefs[over].hold <= 0f) buttonDefs[over].act(); }
            if (down && heldButton >= 0 && buttonDefs[heldButton].hold > 0f)
            {
                float need = buttonDefs[heldButton].hold;
                heldTime += dt;
                if (heldTime >= need && heldTime - dt < need) buttonDefs[heldButton].act();
            }
            if (!down) heldButton = -1;
            prevLeft = down;
            for (int i = 0; i < ButtonCount; i++)
            {
                float need = buttonDefs[i].hold;
                float prog = need <= 0f ? 0f : heldButton == i ? Mathf.Clamp01(heldTime / need) : 0f;
                if (i == 0) prog = Mathf.Max(prog, ExhibitInputGuard.RHoldProgress);
                buttonFill[i].rectTransform.sizeDelta = new Vector2(buttons[i].sizeDelta.x * prog, buttons[i].sizeDelta.y);
                // 상태: 기본 · 올림(밝게) · 켜짐(판정 후함 · 지금 마우스 모드 = 주황) · 길게 누르는 중(채움)
                bool on = (i == BtnMode && FlowFinalOriginal.FlowRehearsal.GenerousPinned) || (i == BtnMouse && SceneManager.GetActiveScene().name == "FlowFinal" && !FlowFinalOriginal.FlowRehearsal.UsingEyes);
                var c = on ? BtnOn : BaseColor(i);
                if (i == over) c = Color.Lerp(c, Color.white, .12f);
                buttons[i].GetComponent<Image>().color = c;
            }

            UpdateStatus();
        }

        // 12/17: 프레임 끝(WaitForEndOfFrame)에 찍으면 모니터가 둘일 때 마지막에 그려진 운영 화면 자신이 찍혀 미리보기가 거울처럼 겹쳤음.
        // Unity 문서대로 관객 화면(0번 디스플레이)의 마지막 카메라가 끝난 직후에 찍는다. (위 화면의 OnGUI 글자는 이 시점 뒤에 그려져 미리보기에 안 보일 수 있음)
        bool wantShot; bool hooked;
        void LateUpdate()
        {
            if (!shown || display == 0 || Time.unscaledTime < nextShot) return;   // 에디터 시험(관객 화면 위에 덮음)에선 자기 자신을 비추므로 캡처 안 함
            nextShot = Time.unscaledTime + .1f;
            if (!hooked) { hooked = true; RenderPipelineManager.endCameraRendering += OnEndCamera; Camera.onPostRender += OnPostCamera; }
            wantShot = true;
        }

        static Camera LastMainCamera()
        {
            Camera last = null;
            foreach (var c in Camera.allCameras)
                if (c.targetDisplay == 0 && c.targetTexture == null && (last == null || c.depth >= last.depth)) last = c;
            return last;
        }

        void OnEndCamera(ScriptableRenderContext _, Camera cam) => OnPostCamera(cam);

        void OnPostCamera(Camera cam)
        {
            if (!wantShot || cam != LastMainCamera()) return;
            wantShot = false;
            try
            {
                int w = Screen.width, h = Screen.height;
                if (w < 16 || h < 16) return;
                if (!shot || shot.width != w || shot.height != h)
                {
                    if (shot) shot.Release();
                    shot = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                    preview.texture = shot;
                    preview.uvRect = SystemInfo.graphicsUVStartsAtTop ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(shot);
            }
            catch (Exception e) { Debug.LogWarning("[Ops] 미리보기 캡처 실패: " + e.Message); }
        }

        // ---------- 상태 ----------
        static readonly (string key, string text)[] PhaseNames =
        {
            ("survey", "풍경 질문 (시선 익히기)"), ("opening", "오프닝 (차 안)"), ("mart/choose", "마트 · 생각 고르는 중"),
            ("mart", "마트 영상"), ("camp/choose", "캠핑장 · 생각 고르는 중"), ("camp", "캠핑장 영상"),
            ("burnt", "탄 고기"), ("ending", "엔딩"), ("diary", "일기장 · 끝나면 R 1초 꾹"),
        };

        static string Friendly(string phase)
        {
            if (string.IsNullOrEmpty(phase)) return "-";
            foreach (var (k, t) in PhaseNames) if (phase.StartsWith(k)) return t;
            return phase;
        }

        FlowFinalOriginal.OriginalMediaArtFlow flow;
        UniGazeTracker tracker;
        float nextFind;
        RawImage camView; Text camNote; Canvas hiddenHint; RawImage gazeDot;

        static Texture2D RingTexture()
        {
            const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - .78f) / .12f), dot = Mathf.Clamp01((.16f - d) / .06f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Max(ring, dot)));
            }
            t.SetPixels32(px); t.Apply(); return t;
        }

        void UpdateGazeDot()
        {
            if (!gazeDot) return;
            bool eyes = FlowFinalOriginal.FlowRehearsal.UsingEyes;
            float age = Time.unscaledTime - FlowFinalOriginal.FlowRehearsal.OperatorGazeTime;
            bool show = eyes && FlowFinalOriginal.FlowRehearsal.OperatorGazeTime >= 0f && age < .5f;
            gazeDot.enabled = show;
            if (!show) return;
            var g = FlowFinalOriginal.FlowRehearsal.OperatorGaze;
            var size = previewRt.rect.size;
            ((RectTransform)gazeDot.transform).anchoredPosition = new Vector2(Mathf.Clamp01(g.x) * size.x, Mathf.Clamp01(g.y) * size.y);
            gazeDot.color = FlowFinalOriginal.FlowRehearsal.OperatorGazeGood ? new Color(1f, .62f, .2f, .95f) : new Color(.7f, .7f, .7f, .6f);   // 주황 = 잘 잡힘, 회색 = 흔들림 · 깜빡임
        }

        void UpdateWebcam()
        {
            if (!camView) return;
            var tex = tracker ? tracker.CameraTexture : null;
            bool live = tex && tex.isPlaying && tracker.HasCameraFrame && tex.width > 16;
            camView.enabled = live;
            if (live)
            {
                if (camView.texture != tex) camView.texture = tex;
                camView.uvRect = tex.videoVerticallyMirrored ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
            }
            else if (camView.texture != null) camView.texture = null;   // 12/17: 마우스 모드 등으로 시선 추적이 카메라를 끄고 지우면 바로 놓음 (지워진 영상을 붙잡지 않게)
            camNote.text = live ? "" : (tracker && tex ? "웹캠 연결 중…" : "웹캠 꺼짐\n(마우스 모드 · 일기장에서는 꺼져요)");
        }

        void UpdateStatus()
        {
            if (Time.unscaledTime >= nextFind)
            {
                nextFind = Time.unscaledTime + 1f;
                if (!flow) flow = FindAnyObjectByType<FlowFinalOriginal.OriginalMediaArtFlow>();
                if (!tracker) tracker = FindAnyObjectByType<UniGazeTracker>();
            }
            try { UpdateWebcam(); } catch (Exception e) { if (camNote) camNote.text = "웹캠 미리보기 오류"; Debug.LogWarning("[Ops] 웹캠 미리보기: " + e.Message); }
            try { UpdateGazeDot(); } catch (Exception e) { if (gazeDot) gazeDot.enabled = false; Debug.LogWarning("[Ops] 시선 동그라미: " + e.Message); }
            string scene = SceneManager.GetActiveScene().name;
            string phase = scene == "FlowFinal" && flow ? flow.Phase : null;
            VisitLog.NotePhase(phase);
            bool eyes = FlowFinalOriginal.FlowRehearsal.UsingEyes;
            if (eyes && tracker && tracker.FaceReady) lastGaze = Time.unscaledTime;
            bool choosing = phase != null && phase.EndsWith("/choose");
            if (choosing) { if (chooseSince < 0) chooseSince = Time.unscaledTime; } else chooseSince = -1;

            title.text = scene == "FlowFinal" ? (flow && flow.EndWaiting ? "끝 — 다음 관객 (R 1초 누르기)" : Friendly(phase)) : CalibrationState();
            // 12/17 사용자: 모드를 바꿔도 표시가 없어 된 건지 몰랐음 → 늘 보이는 판정 칸, 바꾼 뒤 3초는 주황으로 '바뀜'
            bool gen = FlowFinalOriginal.FlowRehearsal.GenerousNow;
            bool justChanged = Time.unscaledTime - FlowFinalOriginal.FlowRehearsal.ModeChangedAt < 3f;
            chipMode.text = (gen ? (FlowFinalOriginal.FlowRehearsal.GenerousAutoNow && !FlowFinalOriginal.FlowRehearsal.GenerousPinned ? "판정  후함 (끊김 많아 자동)" : "판정  후함 · 안경 관객") : "판정  기본")
                + (justChanged ? "   ✔ 바뀜" : "");
            chipMode.color = gen ? Amber : new Color(.85f, .86f, .9f);
            chipModeBg.color = justChanged ? BtnOn : gen ? new Color(.24f, .18f, .08f) : Card;
            chipInput.text = scene != "FlowFinal" ? "입력  보정 화면" : eyes ? "입력  ● 시선" : "입력  ○ 마우스";
            chipInput.color = scene == "FlowFinal" && !eyes ? Amber : new Color(.85f, .86f, .9f);
            if (buttonTexts[BtnMode]) buttonTexts[BtnMode].text = FlowFinalOriginal.FlowRehearsal.GenerousPinned ? "판정 기본으로  (K)" : "판정 후함으로  (K)";
            if (buttonTexts[BtnVolDown]) buttonTexts[BtnVolDown].text = $"소리 −   ({Mathf.RoundToInt(AudioListener.volume * 100)}%)";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine((visitStart >= 0 ? $"이번 관객 {Clock(Time.unscaledTime - visitStart)}  ·  " : "") + $"오늘 완주 {VisitLog.TodayCount}명 · 평균 {Clock(VisitLog.TodayAverage)}");
            if (tracker)
                sb.AppendLine($"웹캠 {(tracker.HasCameraFrame ? "정상" : "영상 없음")}  ·  얼굴 {(tracker.FaceReady ? "잡힘" : "없음")}  ·  시선 모델 {(tracker.ModelReady ? "준비됨" : "준비 중")}");
            else sb.AppendLine("시선 추적: 없음");
            if (scene == "FlowFinal" && eyes)
            {   // 12/17 관람객별 시선 흔들림과 판정 여유 (VisitorGazeSpread)
                var pad = FlowFinalOriginal.FlowRehearsal.OperatorPad; var sp = FlowFinalOriginal.FlowRehearsal.OperatorSpread * Screen.height;
                sb.AppendLine(FlowFinalOriginal.FlowRehearsal.OperatorSpreadCount < 40 ? $"시선 흔들림 측정 중  ·  판정 여유 가로 {pad.x:P0} 세로 {pad.y:P0}"
                    : $"흔들림 {sp.x:F0}/{sp.y:F0}px · 여유 {pad.x:P0}/{pad.y:P0}" + (phase == "survey/intro" ? $" · 머묾 {FlowFinalOriginal.FlowRehearsal.OperatorSurveyStable.x:P0}" : ""));   // 12/17: 짧게 (줄이 넘쳐 아래 줄이 잘렸음)
            }
            if (scene == "FlowFinal" && eyes && FlowFinalOriginal.FlowRehearsal.OperatorDropoutKnown)
                sb.AppendLine($"시선 끊김 {FlowFinalOriginal.FlowRehearsal.OperatorDropout:P0} (최근 4초)");
            if (scene == "FlowFinal" && eyes && FlowFinalOriginal.FlowRehearsal.OperatorLearned != Vector2.zero)
                sb.AppendLine($"배운 치우침 보정 가로 {FlowFinalOriginal.FlowRehearsal.OperatorLearned.x:F0} · 세로 {FlowFinalOriginal.FlowRehearsal.OperatorLearned.y:F0}px");
            status.text = sb.ToString();

            var w = new System.Text.StringBuilder();
            if (scene == "FlowFinal" && eyes && Time.unscaledTime - lastGaze > NoGazeWarn) w.AppendLine($"⚠ {Time.unscaledTime - lastGaze:F0}초째 얼굴 없음 — 관객 확인 / 2 마우스");
            if (chooseSince >= 0 && Time.unscaledTime - chooseSince > ChooseWarn) w.AppendLine($"⚠ 고르는 단계 {Time.unscaledTime - chooseSince:F0}초 — 관객이 떠났으면 다음 관객");
            if (tracker && !tracker.HasCameraFrame && scene != "FlowFinal") w.AppendLine("⚠ 웹캠 영상 없음 — 연결 확인 · F2 카메라 바꾸기");
            if (tracker && tracker.Phase == UniGazeTracker.Stage.Error) w.AppendLine("⚠ 시선 추적 오류: " + tracker.Status);
            else if (tracker && !tracker.ModelReady && Time.unscaledTime > 90f) w.AppendLine("⚠ 시선 모델 준비 안 됨: " + tracker.Status + "  " + ExhibitOps.UniGazeNote);
            if (scene == "FlowFinal" && !string.IsNullOrEmpty(FlowFinalOriginal.FlowRehearsal.OperatorVerify))   // 12/17 보정 확인 단계
                w.AppendLine((FlowFinalOriginal.FlowRehearsal.OperatorVerifyBad ? "⚠ " : "✓ ") + FlowFinalOriginal.FlowRehearsal.OperatorVerify);
            if (scene == "FlowFinal" && eyes && FlowFinalOriginal.FlowRehearsal.OperatorDropoutKnown && FlowFinalOriginal.FlowRehearsal.OperatorDropout > .35f)
                w.AppendLine($"⚠ 시선이 자주 끊김 {FlowFinalOriginal.FlowRehearsal.OperatorDropout:P0} — 안경 반사일 수 있음: 안경 잠깐 벗기 · 조명 각도 · 안 되면 2 마우스");
            if (scene == "FlowFinal" && eyes && FlowFinalOriginal.FlowRehearsal.OperatorPoor) w.AppendLine("⚠ 이 관객은 시선이 많이 흔들림 — 잘 안 골라지면 1 (시선 다시 맞추기) 또는 2 마우스");
            if (fps < LowFps) w.AppendLine($"⚠ 화면이 느림 {fps:F0} fps");
            var mw = Screen.mainWindowDisplayInfo;
            if (!Application.isEditor && (mw.width != 3840 || mw.height != 2160)) w.AppendLine($"⚠ 작품 창이 {mw.name} {mw.width}×{mw.height}에 떠 있음 — 프로젝터를 주 디스플레이 · 3840×2160으로 하고 다시 켜기");
            if (errors > 0) w.AppendLine($"에러 {errors}개: {lastError}");
            var lines = w.ToString().TrimEnd().Split('\n');
            bool anyWarn = lines.Length > 0 && lines[0].Length > 0;
            if (anyWarn && lines.Length > 4) lines = new[] { lines[0], lines[1], lines[2], $"…그 밖에 {lines.Length - 3}개" };
            warn.text = anyWarn ? string.Join("\n", lines) : "✓ 문제 없음";
            warn.color = anyWarn ? new Color(1f, .62f, .52f) : GoodText;
            warnBg.color = anyWarn ? WarnBg : Card;

            // 12/17 사용자: 키를 몰라 조작 못 하는 일이 없게 쓰는 키를 모두 적음
            footer.text = "R 1초 누르기 = 다음 관객  ·  1 시선 다시  ·  2 마우스  ·  3 자세  ·  K 판정\n" +
                          (scene == "FlowFinal" ? "↑↓ 가운데 영상 진하기  ·  Ctrl+←→ 장면 앞뒤  ·  Ctrl+Space 건너뛰기\n" : "F2 카메라 바꾸기 (보정 화면에서만)\n") +
                          "M 커서  ·  G 화면 격자  ·  O 이 화면 숨기기  ·  Ctrl+Shift+Q 2초 = 끄기\n" +
                          $"{DateTime.Now:HH:mm}  ·  {fps:F0} fps";
        }

        // 보정 화면: 대기(1번 키 또는 클릭) / 시선 맞추는 중
        MonoBehaviour calibration;
        static FieldInfo passageField;
        string CalibrationState()
        {
            try
            {
                if (!calibration || !calibration.isActiveAndEnabled)
                {
                    calibration = null;
                    foreach (var c in FindObjectsByType<global::ExhibitionCalibration>(FindObjectsSortMode.None))
                        if (c.isActiveAndEnabled) calibration = c;
                }
                if (!calibration) return "보정 화면";
                var t = calibration.GetType();
                const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
                passageField ??= t.GetField("passage", F);
                string passage = passageField?.GetValue(calibration)?.ToString() ?? "";
                if (passage != "Invitation") return passage == "Retry" ? "시선 맞추기 · 다시 하는 중" : "시선 맞추기 중 (빛 따라 보기)";
                return "대기 · 1번 키 또는 화면 클릭으로 시선 추적 시작";
            }
            catch { return "보정 화면 · 다음 관객 대기"; }
        }

        static string Clock(float s) => s < 0 ? "-" : $"{(int)(s / 60)}:{(int)(s % 60):00}";
    }
}
