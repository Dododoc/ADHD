// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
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
        public int point = -1;
        public double visitorTime;
        public float[] target;
    }

    const double MaxFrameAgeSeconds = 0.25;
    Process worker;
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

    public void Start(string explicitModelRoot = null)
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
                Arguments = "-B -u flow_visitor.py FlowFinalOriginal",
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
            if (File.Exists(Path.Combine(path, "FlowFinalOriginal", "unity_worker.py"))) return path;
            throw new DirectoryNotFoundException("UniGaze 모듈 경로를 확인해 주세요: " + path);
        }
        for (var dir = new DirectoryInfo(Application.dataPath); dir != null; dir = dir.Parent)
        {
            string portable = Path.Combine(dir.FullName, "UniGazeRuntime");
            if (File.Exists(Path.Combine(portable, "FlowFinalOriginal", "unity_worker.py"))) return portable;
            string candidate = Path.Combine(dir.FullName, "ModelComparison");
            if (File.Exists(Path.Combine(candidate, "FlowFinalOriginal", "unity_worker.py"))) return candidate;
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
                if (File.Exists(Path.Combine(path, "FlowFinalOriginal", "unity_worker.py"))) return path;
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

    public bool TryReset() => Available && Submit(new Request { op = "reset" });
    public bool TryFit() => Available && Submit(new Request { op = "fit" });

    public bool TryFrame(WebCamTexture camera, int cameraSession, int point = -1, Vector2 centeredTarget = default)
    {
        if (!Available) return false;
        try
        {
            double capturedAt = Time.realtimeSinceStartupAsDouble;
            if (!sampler.TryCapture(camera, out byte[] uprightJpeg)) return false;
            return TryJpeg(uprightJpeg, capturedAt, cameraSession, point, centeredTarget);
        }
        catch (Exception e) { Fail("카메라 입력 오류: " + e.Message); return false; }
    }

    public bool TryJpeg(byte[] uprightJpeg, double capturedAt, int cameraSession, int point = -1, Vector2 centeredTarget = default)
    {
        if (!Available || uprightJpeg == null || uprightJpeg.Length == 0) return false;
        double jpegReadyAt = Time.realtimeSinceStartupAsDouble;
        if (!double.IsFinite(capturedAt) || capturedAt > jpegReadyAt ||
            jpegReadyAt - capturedAt > MaxFrameAgeSeconds) return false;
        ageAtJpeg = jpegReadyAt - capturedAt;
        return Submit(new Request
        {
            op = "frame",
            visitorTime = capturedAt,
            jpeg = Convert.ToBase64String(uprightJpeg),
            point = point,
            target = point < 0 ? null : new[] { centeredTarget.x, centeredTarget.y }
        }, capturedAt, cameraSession);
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
            if (line == null) throw new EndOfStreamException(ExitMessage());
            var result = JsonUtility.FromJson<UniGazeReply>(line);
            if (result == null || result.id != sent.id)
                throw new InvalidDataException("UniGaze 응답 번호가 일치하지 않습니다.");
            result.op = sent.op;
            result.point = sent.point;
            result.sampleTime = sampleTime;
            result.cameraSession = session;
            if (sent.op == "frame")
            {
                result.ageAtRead = Time.realtimeSinceStartupAsDouble - sampleTime;
                if (result.ok && !result.HasViewer)
                {
                    result.valid = result.hasHead = false;
                }
                result.ageAtJpeg = ageAtJpeg;
                result.workerValid = result.ok && result.valid;
                if (result.ageAtRead > MaxFrameAgeSeconds)
                {
                    result.valid = false;
                    result.hasHead = false;
                    result.reason = "stale";
                }
            }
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
public sealed class UniGazeReply
{
    public int id, count;
    public bool ok, valid, calibrated, hasHead;
    public float x, y;
    public float[] headRotation;
    public string reason, error;
    public bool seatTracking;
    public string visitorState;
    public int measuredFaces, visitorSelected;
    public bool HasViewer => seatTracking && visitorState=="locked" &&
                             visitorSelected>=0 && visitorSelected<measuredFaces;

    // Local request metadata. The worker cannot supply its own capture clock.
    [NonSerialized] public string op;
    [NonSerialized] public int point, cameraSession;
    [NonSerialized] public double sampleTime, ageAtRead, ageAtJpeg;
    [NonSerialized] public bool workerValid;
}
}
