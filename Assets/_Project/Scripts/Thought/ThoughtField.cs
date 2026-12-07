using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ADHD.Flow;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// 위 화면 입자 미디어아트 (설계: Docs/THOUGHT_SCREEN_DESIGN.md v2).
/// 입자 무리 하나가 먼지 → 노이즈 타이포(3구역) → 연상의 파편 → 꼬리 생각 → 아래 화면으로 떨어짐을 끊김 없이 오간다.
/// 형태는 텍스처(글자를 구운 것 / 파편 이미지 · 영상)의 밝은 픽셀에서 목표점을 계속 다시 뽑아 만든다 → 굳지 않음.
/// 연출 값은 인스펙터에서 조정 (지우가 직접 맞출 수 있게).
public class ThoughtField : ThoughtView
{
    [SerializeField] RectTransform area;
    [SerializeField] GazeSource gaze;
    [SerializeField] ComputeShader compute;
    [SerializeField] Shader particleShader;
    [SerializeField] Shader inkShader;
    [SerializeField] TextAsset fragmentsJson;
    [Tooltip("화면용 짧은 문구 (원문 → 제안). 비우거나 끄면 원문 그대로")]
    [SerializeField] TextAsset screenTextJson;
    [SerializeField] bool useScreenText = true;

    [Header("입자")]
    [SerializeField] int particleCount = 120000;
    [Tooltip("입자 크기 (화면 높이 9 기준)")]
    [SerializeField] float particleSize = 0.021f;
    [SerializeField] Color particleColor = new(0.96f, 0.95f, 0.92f, 1f);
    [SerializeField] Color warmColor = new(0.95f, 0.65f, 0.35f, 1f);
    [Range(0f, 1f)] [SerializeField] float dustAlpha = 0.6f;
    [Tooltip("먼지 중 눈에 보이는 비율. 낮을수록 검은 바탕에 성긴 먼지")]
    [Range(0.01f, 1f)] [SerializeField] float dustVisible = 0.1f;
    [SerializeField] float depthRange = 4f;

    [Header("글자")]
    [Tooltip("글자에 붙는 입자 비율. 낮출수록 성기고 흩어져 보임")]
    [Range(0.3f, 1f)] [SerializeField] float textForm = 0.82f;
    [Tooltip("목표점을 다시 뽑는 간격(초). 짧을수록 글자가 살아 움직임")]
    [SerializeField] float textRetarget = 2.8f;
    [Tooltip("생각 하나를 이루는 입자 비율 (전체 입자 중). 낮을수록 점 사이 빈틈이 보임")]
    [Range(0.02f, 0.2f)] [SerializeField] float textShare = 0.09f;
    [Tooltip("글자 · 파편을 이루는 입자의 크기 배율")]
    [Range(0.2f, 1.5f)] [SerializeField] float formSize = 0.55f;
    [Tooltip("글자 · 파편을 이루는 입자의 밝기 배율")]
    [Range(0.5f, 4f)] [SerializeField] float formGain = 2.2f;
    [Tooltip("생각이 3개보다 많을 때 구역마다 다음 생각으로 바뀌는 간격(초)")]
    [SerializeField] float rotateSeconds = 4.5f;
    [Tooltip("글자 덩어리가 제자리에서 떠다니는 폭 (가로, 세로)")]
    [SerializeField] Vector2 drift = new(0.38f, 0.5f);
    [SerializeField] float driftSpeed = 0.09f;
    [Tooltip("글자 · 파편을 이루는 입자가 제자리 주변을 떠다니는 폭: 대부분(최소) ~ 일부(최대). 크게 하면 파편처럼 흩어져 보임")]
    [SerializeField] Vector2 disperse = new(0.035f, 0.55f);

    [Header("먹물 (챕터 처음)")]
    [SerializeField] Color paperColor = new(0.914f, 0.894f, 0.855f, 1f);
    [SerializeField] Color inkColor = new(0.043f, 0.051f, 0.078f, 1f);
    [SerializeField] float paperFadeSeconds = 0.7f;
    [SerializeField] Vector2 dropInterval = new(0.2f, 0.6f);
    [SerializeField] float bloomSeconds = 2.4f;

    [Header("응시")]
    [Tooltip("생각이 맺히는 동안 선택을 잠그는 시간(초): 챕터 처음 / 꼬리 생각")]
    [SerializeField] float readLockSeconds = 4f;
    [SerializeField] float tailLockSeconds = 2f;
    [Tooltip("이만큼 누적해서 바라보면 선택 (초)")]
    [SerializeField] float dwellSeconds = 3f;
    [Tooltip("다른 곳을 볼 때 줄어드는 속도 (초당)")]
    [SerializeField] float dwellDecay = 0.5f;
    [SerializeField] float haloRadius = 1.3f;
    [SerializeField] float haloPush = 9f;

    [Header("연상의 파편")]
    [Tooltip("형태가 맺히는 정도. 다 맺히지 않는 것이 의도 (0.6~0.7)")]
    [Range(0.3f, 1f)] [SerializeField] float fragmentForm = 0.65f;
    [Tooltip("파편 높이 (위 화면 높이에 대한 비율)")]
    [Range(0.2f, 0.6f)] [SerializeField] float fragmentHeight = 0.36f;
    [Tooltip("파편에서 초당 떨어져 나가는 입자 비율")]
    [SerializeField] float fragmentShed = 0.07f;
    [Tooltip("파편을 이루는 입자 비율 (전체 입자 중)")]
    [Range(0.05f, 0.5f)] [SerializeField] float fragmentShare = 0.1f;

    [Header("떨어짐")]
    [SerializeField] float fallSeconds = 1.35f;

    const float H = 9f;
    float W = 16f;
    static readonly Vector3 Origin = new(1000, 0, 0);
    static readonly Vector3 BakeOrigin = new(2000, 0, 0);
    static readonly float[] ZoneY = { 5.5f, 3.9f, 5.0f };   // 구역마다 높이를 달리해 군데군데 놓인 느낌

    bool ready;
    float t;
    ComputeBuffer buffer;
    int kInit, kStep, kReassign;
    Material particleMat, inkMat;
    MaterialPropertyBlock mpb;
    Camera stageCam, bakeCam;
    Text bakeText, hint;
    RenderTexture stageRT, fragA, fragB, fragVideo;
    readonly RenderTexture[] slotRT = new RenderTexture[3];
    VideoPlayer video;
    readonly Vector4[] slotRect = new Vector4[4], slotParam = new Vector4[4], slotMorph = new Vector4[4];
    readonly Vector4[] slotHome = new Vector4[4];
    readonly float[] slotScale = { 1f, 1f, 1f, 1f };
    readonly Vector4[] drops = new Vector4[16];
    int dropCount;
    float inkFull = 1f;
    Vector4 blobOn, attract = new(-1, 0, 0, 0);
    Vector4 flow = new(0.5f, 0.35f, 0.02f, 0.9f);
    float tint, shed;
    Vector2 fragCenter, lastChosenCenter;
    Texture fragTexA;
    int forced = -1;
    Coroutine fragRoutine;
    JObject fragments, screenText, screenByInitial;
    string contextInitial;

    /// 노이즈 글자는 읽기 느려서 화면에는 짧은 문구를 띄움 (THOUGHT_TEXT_REVIEW의 제안, 팀 확정 전)
    /// 먼저 "이 초기 생각 아래에서는 이렇게"(by_initial)를 찾고, 없으면 기본 화면용 문구, 그것도 없으면 원문.
    string Disp(string original)
    {
        if (!useScreenText || original == null) return original;
        if (contextInitial != null && screenByInitial?[contextInitial] is JObject per && per[original] != null) return (string)per[original];
        return screenText != null && screenText[original] != null ? (string)screenText[original] : original;
    }

    public override void SetContext(string initialThought) => contextInitial = initialThought;
    public override string Display(string original) { Ensure(); return Disp(original); }

    void Start() => Ensure();

    void Ensure()
    {
        if (ready) return;
        ready = true;
        if (area == null) area = (RectTransform)transform;
        Canvas.ForceUpdateCanvases();
        var r = area.rect;
        W = r.height > 1f ? Mathf.Clamp(H * r.width / r.height, 9f, 40f) : 16f;
        fragments = fragmentsJson != null ? (JObject)JObject.Parse(fragmentsJson.text)["fragments"] : new JObject();
        var st = screenTextJson != null ? JObject.Parse(screenTextJson.text) : null;
        screenText = st?["screen"] as JObject;
        screenByInitial = st?["by_initial"] as JObject;

        var root = new GameObject("ThoughtStage").transform;
        root.position = Origin;
        // 무대 카메라 → 렌더 텍스처 → 위 화면 영역의 RawImage
        stageRT = new RenderTexture(Mathf.Min(3840, Mathf.RoundToInt(1080 * W / H)), 1080, 0, RenderTextureFormat.ARGB32) { name = "ThoughtStageRT" };
        var camGo = new GameObject("StageCamera", typeof(Camera));
        camGo.transform.SetParent(root, false); camGo.transform.localPosition = new Vector3(W / 2, H / 2, -10);
        stageCam = camGo.GetComponent<Camera>();
        stageCam.orthographic = true; stageCam.orthographicSize = H / 2; stageCam.clearFlags = CameraClearFlags.SolidColor;
        stageCam.backgroundColor = inkColor; stageCam.targetTexture = stageRT; stageCam.nearClipPlane = 0.1f; stageCam.farClipPlane = 50f;
        var view = UiKit.Rect("Field", area, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
        view.texture = stageRT; view.raycastTarget = false;
        hint = UiKit.Label("Hint", UiKit.Rect("HintBox", area, new Vector2(0.02f, 0.9f), new Vector2(0.98f, 0.99f)),
                           22, TextAnchor.UpperCenter, new Color(0.6f, 0.6f, 0.62f, 0.7f));

        // 바탕 (종이 · 먹물)
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "InkBackground"; quad.transform.SetParent(root, false);
        quad.transform.localPosition = new Vector3(W / 2, H / 2, 5); quad.transform.localScale = new Vector3(W, H, 1);
        inkMat = new Material(inkShader);
        quad.GetComponent<MeshRenderer>().sharedMaterial = inkMat;

        // 글자 굽기: 떨어진 곳의 월드 캔버스를 카메라로 텍스처에 찍음
        var bakeRoot = new GameObject("ThoughtTextBake").transform; bakeRoot.position = BakeOrigin;
        var bc = new GameObject("BakeCamera", typeof(Camera)); bc.transform.SetParent(bakeRoot, false); bc.transform.localPosition = new Vector3(0, 0, -5);
        bakeCam = bc.GetComponent<Camera>(); bakeCam.orthographic = true; bakeCam.clearFlags = CameraClearFlags.SolidColor;
        bakeCam.backgroundColor = Color.black; bakeCam.enabled = false; bakeCam.nearClipPlane = 0.1f; bakeCam.farClipPlane = 20f;
        var cv = new GameObject("BakeCanvas", typeof(Canvas)); cv.transform.SetParent(bakeRoot, false);
        cv.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var crt = (RectTransform)cv.transform; crt.sizeDelta = new Vector2(512, 256); crt.localScale = Vector3.one * 0.02f;
        var box = UiKit.Rect("Pad", crt, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
        bakeText = UiKit.Label("Text", box, 72, TextAnchor.MiddleCenter, Color.white);
        bakeText.fontStyle = FontStyle.Bold; bakeText.lineSpacing = 0.95f;
        bakeText.horizontalOverflow = HorizontalWrapMode.Overflow; bakeText.verticalOverflow = VerticalWrapMode.Overflow;   // 줄바꿈과 크기는 Bake가 정함

        for (int i = 0; i < 3; i++) slotRT[i] = NewMaskRT(1024, 512, "ThoughtSlot" + i);
        fragA = NewMaskRT(960, 540, "FragmentA"); fragB = NewMaskRT(960, 540, "FragmentB"); fragVideo = NewMaskRT(960, 540, "FragmentVideo");
        video = root.gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false; video.renderMode = VideoRenderMode.RenderTexture; video.targetTexture = fragVideo;
        video.audioOutputMode = VideoAudioOutputMode.None; video.isLooping = false; video.source = VideoSource.Url;
        fragTexA = fragA;

        float zw = W / 3f, sw = Mathf.Min(zw * 0.98f, 6.4f), sh = sw * 0.5f;
        for (int z = 0; z < 3; z++) slotRect[z] = slotHome[z] = new Vector4(zw * (z + 0.5f) - sw / 2, ZoneY[z] - sh / 2, sw, sh);
        for (int z = 0; z < 3; z++) slotParam[z] = new Vector4(textForm, 0, textRetarget, 0);

        kInit = compute.FindKernel("Init"); kStep = compute.FindKernel("Step"); kReassign = compute.FindKernel("Reassign");
        buffer = new ComputeBuffer(particleCount, sizeof(float) * 16);
        compute.SetInt("_Count", particleCount);
        compute.SetVector("_World", new Vector4(W, H, depthRange, 0f));
        compute.SetBuffer(kInit, "_P", buffer);
        compute.Dispatch(kInit, Groups, 1, 1);
        particleMat = new Material(particleShader);
        mpb = new MaterialPropertyBlock();
    }

    static RenderTexture NewMaskRT(int w, int h, string name)
    {
        var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = name, useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Clamp };
        rt.Create();
        var prev = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, Color.black); RenderTexture.active = prev;
        return rt;
    }

    int Groups => Mathf.CeilToInt(particleCount / 256f);

    void OnDestroy()
    {
        buffer?.Release();
        foreach (var rt in new[] { stageRT, fragA, fragB, fragVideo }.Concat(slotRT)) if (rt != null) rt.Release();
    }

    // ───────── 매 프레임: 입자 계산과 그리기 ─────────

    void Update()
    {
        if (!ready) return;
        float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
        t += dt;
        bool looking = gaze != null && gaze.IsLookingUp;
        Vector2 g = gaze != null ? gaze.Point01 : new Vector2(0.5f, 0.5f);
        var gw = new Vector2(g.x * W, g.y * H);

        for (int z = 0; z < 4; z++)
        {   // 떠 있는 느낌: 구역마다 제자리 주변을 느리게 떠다님 (고정된 자리에 박혀 있지 않게)
            var h = slotHome[z]; float k = slotScale[z];
            float dx = (Mathf.PerlinNoise(t * driftSpeed + z * 17.3f, 3.1f) - 0.5f) * 2f * drift.x;
            float dy = (Mathf.PerlinNoise(5.7f, t * driftSpeed * 1.3f + z * 9.1f) - 0.5f) * 2f * drift.y;
            slotRect[z] = new Vector4(h.x + dx - h.z * (k - 1) / 2, h.y + dy - h.w * (k - 1) / 2, h.z * k, h.w * k);
        }
        compute.SetFloat("_T", t); compute.SetFloat("_Dt", dt);
        compute.SetVector("_Disp", new Vector4(disperse.x, disperse.y, 0, 0));
        compute.SetVectorArray("_SlotRect", slotRect); compute.SetVectorArray("_SlotParam", slotParam); compute.SetVectorArray("_SlotMorph", slotMorph);
        compute.SetVector("_Gaze", new Vector4(gw.x, gw.y, haloRadius, looking ? haloPush : 0f));
        compute.SetVector("_Attract", attract);
        compute.SetVector("_Flow", flow);
        compute.SetVector("_Dust", new Vector4(dustAlpha, dustVisible, 0, 0));
        compute.SetFloat("_Shed", shed);
        compute.SetTexture(kStep, "_T0", slotRT[0]); compute.SetTexture(kStep, "_T1", slotRT[1]); compute.SetTexture(kStep, "_T2", slotRT[2]);
        compute.SetTexture(kStep, "_T3", fragTexA); compute.SetTexture(kStep, "_T4", fragB);
        compute.SetBuffer(kStep, "_P", buffer);
        compute.Dispatch(kStep, Groups, 1, 1);

        inkMat.SetColor("_Paper", paperColor); inkMat.SetColor("_Ink", inkColor);
        inkMat.SetVector("_WorldSize", new Vector4(W, H, 0, 0));
        inkMat.SetVectorArray("_Drops", drops); inkMat.SetInt("_DropCount", dropCount);
        inkMat.SetFloat("_InkT", t); inkMat.SetFloat("_InkFull", inkFull);
        inkMat.SetVectorArray("_BlobRect", new[] { slotRect[0], slotRect[1], slotRect[2] }); inkMat.SetVector("_BlobOn", blobOn);
        inkMat.SetTexture("_B0", slotRT[0]); inkMat.SetTexture("_B1", slotRT[1]); inkMat.SetTexture("_B2", slotRT[2]);
        inkMat.SetVector("_Halo", new Vector4(gw.x, gw.y, haloRadius * 1.6f, looking ? 0.035f : 0f));

        mpb.SetBuffer("_P", buffer);
        mpb.SetVector("_Origin", Origin);
        mpb.SetColor("_Color", particleColor);
        mpb.SetFloat("_Size", particleSize);
        mpb.SetFloat("_DepthRange", depthRange);
        mpb.SetFloat("_FormSize", formSize);
        mpb.SetFloat("_FormGain", formGain);
        mpb.SetVector("_Tint", new Vector4(warmColor.r, warmColor.g, warmColor.b, tint));
        var rp = new RenderParams(particleMat)
        {
            camera = stageCam, matProps = mpb,
            worldBounds = new Bounds(Origin + new Vector3(W / 2, H / 2, 0), new Vector3(W * 3, H * 3, 60)),
        };
        Graphics.RenderPrimitives(rp, MeshTopology.Triangles, 6, particleCount);
    }

    void Reassign(int from, int to, float h1Min, float h1Max, Vector2 focus, float delay, float perDist, float jitter, float burst)
    {
        compute.SetFloat("_T", t);
        compute.SetInt("_From", from); compute.SetInt("_To", to);
        compute.SetVector("_H", new Vector4(h1Min, h1Max, 0f, 1.01f));
        compute.SetVector("_Focus", new Vector4(focus.x, focus.y, delay, perDist));
        compute.SetVector("_Re2", new Vector4(jitter, burst, 0, 0));
        compute.SetBuffer(kReassign, "_P", buffer);
        compute.Dispatch(kReassign, Groups, 1, 1);
    }

    void Bake(string text, RenderTexture rt)
    {
        // 글자 크기는 작게, 6px 단계로만 쓴다. 자동 맞춤(best fit)으로 큰 글자를 문구마다 다른 크기로 구우면
        // 동적 글꼴 텍스처가 가득 차 두 번째 문구부터 글자가 만들어지지 않음 (11/26에 겪음).
        string s = Disp(text ?? "").Replace(" / ", "\n");
        if (!s.Contains("\n") && s.Length > 10) s = WrapText(s, Mathf.CeilToInt(Mathf.Sqrt(s.Length * 2.4f)));
        var lines = s.Split('\n');
        if (bakeText.font == null) bakeText.font = UiKit.KoreanFont;
        var box = ((RectTransform)bakeText.transform).rect;
        float size = Mathf.Min(box.height / (lines.Length * 1.2f), box.width / (Mathf.Max(1, lines.Max(l => l.Length)) * 0.98f));
        bakeText.fontSize = Mathf.Clamp(Mathf.FloorToInt(size / 6f) * 6, 18, 96);
        bakeText.text = s;
        Canvas.ForceUpdateCanvases();
        if (s.Trim().Length > 0 && bakeText.cachedTextGenerator.vertexCount == 0)
        {   // 글꼴 텍스처가 방금 다시 만들어진 경우: 한 번 더
            bakeText.font.RequestCharactersInTexture(s, bakeText.fontSize, bakeText.fontStyle);
            bakeText.SetAllDirty(); Canvas.ForceUpdateCanvases();
            if (bakeText.cachedTextGenerator.vertexCount == 0) Debug.LogWarning($"[ThoughtField] 글자를 굽지 못함: {s}");
        }
        float aspect = (float)rt.width / rt.height;
        bakeCam.orthographicSize = Mathf.Max(5.12f / 2f, 10.24f / aspect / 2f);
        bakeCam.targetTexture = rt;
        bakeCam.Render();
        bakeCam.targetTexture = null;
    }

    /// 띄어쓰기에서 끊어 한 줄이 perLine 글자 안팎이 되게 (화면용 문구가 없는 긴 원문용)
    static string WrapText(string s, int perLine)
    {
        var sb = new System.Text.StringBuilder(); int n = 0;
        foreach (var word in s.Split(' '))
        {
            if (n > 0 && n + 1 + word.Length > perLine) { sb.Append('\n'); n = 0; }
            else if (n > 0) { sb.Append(' '); n++; }
            sb.Append(word); n += word.Length;
        }
        return sb.ToString();
    }

    Vector2 Center(int slot) => new(slotRect[slot].x + slotRect[slot].z / 2, slotRect[slot].y + slotRect[slot].w / 2);

    // ───────── FlowRunner가 부르는 것 ─────────

    string baseHint = "";
    public override void SetHint(string s) { Ensure(); baseHint = s ?? ""; hint.text = baseHint; }
    public override void ForcePick(int optionIndex) => forced = optionIndex;

    public override void SetMood(string scene)
    {
        Ensure();
        bool camp = scene == "camp";
        flow = camp ? new Vector4(0.22f, 0.28f, 0.1f, 0.8f) : new Vector4(0.5f, 0.4f, 0.02f, 0.9f);   // 캠핑: 느리게 위로 / 마트: 빠르고 촘촘
        tint = camp ? 0.12f : 0f;                                                                      // 캠핑: 불티 색 입자
    }

    public override void ResetView()
    {
        Ensure();
        StopAllCoroutines(); fragRoutine = null; flowRoutine = null;
        Reassign(-2, -1, 0f, 1.01f, new Vector2(W / 2, H / 2), 0, 0, 0, 0.5f);
        Reassign(9, -1, 0f, 1.01f, new Vector2(W / 2, H / 2), 0, 0, 0, 0f);
        inkFull = 1f; dropCount = 0; blobOn = Vector4.zero; attract = new Vector4(-1, 0, 0, 0); shed = 0f; forced = -1;
        for (int z = 0; z < 3; z++) slotParam[z].w = 0;
        if (video.isPlaying) video.Stop();
    }

    public override IEnumerator Choose(IList<string> options, Action<int> onChosen, ChooseMode mode)
    {
        Ensure();
        forced = -1;
        var pools = new[] { new List<int>(), new List<int>(), new List<int>() };
        int[] zones = options.Count switch { 1 => new[] { 1 }, 2 => new[] { 0, 2 }, _ => new[] { 0, 1, 2 } };
        if (options.Count <= 3) for (int i = 0; i < options.Count; i++) pools[zones[i]].Add(i);
        else for (int i = 0; i < options.Count; i++) pools[i % 3].Add(i);   // 구역마다 차례로 뜰 생각들
        var cur = new int[3]; var dwell = new float[3];
        var rot = new[] { 0f, rotateSeconds / 3f, rotateSeconds * 2f / 3f };
        var order = zones.OrderBy(_ => UnityEngine.Random.value).ToArray();
        for (int z = 0; z < 3; z++) { slotParam[z] = new Vector4(textForm, 0, textRetarget, 0); Bake("", slotRT[z]); }
        float started = t, lockFor;

        // 파편이 풀려 꼬리 생각으로: 파편 입자와 끌려와 있던 먼지를 놓아줌
        if (flowRoutine != null) { StopCoroutine(flowRoutine); flowRoutine = null; Reassign(FlowSlot, -1, 0f, 1.01f, Center(FlowSlot), 0, 0, 0, 0.6f); }   // 아직 떠 있는 흐르는 생각은 먼지로
        if (fragRoutine != null) { StopCoroutine(fragRoutine); fragRoutine = null; }
        attract = new Vector4(-1, 0, 0, 0); shed = 0f;

        if (mode == ChooseMode.Paper)
        {
            lockFor = readLockSeconds;
            Reassign(3, -1, 0f, 1.01f, new Vector2(W / 2, H / 2), 0, 0, 0, 0.5f);
            // 검은 화면 → 종이색. 생각이 하나둘 맺히고(검은 덩어리가 감쌈), 생각마다 먹물 방울이 떨어져 번짐
            dropCount = 0;
            for (float u = 0; u < 1f; u += Time.deltaTime / paperFadeSeconds) { inkFull = 1f - Mathf.SmoothStep(0, 1, u); yield return null; }
            inkFull = 0f;
            foreach (int z in order)
            {
                Bake(options[pools[z][0]], slotRT[z]);
                Reassign(-2, z, z * textShare, (z + 1) * textShare, Center(z), 0f, 0.04f, 0.5f, 0f);
                StartCoroutine(Fade(v => blobOn[z] = v, 0f, 1f, 0.5f));
                yield return Wait(UnityEngine.Random.Range(dropInterval.x, dropInterval.y));
            }
            yield return Wait(0.5f);
            foreach (int z in order)
            {
                var c = Center(z);
                drops[dropCount++] = new Vector4(c.x + UnityEngine.Random.Range(-0.4f, 0.4f), c.y + UnityEngine.Random.Range(-0.2f, 0.2f), t, Mathf.Max(W, H) * 1.1f);
                yield return Wait(UnityEngine.Random.Range(dropInterval.x, dropInterval.y));
            }
            StartCoroutine(FinishInk());
        }
        else
        {
            lockFor = tailLockSeconds;
            Vector2 from = fragCenter == Vector2.zero ? new Vector2(W / 2, H / 2) : fragCenter;
            foreach (int z in order)
            {   // 마지막 파편이 갈래로 풀리며 꼬리 생각 글자로
                Bake(options[pools[z][0]], slotRT[z]);
                Reassign(-2, z, z * textShare, (z + 1) * textShare, from, 0f, 0.07f, 0.35f, 1.2f);
                yield return Wait(UnityEngine.Random.Range(0.15f, 0.35f));
            }
            Reassign(3, -1, 0f, 1.01f, from, 0, 0, 0, 0.8f);   // 글자가 되지 않은 나머지 파편은 먼지로
        }

        int chosen = -1, cz = -1;
        while (chosen < 0)
        {
            float dt = Time.deltaTime;
            int gz = gaze != null && gaze.IsLookingUp ? gaze.Zone : -1;
            bool unlocked = t - started >= lockFor;
            for (int z = 0; z < 3; z++)
            {
                if (pools[z].Count == 0) continue;
                if (pools[z].Count > 1 && z != gz)
                {   // 구역의 다음 생각으로: 같은 입자가 새 글자로 다시 모임 (바라보는 동안은 멈춤)
                    rot[z] += dt;
                    if (rot[z] >= rotateSeconds)
                    {
                        rot[z] = 0; cur[z] = (cur[z] + 1) % pools[z].Count; Bake(options[pools[z][cur[z]]], slotRT[z]); dwell[z] = 0;
                        Reassign(z, z, 0f, 1.01f, Center(z), 0f, 0f, 0.7f, 0.6f);   // 앞 생각이 가루로 풀렸다가 다음 생각으로 다시 모임 (글자가 겹쳐 보이지 않게)
                    }
                }
                if (unlocked && z == gz) dwell[z] += dt; else dwell[z] = Mathf.Max(0, dwell[z] - dwellDecay * dt);   // 잠깐 다른 곳을 봐도 0으로 돌아가지 않음
                if (dwell[z] >= dwellSeconds && chosen < 0) { cz = z; chosen = pools[z][cur[z]]; }
            }
            if (forced >= 0)
            {
                for (int z = 0; z < 3 && chosen < 0; z++)
                {
                    int at = pools[z].IndexOf(forced);
                    if (at < 0) continue;
                    if (cur[z] != at) { cur[z] = at; Bake(options[forced], slotRT[z]); yield return Wait(0.8f); }
                    cz = z; chosen = forced;
                }
                forced = -1;
            }
            int best = 0; for (int z = 1; z < 3; z++) if (dwell[z] > dwell[best]) best = z;
            float p = Mathf.Clamp01(dwell[best] / dwellSeconds);
            for (int z = 0; z < 3; z++) slotParam[z].w = z == best ? p : -0.45f * p;   // 응시한 생각은 밝아지고 나머지는 물러남
            attract = p > 0.03f ? new Vector4(best, p * 0.35f, 0, 0) : new Vector4(-1, 0, 0, 0);   // 끌려오는 먼지의 양이 곧 진행 표시
            hint.text = unlocked ? baseHint : $"{baseHint}  (읽는 중 {Mathf.CeilToInt(lockFor - (t - started))})";
            yield return null;
        }

        // 한 번 숨 쉬듯 부풀었다가
        slotParam[cz].w = 1f; attract = new Vector4(-1, 0, 0, 0);
        for (float u = 0; u < 1f; u += Time.deltaTime / 0.3f) { slotScale[cz] = 1f + 0.1f * Mathf.Sin(u * Mathf.PI); yield return null; }
        slotScale[cz] = 1f;
        Vector2 cc = Center(cz); lastChosenCenter = cc;
        var others = zones.Where(z => z != cz).OrderBy(_ => UnityEngine.Random.value).ToArray();
        if (mode == ChooseMode.Tail)
        {   // 고른 꼬리 생각이 폭포처럼 쏟아져 경계에서 꺾여 흐름 → 아래 화면에 문장으로 내려앉음(FlowRunner)
            Reassign(cz, 9, 0f, 1.01f, cc, 0f, 0f, 0.55f, 0.5f);
            foreach (int z in others) { yield return Wait(UnityEngine.Random.Range(0.1f, 0.25f)); Reassign(z, -1, 0f, 1.01f, Center(z), 0, 0, 0, 1.0f); }
            yield return Wait(fallSeconds);
        }
        else
        {   // 고른 생각이 먼저 터지고, 나머지는 시간차로 풀림
            Reassign(cz, -1, 0f, 1.01f, cc, 0, 0, 0, 3.2f);
            foreach (int z in others) { yield return Wait(UnityEngine.Random.Range(0.1f, 0.5f)); Reassign(z, -1, 0f, 1.01f, Center(z), 0, 0, 0, 1.0f); }
        }
        for (int z = 0; z < 3; z++) slotParam[z].w = 0;
        onChosen(chosen);
    }

    IEnumerator FinishInk()
    {
        yield return Wait(bloomSeconds);
        inkFull = 1f; dropCount = 0; blobOn = Vector4.zero;
    }

    public override bool BeginFragments(string initialThought, float seconds)
    {
        Ensure();
        var entry = fragments.Properties().FirstOrDefault(p => initialThought.StartsWith(p.Name))?.Value as JObject;
        if (entry == null) return false;
        string id = (string)entry["id"];
        float fh = H * fragmentHeight, fw = fh * 16f / 9f;
        // 화면 가운데가 아니라 고른 생각이 있던 자리 근처에 작게
        float cx = Mathf.Clamp(lastChosenCenter == Vector2.zero ? W / 2 : lastChosenCenter.x, fw / 2 + 0.3f, W - fw / 2 - 0.3f);
        fragCenter = new Vector2(cx, H * 0.52f);
        slotRect[3] = slotHome[3] = new Vector4(fragCenter.x - fw / 2, fragCenter.y - fh / 2, fw, fh);
        slotParam[3] = new Vector4(fragmentForm, t + 0.7f, 0.22f, 0.1f);
        slotMorph[3] = Vector4.zero;

        string dir = Path.Combine(ContiLibrary.RepoRoot, "Art", "ThoughtFragments");
        string mp4 = Latest(dir, id + "_AB_v*.mp4"), pa = Latest(dir, id + "_A_v*.png"), pb = Latest(dir, id + "_B_v*.png");
        bool morph = true;
        if (mp4 != null)
        {   // A → B로 변하는 영상: 입자가 매 프레임 영상의 밝은 곳을 따라감
            morph = false; fragTexA = fragVideo;
            video.Stop(); video.url = mp4;
            video.prepareCompleted -= OnPrepared; video.prepareCompleted += OnPrepared;
            videoSeconds = Mathf.Max(0.5f, seconds - 0.7f);
            video.Prepare();
        }
        else if (pa != null && pb != null) { fragTexA = fragA; LoadInto(pa, fragA); LoadInto(pb, fragB); }
        else { fragTexA = fragA; Bake((string)entry["a"], fragA); Bake((string)entry["b"], fragB); }   // 소스가 아직 없으면 글자로 대신

        Reassign(-2, 3, 0f, fragmentShare, lastChosenCenter == Vector2.zero ? fragCenter : lastChosenCenter, 0.25f, 0.05f, 0.4f, 0f);
        attract = new Vector4(3, 0.12f, 0, 0);   // 떨어져 나간 만큼 먼지에서 새 입자가 들어와 채움
        shed = fragmentShed;
        if (fragRoutine != null) StopCoroutine(fragRoutine);
        fragRoutine = StartCoroutine(MorphFragment(seconds, morph));
        return true;
    }

    /// 흐르는 생각: 가운데 글자 구역(1)에 고르기 화면과 같은 방식으로 글자가 잠깐 맺혔다가 먼지로 흩어짐.
    /// 결과 영상 도중에만 부른다 (그때는 고르는 생각이 떠 있지 않아 구역이 비어 있음)
    public override void Flow(string text, float seconds)
    {
        Ensure();
        if (flowRoutine != null) { StopCoroutine(flowRoutine); Reassign(FlowSlot, -1, 0f, 1.01f, Center(FlowSlot), 0, 0, 0, 0.6f); }
        slotParam[FlowSlot] = new Vector4(textForm, 0, textRetarget, 0);
        Bake(text, slotRT[FlowSlot]);
        Reassign(-2, FlowSlot, FlowSlot * textShare, (FlowSlot + 1) * textShare, Center(FlowSlot), 0f, 0.04f, 0.5f, 0f);
        flowRoutine = StartCoroutine(FlowOut(seconds));
    }

    const int FlowSlot = 1;
    Coroutine flowRoutine;

    IEnumerator FlowOut(float seconds)
    {
        yield return Wait(seconds);
        Reassign(FlowSlot, -1, 0f, 1.01f, Center(FlowSlot), 0, 0, 0, 1.0f);
        flowRoutine = null;
    }

    float videoSeconds;
    void OnPrepared(VideoPlayer vp)
    {
        vp.playbackSpeed = Mathf.Clamp((float)(vp.length / videoSeconds), 0.25f, 4f);   // 다가가는 컷 길이에 맞춤
        vp.Play();
    }

    IEnumerator MorphFragment(float seconds, bool morph)
    {
        // A가 다 맺히기 전에, A의 한 부분(위쪽: 김 · 연기 · 불티가 나는 쪽)에서부터 B로 번져 감
        var start = new Vector2(0.55f, 0.8f);   // 구역 안의 0~1 좌표
        float a = seconds * 0.4f, b = seconds * 0.9f;
        for (float u = 0; u < seconds; u += Time.deltaTime)
        {
            float x = morph ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, u)) : 0f;
            slotMorph[3] = new Vector4(x, start.x, start.y, morph ? 1f : 0f);
            yield return null;
        }
        fragRoutine = null;
    }

    static string Latest(string dir, string pattern) =>
        Directory.Exists(dir) ? Directory.GetFiles(dir, pattern).OrderBy(f => f).LastOrDefault() : null;

    static void LoadInto(string path, RenderTexture rt)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
        if (tex.LoadImage(File.ReadAllBytes(path))) Graphics.Blit(tex, rt);
        Destroy(tex);
    }

    IEnumerator Fade(Action<float> set, float from, float to, float seconds)
    {
        for (float u = 0; u < 1f; u += Time.deltaTime / seconds) { set(Mathf.Lerp(from, to, u)); yield return null; }
        set(to);
    }

    IEnumerator Wait(float seconds) { for (float u = 0; u < seconds; u += Time.deltaTime) yield return null; }
}
