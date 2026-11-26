using System;
using System.Collections;
using System.Collections.Generic;
using ADHD.Flow;
using UnityEngine;
using UnityEngine.UI;

/// 위 화면(생각)의 간단한 버전 (글자만). 입자 미디어아트는 ThoughtField.
/// 고를 수 있는 생각을 좌·중·우 3구역에 하나씩 띄운다 (한 구역에 겹치지 않게, THOUGHT_SCREEN.md 2장).
/// 생각이 3개보다 많으면 구역마다 차례로 바뀌어 뜬다 (바라보는 구역은 바뀌지 않음). 나머지는 흐린 배경 딴생각으로 떠다님.
/// 응시하면 커지며 진행 막대가 차고, 다 차면 그 생각이 아래 화면 위쪽으로 떨어진다.
/// 연출 값은 인스펙터에서 조정 (지우가 직접 맞출 수 있게).
public class ThoughtScreen : ThoughtView
{
    [SerializeField] RectTransform area;
    [SerializeField] GazeSelector selector;
    [SerializeField] LowerScreen lower;

    [Header("배치")]
    [SerializeField] int textSize = 46;
    [Tooltip("생각이 3개보다 많을 때 구역마다 다음 생각으로 바뀌는 간격(초)")]
    [SerializeField] float rotateSeconds = 3.5f;
    [SerializeField] float swapFadeSeconds = 0.35f;
    [SerializeField] int ambientCount = 12;

    [Header("응시")]
    [SerializeField] float gazedScale = 1.25f;
    [SerializeField] Color idleColor = new(0.85f, 0.86f, 0.9f, 0.75f);
    [SerializeField] Color gazedColor = new(1f, 0.93f, 0.75f, 1f);   // 샴페인 골드

    [Header("선택")]
    [SerializeField] float fallSeconds = 1.0f;

    Text hint;

    void Awake()
    {
        if (area == null) area = (RectTransform)transform;
        UiKit.Fill("Back", area, new Color32(11, 13, 20, 255));
        hint = UiKit.Label("Hint", UiKit.Rect("HintBox", area, new Vector2(0.02f, 0.9f), new Vector2(0.98f, 0.99f)),
                           22, TextAnchor.UpperCenter, new Color(1, 1, 1, 0.35f));
    }

    public override void SetHint(string s) => hint.text = s;

    int forced = -1;
    /// 자동 진행(시연·테스트)용: 응시 없이 options의 i번째를 고른 것으로 처리 (떨어지는 연출은 같음)
    public override void ForcePick(int optionIndex) => forced = optionIndex;

    public override void ResetView()
    {
        StopAllCoroutines();
        foreach (Transform c in area) if (c.name == "Choice") Destroy(c.gameObject);
    }

    class Slot
    {
        public RectTransform rt; public Text text; public RectTransform bar;
        public List<int> pool = new(); public int cur; public float timer; public float swap = -1f; public CanvasGroup group;
    }

    /// options 중 하나를 응시로 고르면 onChosen(번호)을 부르고 끝난다.
    public override IEnumerator Choose(IList<string> options, Action<int> onChosen, ChooseMode mode)
    {
        var root = UiKit.Rect("Choice", area, Vector2.zero, Vector2.one);
        var slots = new Slot[3];
        int[] zonesUsed = options.Count switch { 1 => new[] { 1 }, 2 => new[] { 0, 2 }, _ => new[] { 0, 1, 2 } };
        for (int z = 0; z < 3; z++)
        {
            var s = new Slot();
            s.rt = UiKit.Rect($"Zone{z}", root, new Vector2(z / 3f + 0.02f, 0.25f), new Vector2((z + 1) / 3f - 0.02f, 0.75f));
            s.group = s.rt.gameObject.AddComponent<CanvasGroup>();
            s.text = UiKit.Label("Text", s.rt, textSize, TextAnchor.MiddleCenter, idleColor);
            var barBox = UiKit.Rect("Bar", s.rt, new Vector2(0.2f, 0.05f), new Vector2(0.8f, 0.07f));
            s.bar = UiKit.Fill("Fill", barBox, gazedColor).rectTransform;
            s.bar.anchorMax = new Vector2(0, 1);
            s.timer = z * rotateSeconds / 3f;   // 세 구역이 동시에 바뀌지 않게
            slots[z] = s;
        }
        if (options.Count <= 3)
            for (int i = 0; i < options.Count; i++) slots[zonesUsed[i]].pool.Add(i);
        else
            for (int i = 0; i < options.Count; i++) slots[i % 3].pool.Add(i);   // 구역마다 차례로 뜰 생각들

        // 배경 딴생각: 고를 수 없는 흐린 글자 (생각이 많을 때만)
        var ambient = new List<(RectTransform rt, Vector2 vel)>();
        if (options.Count > 3)
            for (int k = 0; k < ambientCount; k++)
            {
                var a = UiKit.Rect("Ambient", root, Vector2.zero, Vector2.zero);
                a.sizeDelta = new Vector2(520, 60);
                var r = area.rect;
                a.anchoredPosition = new Vector2(UnityEngine.Random.Range(0f, r.width), UnityEngine.Random.Range(0f, r.height));
                var t = UiKit.Label("T", a, textSize / 2, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.08f));
                t.text = options[k % options.Count];
                ambient.Add((a, new Vector2(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(4f, 14f))));
            }

        int chosen = -1, chosenZone = -1;
        void Handler(int zone)
        {
            if (chosen >= 0 || zone < 0 || zone > 2 || slots[zone].pool.Count == 0) return;
            chosenZone = zone; chosen = slots[zone].pool[slots[zone].cur];
        }
        selector.ResetDwell();
        selector.OnSelected += Handler;
        forced = -1;
        try
        {
            while (chosen < 0)
            {
                if (forced >= 0)
                {
                    for (int z = 0; z < 3 && chosen < 0; z++)
                    {
                        int at = slots[z].pool.IndexOf(forced);
                        if (at >= 0) { slots[z].cur = at; slots[z].swap = -1; slots[z].group.alpha = 1; slots[z].text.text = options[forced]; chosenZone = z; chosen = forced; }
                    }
                    forced = -1;
                    if (chosen >= 0) break;
                }
                for (int z = 0; z < 3; z++)
                {
                    var s = slots[z];
                    bool gazed = selector.CurrentZone == z;
                    if (s.pool.Count == 0) { s.text.text = ""; s.bar.anchorMax = new Vector2(0, 1); continue; }
                    // 차례로 바뀌기 (바라보는 동안은 멈춤)
                    if (s.pool.Count > 1 && !gazed)
                    {
                        s.timer += Time.deltaTime;
                        if (s.timer >= rotateSeconds && s.swap < 0) { s.timer = 0; s.swap = 0; }
                    }
                    if (s.swap >= 0)
                    {
                        s.swap += Time.deltaTime;
                        float h = swapFadeSeconds;
                        if (s.swap >= h && s.swap - Time.deltaTime < h) s.cur = (s.cur + 1) % s.pool.Count;
                        s.group.alpha = s.swap < h ? 1f - s.swap / h : Mathf.Clamp01((s.swap - h) / h);
                        if (s.swap >= 2 * h) { s.swap = -1; s.group.alpha = 1; }
                    }
                    s.text.text = options[s.pool[s.cur]];
                    float p = gazed ? selector.Progress : 0f;
                    s.text.color = Color.Lerp(idleColor, gazedColor, gazed ? 0.4f + 0.6f * p : 0f);
                    s.rt.localScale = Vector3.one * Mathf.Lerp(1f, gazedScale, p);
                    s.bar.anchorMax = new Vector2(p, 1);
                }
                foreach (var (rt, vel) in ambient)
                {
                    var pos = rt.anchoredPosition + vel * Time.deltaTime;
                    if (pos.y > area.rect.height + 40) pos.y = -40;
                    rt.anchoredPosition = pos;
                }
                yield return null;
            }
        }
        finally { selector.OnSelected -= Handler; }

        // 선택: 고른 생각이 아래 화면 위쪽(내려앉는 자리)으로 떨어지고, 나머지는 흩어지며 사라짐
        var pick = slots[chosenZone];
        pick.group.alpha = 1; pick.bar.anchorMax = new Vector2(0, 1);
        Vector3 from = pick.rt.position, to = lower != null ? lower.LandTarget.position : from + Vector3.down * 400;
        Vector3 s0 = pick.rt.localScale;
        for (float t = 0; t < fallSeconds; t += Time.deltaTime)
        {
            float u = t / fallSeconds, e = u * u;   // 떨어지듯 점점 빨라짐
            pick.rt.position = Vector3.Lerp(from, to, e);
            pick.rt.localScale = Vector3.Lerp(s0, Vector3.one * 0.95f, u);
            pick.text.color = gazedColor;
            for (int z = 0; z < 3; z++) if (z != chosenZone) slots[z].group.alpha = 1f - u;
            foreach (var (rt, _) in ambient) rt.localScale = Vector3.one * (1f - u);
            yield return null;
        }
        Destroy(root.gameObject);
        onChosen(chosen);
    }
}
