using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 아래 화면 가장자리 (12/14 사용자): 사람 시야처럼 모서리 · 양옆이 둥글게 어두워지고, 위쪽 띠는 흐려지며 어두워져 위 화면과 자연스럽게 이어진다.
    /// 우리 쪽(아래 화면)에만 얹는다 — 위 화면은 팀원 담당. 셰이더 = Art/Shaders/Resources/LowerEdge.shader
    public partial class LowerScreen
    {
        [Header("가장자리 (12/14)")]
        [SerializeField] bool edgeOn = true;
        [Range(0f, 1f)] [SerializeField] float edgeVignette = 1f;
        [Tooltip("어두워지기 시작하는 거리 · 가장 어두운 거리 (가운데 0, 화면 모서리 약 1.3)")]
        [SerializeField] Vector2 edgeRange = new Vector2(0.62f, 1.12f);   // 12/15 2차: 가장자리에서 완전히 검게
        [Tooltip("세로 비율: 작을수록 위아래보다 양옆이 더 어두움")]
        [Range(0.3f, 1.5f)] [SerializeField] float edgeYScale = 1.05f;
        [Tooltip("위쪽 흐림 띠 높이 (화면 높이 비율)")]
        [Range(0f, 0.5f)] [SerializeField] float edgeTopBand = 0.22f;
        [Range(0f, 1f)] [SerializeField] float edgeTopDark = 1f;
        [Tooltip("가장자리 색 = 위 화면 바탕색 (경계선이 안 보이게)")] [SerializeField] Color edgeColor = new Color(0.02f, 0.012f, 0.01f, 1f);

        RawImage edgeImg; Material edgeMat; RenderTexture edgeA, edgeB;

        void BuildEdge()
        {
            var sh = Resources.Load<Shader>("LowerEdge");
            if (sh == null) return;
            edgeMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; owned.Add(edgeMat);
            edgeImg = UiKit.Rect("Edge", frame, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            edgeImg.raycastTarget = false; edgeImg.material = edgeMat;
            edgeA = new RenderTexture(320, 180, 0) { name = "EdgeA", filterMode = FilterMode.Bilinear };
            edgeB = new RenderTexture(160, 90, 0) { name = "EdgeB", filterMode = FilterMode.Bilinear };
            owned.Add(edgeA); owned.Add(edgeB);
            edgeImg.texture = edgeB;
        }

        void UpdateEdge()
        {
            if (edgeImg == null) return;
            edgeImg.enabled = edgeOn;
            if (!edgeOn) return;
            edgeMat.SetFloat("_Vig", edgeVignette); edgeMat.SetFloat("_Inner", edgeRange.x); edgeMat.SetFloat("_Outer", edgeRange.y);
            var fr = frame.rect; edgeMat.SetFloat("_Aspect", fr.height > 1f ? fr.width / fr.height : 16f / 9f);
            edgeMat.SetFloat("_YScale", edgeYScale); edgeMat.SetFloat("_TopBand", edgeTopBand); edgeMat.SetFloat("_TopDark", edgeTopDark);
            edgeMat.SetColor("_EdgeCol", edgeColor);
            edgeMat.SetFloat("_BlurOn", 0f);   // 12/15 2차: 흐린 띠를 없앰 (S1-3 11.7초 위쪽 하얀 흐림 — 어둡게 한 화면 위에 밝은 흐림이 얹혔음)
        }
    }
}
