using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 일기장 손글씨 (12/14).
    /// - 시작 D-0: 일기장에서 멈춘 동안 이미 쓴 일기가 보임. 첫 줄 · 끝 줄은 또렷하고, 가운데 세 줄(마트 · 탄 고기 · 엔딩)은
    ///   잉크가 번진 듯 흐려 못 읽음 (관객이 아직 고르기 전). 카메라가 사진 쪽으로 다가가면 글씨도 종이에 붙어 같이 커짐.
    /// - 끝 D-0r(D-0 거꾸로): 사진에서 빠져나오는 동안 같은 모습(가운데는 겪은 경로의 문장이 번진 채) → 일기장에 멈추면
    ///   가운데 줄이 하나씩 초점이 맞듯 또렷해짐 → 질문 한 줄이 잉크처럼 번지며 적힘.
    /// - 줌 표: flow.json diary.zoom (Art/Video/A_1211/check/D-0_1214/zoom_track.json에서 build_flow가 넣음)
    public partial class LowerScreen
    {
        [Header("일기장 손글씨 (12/14)")]
        [SerializeField] string diaryClip = "D-0r", diaryIntroClip = "D-0";
        [SerializeField] Vector2 diaryPageMin = new Vector2(0.522f, 0.08f), diaryPageMax = new Vector2(0.832f, 0.668f);   // 오른쪽 면 안쪽 (멈춘 일기장 화면 비율, 아래가 0)
        [Tooltip("12/17 사용자: 고딕 같아서 손글씨로 · 크게 · 두껍게. 비우면 예전 Gaegu (diaryBold)")]
        [SerializeField] string diaryFontName = "DiaryFonts/GamjaFlower-Regular";
        [Tooltip("12/17: 40 → 48. 가장 긴 일기 + 질문이 쪽 안에 들어가는 최대 (50부터 넘침)")]
        [SerializeField] int diaryInkSize = 48;
        [SerializeField] float diaryLineSpacing = 1.2f;   // 12/17 사용자: 위에 몰려 답답함 → 줄 간격 넓힘 (가장 긴 일기 + 질문이 쪽 안에 드는 최대)
        [Tooltip("획 두께 더하기 (같은 색 테두리, 화소). 0이면 끔")]
        [SerializeField] float diaryThicken = 0.9f;
        [SerializeField] bool diaryBold = true;
        [Tooltip("12/17 질문 차례: 일기 줄이 흐려질 밝기 · 걸리는 초")]
        [SerializeField] Vector2 diaryLinesFade = new Vector2(0.22f, 0.8f);
        [Tooltip("12/17 질문 글자를 일기 줄보다 이만큼 크게")]
        [SerializeField] int diaryQuestionBigger = 6;
        [SerializeField] Color32 diaryInk = new Color32(52, 44, 60, 255);
        [Tooltip("번진 잉크: 겹쳐 그리는 장 수 · 퍼진 반경(px)")]
        [SerializeField] int diaryBlurCopies = 14;
        [SerializeField] float diaryBlurRadius = 10f;
        [Tooltip("끝: 가운데 한 줄이 또렷해지는 초 · 줄 사이 쉼")]
        [SerializeField] Vector2 diaryFocusSeconds = new Vector2(1.5f, 0.35f);

        [Tooltip("질문: 다 적힌 뒤 머무는 초 · 위로 떠올라 사라지는 초")]
        [SerializeField] Vector2 diaryQuestionRise = new Vector2(1.6f, 2.2f);

        /// 12/14: 질문이 일기장에서 떠올라 아래 화면 위쪽으로 빠져나가기 시작할 때 (글 한 줄). 위 화면(팀원 미디어아트)이 받아서
        /// 이어 떠오르게 함 — Docs/COLLAB.md "질문 넘겨받기". 위 화면이 안 받아도 아래 화면은 그대로 끝남
        public event System.Action<string> DiaryQuestionRise;

        JObject diaryData;
        Text diaryQuestionInk;
        CanvasGroup diaryQuestionGroup;
        RectTransform diaryScaleRt, diaryZoomRt;
        CanvasGroup diaryFadeGroup;   // 12/16: D-0 끝 디졸브(차 안으로) 동안 손글씨도 같이 흐려짐 (flow.json diary.zoom["D-0_fade"] = [시작, 끝] 컷 비율)
        CanvasGroup diaryInkGroup;
        Text diaryInkText;
        readonly List<Text> diaryBlurTexts = new();
        string[] inkLines = new string[0];
        float[] inkClear = new float[0], inkBlur = new float[0];
        float inkBlurR = 1f;
        string inkTail = "";
        int inkLastSplit;   // 12/15: 마지막 줄 앞부분(이 글자 수까지)을 번진 채로. 시작 일기장만 — "애들한테 너무 미안했다."만 읽힘
        string inkFor;      // 12/15: 이 글씨가 붙은 컷(D-0 · D-0r). 화면에 그 컷이 실제로 보일 때만 그림 — 앞 컷 끝 화면(멈춤 · 눈 감기) 위에 미리 뜨던 것을 막음

        /// 12/17: 손글씨 글꼴(한글)을 처음 쓸 때 글자 그림을 만드느라 일기장에서 멈칫하지 않게, flow.json 일기 글자를 미리 올려 둠
        void WarmDiaryFont()
        {
            try
            {
                if (diaryData == null || diaryInkText == null || diaryInkText.font == null) return;
                var sb = new StringBuilder();
                foreach (var v in diaryData.DescendantsAndSelf()) if (v is JValue jv && jv.Type == JTokenType.String) sb.Append((string)jv);
                diaryInkText.font.RequestCharactersInTexture(sb.ToString(), diaryInkSize, FontStyle.Normal);
            }
            catch (System.Exception e) { Debug.LogWarning("[일기장] 글꼴 미리 올리기 실패: " + e.Message); }
        }

        /// 12/17: 줄 간격을 넓혔더니 가장 긴 일기 + 질문이 쪽 아래로 넘침 → 넘칠 때만 줄 간격(1.2 → 0.95), 그다음 글자 크기(→ 40)를 줄여 쪽 안에 맞춤.
        /// 모든 글 겹(번짐 · 잉크 · 질문)에 같은 값을 넣어 줄 자리가 어긋나지 않게 함
        void FitDiary(string full)
        {
            try
            {
                if (diaryInkText == null) return;
                var t0 = diaryInkText; float boxH = t0.rectTransform.rect.height;
                if (boxH < 10f) return;
                string keep = t0.text; float spacing = diaryLineSpacing; int size = diaryInkSize;
                t0.text = full;     // 같은 프레임 안에서 재고 되돌림 (그려지지 않음)
                float Height() { t0.lineSpacing = spacing; t0.fontSize = size; return t0.preferredHeight; }
                while (Height() > boxH * 0.96f && spacing > 0.951f) spacing -= 0.05f;
                while (Height() > boxH * 0.96f && size > 40) size -= 2;
                Debug.Log($"[일기장] 쪽 높이 {boxH:0} · 글 높이 {Height():0}");
                t0.text = keep;
                foreach (var t in AllDiaryTexts()) { t.lineSpacing = spacing; t.fontSize = size; }
                if (spacing < diaryLineSpacing - 0.01f || size < diaryInkSize) Debug.Log($"[일기장] 쪽에 맞춤: 줄 간격 {spacing:0.00} · 크기 {size}");
            }
            catch (System.Exception e) { Debug.LogWarning("[일기장] 쪽 맞춤 실패: " + e.Message); }
        }

        IEnumerable<RectTransform> DiaryBoxes()
        {
            foreach (var t in AllDiaryTexts()) yield return (RectTransform)t.transform.parent;
            if (diaryQuestionInk) yield return (RectTransform)diaryQuestionInk.transform.parent;
        }

        /// 12/17: 일기 글 + 질문이 쪽 높이를 넘으면 모든 글 상자를 왼쪽 위 기준으로 같이 줄임 (0.6초). 넘지 않으면 그대로
        IEnumerator FitQuestionRoom(string full)
        {
            if (diaryQuestionInk == null) yield break;
            var q = diaryQuestionInk; float boxH = q.rectTransform.rect.height;
            q.text = full; float need = q.preferredHeight; q.text = "";
            float s = need > boxH * 0.97f && need > 1f ? Mathf.Max(0.7f, boxH * 0.97f / need) : 1f;
            if (s >= 0.999f) yield break;
            Debug.Log($"[일기장] 질문 자리: 글 묶음 {s:0.00}배");
            foreach (var rt in DiaryBoxes()) rt.pivot = new Vector2(0f, 1f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
            {
                float k = Mathf.Lerp(1f, s, Mathf.SmoothStep(0f, 1f, t));
                foreach (var rt in DiaryBoxes()) rt.localScale = new Vector3(k, k, 1f);
                yield return null;
            }
            foreach (var rt in DiaryBoxes()) rt.localScale = new Vector3(s, s, 1f);
        }

        IEnumerable<Text> AllDiaryTexts()
        {
            foreach (var t in diaryBlurTexts) yield return t;
            if (diaryInkText) yield return diaryInkText;
        }

        void BuildDiaryInk()
        {
            // 영상 그림과 같은 배율(imgStart) → 일기장 줌(D-0 · D-0r 프레임마다) → 오른쪽 면
            diaryScaleRt = UiKit.Rect("DiaryScale", frame, Vector2.zero, Vector2.one);
            diaryInkGroup = diaryScaleRt.gameObject.AddComponent<CanvasGroup>(); diaryInkGroup.alpha = 0; diaryInkGroup.blocksRaycasts = false;
            diaryZoomRt = UiKit.Rect("DiaryZoom", diaryScaleRt, Vector2.zero, Vector2.one);
            diaryZoomRt.pivot = new Vector2(0f, 1f);
            diaryFadeGroup = diaryZoomRt.gameObject.AddComponent<CanvasGroup>(); diaryFadeGroup.blocksRaycasts = false;
            var page = UiKit.Rect("DiaryInk", diaryZoomRt, diaryPageMin, diaryPageMax);
            // 12/16 사용자: 일기 글자가 프로젝터 화면에서 잘 안 보임 → 굵은 손글씨
            var hand = (string.IsNullOrEmpty(diaryFontName) ? null : Resources.Load<Font>(diaryFontName))
                       ?? Resources.Load<Font>(diaryBold ? "DiaryFonts/Gaegu-Bold" : "DiaryFonts/Gaegu-Regular");
            Text Make(string n)
            {
                var t = UiKit.Label(n, UiKit.Rect(n + "Box", page, Vector2.zero, Vector2.one), diaryInkSize, TextAnchor.UpperLeft, diaryInk);
                if (hand != null) t.font = hand;
                t.lineSpacing = diaryLineSpacing; t.supportRichText = true; t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
                if (diaryThicken > 0f && !n.StartsWith("DiaryBlur"))
                {   // 손글씨 획이 가늘어 프로젝터에서 흐림 → 같은 잉크 색 테두리로 두껍게 (글자 알파를 따라감)
                    var o = t.gameObject.AddComponent<Outline>();
                    o.effectColor = diaryInk; o.effectDistance = new Vector2(diaryThicken, -diaryThicken); o.useGraphicAlpha = true;
                }
                return t;
            }
            for (int i = 0; i < Mathf.Max(1, diaryBlurCopies); i++) diaryBlurTexts.Add(Make("DiaryBlur" + i));
            diaryInkText = Make("DiaryInkText");
            diaryQuestionInk = Make("DiaryQuestion");     // 줄 자리를 맞추려고 앞 줄들을 투명하게 담고, 상자째 위로 띄움
            diaryQuestionGroup = diaryQuestionInk.transform.parent.gameObject.AddComponent<CanvasGroup>();
        }

        void HideDiaryInk()
        {
            if (diaryInkGroup == null) return;
            diaryInkGroup.alpha = 0; inkLines = new string[0]; inkTail = ""; inkFor = null;
            diaryInkText.text = ""; foreach (var t in diaryBlurTexts) t.text = "";
            ResetQuestion();
        }

        void ResetQuestion()
        {
            ResetQuestionStage();
            if (diaryQuestionInk == null) return;
            diaryQuestionInk.text = ""; diaryQuestionGroup.alpha = 1f;
            foreach (var t in AllDiaryTexts()) t.canvasRenderer.SetAlpha(1f);
            foreach (var b in DiaryBoxes()) b.localScale = Vector3.one;
            var rt = (RectTransform)diaryQuestionInk.transform.parent; rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one;
        }

        /// 컷이 시작될 때: 시작 일기장이면 미리 보기, 끝 일기장이면 그대로(DiaryInk가 다룸), 그 밖에는 지움
        void DiaryInkOnCut(string cutId)
        {
            if (cutId == diaryIntroClip && diaryData != null)
            {
                // 가운데 줄은 아직 모름 → 아무 경로의 문장을 번진 채로 (못 읽음)
                var ls = DiaryLines(diaryData, "M1", null, "E1");
                ResetQuestion();
                string last = ls[ls.Length - 1];
                int cut = last.LastIndexOf("...");
                SetInk(ls, new[] { 1f, 0f, 0f, 0f, 1f }, new[] { 0f, 1f, 1f, 1f, 0f }, 1f, "");
                inkLastSplit = cut > 0 ? cut + 3 : 0; RenderInk();
                diaryInkGroup.alpha = 1; inkFor = diaryIntroClip;
                return;
            }
            if (cutId != diaryClip && diaryInkGroup != null && diaryInkGroup.alpha > 0f) HideDiaryInk();
        }

        void SetInk(string[] ls, float[] clear, float[] blur, float r, string tail)
        {
            inkLines = ls; inkClear = clear; inkBlur = blur; inkBlurR = r; inkTail = tail; inkLastSplit = 0;
            RenderInk();
        }

        /// 또렷한 글씨 한 장 + 번진 글씨 여러 장. 모든 장이 같은 글을 담고(안 보일 줄은 투명) 줄 자리가 늘 같음
        void RenderInk()
        {
            if (diaryInkText == null) return;
            string rgb = ColorUtility.ToHtmlStringRGB(diaryInk);
            string Tag(float a) => "<color=#" + rgb + Mathf.Clamp((int)(Mathf.Clamp01(a) * 255f), 0, 255).ToString("X2") + ">";
            string Layer(float[] a, string tail, float headA)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < inkLines.Length; i++)
                {
                    if (i > 0) sb.Append('\n');
                    int al = Mathf.Clamp((int)(Mathf.Clamp01(i < a.Length ? a[i] : 0f) * 255f), 0, 255);
                    string ln = inkLines[i];
                    if (i == inkLines.Length - 1 && inkLastSplit > 0 && inkLastSplit < ln.Length)
                    {
                        sb.Append(Tag(headA)).Append(ln, 0, inkLastSplit).Append("</color>");
                        ln = ln.Substring(inkLastSplit);
                    }
                    sb.Append("<color=#").Append(rgb).Append(al.ToString("X2")).Append('>').Append(ln).Append("</color>");
                }
                return sb.Append(tail).ToString();
            }
            diaryInkText.text = Layer(inkClear, inkTail, 0f);
            int n = diaryBlurTexts.Count;
            // 번진 장: 한 장마다 옅게(겹치면 진해짐), 반경 안에 고르게 흩어 놓음
            var ba = new float[inkBlur.Length];
            for (int i = 0; i < ba.Length; i++) ba[i] = Mathf.Clamp01(inkBlur[i] * 2.4f / n);
            string blurText = Layer(ba, "", Mathf.Clamp01(2.4f / n));
            for (int k = 0; k < n; k++)
            {
                float ang = k * 2.39996f, rad = diaryBlurRadius * inkBlurR * Mathf.Sqrt((k + 0.5f) / n);   // 해바라기 배치
                var rt = diaryBlurTexts[k].rectTransform.parent as RectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.6f);
                diaryBlurTexts[k].text = blurText;
            }
        }

        /// D-0 · D-0r 동안 글씨가 종이에 붙어 같이 커짐 (flow.json diary.zoom: 프레임마다 e, 화면 = 첫 그림의 box(e))
        void UpdateDiaryZoom()
        {
            if (diaryInkGroup == null) return;
            bool show = inkFor != null && shownCut == inkFor;
            if (diaryScaleRt.gameObject.activeSelf != show) diaryScaleRt.gameObject.SetActive(show);
            if (!show || diaryInkGroup.alpha <= 0f) return;
            diaryScaleRt.localScale = imgStart.rectTransform.localScale;
            float e = 0f;
            if ((shownCut == diaryIntroClip || shownCut == diaryClip) && diaryData?["zoom"] is JObject z && z[shownCut] is JArray es && es.Count > 0)
                e = (float)es[Mathf.Clamp(Mathf.RoundToInt(CutTime01 * (es.Count - 1)), 0, es.Count - 1)];
            float fade = 1f;
            if (diaryData?["zoom"]?[shownCut + "_fade"] is JArray fa && fa.Count == 2)
                fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp((float)fa[0], (float)fa[1], CutTime01));
            diaryFadeGroup.alpha = fade * (1f - QuestionFilmFade);   // 12/17: 질문만 남을 때 일기 글도 그림과 같이 사라짐
            var crop = diaryData?["zoom"]?["crop"] as JArray;
            if (crop == null || e <= 0f) { diaryZoomRt.localScale = Vector3.one; diaryZoomRt.anchoredPosition = Vector2.zero; return; }
            float x0 = (float)crop[0] * e, y0 = (float)crop[1] * e, x1 = 1920f + ((float)crop[2] - 1920f) * e;
            float sc = 1920f / Mathf.Max(1f, x1 - x0);
            var fr = frame.rect;
            diaryZoomRt.localScale = new Vector3(sc, sc, 1f);
            diaryZoomRt.anchoredPosition = new Vector2(-x0 / 1920f * fr.width * sc, y0 / 1080f * fr.height * sc);
        }

        /// 엔딩 뒤: D-0r을 틀고(번진 일기가 같이 보임) → 멈춘 일기장에서 가운데 줄이 하나씩 또렷해짐 → 질문이 번지며 적힘
        IEnumerator DiaryInk(string[] lines, float lineSeconds, string question)
        {
            ClearSubtitle(); SetCall(false); SetPhotoMark(false);
            var clear = new float[lines.Length]; var blur = new float[lines.Length];
            for (int i = 0; i < lines.Length; i++) { bool mid = i > 0 && i < lines.Length - 1; clear[i] = mid ? 0f : 1f; blur[i] = mid ? 1f : 0f; }
            ResetQuestion();
            FitDiary(string.Join("\n", lines));
            SetInk(lines, clear, blur, 1f, "");
            diaryInkGroup.alpha = 1; inkFor = diaryClip;
            yield return PlayCut(diaryClip);     // 마지막 장면(펼친 일기장)이 화면에 남음
            labelText = "일기장"; label.text = showCutLabel ? labelText : "";
            float sp = Mathf.Max(1f, Speed);
            for (float t = 0; t < 0.6f / sp; t += Time.deltaTime) yield return null;
            for (int i = 1; i < lines.Length - 1; i++)
            {
                for (float t = 0; t < 1f; t += Time.deltaTime * sp / Mathf.Max(0.1f, diaryFocusSeconds.x))
                {
                    float k = Mathf.SmoothStep(0f, 1f, t);
                    clear[i] = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 0.75f)); blur[i] = 1f - k;
                    // 번진 장들은 모든 줄이 같이 쓰므로 반경은 그대로 두고(다른 줄까지 또렷해짐) 옅어지기만
                    RenderInk();
                    yield return null;
                }
                clear[i] = 1f; blur[i] = 0f; RenderInk();
                for (float t = 0; t < diaryFocusSeconds.y / sp; t += Time.deltaTime) yield return null;
            }
            if (string.IsNullOrEmpty(question)) yield break;
            for (float t = 0; t < lineSeconds * 0.4f; t += Time.deltaTime) yield return null;
            // 질문: 한 줄 띄우고 글자가 앞에서부터 잉크처럼 번지며 나타남 → 잠깐 머물고 → 종이에서 떠올라 위로 빠져나감 (위 화면이 이어받음)
            // 12/17 사용자: 질문은 전처럼 일기 맨 아래에 써지고 → 일기 그림과 글이 사라지고 그 글만 남아 → 위로 크게 입자처럼 (팀원 StageQuestion)
            string rgb = ColorUtility.ToHtmlStringRGB(diaryInk);
            var pre = new StringBuilder();
            foreach (var l in lines) pre.Append("<color=#").Append(rgb).Append("00>").Append(l).Append("</color>\n");
            pre.Append('\n');
            ResetQuestion();
            yield return FitQuestionRoom(pre + question);   // 일기 글이 쪽을 다 채우면 묶음을 살짝 줄여 질문 자리를 냄
            if (questionStage1217 && Centred && PrepareQuestionInk())
            {
                yield return StageQuestion(pre.ToString(), question, rgb, sp);
                if (QuestionStageActive) yield break;
                // A missing glyph surface leaves the original diary path available.
            }
            float sec = Mathf.Max(0.3f, lineSeconds) * Mathf.Clamp(question.Length / 18f, 0.6f, 1.6f);
            const float spread = 4f;
            for (float t = 0; t < 1f; t += Time.deltaTime / sec)
            {
                float head = t * (question.Length + spread);
                var sb = new StringBuilder(pre.ToString());
                for (int i = 0; i < question.Length; i++)
                {
                    float a = Mathf.Clamp01((head - i) / spread);
                    if (a <= 0f) break;
                    sb.Append("<color=#").Append(rgb).Append(((int)(a * 255)).ToString("X2")).Append('>').Append(question[i]).Append("</color>");
                }
                diaryQuestionInk.text = sb.ToString();
                yield return null;
            }
            diaryQuestionInk.text = pre + "<color=#" + rgb + ">" + question + "</color>";
            for (float t = 0; t < diaryQuestionRise.x / sp; t += Time.deltaTime) yield return null;
            DiaryQuestionRise?.Invoke(question);
            CutMarker?.Invoke(diaryClip, "question_rise");      // 소리 시점 (Docs/SOUND_LIST.md)
            var box = (RectTransform)diaryQuestionInk.transform.parent;
            float up = frame.rect.height * 0.05f;  // 멀리 날지 않음 — 위 일기 줄과 겹치면 지저분함. 제자리에서 살짝 떠오르며 흩어지고, 위 화면이 이어받음
            for (float t = 0; t < 1f; t += Time.deltaTime * sp / Mathf.Max(0.1f, diaryQuestionRise.y))
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                box.anchoredPosition = new Vector2(0f, up * k);
                box.localScale = Vector3.one * (1f + 0.06f * k);
                diaryQuestionGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.8f));
                yield return null;
            }
            diaryQuestionGroup.alpha = 0f;
        }
    }
}
