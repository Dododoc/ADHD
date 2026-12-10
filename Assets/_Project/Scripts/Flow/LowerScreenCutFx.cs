using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 컷에 얹는 짧은 연출 (12/9). 영상 · 콘티 그림 어느 쪽이든 같은 자리 · 같은 비율 시각에 나온다.
    /// - 눈 깜빡임: 폰을 보다가 고개를 드는 컷(M3-2 · M4-2 계열) 앞부분에서 위아래 눈꺼풀이 한 번 닫혔다 열림
    /// - 암전: 계산이 끝나고 매장을 나가는 컷(K3-1b) 앞에서 화면이 잠깐 까매졌다가 열림 (계산한 시간을 건너뜀)
    /// - 가격 숫자: 장난감 섬 컷(M5-1) 끝부분에 블록 상자 가격 카드 위로 숫자를 얹음 (영상 · 그림에는 숫자 없음)
    public partial class LowerScreen
    {
        [Header("컷 연출 (12/9)")]
        [Tooltip("눈 깜빡임 켜기. 12/9 사용자 결정: 힉스필드 영상이 나올 때까지 끔 (지금은 깜빡임보다 화면이 끊긴 것처럼 보임). 다시 켤 때 고칠 것: 직선 띠 대신 가장자리가 둥글고 끝이 흐린 눈꺼풀, 감기는 조금 느리게 · 감은 채는 아주 짧게 · 뜨기는 더 느리게, 감기 직전 · 뜬 직후 살짝 흐림이나 어두워짐, 시점은 영상에서 고개를 드는 순간")]
        [SerializeField] bool blinkEnabled = false;
        [Tooltip("이 이름으로 시작하는 컷에서 눈을 한 번 깜빡인다 (폰을 보다 고개를 드는 컷)")]
        [SerializeField] string[] blinkCuts = { "M3-2", "M4-2" };
        [Tooltip("컷 길이에 대한 비율: 이 시각에 눈을 감기 시작한다")]
        [Range(0f, 0.9f)] [SerializeField] float blinkAt = 0.08f;
        [Tooltip("감기 · 감은 채 · 뜨기 (초)")]
        [SerializeField] Vector3 blinkSeconds = new Vector3(0.09f, 0.07f, 0.14f);
        [Tooltip("이 컷이 시작되기 전에 잠깐 암전 (계산을 마친 시간을 건너뜀)")]
        [SerializeField] string[] dipBeforeCuts = { "K3-1b" };
        [Tooltip("어두워지기 · 까만 채 · 밝아지기 (초)")]
        [SerializeField] Vector3 dipSeconds = new Vector3(0.25f, 0.35f, 0.4f);
        [Tooltip("가격 숫자를 얹는 컷")]
        [SerializeField] string priceCut = "M5-1";
        [SerializeField] string priceText = "129,000원";
        [Tooltip("컷 길이에 대한 비율: 이 시각부터 숫자가 나타난다. 카드는 걷는 동안 움직이다 98%쯤 멈추므로 멈춘 뒤에 띄움 (13.5초 컷 기준)")]
        [Range(0f, 1f)] [SerializeField] float priceFrom = 0.97f;
        [Tooltip("그림 안에서 숫자 자리 (왼쪽 아래 0,0 · 오른쪽 위 1,1 기준의 x, y, 너비, 높이). 끝 프레임의 카드(0.399, 0.305, 0.085×0.088, Blender 카메라 투영 12/9) 중 주황 띠(아래 30%)를 뺀 흰 부분. 영상이 들어오면 다시 맞춤")]
        [SerializeField] Rect priceCard = new Rect(0.399f, 0.3314f, 0.085f, 0.0616f);
        [SerializeField] Color priceColor = new Color32(40, 34, 30, 255);

        RectTransform lidTop, lidBottom;
        Image dipCover;
        Text priceLabel;
        Coroutine fxRoutine;
        bool dipped;

        void BuildCutFx()
        {
            var root = UiKit.Rect("CutFx", frame, Vector2.zero, Vector2.one);
            root.SetSiblingIndex(curtain.transform.GetSiblingIndex());      // 그림 · 영상 위, 자막 · 막 아래
            var priceBox = UiKit.Rect("PriceBox", root, priceCard.min, priceCard.max);
            priceLabel = UiKit.Label("Price", priceBox, 22, TextAnchor.MiddleCenter, priceColor);
            priceLabel.resizeTextForBestFit = true; priceLabel.resizeTextMinSize = 8; priceLabel.resizeTextMaxSize = 60;
            priceLabel.fontStyle = FontStyle.Bold; priceLabel.text = "";
            lidTop = Lid("LidTop", root, 1f); lidBottom = Lid("LidBottom", root, 0f);
            dipCover = UiKit.Fill("Dip", root, new Color(0, 0, 0, 0));
            dipCover.raycastTarget = false;
        }

        static RectTransform Lid(string n, Transform parent, float pivotY)
        {
            var rt = UiKit.Rect(n, parent, new Vector2(0, pivotY), new Vector2(1, pivotY));
            rt.pivot = new Vector2(0.5f, pivotY); rt.sizeDelta = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>(); img.color = Color.black; img.raycastTarget = false;
            return rt;
        }

        static bool Starts(string[] list, string cutId) => list != null && list.Any(p => !string.IsNullOrEmpty(p) && cutId.StartsWith(p));

        /// PlayOne 맨 앞: 앞 컷의 연출을 지우고, 이 컷 앞에 암전이 있으면 앞 화면 위로 어두워질 때까지 기다린다
        IEnumerator BeginCutFx(string cutId)
        {
            StopCutFx();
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
            if (dipCover == null) return;
            fxRoutine = StartCoroutine(CutFx(cutId));
        }

        IEnumerator CutFx(string cutId)
        {
            for (float w = 0; shownCut != cutId && w < 6f; w += Time.deltaTime) yield return null;      // 영상을 여는 동안은 기다림
            float dur = CutSeconds(cutId) / (HasVideo(cutId) ? 1f : Mathf.Max(0.1f, photoSpeed));
            float sp = Mathf.Max(1f, Speed);
            if (dipped)
            {
                dipped = false;
                for (float t = 0; t < dipSeconds.z; t += Time.deltaTime * sp) { SetDip(1f - t / dipSeconds.z); yield return null; }
                SetDip(0f);
            }
            bool blink = blinkEnabled && Starts(blinkCuts, cutId), price = cutId == priceCut && !string.IsNullOrEmpty(priceText);
            float elapsed = 0;
            if (blink)
            {
                for (; elapsed < dur * blinkAt; elapsed += Time.deltaTime) yield return null;
                float a = blinkSeconds.x / sp, b = blinkSeconds.y / sp, c = blinkSeconds.z / sp;
                for (float t = 0; t < a; t += Time.deltaTime) { SetLids(Mathf.SmoothStep(0, 1, t / a)); elapsed += Time.deltaTime; yield return null; }
                SetLids(1f);
                for (float t = 0; t < b; t += Time.deltaTime) { elapsed += Time.deltaTime; yield return null; }
                for (float t = 0; t < c; t += Time.deltaTime) { SetLids(1f - Mathf.SmoothStep(0, 1, t / c)); elapsed += Time.deltaTime; yield return null; }
                SetLids(0f);
            }
            if (price)
            {
                for (; elapsed < dur * priceFrom; elapsed += Time.deltaTime) yield return null;
                priceLabel.text = priceText;
                for (float t = 0; t < 0.4f; t += Time.deltaTime) { SetPrice(t / 0.4f); yield return null; }
                SetPrice(1f);
            }
            fxRoutine = null;
        }

        void SetDip(float a) => dipCover.color = new Color(0, 0, 0, Mathf.Clamp01(a));
        void SetLids(float closed)
        {
            float h = frame.rect.height * 0.5f * Mathf.Clamp01(closed);
            lidTop.sizeDelta = new Vector2(0, h); lidBottom.sizeDelta = new Vector2(0, h);
        }
        void SetPrice(float a) { var c = priceColor; c.a *= Mathf.Clamp01(a); priceLabel.color = c; }

        /// 다음 컷 · 지우기 때: 깜빡임 · 가격을 바로 없앰. 암전 중이면 다음 컷이 풀어 주므로 남겨 둠
        void StopCutFx()
        {
            if (fxRoutine != null) { StopCoroutine(fxRoutine); fxRoutine = null; }
            if (lidTop == null) return;
            SetLids(0f);
            if (priceLabel != null) priceLabel.text = "";
            if (!dipped) SetDip(0f);
        }
    }
}
