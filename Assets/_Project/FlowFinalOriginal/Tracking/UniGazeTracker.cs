// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns one webcam and one UniGaze worker. Gaze coordinates use Unity viewport space.</summary>
[DefaultExecutionOrder(-100)]
public sealed class UniGazeTracker : MonoBehaviour
{
    public enum Stage { Idle, Starting, Preview, Resetting, Collecting, Fitting, Tracking, Error }

    [Tooltip("Optional absolute path to the model runtime. Empty uses automatic discovery.")]
    public string modelRoot;
    [Min(0)] public int cameraIndex;
    // Calibrated positions span the full logical viewport. A projection game can
    // assign these coordinates to the upper part of one physical display.
    [Range(.1f, 1f)] public float TrackingHeightFraction = 1f;
    [Min(0f), Tooltip("Seconds between accepting a point and presenting the next one.")]
    public float PointTransitionSeconds;
    public int TrackingHeightPixels => Mathf.Max(1, Mathf.RoundToInt(Screen.height * TrackingHeightFraction));
    public Vector2 CalibrationTargetPixels => Vector2.Scale(CalibrationTarget, new Vector2(Screen.width, TrackingHeightPixels));
    public Stage Phase { get; private set; }
    public string Status { get; private set; } = "";
    public bool IsCalibrated => Phase == Stage.Tracking;
    public int Epoch { get; private set; }
    public int PointIndex { get; private set; }
    public int PointSampleCount { get; private set; }
    public bool WaitingOnPoint => Phase == Stage.Collecting && Now - pointStarted >= 8;
    internal float PointHintAge => (float)(Now - pointStarted - 8);
    /// <summary>Accepted point index and normalized top-left position in the calibrated region.</summary>
    public event Action<int, Vector2> CalibrationPointAccepted;
    public bool HasCameraFrame { get; private set; }
    public bool FaceReady => lastFaceTime >= 0 && Now - lastFaceTime <= .5;
    public double SampleTime { get; private set; }
    public Vector2? Gaze => IsCalibrated && Now - SampleTime <= .15 ? smoothedGaze : null;
    public Vector2? RawGaze => IsCalibrated && Now - SampleTime <= .15 ? rawGaze : null;
    public Quaternion? Head => Now - SampleTime <= .25 ? head : null;
    public Quaternion? StableHead => Now - SampleTime <= .25 ? stableHead : null;
    public bool LaptopMode => client != null && client.LaptopMode;
    public double? InteractionReceivedAt => LaptopMode ? receivedAt : null;
    public Vector2? InteractionGaze => LaptopMode
        ? (IsCalibrated && HasRecentReply ? interactionGaze : null) : Gaze;
    public Quaternion? InteractionHead => LaptopMode ? (HasRecentReply ? stableHead : null) : StableHead;
    public Quaternion? InteractionRawHead => LaptopMode ? (HasRecentReply ? head : null) : Head;
    bool HasRecentReply => receivedAt.HasValue && Now - receivedAt.Value <= .25;
    // GUI space (upper-left origin), identical to the nine browser calibration targets.
    public Vector2 CalibrationTarget => GetCalibrationTarget(PointIndex);
    public Vector2 GetCalibrationTarget(int index) => targets[Mathf.Clamp(index, 0, targets.Length - 1)];
    public Vector2 FirstCalibrationTarget => targets[0];
    public int PointCount => targets.Length;

    static readonly Vector2[] targets = {
        new Vector2(.15f,.2f), new Vector2(.5f,.2f), new Vector2(.85f,.2f),
        new Vector2(.85f,.5f), new Vector2(.5f,.5f), new Vector2(.15f,.5f),
        new Vector2(.15f,.8f), new Vector2(.5f,.8f), new Vector2(.85f,.8f)
    };
    static double Now => Time.realtimeSinceStartupAsDouble;
    WebCamTexture webcam;
    readonly global::GazeCaptureGuard guard = new();
    UniGazeUnityClient client;
    double started, pointStarted, lastFaceTime = -1, lastCameraUpdate;
    double nextObservation;
    string seatState;
    int captureWidth, captureHeight, captureRotation, viewportWidth, viewportHeight, trackingHeight;
    bool captureMirrored;
    Vector2? smoothedGaze, rawGaze;
    Quaternion? head;
    Quaternion? stableHead;
    readonly UniGazeHeadFilter headFilter = new UniGazeHeadFilter();

    double? receivedAt;
    Vector2? interactionGaze;
    readonly UniGazeCursorFilter laptopCursor = new UniGazeCursorFilter(.45);
    readonly UniGazeCursorFilter cursorFilter = new UniGazeCursorFilter();
    FrameTimings frameTimings;

    sealed class FrameTimings
    {
        readonly List<double> agesMs = new List<double>();
        double windowStart, totalCaptureToJpegMs;
        int valid, validWithin150, validWithin250;

        public void Observe(UniGazeReply frame)
        {
            double receivedAt = frame.sampleTime + frame.ageAtRead;
            if (agesMs.Count == 0) windowStart = receivedAt;
            agesMs.Add(frame.ageAtRead * 1000);
            totalCaptureToJpegMs += frame.ageAtJpeg * 1000;
            if (frame.workerValid)
            {
                valid++;
                if (frame.ageAtRead <= .15) validWithin150++;
                if (frame.ageAtRead <= .25) validWithin250++;
            }
            if (receivedAt - windowStart >= 5) Flush();
        }

        public void Flush()
        {
            int frames = agesMs.Count;
            if (frames == 0) return;
            agesMs.Sort();
            double median = (agesMs[(frames - 1) / 2] + agesMs[frames / 2]) / 2;
            double p95 = agesMs[(int)Math.Ceiling(.95 * frames) - 1];
            Debug.Log(FormattableString.Invariant($"UNIGAZE_FRAME_TIMING frames={frames} valid={valid} validWithin150ms={validWithin150} validWithin250ms={validWithin250} captureToReadMedianMs={median:F1} captureToReadP95Ms={p95:F1} captureToJpegMeanMs={totalCaptureToJpegMs / frames:F1}"));
            agesMs.Clear();
            totalCaptureToJpegMs = 0;
            valid = validWithin150 = validWithin250 = 0;
        }
    }

    public void StartCamera()
    {
        StopCamera();
        try
        {
            var cameras = WebCamTexture.devices;
            if (cameraIndex < 0 || cameraIndex >= cameras.Length)
                throw new InvalidOperationException("선택한 웹캠을 찾을 수 없습니다.");
            webcam = new WebCamTexture(cameras[cameraIndex].name, 1920, 1080, 30);
            webcam.Play();
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("UNIGAZE_FRAME_DIAGNOSTICS")))
                frameTimings = new FrameTimings();
            client = new UniGazeUnityClient();
            client.Start(modelRoot);
            started = lastCameraUpdate = Now;
            Phase = Stage.Starting;
            Status = "카메라와 모델 준비 중… 첫 실행은 시간이 걸릴 수 있습니다.";
        }
        catch (Exception e) { Fail(e.Message); }
    }

    public bool BeginCalibration()
    {
        if (Phase != Stage.Preview && Phase != Stage.Tracking) return false;
        // Update owns the request queue. Drain the outstanding preview frame before sending reset.
        InvalidateInput();
        Phase = Stage.Resetting;
        Status = "새 보정을 준비합니다.";
        return true;
    }

    public void StopCamera()
    {
        if (webcam != null)
            Debug.Log($"[FlowFinalGaze] camera-stop phase={Phase} accepted={PointIndex}/{PointCount}");
        guard.Reset();
        nextObservation=0;
        seatState=null;
        HasCameraFrame = false;
        frameTimings?.Flush();
        frameTimings = null;
        client?.Dispose();
        client = null;
        if (webcam != null)
        {
            webcam.Stop();
            Destroy(webcam);
            webcam = null;
        }
        InvalidateInput();
        Phase = Stage.Idle;
        Status = "";
    }

    void InvalidateInput()
    {
        Epoch++;
        rawGaze = smoothedGaze = null;
        head = stableHead = null;
        headFilter.Reset();
        laptopCursor.Reset();
        interactionGaze = null;
        receivedAt = null;
        lastFaceTime = -1;
        cursorFilter.Reset();
    }

    void Fail(string message, string reason = "worker")
    {
        Debug.LogWarning($"[FlowFinalGaze] failure={reason} phase={Phase} accepted={PointIndex}/{PointCount} samples={PointSampleCount}");
        StopCamera();
        Status = message;
        Phase = Stage.Error;
    }

    void OnDisable() => StopCamera();

    void Update()
    {
        if (client == null || webcam == null) return;
        try
        {
            if (!string.IsNullOrEmpty(client.Error)) { Fail(client.Error); return; }
            bool freshFrame = webcam.didUpdateThisFrame && webcam.width > 16 && webcam.height > 16;
            if (freshFrame)
            {
                HasCameraFrame = true;
                lastCameraUpdate = Now;
                guard.Observe(lastCameraUpdate);
            }
            if (Now - lastCameraUpdate >= 12) { Fail("카메라 영상이 중단됐습니다. 카메라 사용 앱을 닫고 다시 연결해 주세요.", "camera-timeout"); return; }
            if (Phase == Stage.Tracking && HasCameraFrame && guard.TryReconnect(Now, lastCameraUpdate))
            {
                // Retain the calibrated worker. Do not reset the 12-second limit
                // or allow a reply from the old texture to become a new fixation.
                InvalidateInput();
                HasCameraFrame = false;
                string device = webcam.deviceName;
                webcam.Stop();
                Destroy(webcam);
                webcam = new WebCamTexture(device, captureWidth, captureHeight, 30);
                webcam.Play();
                Debug.LogWarning("[FlowFinalGaze] camera-reconnect");
                return;
            }
            if (Phase == Stage.Tracking && !HasCameraFrame) return;
            if ((Phase == Stage.Collecting || Phase == Stage.Tracking || Phase == Stage.Fitting) &&
                (Screen.width != viewportWidth || Screen.height != viewportHeight || TrackingHeightPixels != trackingHeight ||
                 (freshFrame && (webcam.width != captureWidth || webcam.height != captureHeight ||
                  webcam.videoRotationAngle != captureRotation || webcam.videoVerticallyMirrored != captureMirrored))))
            {
                Fail("화면 또는 카메라 방향이 바뀌었습니다. 새 크기에서 다시 보정해 주세요.", "geometry"); return;
            }
            if (Phase == Stage.Collecting && Now - pointStarted >= 30)
            {
                Fail("해당 점에서 눈을 충분히 추적하지 못했습니다. 조명과 카메라 위치를 확인하고 다시 시작해 주세요.", "point-timeout");
                return;
            }
            if (client.TryRead(out var response)) Handle(response);
            if (client == null) return;
            if (client.Busy) return;
            switch (Phase)
            {
                case Stage.Resetting: client.TryReset(); break;
                case Stage.Fitting: client.TryFit(); break;
                case Stage.Collecting:
                    // Keep observing the same seat during flights, never use a moving target as a label.
                    if (Now < pointStarted + .85)
                    {
                        if (Now >= nextObservation && Now < pointStarted + .64 && client.TryFrame(webcam, Epoch))
                            nextObservation=Now+.12;
                        break;
                    }
                    client.TryFrame(webcam, Epoch, PointIndex, CalibrationTarget - Vector2.one * .5f);
                    break;
                case Stage.Preview:
                case Stage.Tracking:
                    client.TryFrame(webcam, Epoch); break;
            }
        }
        catch (Exception e) { Fail(e.Message); }
    }

    void Handle(UniGazeReply reply)
    {
        if (reply.op == "frame" && reply.cameraSession != Epoch) return;
        if (!reply.ok) { Fail(reply.error); return; }
        switch (reply.op)
        {
            case "init":
                if (Phase == Stage.Starting) { Phase = Stage.Preview; Status = "얼굴과 눈 추적을 기다리는 중…"; }
                break;
            case "reset":
                viewportWidth = Screen.width; viewportHeight = Screen.height;
                trackingHeight = TrackingHeightPixels;
                captureWidth = webcam.width; captureHeight = webcam.height;
                captureRotation = webcam.videoRotationAngle; captureMirrored = webcam.videoVerticallyMirrored;
                PointIndex = PointSampleCount = 0; pointStarted = Now; Phase = Stage.Collecting;
                break;
            case "fit":
                if (!reply.calibrated) { Fail("보정 모델을 만들 수 없습니다.", "fit"); return; }
                Phase = Stage.Tracking; Status = "시선 보정 완료";
                Debug.Log($"[FlowFinalGaze] fit=ok accepted={PointIndex}/{PointCount}");
                break;
            case "frame":
                if (!reply.HasViewer) lastFaceTime=-1;
                if (seatState!=reply.visitorState)
                {
                    seatState=reply.visitorState;
                    Debug.Log($"[FlowFinalGaze] seat={seatState} faces={reply.measuredFaces} selected={reply.visitorSelected}");
                }
                if (Phase==Stage.Collecting && reply.point<0) return;
                ObserveFrame(reply);
                frameTimings?.Observe(reply);
                if (Phase == Stage.Preview)
                    Status = reply.workerValid && !reply.valid
                        ? "얼굴은 보이지만 추적 결과가 늦게 도착하고 있어요. 보정을 시작하려면 0.25초 이내에 결과가 필요해요."
                        : "얼굴과 눈 추적을 기다리는 중…";
                if (Phase != Stage.Collecting || reply.point != PointIndex) return;
                if (!reply.valid || reply.sampleTime < pointStarted + .85 || reply.ageAtRead > .25) return;
                // The worker count can include valid images whose replies expired in transit.
                PointSampleCount = Mathf.Min(reply.count, PointSampleCount + 1);
                if (PointSampleCount < 6 || Now - pointStarted < 1.8) return;
                int acceptedIndex = PointIndex;
                Vector2 acceptedTarget = CalibrationTarget;
                PointIndex++;
                Debug.Log($"[FlowFinalGaze] point-accepted={PointIndex}/{PointCount} samples={PointSampleCount}");
                PointSampleCount = 0;
                pointStarted = Now + Mathf.Max(0f, PointTransitionSeconds);
                if (PointIndex >= targets.Length) { Phase = Stage.Fitting; Status = "시선 보정 계산 중…"; }
                CalibrationPointAccepted?.Invoke(acceptedIndex, acceptedTarget);
                break;
        }
    }

    void ObserveFrame(UniGazeReply reply)
    {
        SampleTime = reply.sampleTime;
        receivedAt = SampleTime + reply.ageAtRead;
        bool fresh = reply.ageAtRead >= 0 && reply.ageAtRead <= .25;
        head = fresh && reply.hasHead ? HeadOrientation(reply.headRotation) : null;
        if (head.HasValue) stableHead = headFilter.Step(head.Value, SampleTime);
        else { stableHead = null; headFilter.Reset(); }
        if (fresh && reply.valid) lastFaceTime = SampleTime;
        rawGaze = smoothedGaze = null;
        interactionGaze = null;
        if (!IsCalibrated || !reply.valid || !reply.calibrated || !fresh) return;
        var position = new Vector2(.5f + reply.x, .5f - reply.y);
        if (!float.IsFinite(position.x) || !float.IsFinite(position.y)) return;
        // The accuracy check also measures fresh raw positions outside the game screen.
        if (reply.ageAtRead <= .15) rawGaze = position;
        if (position.x < 0 || position.y < 0 || position.x > 1 || position.y > 1) return;
        if (rawGaze.HasValue)
            smoothedGaze = cursorFilter.Step(position, SampleTime, viewportWidth, TrackingHeightPixels);
        if (LaptopMode)
            interactionGaze = laptopCursor.Step(position, SampleTime, viewportWidth, TrackingHeightPixels);
    }

    public static Quaternion? HeadOrientation(float[] r)
    {
        if (r == null || r.Length != 9) return null;
        foreach (float component in r) if (!float.IsFinite(component)) return null;
        // The model's +Z points back into the head and +Y points down. Using both columns
        // in participant coordinates makes a right/up turn yield +X/+Y relative drag.
        var forward = new Vector3(r[2], r[5], r[8]);
        var up = new Vector3(r[1], r[4], r[7]);
        if (forward.sqrMagnitude < .01f || Vector3.Cross(forward, up).sqrMagnitude < .01f) return null;
        return Quaternion.LookRotation(forward, up);
    }

}
}
