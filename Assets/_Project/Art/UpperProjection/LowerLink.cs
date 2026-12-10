using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ADHD.Flow
{
    // Temporary implementation of VIDEO_MERGE_UPPER.md. Remove this partial
    // when the lower projection supplies these public members itself.
    public partial class LowerScreen
    {
        readonly HashSet<string> warmedVideos = new();
        string linkedCut, linkedVideoPath;
        bool linkedHolding, linkedVideo, linkedEnded;
        float linkedTime, markerTime = -1;
        double lastVideoLength;

        public string CurrentCut => shownCut;
        public bool IsVideo => shownCut != null && videoCut == shownCut && imgStart && imgStart.texture == videoTex;
        public bool IsHolding => shownCut != null && (restingOnEndFrame || (IsVideo && VideoAtEnd));
        bool DecoderMatchesCut => video && video.isPrepared &&
            video.url == (linkedCut == shownCut ? linkedVideoPath : VideoPath(shownCut));
        bool VideoAtEnd => DecoderMatchesCut
            ? video.frameCount > 0 && video.frame >= (long)video.frameCount - 1
            : linkedVideo && linkedCut == shownCut && linkedHolding;
        public float CutTime01
        {
            get
            {
                if (CurrentCut == null) return 0f;
                if (IsHolding) return 1f;
                if (!IsVideo) return Mathf.Clamp01(FrameBlend);
                return DecoderMatchesCut && video.length > 0 ? Mathf.Clamp01((float)(video.time / video.length)) : linkedTime;
            }
        }
        public float CutLengthSeconds => CurrentCut == null ? 0 :
            IsVideo ? (float)(DecoderMatchesCut && video.length > 0 ? video.length : lastVideoLength) / Mathf.Clamp(Speed, .1f, 8f) :
            CutSeconds(CurrentCut) / Mathf.Max(.1f, photoSpeed);

        public event Action<string> CutStarted;
        public event Action<string> CutEnded;
        public event Action<string, string> CutMarker;

        public Vector2 ScreenToVideoUv(Vector2 screenPos)
        {
            if (CurrentCut == null || !imgStart || !imgStart.texture || imgStart.color.a < .35f ||
                !TryScreenPointInFrame(screenPos, out Vector2 viewport))
                return Vector2.one * -1f;
            if (IsVideo) return viewport;
            return (viewport - Vector2.one * .5f) / Mathf.Max(.001f, FrameScale) + Vector2.one * .5f;
        }

        public bool TryMouseInFrame(out Vector2 uv)
        {
            uv = Vector2.one * -1f;
            var mouse = Mouse.current;
            if (!Application.isFocused || mouse == null || !frame) return false;
            if (!frameCanvas) frameCanvas = frame.GetComponentInParent<Canvas>().rootCanvas;
            if (mouse.displayIndex.ReadValue() != frameCanvas.targetDisplay) return false;
            uv = ScreenToVideoUv(mouse.position.ReadValue());
            return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
        }

        public void Preload(IEnumerable<string> cutIds)
        {
            if (cutIds == null) return;
            var pending = new List<string>();
            foreach (var cut in cutIds)
            {
                if (string.IsNullOrEmpty(cut)) continue;
                var path = VideoPath(cut);
                if (File.Exists(path) && warmedVideos.Add(path)) pending.Add(path);
            }
            // Warm the MP4 header/index in the file cache. The lower team's
            // implementation can replace this with a prepared decoder.
            if (pending.Count == 0) return;
            _ = Task.Run(() =>
            {
                var buffer = new byte[256 * 1024];
                foreach (var path in pending)
                {
                    try
                    {
                        using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                        file.Read(buffer, 0, buffer.Length);
                        if (file.Length <= buffer.Length) continue;
                        file.Seek(-buffer.Length, SeekOrigin.End);
                        file.Read(buffer, 0, buffer.Length);
                    }
                    catch (IOException) { /* Playback will use its normal fallback. */ }
                    catch (UnauthorizedAccessException) { /* Playback will use its normal fallback. */ }
                }
            });
        }

        partial void PublishLinkedCutState()
        {
            string cut = CurrentCut;
            bool videoOn = IsVideo, holding = IsHolding;
            float time = CutTime01;
            bool newCut = cut != linkedCut || videoOn != linkedVideo ||
                          (linkedHolding && !holding && time < .9f);
            if (videoOn && DecoderMatchesCut && video.length > 0) lastVideoLength = video.length;
            if (newCut)
            {
                if (linkedTime >= .995f) RecordLinkEnd(linkedCut);
                linkedCut = cut;
                linkedEnded = false;
                linkedVideo = videoOn;
                linkedVideoPath = videoOn ? VideoPath(cut) : null;
                markerTime = holding ? 1f : -1f;
                if (cut != null)
                {
                    CutStarted?.Invoke(cut);
                    if (!holding && cut == callCut) CutMarker?.Invoke(cut, "call");
                }
            }
            if (cut != null)
            {
                // Still markers are placed by the original camera move's
                // progress, while object hit testing follows the actual blend.
                float timeline = videoOn || holding || Mathf.Approximately(pushIn, 1f)
                    ? time : Mathf.InverseLerp(1f, pushIn, FrameScale);
                if ((!newCut || !holding) && lines?[cut] is JArray list)
                {
                    for (int i = 0; i < list.Count; i++)
                        if (list[i]?["at"]?.Value<float>() is float at && at > markerTime && at <= timeline)
                            CutMarker?.Invoke(cut, $"line:{i}");
                    markerTime = Mathf.Max(markerTime, timeline);
                }
                if (!linkedHolding && holding && !newCut) RecordLinkEnd(cut);
            }
            linkedTime = time;
            linkedHolding = holding;
        }

        internal void RecordLinkEnd(string cut)
        {
            if (cut == null || cut != linkedCut || linkedEnded) return;
            linkedEnded = true;
            CutEnded?.Invoke(cut);
        }
    }
}

public sealed partial class OriginalMediaArtFlow
{
    // The coroutine can move to the next cut before a LateUpdate observes
    // the previous cut's last frame, including when the operator skips it.
    partial void NotifyLowerCutComplete(string cutId) => lower.RecordLinkEnd(cutId);
}