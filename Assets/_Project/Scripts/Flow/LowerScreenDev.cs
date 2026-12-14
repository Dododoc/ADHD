#if UNITY_EDITOR
using Newtonsoft.Json.Linq;

namespace ADHD.Flow
{
    /// 12/15 점검 모드(FlowTestMode)용 창구. 에디터에서만. 영상 안 시각으로 건너뛰기 · 지금 영상 시각 읽기 · 일기 표.
    public partial class LowerScreen
    {
        internal string DevVideoCut => videoCut;
        internal double DevVideoTime => video != null ? video.time : -1;
        internal double DevVideoLength => video != null ? video.length : 0;
        internal JObject DevDiaryData => diaryData;
        internal float DevLid => lidNow;

        /// 지금 재생 중인 영상을 sec초로 (음수면 끝에서부터)
        internal void DevSeek(double sec)
        {
            if (video == null || !video.isPrepared) return;
            double len = video.length;
            double t = sec < 0 ? len + sec : sec;
            video.time = System.Math.Max(0, System.Math.Min(len - 0.05, t));
        }
    }
}
#endif
