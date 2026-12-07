using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 아래 화면(1인칭 영상 자리). 지금은 콘티의 시작 프레임 → 끝 프레임을 교차 페이드로 보여 준다.
    /// 영상이 나오면 PlayCut 안만 VideoPlayer로 바꾸면 된다 (FlowRunner는 그대로).
    public partial class LowerScreen : MonoBehaviour
    {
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

        [Header("생각 모드")]
        [Range(0f, 1f)] [SerializeField] float dimAlpha = 0.55f;
        [SerializeField] float dimFadeSeconds = 0.6f;

        [Header("개발용")]
        [SerializeField] bool showCutLabel = true;

        RawImage imgStart, imgEnd;
        Image dim;
        Text landed, label;
        RectTransform landRect;
        float dimTarget;

        /// 떨어진 생각이 내려앉는 자리 (위쪽 1/4). ThoughtScreen이 떨어뜨릴 목표로 씀
        public RectTransform LandTarget => landRect;
        public float FrameBlend => imgEnd.color.a;
        public float FrameScale => imgStart.rectTransform.localScale.x;
        public float Speed { get; set; } = 1f;
        public bool SkipRequested { get; set; }

        void Awake()
        {
            if (frame == null) frame = (RectTransform)transform;
            UiKit.Fill("Back", frame, new Color32(11, 13, 20, 255));
            imgStart = MakeRaw("Start"); imgEnd = MakeRaw("End");
            dim = UiKit.Fill("Dim", frame, new Color(0.02f, 0.03f, 0.06f, 0f));
            landRect = UiKit.Rect("Land", frame, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.98f));
            landed = UiKit.Label("LandText", landRect, 44, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.85f, 0f));
            label = UiKit.Label("CutLabel", UiKit.Rect("CutLabelBox", frame, new Vector2(0.01f, 0.01f), new Vector2(0.6f, 0.07f)),
                                22, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.6f));
        }

        RawImage MakeRaw(string n)
        {
            var rt = UiKit.Rect(n, frame, Vector2.zero, Vector2.one);
            var r = rt.gameObject.AddComponent<RawImage>(); r.raycastTarget = false; r.color = new Color(1, 1, 1, 0);
            return r;
        }

        void Update()
        {
            var c = dim.color;
            c.a = Mathf.MoveTowards(c.a, dimTarget, Time.deltaTime / Mathf.Max(0.01f, dimFadeSeconds) * dimAlpha);
            dim.color = c;
        }

        public void SetDim(bool on) => dimTarget = on ? dimAlpha : 0f;

        /// 컷의 끝 프레임에서 멈춘 화면 (허브, 꼬리 생각 고르기)
        public void Hold(string cutId)
        {
            restingOnEndFrame = true;
            imgStart.texture = ContiLibrary.Frame(cutId, true); imgStart.color = Color.white;
            imgEnd.color = new Color(1, 1, 1, 0);
            imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one * pushIn;
            SetLabel(cutId, "멈춤");
        }

        /// 지금 속도에서 이 컷이 재생되는 시간(초)
        public float CutSeconds(string cutId)
        {
            var info = ContiLibrary.Info(cutId);
            return (info.sec > 0 ? info.sec : defaultCutSeconds) / Mathf.Max(0.05f, Speed);
        }

        public IEnumerator PlayCut(string cutId)
        {
            restingOnEndFrame = false;
            var info = ContiLibrary.Info(cutId);
            float dur = (info.sec > 0 ? info.sec : defaultCutSeconds) / Mathf.Max(0.05f, Speed);
            imgStart.texture = ContiLibrary.Frame(cutId, false);
            imgEnd.texture = ContiLibrary.Frame(cutId, true);
            imgStart.color = Color.white; imgEnd.color = new Color(1, 1, 1, 0);
            SetLabel(cutId, info.title != "" ? info.title : info.note);
            SkipRequested = false;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (SkipRequested) break;
                float u = t / dur;
                float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(holdStart, 1f - holdEnd, u));
                imgEnd.color = new Color(1, 1, 1, a);
                float s = Mathf.Lerp(1f, pushIn, u);
                imgStart.rectTransform.localScale = imgEnd.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
            SkipRequested = false;
            // 끝 프레임으로 고정 (다음 컷의 시작이나 멈춤 화면과 이어짐)
            restingOnEndFrame = true;
            imgStart.texture = imgEnd.texture; imgStart.color = Color.white; imgEnd.color = new Color(1, 1, 1, 0);
        }

        public void Land(string text) { landed.text = text; StartCoroutine(FadeLand(1f, 0.25f)); }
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

        public void Clear()
        {
            shownCut = null;
            if (memoryCue) memoryCue.enabled = false;
            imgStart.color = imgEnd.color = new Color(1, 1, 1, 0);
            var c = landed.color; c.a = 0; landed.color = c;
            label.text = "";
        }

        void SetLabel(string id, string note)
        {
            shownCut=id;
            label.text=showCutLabel ? $"{id}  {note}" : "";
        }
    }
}
