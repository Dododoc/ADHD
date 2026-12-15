using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Process = System.Diagnostics.Process;

// Invitation only. No recognition or storage of identity. The preview camera
// is transferred to the tracker before the first calibration frame.
public sealed class HeadStart : IDisposable
{
    public sealed class Hold
    {
        double last = -1;
        public bool Fired { get; private set; }

        public bool Observe(string state, double time)
        {
            if (Fired || !double.IsFinite(time) || time < 0 || time <= last) return false;
            last = time;
            // A single supported chin is the start event, independent of gaze readiness.
            Fired = state == "CHIN";
            return Fired;
        }
    }
    readonly UniGazeCameraSampler sampler = new() { LaptopMode = true };
    readonly Hold hold = new();
    readonly string device;
    WebCamTexture preview;
    Process worker;
    Task<string> pending;
    double sent, lastFrame;
    bool booting = true;
    public bool Ready { get; private set; }
    public double CaptureTime => sent;
    double lastFace = -1;
    public bool FaceVisible(double now) => lastFace >= 0 && now - lastFace < .4;

    public HeadStart(string root, string selected, double now)
    {
        device = selected;
        string folder = Path.Combine(Application.streamingAssetsPath, "FlowFinalInvitation");
        string exe = Path.Combine(UniGazeUnityClient.FindModelRoot(root), "python", "python.exe");
        if (!File.Exists(exe) || !File.Exists(Path.Combine(folder, "invitation.py")))
            throw new FileNotFoundException("손동작 인식 파일을 찾을 수 없습니다.");
        var info = new System.Diagnostics.ProcessStartInfo
        {
            FileName = exe, Arguments = "-B -u invitation.py", WorkingDirectory = folder,
            RedirectStandardInput = true, RedirectStandardOutput = true,
            UseShellExecute = false, CreateNoWindow = true
        };
        info.EnvironmentVariables["PYTHONNOUSERSITE"] = "1";
        info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        worker = Process.Start(info);
        sent = now;
        var pipe = worker;
        pending = Task.Run(() => Exchange(pipe, default));
    }

    static string Exchange(Process pipe, UniGazeCameraSampler.Frame frame)
    {
        try
        {
            if (frame.Present)
            {
                var data = frame.Encode();
                var input = pipe.StandardInput.BaseStream;
                input.Write(BitConverter.GetBytes(data.Length), 0, 4);
                input.Write(data, 0, data.Length);
                input.Flush();
            }
            return pipe.StandardOutput.ReadLine();
        }
        catch (Exception) { return null; } // A click may end the preview mid-read.
    }

    public bool Tick(double now)
    {
        if (pending != null)
        {
            if (now - sent > (booting ? 15 : 2)) throw new TimeoutException("손동작 인식 응답 지연");
            if (!pending.IsCompleted) return false;
            string reply = pending.Result;
            pending = null;
            if (reply == null) throw new IOException("손동작 인식 종료");
            if (booting)
            {
                if (reply != "READY") throw new IOException("손동작 인식 준비 실패");
                booting = false;
                preview = new WebCamTexture(device, 1920, 1080, 30);
                preview.Play();
                lastFrame = now;
            }
            else
            {
                Ready = true;
                if (now - sent >= .34) reply = "NONE";
                // Both CLEAR and CHIN require a face. Keep observing the preview
                // after the start event if the gaze worker is still loading.
                lastFace = reply == "CLEAR" || reply == "CHIN" ? sent : -1;
                if (hold.Observe(reply, sent)) return true;
            }
        }
        if (now - lastFrame > 8) throw new TimeoutException("시작 화면 카메라 응답 지연");
        // One job at a time. Capture upright pixels on Unity's thread and
        // encode off-thread. Never accumulate a queue of old gesture frames.
        if (now - sent >= (hold.Fired ? .10 : .04) && sampler.TryBorrow(preview, out var frame, false))
        {
            sent = lastFrame = now;
            var pipe = worker;
            pending = Task.Run(() => Exchange(pipe, frame));
        }
        return false;
    }

    public WebCamTexture TakeCamera(string name, double now)
    {
        if (!preview || device != name || !preview.isPlaying || preview.width <= 16 || now - lastFrame > .6)
            return null;
        var owned = preview;
        preview = null;
        return owned;
    }

    public void Dispose()
    {
        if (preview)
        {
            preview.Stop();
            UnityEngine.Object.Destroy(preview);
            preview = null;
        }
        sampler.Dispose();
        if (worker == null) return;
        try { if (!worker.HasExited) worker.Kill(); }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
        worker.Dispose();
        worker = null;
    }
}
