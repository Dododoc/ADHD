var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
MonoBehaviour flow = null;
foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>()) if (mb.GetType().FullName == "FlowFinalOriginal.OriginalMediaArtFlow") flow = mb;
var lower = UnityEngine.Object.FindAnyObjectByType<ADHD.Flow.LowerScreen>();
var video = (UnityEngine.Video.VideoPlayer)lower.GetType().GetField("video", F).GetValue(lower);
flow.StopAllCoroutines(); lower.StopAllCoroutines();
var pt0 = (Newtonsoft.Json.Linq.JObject)lower.GetType().GetField("phoneTrack", F).GetValue(lower); var pt = (Newtonsoft.Json.Linq.JObject)pt0.DeepClone();
var vid = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("D:/Projects/ADHD/ADHD/Art/Video/A_1211/check/phone_track_video/phone_track_video.json"));
pt["K0b-1"] = vid["K0b-1"]; lower.SetPhoneTrack(pt);
flow.GetType().GetProperty("Speed").SetValue(flow, 1f);
lower.GetType().GetMethod("HidePictures", F).Invoke(lower, new object[] { false });
lower.Clear(); lower.SetDim(false); lower.Curtain(false, 0.1f);
string dir = "D:/ClaudeCode/tmp/claude/s/553316669509/scratchpad/cap5/";
System.IO.Directory.CreateDirectory(dir);
var log = new System.Text.StringBuilder();
float[] targets = { 0.52f, 0.56f, 0.60f, 0.64f, 0.68f, 0.70f, 0.75f, 0.85f, 0.95f };
System.Collections.IEnumerator Watch() {
  for (int i = 0; i < targets.Length; i++) {
    while (!(lower.CurrentCut == "K0b-1" && lower.CutTime01 >= targets[i])) yield return null;
    video.Pause(); Time.timeScale = 0;
    string line = $"{i} target {targets[i]:0.00} t={lower.CutTime01:0.000} frame={video.frame}/{video.frameCount} screen={Screen.width}x{Screen.height}";
    yield return new WaitForEndOfFrame();
    ScreenCapture.CaptureScreenshot(dir + $"K0b_{i}.png");
    for (int k = 0; k < 6; k++) yield return null;
    log.AppendLine(line); System.IO.File.WriteAllText(dir + "log.txt", log.ToString());
    Time.timeScale = 1; video.Play();
  }
}
System.Collections.IEnumerator Route() {
  foreach (var c in new[] { "M1-3w", "K0b-1", "K1-1k" }) { yield return lower.PlayCut(c); }
  log.AppendLine("done"); System.IO.File.WriteAllText(dir + "log.txt", log.ToString());
}
lower.StartCoroutine(Route());
lower.StartCoroutine(Watch());
return "started";
