using Klak.Spout;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace ADHD.Output
{
    /// FlowFinal sends one 2496×2160 raster to TouchDesigner via Spout.
    /// 씬 · 프리팹을 고치지 않도록 게임이 시작될 때 스스로 생겨서 씬이 바뀌어도 남는다 (보정 씬 → FlowFinal).
    /// G: 매핑용 격자 화면 켜기/끄기 · M: 마우스 커서 보이기/숨기기 (실행 파일에서는 처음에 숨김)
    public sealed class ExhibitionOutput : MonoBehaviour
    {
        public const int WallWidth = 2496, WallHeight = 2160, FilmWidth = 1920;
        public const float FilmInset = (WallWidth-FilmWidth) / (2f*WallWidth);
        static bool SingleProjector => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
            is "FlowFinal" or "ExhibitionCalibration";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SizePlayer()
        {
            if (!Application.isEditor && SingleProjector)
                Screen.SetResolution(WallWidth, WallHeight, FullScreenMode.FullScreenWindow);
        }

        const string PrefabPath = "ExhibitionOutput";      // Resources/ExhibitionOutput.prefab (SpoutSender가 붙어 있음)

        [Header("Spout")]
        [Tooltip("TouchDesigner의 Syphon Spout In TOP에서 고를 이름")]
        [SerializeField] string spoutName = "ADHD_Main";
        [SerializeField] SpoutSender sender;

        [Header("매핑 격자 (G)")]
        [SerializeField] int gridStep = 120;
        [Tooltip("위 · 아래 화면 경계 (화면 아래에서부터, 픽셀). 2496×2160이면 1080")]
        [SerializeField] int boundaryY = 1080;
        [Tooltip("구형 두 대 구성 전용. 단일 프로젝터 전시에서는 적용하지 않습니다.")]
        [SerializeField] int overlap = 60;

        static ExhibitionOutput instance;
        int previousRate;
        bool limitedRate;
        bool gridOn;
        Texture2D gridTex;

        public static ExhibitionOutput Instance => instance;
        public bool GridVisible => gridOn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance) return;
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (!prefab) { Debug.LogWarning("[Output] Resources/ExhibitionOutput 프리팹이 없어 Spout를 보내지 않음"); return; }
            var go = Instantiate(prefab);
            go.name = "Exhibition Output";
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            if (instance && instance != this) { Destroy(gameObject); return; }
            instance = this;
            // An uncapped 4K Game view can starve webcam updates. Keep the
            // same frame budget across the calibration and artwork handoff.
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene == "EyeTrackingDevelopment" || scene == "EyeTrackingCalibration" ||
                (Application.isEditor && SingleProjector))
            {
                previousRate = Application.targetFrameRate;
                if (previousRate < 0 || previousRate > 60)
                {
                    Application.targetFrameRate = 60;
                    limitedRate = true;
                }
            }
            // 12/16 전시 빌드: 60fps · vSync로 고정 (제한 없으면 4K에서 렉 · 발열, 웹캠 갱신이 밀림)
            if (ADHD.Ops.ExhibitOps.ExhibitMode && !Application.isEditor) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; }   // vSync는 창 두 개 · 4K30 연결에서 30fps로 떨어질 수 있어 끔
            if (sender) sender.spoutName = spoutName;
            if (!Application.isEditor) Cursor.visible = false;
            // 12/17: 처음 씬 이름을 못 읽거나 저장된 창 크기가 남아 창이 화면 전체(3840)로 뜨는 일이 있어, 씬이 열린 뒤 한 번 더 2496×2160으로 맞춤
            if (!Application.isEditor && SingleProjector && (Screen.width != WallWidth || Screen.height != WallHeight) && Display.main.systemHeight >= WallHeight)
            {
                Debug.Log($"[Output] 창 {Screen.width}×{Screen.height} → {WallWidth}×{WallHeight}로 다시 맞춤");
                Screen.SetResolution(WallWidth, WallHeight, FullScreenMode.FullScreenWindow);
            }
            Debug.Log($"[Output] Spout '{spoutName}' 보냄 {Screen.width}×{Screen.height}");
        }

        void OnDestroy()
        {
            if (limitedRate && Application.targetFrameRate == 60)
                Application.targetFrameRate = previousRate;
            if (instance == this) instance = null;
            if (gridTex) Destroy(gridTex);
        }

        float nextSizeCheck; int sizeFixes;
        /// 12/17: 운영 모니터(2번 디스플레이)를 켜면 관객 창이 화면 전체(3840)로 돌아가는 일이 있어, 2초마다 확인해 2496×2160으로 되돌림 (최대 5번, 로그에 남김)
        void KeepWallSize()
        {
            if (Application.isEditor || !SingleProjector || Time.unscaledTime < nextSizeCheck || sizeFixes >= 5) return;
            nextSizeCheck = Time.unscaledTime + 2f;
            if (Screen.width == WallWidth && Screen.height == WallHeight) return;
            if (Display.main.systemHeight < WallHeight) return;   // 4K가 아닌 화면(시험용 노트북)에서는 그대로
            sizeFixes++;
            Debug.Log($"[Output] 창 {Screen.width}×{Screen.height} (디스플레이 {Display.main.systemWidth}×{Display.main.systemHeight}) → {WallWidth}×{WallHeight}로 맞춤 {sizeFixes}번째");
            Screen.SetResolution(WallWidth, WallHeight, FullScreenMode.FullScreenWindow);
        }

        // 12/17 사용자: 보정 때부터 소리 — 분기 때 까는 바탕 판(ma_pad_warm_A)을 보정 화면에서도. 작품 씬으로 넘어가면 1.5초에 빠짐
        AudioSource calibPad; AudioListener padListener; bool calibPadLoading; float calibPadVol;
        const string PadRel = "Assets/_Project/Audio/MediaArt/ma_pad_warm_A.wav";
        bool calibWasOn;
        void UpdateCalibrationPad()
        {
            bool on = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "ExhibitionCalibration";
            if (ADHD.Flow.ThinkAmbPlayer.Enabled)
            {   // 12/17: amb_think 처음(조용히 열림)부터. 풍경 질문이 같은 소리를 그대로 이어받음 (ThinkAmbPlayer 한 곳에서 틂)
                if (on && !calibWasOn) ADHD.Flow.ThinkAmbPlayer.NewVisit();
                calibWasOn = on;
                calibPadVol = Mathf.MoveTowards(calibPadVol, on ? 1f : 0f, Time.unscaledDeltaTime / 1.5f);
                if (calibPadVol > 0f) ADHD.Flow.ThinkAmbPlayer.Want("intro", calibPadVol);
                if (padListener == null) { padListener = GetComponent<AudioListener>(); if (padListener == null) padListener = gameObject.AddComponent<AudioListener>(); }
                if (padListener.enabled != on) padListener.enabled = on;
                return;
            }
            // 보정 장면에는 AudioListener가 없어 소리가 안 들렸음(콘솔 'no audio listeners') → 보정 장면에서만 켜는 리스너
            if (padListener == null) { padListener = GetComponent<AudioListener>(); if (padListener == null) padListener = gameObject.AddComponent<AudioListener>(); }
            if (padListener.enabled != on) padListener.enabled = on;
            if (calibPad == null)
            {
                if (!on || calibPadLoading) return;
                calibPadLoading = true; StartCoroutine(LoadPad()); return;
            }
            calibPadVol = Mathf.MoveTowards(calibPadVol, on ? 1f : 0f, Time.unscaledDeltaTime / 1.5f);
            calibPad.volume = calibPadVol;
            if (calibPadVol > 0f && !calibPad.isPlaying) calibPad.Play();
            else if (calibPadVol <= 0f && calibPad.isPlaying) calibPad.Stop();
        }
        System.Collections.IEnumerator LoadPad()
        {
            string root = System.IO.Directory.GetParent(Application.dataPath).FullName;
            string abs = System.IO.Path.Combine(root, PadRel.Replace('/', System.IO.Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(abs)) { Debug.LogWarning("[Output] 보정 바탕 소리 파일 없음: " + abs); yield break; }
            using var req = UnityWebRequestMultimedia.GetAudioClip("file:///" + abs.Replace('\\', '/'), AudioType.WAV);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) { Debug.LogWarning("[Output] 보정 바탕 소리 못 읽음: " + req.error); yield break; }
            calibPad = gameObject.AddComponent<AudioSource>();
            calibPad.clip = DownloadHandlerAudioClip.GetContent(req); calibPad.loop = true; calibPad.playOnAwake = false; calibPad.spatialBlend = 0f; calibPad.volume = 0f;
            Debug.Log("[Output] 보정 바탕 소리 준비");
        }

        void Update()
        {
            KeepWallSize();
            try { UpdateCalibrationPad(); } catch (System.Exception e) { Debug.LogWarning("[Output] 보정 바탕 소리: " + e.Message); }
            var k = Keyboard.current;
            if (k == null) return;
            if (k.gKey.wasPressedThisFrame) SetGrid(!GridVisible);
            if (k.mKey.wasPressedThisFrame) Cursor.visible = !Cursor.visible;
            if (GridVisible && gridTex && (gridTex.width != Screen.width || gridTex.height != Screen.height)) DrawGrid();
        }

        public void SetGrid(bool on)
        {
            gridOn = on;
            if (on) DrawGrid();
        }

        /// IMGUI로 그림: 보정 화면이 OnGUI로 그려져 uGUI 캔버스를 덮으므로, 격자는 그보다 앞(depth 가장 작게)에 둔다
        void OnGUI()
        {
            GUI.depth = -10000;     // 모든 이벤트에서 정해야 순서에 반영됨 (Repaint에서만 정하면 무시됨)
            if (!gridOn || !gridTex || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), gridTex, ScaleMode.StretchToFill, false);
        }

        /// 전시용 격자에서 빨간 선은 상하 경계, 노란 선은 하단 영상의 양쪽 끝이다.
        void DrawGrid()
        {
            int w = Mathf.Max(2, Screen.width), h = Mathf.Max(2, Screen.height);
            float sy = h / (float)WallHeight;
            bool one = SingleProjector;
            int by = one ? h/2 : Mathf.RoundToInt(boundaryY * sy), ov = one ? 0 : Mathf.RoundToInt(overlap * sy);
            int side = one ? Mathf.RoundToInt(w*FilmInset) : 0;
            if (gridTex) Destroy(gridTex);
            gridTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[w * h];
            var upperTint = new Color32(0, 28, 48, 255);
            var lowerTint = new Color32(36, 20, 0, 255);
            for (int y = 0; y < h; y++)
            {
                var row = y >= by ? upperTint : lowerTint;
                if (Mathf.Abs(y - by) <= ov) row = new Color32(70, 64, 0, 255);
                for (int x = 0; x < w; x++) px[y * w + x] =
                    y<by && (x<side || x>=w-side) ? new Color32(8,8,8,255) : row;
            }
            void Put(int x, int y, Color32 c) { if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; }
            void HLine(int y, int t, Color32 c) { for (int d = 0; d < t; d++) for (int x = 0; x < w; x++) Put(x, y + d - t / 2, c); }
            void VLine(int x, int t, Color32 c) { for (int d = 0; d < t; d++) for (int y = 0; y < h; y++) Put(x + d - t / 2, y, c); }
            var gray = new Color32(110, 110, 110, 255);
            int step = Mathf.Max(8, Mathf.RoundToInt(gridStep * sy));
            for (int x = 0; x <= w; x += step) VLine(x, 1, gray);
            for (int y = 0; y <= h; y += step) HLine(y, 1, gray);
            var white = new Color32(255, 255, 255, 255);
            VLine(w / 2, 3, white);
            HLine(by + (h - by) / 2, 3, white);     // 위 화면 가운데
            HLine(by / 2, 3, white);                // 아래 화면 가운데
            var yellow = new Color32(255, 220, 0, 255);
            if (one)
            {
                for(int y=0;y<by;y++) { Put(side,y,yellow); Put(w-side-1,y,yellow); }
            }
            else { HLine(by + ov, 2, yellow); HLine(by - ov, 2, yellow); }
            HLine(by, 5, new Color32(255, 40, 40, 255));
            // 12/16 바깥 테두리 (현장에서 스크린 가장자리 · 프로젝터 줌 맞추기)
            var edge = new Color32(255, 0, 255, 255);
            HLine(1, 3, edge); HLine(h - 2, 3, edge); VLine(1, 3, edge); VLine(w - 2, 3, edge);
            var green = new Color32(0, 255, 90, 255);
            int arm = Mathf.RoundToInt(160 * sy);
            for (int d = 0; d < 6; d++)
                for (int i = 0; i < arm; i++)
                {
                    Put(i, d, green); Put(d, i, green);
                    Put(w - 1 - i, d, green); Put(w - 1 - d, i, green);
                    Put(i, h - 1 - d, green); Put(d, h - 1 - i, green);
                    Put(w - 1 - i, h - 1 - d, green); Put(w - 1 - d, h - 1 - i, green);
                }
            // 원: 위 · 아래 화면 가운데에 지름 = 칸 4개 (워프가 찌그러졌는지 보기)
            void Circle(int cx, int cy, int r, Color32 c)
            {
                for (int a = 0; a < 2000; a++)
                {
                    float t = a / 2000f * Mathf.PI * 2f;
                    for (int d = -1; d <= 1; d++) Put(cx + Mathf.RoundToInt((r + d) * Mathf.Cos(t)), cy + Mathf.RoundToInt((r + d) * Mathf.Sin(t)), c);
                }
            }
            Circle(w / 2, by + (h - by) / 2, step * 2, white);
            Circle(w / 2, by / 2, step * 2, white);
            gridTex.SetPixels32(px);
            gridTex.Apply(false);
        }
    }
}
