using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ADHD.Flow
{
    /// 위 화면이 아래 화면을 읽는 창구 중 이쪽에만 있는 것 (12/9 만듦, 12/10 줄임).
    /// 공개 창구 본체(CurrentCut · IsVideo · IsHolding · CutTime01 · CutLengthSeconds · CutStarted · CutEnded ·
    /// CutMarker의 line:i · ScreenToVideoUv · TryMouseInFrame · Preload)는 팀원의 Art/UpperProjection/LowerLink.cs가 맡는다.
    /// 12/9의 이 파일이 커밋되지 않은 사이 팀원이 같은 목록(Docs/VIDEO_MERGE_UPPER.md)으로 따로 만들어 둘이 겹쳤음 →
    /// 팀원 코드가 그쪽 모양에 맞춰져 있어 그쪽을 기준으로 하고, 여기는 겹치지 않는 것만 남김.
    public partial class LowerScreen
    {
        /// 흐르는 생각 표(flow.json의 flowing)를 받아 둔다. 표시 시점(CutMarker "thought:i")에만 씀
        public void SetFlowing(JObject table) => flowing = table;

        JObject flowing;
        float linkPhoto01;      // 콘티 그림 컷의 진행 0~1 (LowerScreen이 적음)
        Coroutine markerRoutine;

        /// 컷이 화면에 붙은 순간 (PlayOne · PlayVideo가 부름). 시작 알림과 대사 시점은 LowerLink가 보냄
        void LinkBegin(string cutId)
        {
            linkPhoto01 = 0f;
            if (markerRoutine != null) StopCoroutine(markerRoutine);
            markerRoutine = flowing != null ? StartCoroutine(ThoughtMarkers(cutId)) : null;
        }

        /// 컷이 끝 프레임에 닿은 순간. completed=false면 되돌리기로 끊긴 것. 끝 알림은 LowerLink가 보냄
        void LinkEnd(string cutId, bool completed)
        {
            if (markerRoutine != null) { StopCoroutine(markerRoutine); markerRoutine = null; }
            if (completed) linkPhoto01 = 1f;
        }

        /// 흐르는 생각의 표시 시점 (CutMarker "thought:i"). 대사 "line:i"는 LowerLink가 보냄
        IEnumerator ThoughtMarkers(string cutId)
        {
            var marks = new List<(float at, string name)>();
            if (flowing?[cutId] is JArray fl) marks.AddRange(fl.OfType<JObject>().Select((o, i) => ((float)o["at"], "thought:" + i)));
            else if (flowing?[cutId] is JObject one) marks.Add(((float)one["at"], "thought:0"));
            marks.Sort((a, b) => a.at.CompareTo(b.at));
            foreach (var m in marks)
            {
                while (shownCut == cutId && !IsHolding && CutTime01 < m.at) yield return null;
                if (shownCut != cutId) yield break;
                CutMarker?.Invoke(cutId, m.name);
            }
            markerRoutine = null;
        }

        /// 대사 · 연출을 컷 안의 비율 시점까지 기다림 (영상 길이가 프리비즈와 달라도 맞게). 컷이 바뀌면 false
        IEnumerator WaitCut01(string cutId, float at, Action<bool> done)
        {
            for (float w = 0; shownCut != cutId && w < 6f; w += Time.deltaTime) yield return null;     // 영상을 여는 동안
            while (shownCut == cutId && !IsHolding && CutTime01 < at) yield return null;
            done(shownCut == cutId);
        }
    }
}
