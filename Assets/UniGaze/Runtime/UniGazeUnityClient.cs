using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Main-thread API. The child process owns inference only; the caller owns the webcam.
public sealed class UniGazeUnityClient : IDisposable
{
    [Serializable]
    sealed class Request
    {
        public int id;
        public string op;
        public string jpeg;
        public double pairCaptureTime;
        public double visitorTime;
        [NonSerialized] public UniGazeCameraSampler.Frame borrowed;
        [NonSerialized] public long captureTick;
        [NonSerialized] public bool skipped;
        public int point = -1;
        public float[] target;
        public bool naturalEyeCalibration;
        public bool ambientLandmarks;
        public UniGazeEyeSample[] eyes;
        public int[] acceptedFrameIds;
        public bool onePass;
        public bool fixationValidation;
        public bool compareFixations;
        public bool meterTrackingLight;
#if UNITY_EDITOR
        public string visitorPhase;
        public bool keepVisitor, confirmVisitor;
#endif
    }

    const double MaxFrameAgeSeconds = 0.25;
    Process worker;
    bool meterTrackingLight, fullVisit;
    Task<string> pending;
    Request sent;
    double sampleTime, submittedAt, ageAtJpeg;
    int session, nextId;
    bool disposed;
    string lastStderr;
    readonly object stderrLock = new object();
    readonly UniGazeCameraSampler sampler = new UniGazeCameraSampler();

    public bool Busy => pending != null;
    public string Error { get; private set; }
    public string ModelRoot { get; private set; }
    public bool LaptopMode { get; private set; }
    public bool AmbientLandmarks { get; set; }
    public bool PreserveDarkFrameDetail { get; set; }
#if UNITY_EDITOR
    public string VisitorPhase { get; set; }
    public double VisitorStarted { get; set; }
    public bool ConfirmVisitor { get; set; }
    public static event Action<UniGazeReply> VisitorObserved;
    public const string AnchorSession = "FlowFinal.LiveGaze.AnchorForPlay";
    public const string FriendPlusKey = "FlowFinal.LiveGaze.FriendPlus";
    public const string EyePairKey = "FlowFinal.LiveGaze.EyePair";
    const string ArtworkSession = "EyeTrackingDevelopment.FlowFinal.Once";
    public static bool EyePair => !UniGazeTracker.Exhibition && FriendPlus && UnityEditor.SessionState.GetBool(EyePairKey, false);
    public static bool FriendPlus => UniGazeTracker.Exhibition || UniGazeTracker.FriendTrial &&
        UnityEditor.SessionState.GetBool(FriendPlusKey, false);
#else
    public static bool EyePair => false;
    public static bool FriendPlus => UniGazeTracker.Exhibition;
#endif

    public void Start(string explicitModelRoot = null, int captureWidth = 0, int captureHeight = 0)
    {
        if (disposed || worker != null || Error != null) return;
        try
        {
            ModelRoot = FindModelRoot(explicitModelRoot);
            string configuredMode = Environment.GetEnvironmentVariable("UNIGAZE_LAPTOP_MODE");
            // Unity Hub does not inherit the laptop launcher's variables. Use its prepared
            // Intel GPU profile when available, while allowing an explicit 0/1 override.
            LaptopMode = string.IsNullOrWhiteSpace(configuredMode)
                ? SystemInfo.graphicsDeviceVendorID == 0x8086
                    && File.Exists(Path.Combine(ModelRoot, "laptop_inference", "ir", "fan1.xml"))
                : configuredMode == "1";
            sampler.LaptopMode = LaptopMode;
            var options = new ProcessStartInfo
            {
                Arguments = "-u unity_worker.py",
                WorkingDirectory = ModelRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            options.FileName = Path.Combine(ModelRoot, "python", "python.exe");
            if (!File.Exists(options.FileName)) ConfigureDevelopmentInterpreter(options);
            options.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            options.EnvironmentVariables["PYTHONNOUSERSITE"] = "1";
            options.EnvironmentVariables["UNIGAZE_LAPTOP_MODE"] = LaptopMode ? "1" : "0";
            options.EnvironmentVariables["UNIGAZE_COMPARE_NATIVE_FACE"] = "0";
            options.EnvironmentVariables["UNIGAZE_COMPARE_PEAKS"] = "0";
            options.EnvironmentVariables["UNIGAZE_ANCHOR_METRICS"] = "0";
            // Never fall back to a different calibration model for this session.
            bool exhibition = UniGazeTracker.Exhibition;
            if (exhibition) options.EnvironmentVariables.Remove("UNIGAZE_FRAME_DIAGNOSTICS");
            if (UniGazeTracker.FriendTrial)
            {
                if (!File.Exists(Path.Combine(ModelRoot, "FriendOriginal", "unity_worker.py")))
                    throw new FileNotFoundException("FriendOriginal 시선 모듈이 없습니다.");
                fullVisit = exhibition;
                bool paired = exhibition, dimCheck = false;
#if UNITY_EDITOR
                if (!exhibition)
                {
                    fullVisit = !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(ArtworkSession, ""));
                    paired = fullVisit && UnityEditor.SessionState.GetBool(ArtworkSession + ".Paired", false);
                    dimCheck = paired && !UnityEditor.SessionState.GetBool(FlowTestFrames.OptOut, false);
                }
#endif
                if (fullVisit && (!File.Exists(Path.Combine(ModelRoot, "flow_visitor.py")) ||
                                  !File.Exists(Path.Combine(ModelRoot, "visitor_track.py"))))
                    throw new FileNotFoundException("UniGazeRuntime 관람자 추적 모듈이 없습니다.");
                options.EnvironmentVariables["FLOW_SEAT_FOLLOW"] = paired ? "1" : "0";
                options.EnvironmentVariables["FLOW_SEAT_RETURN"] = paired ? "1" : "0";
                options.EnvironmentVariables["FLOW_DIM_CHECK"] = dimCheck ? "1" : "0";
                options.Arguments = fullVisit ? "-B -u flow_visitor.py FriendOriginal" : "-B -u FriendOriginal/unity_worker.py";
                options.EnvironmentVariables["UNIGAZE_FRIEND_METRICS"] = FriendPlus ? "1" : "0";
                options.EnvironmentVariables["UNIGAZE_EYE_PAIR"] = EyePair ? "1" : "0";
            }
#if UNITY_EDITOR
            bool comparison = !exhibition && UnityEditor.SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false);
            if (comparison &&
                UnityEditor.SessionState.GetBool(AnchorSession, false))
                options.EnvironmentVariables["UNIGAZE_ANCHOR_METRICS"] = "1";
            if (!LaptopMode && comparison &&
                UnityEditor.SessionState.GetBool("FlowFinal.LiveGaze.NativeFaceForPlay", false))
                options.EnvironmentVariables["UNIGAZE_COMPARE_NATIVE_FACE"] = "1";
            if (!LaptopMode && comparison &&
                UnityEditor.SessionState.GetBool("FlowFinal.LiveGaze.PeakForPlay", false))
                options.EnvironmentVariables["UNIGAZE_COMPARE_PEAKS"] = "1";
#endif
            if (captureWidth > 0 && captureHeight > 0)
            {
                options.EnvironmentVariables["UNIGAZE_CAPTURE_WIDTH"] = captureWidth.ToString();
                options.EnvironmentVariables["UNIGAZE_CAPTURE_HEIGHT"] = captureHeight.ToString();
            }
            worker = new Process { StartInfo = options };
            worker.ErrorDataReceived += OnStderr;
            worker.Start();
            worker.BeginErrorReadLine();
            Submit(new Request { op = "init" });
        }
        catch (Exception e) { Fail(e.Message); }
    }

    void ConfigureDevelopmentInterpreter(ProcessStartInfo options)
    {
        string venv = Path.Combine(ModelRoot, ".venv");
        string launcher = Path.Combine(venv, "Scripts", "python.exe");
        if (!File.Exists(launcher)) throw new FileNotFoundException("UniGaze Python 환경이 없습니다.", launcher);

        // The Windows venv executable forwards to another python.exe. Own the actual interpreter
        // and give it the launcher's venv identity so killing this client also releases CUDA.
        string pythonHome = null;
        foreach (string line in File.ReadLines(Path.Combine(venv, "pyvenv.cfg")))
            if (line.StartsWith("home = ", StringComparison.OrdinalIgnoreCase))
                pythonHome = line.Substring(7).Trim();
        options.FileName = Path.Combine(pythonHome ?? "", "python.exe");
        if (string.IsNullOrEmpty(pythonHome) || !File.Exists(options.FileName))
            throw new FileNotFoundException("UniGaze Python 실행 파일을 찾을 수 없습니다.", options.FileName);
        options.EnvironmentVariables["__PYVENV_LAUNCHER__"] = launcher;
    }

    public static string FindModelRoot(string explicitRoot = null)
    {
        string configured = string.IsNullOrWhiteSpace(explicitRoot)
            ? Environment.GetEnvironmentVariable("UNIGAZE_MODEL_ROOT") : explicitRoot;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            string path = Path.GetFullPath(configured);
            if (File.Exists(Path.Combine(path, "unity_worker.py"))) return path;
            throw new DirectoryNotFoundException("UniGaze 모듈 경로를 확인해 주세요: " + path);
        }
        for (var dir = new DirectoryInfo(Application.dataPath); dir != null; dir = dir.Parent)
        {
            string portable = Path.Combine(dir.FullName, "UniGazeRuntime");
            if (File.Exists(Path.Combine(portable, "unity_worker.py"))) return portable;
            string candidate = Path.Combine(dir.FullName, "ModelComparison");
            if (File.Exists(Path.Combine(candidate, "unity_worker.py"))) return candidate;
        }
#if UNITY_EDITOR
        // A local editor can reuse an installed worker without shipping its path in a scene.
        var projectRoot = Directory.GetParent(Application.dataPath);
        string settings = Path.Combine(projectRoot.FullName, "UserSettings", "UniGazeModelRoot.txt");
        if (File.Exists(settings))
        {
            string localRoot = File.ReadAllText(settings).Trim();
            if (localRoot.Length != 0)
            {
                string path = Path.GetFullPath(Path.Combine(projectRoot.FullName, localRoot));
                if (File.Exists(Path.Combine(path, "unity_worker.py"))) return path;
            }
        }
#endif
        throw new DirectoryNotFoundException("UniGazeRuntime 폴더를 게임 옆에 두거나 UNIGAZE_MODEL_ROOT에 경로를 지정하세요.");
    }

    void OnStderr(object sender, DataReceivedEventArgs args)
    {
        if (string.IsNullOrWhiteSpace(args.Data)) return;
        lock (stderrLock) lastStderr = args.Data.Length > 500 ? args.Data.Substring(0, 500) : args.Data;
    }

    bool Available => !disposed && worker != null && pending == null && Error == null;

    public bool TryReset()
    {
        var request = new Request { op = "reset" };
#if UNITY_EDITOR
        request.keepVisitor = !string.IsNullOrEmpty(VisitorPhase);
#endif
        return Available && Submit(request);
    }
    public bool TryFit(int[] acceptedFrameIds = null, bool onePass = false, bool fixationValidation = false)
    {
        if (!Available) return false;
        var request = new Request { op = "fit", acceptedFrameIds = acceptedFrameIds,
            onePass = onePass, fixationValidation = fixationValidation };
#if UNITY_EDITOR
        request.compareFixations = !UniGazeTracker.Exhibition && fixationValidation &&
            UnityEditor.SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false);
#endif
        return Submit(request);
    }
    public bool TryFitEyes(UniGazeEyeSample[] eyes) =>
        Available && Submit(new Request { op = "fit-eyes", eyes = eyes });

    public bool TryFrame(WebCamTexture camera, int cameraSession, int point = -1, Vector2 centeredTarget = default,
        bool naturalEyeCalibration = false)
    {
        if (!Available) return false;
        try
        {
            double capturedAt = Time.realtimeSinceStartupAsDouble;
            if (fullVisit)
            {
                long tick = Stopwatch.GetTimestamp();
                if (!sampler.TryBorrow(camera, out var frame, PreserveDarkFrameDetail)) return false;
                var request = FrameRequest(capturedAt, point, centeredTarget, naturalEyeCalibration);
                request.borrowed = frame;
                request.captureTick = tick;
                return Submit(request, capturedAt, cameraSession);
            }
            if (!sampler.TryCapture(camera, out byte[] uprightJpeg, PreserveDarkFrameDetail)) return false;
            return TryJpeg(uprightJpeg, capturedAt, cameraSession, point, centeredTarget, naturalEyeCalibration);
        }
        catch (Exception e) { Fail("카메라 입력 오류: " + e.Message); return false; }
    }

    public bool TryJpeg(byte[] uprightJpeg, double capturedAt, int cameraSession, int point = -1, Vector2 centeredTarget = default,
        bool naturalEyeCalibration = false)
    {
        if (!Available || uprightJpeg == null || uprightJpeg.Length == 0) return false;
        double jpegReadyAt = Time.realtimeSinceStartupAsDouble;
        if (!double.IsFinite(capturedAt) || capturedAt > jpegReadyAt ||
            jpegReadyAt - capturedAt > MaxFrameAgeSeconds) return false;
        ageAtJpeg = jpegReadyAt - capturedAt;
        var request = FrameRequest(capturedAt, point, centeredTarget, naturalEyeCalibration);
        request.jpeg = Convert.ToBase64String(uprightJpeg);
        return Submit(request, capturedAt, cameraSession);
    }

    Request FrameRequest(double capturedAt, int point, Vector2 centeredTarget, bool naturalEyeCalibration)
    {
        return new Request
        {
            op = "frame",
            point = point,
            naturalEyeCalibration = point >= 0 && naturalEyeCalibration,
            pairCaptureTime = capturedAt,
#if UNITY_EDITOR
            visitorPhase = VisitorPhase,
            visitorTime = VisitorPhase == null ? capturedAt : capturedAt - VisitorStarted,
            confirmVisitor = ConfirmVisitor,
#else
            visitorTime = capturedAt,
#endif
            ambientLandmarks = AmbientLandmarks,
            meterTrackingLight = point < 0 && meterTrackingLight,
            target = point < 0 ? null : new[] { centeredTarget.x, centeredTarget.y }
        };
    }

    bool Submit(Request request, double capture = 0, int cameraSession = 0)
    {
        request.id = ++nextId;
        sent = request;
        sampleTime = capture;
        session = cameraSession;
        submittedAt = Time.realtimeSinceStartupAsDouble;
        var process = worker;
        pending = Task.Run(() =>
        {
            // Busy owns this buffer through TryRead. No additional queue, texture
            // calls or main-thread wait, and the original capture clock is retained.
            if (request.borrowed.Present)
            {
                var bytes = request.borrowed.Encode();
                request.borrowed = default;
                ageAtJpeg = (Stopwatch.GetTimestamp() - request.captureTick) / (double)Stopwatch.Frequency;
                if (bytes == null || bytes.Length == 0 || ageAtJpeg > MaxFrameAgeSeconds)
                {
                    request.skipped = true;
                    return string.Empty;
                }
                request.jpeg = Convert.ToBase64String(bytes);
            }
            string line = JsonUtility.ToJson(request);
            process.StandardInput.WriteLine(line);
            process.StandardInput.Flush();
            return process.StandardOutput.ReadLine();
        });
        return true;
    }

    public bool TryRead(out UniGazeReply reply)
    {
        reply = null;
        if (pending == null)
        {
            if (Available && worker.HasExited) Fail(ExitMessage());
            return false;
        }
        if (!pending.IsCompleted)
        {
            double timeout = sent.op == "init" ? 180 : 30;
            if (Time.realtimeSinceStartupAsDouble - submittedAt > timeout)
                Fail("UniGaze 응답 시간 초과 (" + sent.op + ")");
            return false;
        }
        var task = pending;
        pending = null;
        try
        {
            string line = task.GetAwaiter().GetResult();
            if (sent.skipped) return false; // Nothing sent to Python for this expired input.
            if (line == null) throw new EndOfStreamException(ExitMessage());
            var result = JsonUtility.FromJson<UniGazeReply>(line);
            if (result == null || result.id != sent.id)
                throw new InvalidDataException("UniGaze 응답 번호가 일치하지 않습니다.");
            result.op = sent.op;
            if (sent.op == "reset") meterTrackingLight = false;
            if (sent.op == "fit") meterTrackingLight = sent.compareFixations && result.ok;
            result.point = sent.point;
            result.sampleTime = sampleTime;
            result.cameraSession = session;
            if (sent.op == "frame")
            {
                result.ageAtRead = Time.realtimeSinceStartupAsDouble - sampleTime;
                result.ageAtJpeg = ageAtJpeg;
                if (result.seatTracking && !result.HasViewer)
                    result.valid = result.hasHead = result.probeAvailable = false;
                result.workerValid = result.ok && result.valid;
                if (result.ageAtRead > MaxFrameAgeSeconds)
                {
                    result.valid = false;
                    result.hasHead = false;
                    result.reason = "stale";
                }
            }
#if UNITY_EDITOR
            if (!UniGazeTracker.Exhibition) FlowTestFrames.Store(sent.jpeg,sent.target,result);
            if (!string.IsNullOrEmpty(sent.visitorPhase) && result.ok)
            {
                if (string.IsNullOrEmpty(result.visitorState))
                    throw new InvalidDataException("시선 모듈에서 관람자 고정 상태를 받지 못했습니다.");
                VisitorObserved?.Invoke(result);
            }
            if (sent.compareFixations)
            {
                if (!string.IsNullOrEmpty(result.comparisonVisit))
                    UnityEngine.Debug.Log($"[UniGaze paired fit] visit={result.comparisonVisit}");
                if (result.fixationComparison?.current != null && result.fixationComparison.candidate != null)
                    UnityEngine.Debug.Log($"[UniGaze paired fit] current={result.fixationComparison.current} candidate={result.fixationComparison.candidate} robust={result.robustVerdict} points={result.robustPoints}/9 hits={result.robustHits}/{result.robustTotal}");
                else
                    UnityEngine.Debug.LogWarning("[UniGaze paired fit] unavailable " + result.fixationComparisonError);
            }
#endif
            reply = result;
            return true;
        }
        catch (Exception e) { Fail(e.Message); return false; }
    }

    string ExitMessage()
    {
        lock (stderrLock) return "UniGaze 프로세스 종료. " + lastStderr;
    }

    void Fail(string message)
    {
        Error = message;
        Dispose();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        sampler.Dispose();
        var process = worker;
        worker = null;
        if (process == null) return;
        // No queued frames or shared server to drain. This handle is our own Python process.
        try { if (!process.HasExited) process.Kill(); }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception e) { UnityEngine.Debug.LogWarning(e.Message); }
        if (pending != null)
        {
            pending.ContinueWith(t => { var observed = t.Exception; process.Dispose(); }, TaskScheduler.Default);
            pending = null;
        }
        else process.Dispose();
    }
}

[Serializable]
public sealed class UniGazeEyeSample
{
    public string label;
    public float[] ear;
}

[Serializable]
public sealed class UniGazeEyeMeter
{
    public int count;
    public float meanLuma, meanContrast;
}

[Serializable]
public sealed class UniGazeExposureDetail
{
    public int frame, left, right, both, region;
    public UniGazeEyeMeter leftRejected, rightRejected;
}

[Serializable]
public sealed class UniGazeTargetCheck
{
    public int attempts, exposureFrames, noFaceFrames, multipleFaceFrames, blinkFrames, otherFrames;
    public int accepted, trainingOpen, trainingUsed, heldOut, @checked, hits, insideTolerance;
    public int eyeMetered;
    public float medianDx, medianDy, meanLeftLuma, meanRightLuma;
    public float spreadX, spreadY;
    public float meanLeftContrast, meanRightContrast;
    public int tailMisses, contrastMetered;
    public bool fixationStable;
    public UniGazeExposureDetail exposureDetail;
}

#if UNITY_EDITOR
[Serializable]
public sealed class UniGazeFitSummary
{
    public string coverage, issue;
    public int validated, cells, hits, total, inTolerance, evaluated;
    public int[] recovered;

    public override string ToString() =>
        $"{coverage}({issue}, points={validated}/9, cells={cells}, qualified={hits}/{total}, " +
        $"inTolerance={inTolerance}/{evaluated}, recovered=[{string.Join(",", recovered ?? Array.Empty<int>())}])";
}

[Serializable]
public sealed class UniGazeFitComparison
{
    public UniGazeFitSummary current, candidate;
}
#endif

[Serializable]
public sealed class UniGazeReply
{
    public int id, count;
    public bool ok, valid, calibrated, hasHead, hasEyes, calibrationCandidate;
    public float x, y;
    public float[] headRotation;
    public float leftEar, rightEar;
    public string reason, error;
    public string inputReason;
    public bool meteredEyes;
    public int leftLuma, rightLuma;
    public string gazeCoverage, fitIssue, mappingMethod;
    public UniGazeTargetCheck[] targetChecks;
    // The paired path needs the selected seat, calibrated prediction and
    // measured posture from this same frame for the transition correction.
    public bool probeAvailable;
    public float[] probeOrigin, probeRotation, probeHead, probeFace;
    public int[] dimEyeV1;
    public int measuredFaces;
    public bool seatTracking;
    public int visitorSelected;
    public bool HasViewer => seatTracking ? visitorState=="locked" &&
        visitorSelected>=0 && visitorSelected<measuredFaces : measuredFaces==1;
#if UNITY_EDITOR
    public string pairReason;
    public float[] pairAngles, pairHead, pairEar;
    public float pairMs;
#endif
    public float[] measuredEar;
    public float[] inputPitchYaw;
    public float[] probeTimes;
    public int probeFlags;
    public float probeX, probeY, probePitch, probeYaw;
    public string probeReason;
    public string visitorState, visitorTrace;
#if UNITY_EDITOR
    public string robustVerdict, comparisonVisit;
    public int robustPoints, robustHits, robustTotal;
    public UniGazeFitComparison fixationComparison;
    public string fixationComparisonError;
#endif

    // Local request metadata. The worker cannot supply its own capture clock.
    [NonSerialized] public string op;
    [NonSerialized] public int point, cameraSession;
    [NonSerialized] public double sampleTime, ageAtRead, ageAtJpeg;
    [NonSerialized] public bool workerValid;
}

#if UNITY_EDITOR
// Only the explicit development trials arm the recorder. Ordinary play and builds never do.
public static class FlowTestFrames
{
    public const string OptOut="EyeTrackingDevelopment.SkipLocalFrames";
    public static bool Recording=>sink!=null;
    static Writer sink;
    public static void Begin(string archive)
    {
        End();
        if (UniGazeTracker.Exhibition || Application.isBatchMode || !Application.isPlaying || string.IsNullOrEmpty(archive) ||
            UnityEditor.SessionState.GetBool(OptOut,false) ||
            !UnityEditor.SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey,false)) return;
        try
        {
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ADHD","GazeTests");
            var path=Path.Combine(root,Path.GetFileNameWithoutExtension(archive));
            sink=new Writer(path,Screen.width,Screen.height,UniGazeTracker.FriendTrial);
            UnityEngine.Debug.Log("[GazeTests] 추적용 카메라 입력을 이 PC에 저장합니다. "+path);
        }
        catch(Exception e){UnityEngine.Debug.LogWarning("[GazeTests] 저장 시작 실패 "+e.Message);}
    }
    internal static void Store(string jpeg,float[] target,UniGazeReply r)
    {
        if(sink==null || (r.op!="frame" && r.op!="reset" && r.op!="fit"))return;
        try { sink.Add(jpeg,target,r); }
        catch(Exception e) { UnityEngine.Debug.LogWarning("[GazeTests] "+e.Message);End(); }
    }
    public static void End()
    {
        var last=sink; sink=null;
        if(last==null)return;
        try
        {
            last.Close();
            if(last.Dropped>0 || last.Error!=null) UnityEngine.Debug.LogWarning($"[GazeTests] 저장 누락 {last.Dropped} {last.Error}");
            else UnityEngine.Debug.Log($"[GazeTests] 카메라 입력 {last.Saved}개 저장 완료");
        }
        catch(Exception e){UnityEngine.Debug.LogWarning("[GazeTests] "+e.Message);}
    }
    [Serializable] sealed class Row
    {
        public string op,file,reason;
        public int id,point,epoch,faces;
        public int visitorSelected;
        public string visitorState;
        public double t,delay;
        public bool ok,valid,calibrated,workerValid;
        public float[] target,angles,uv,ear,face,head;
        public int[] light,dimEyeV1;
    }
    internal sealed class Writer
    {
        readonly System.Collections.Concurrent.BlockingCollection<(string row,string file,string encoded)> queue=new(16);
        readonly string dir;
        readonly Task saving;
        readonly DriveInfo device;
        int sequence;
        public int Dropped {get;private set;}
        public int Saved {get;private set;}
        public volatile string Error;
        public Writer(string path,int width,int height,bool friend)
        {
            dir=Path.GetFullPath(path);
            device=new DriveInfo(Path.GetPathRoot(dir));
            if(Directory.Exists(dir))throw new IOException("중복된 회차입니다.");
            if(device.AvailableFreeSpace<2L*1024*1024*1024)throw new IOException("저장 공간이 부족합니다.");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,"session.json"),
                "{\"schema\":1,\"width\":"+width+",\"height\":"+height+",\"worker\":\""+(friend?"FriendOriginal":"development")+"\"}");
            saving=Task.Run(Consume);
        }
        internal void Add(string jpeg,float[] target,UniGazeReply r)
        {
            if(Error!=null)throw new IOException(Error);
            string file=r.op=="frame" ? (++sequence).ToString("D6")+".jpg" : "";
            string row=JsonUtility.ToJson(new Row {
                file=file,id=r.id,epoch=r.cameraSession,op=r.op,ok=r.ok,point=r.point,target=target,
                t=r.sampleTime,delay=r.ageAtRead,workerValid=r.workerValid,valid=r.valid,reason=r.reason,
                calibrated=r.calibrated,faces=r.measuredFaces,ear=r.measuredEar,face=r.probeFace,
                visitorSelected=r.seatTracking?r.visitorSelected:-1, visitorState=r.visitorState,
                head=r.probeRotation,angles=r.inputPitchYaw,light=r.meteredEyes?new[]{r.leftLuma,r.rightLuma}:null,
                dimEyeV1=r.dimEyeV1,
                uv=r.probeAvailable?new[]{.5f+r.probeX,.5f-r.probeY}:null});
            if(!queue.TryAdd((row,file,jpeg)))
            {
                Dropped++;
                throw new IOException("저장 대기열 한도 초과");
            }
        }
        void Consume()
        {
            try
            {
                using var manifest=new StreamWriter(Path.Combine(dir,"frames.jsonl"),false,new UTF8Encoding(false)){AutoFlush=true};
                foreach(var item in queue.GetConsumingEnumerable())
                {
                    if(item.file.Length>0)
                    {
                        if(Saved%32==0 && device.AvailableFreeSpace<2L*1024*1024*1024)
                            throw new IOException("저장 공간이 부족합니다.");
                        File.WriteAllBytes(Path.Combine(dir,item.file),Convert.FromBase64String(item.encoded));
                        Saved++;
                    }
                    manifest.WriteLine(item.row);
                }
            }
            catch(Exception e){Error=e.Message;}
        }
        internal void Close()
        {
            queue.CompleteAdding();
            saving.GetAwaiter().GetResult();
            queue.Dispose();
            if(Error==null && Dropped==0) File.WriteAllText(Path.Combine(dir,"saved.count"),Saved.ToString());
        }
    }
}
#endif
