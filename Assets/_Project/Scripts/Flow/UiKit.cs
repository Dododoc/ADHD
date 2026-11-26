using UnityEngine;
using UnityEngine.UI;

namespace ADHD.Flow
{
    /// 프로토타입 화면 요소를 코드로 만드는 도우미. 한글은 OS 글꼴(맑은 고딕)을 동적으로 씀.
    /// 최종 글꼴은 지우가 고른 OFL 글꼴로 바꾼다 (THOUGHT_SCREEN.md 3장).
    public static class UiKit
    {
        static Font font;
        // 이 프로젝트는 Play 때 도메인 리로드를 끄고 있어 static 값이 다음 Play까지 남는다.
        // 지난 Play에서 만든 글꼴은 이미 파괴된 상태이므로 (== null 은 참, ??= 로는 못 거름) Unity 방식으로 확인하고, Play 시작 때 비운다.
        public static Font KoreanFont
        {
            get
            {
                if (font == null)
                    font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 48);
                return font;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => font = null;

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Fill(string name, Transform parent, Color c)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        public static Text Label(string name, Transform parent, int size, TextAnchor align, Color c)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = KoreanFont; t.fontSize = size; t.alignment = align; t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
