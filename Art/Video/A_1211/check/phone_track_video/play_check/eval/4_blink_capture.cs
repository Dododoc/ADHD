var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
MonoBehaviour flow = null;
foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>()) if (mb.GetType().FullName == "FlowFinalOriginal.OriginalMediaArtFlow") flow = mb;
var lower = UnityEngine.Object.FindAnyObjectByType<ADHD.Flow.LowerScreen>();
var T = lower.GetType();
var video = (UnityEngine.Video.VideoPlayer)T.GetField("video", F).GetValue(lower);
flow.StopAllCoroutines(); lower.StopAllCoroutines();
flow.GetType().GetProperty("Speed").SetValue(flow, 1f);
T.GetMethod("HidePictures", F).Invoke(lower, new object[] { false });
lower.Clear(); lower.SetDim(false); lower.Curtain(false, 0.1f);
// 실행 중에만: 깜빡임 켜고, 이 이음새 하나만 고름 (씬 · 파일은 안 바꿈)
T.GetField("blinkEnabled", F).SetValue(lower, true);
T.GetField("blinkSeams", F).SetValue(lower, new[] { "M1-3w>K0b-1" });
var seamsSet = (System.Collections.Generic.HashSet<string>)T.GetField("seams", F).GetValue(lower);
string dir = "D:/ClaudeCode/tmp/claude/s/553316669509/scratchpad/blink2/";
System.IO.Directory.CreateDirectory(dir);
var log = new System.Text.StringBuilder();
log.AppendLine($"flow.json seams {seamsSet.Count}개, M1-3w>K0b-1 들어 있음={seamsSet.Contains("M1-3w>K0b-1")}");
float Lid() => (float)T.GetField("lidNow", F).GetValue(lower);
float Blur() => (float)T.GetField("blurNow", F).GetValue(lower);
string[] names = { "1_감기직전_흐려짐", "2_감는중", "3_닫힘", "4_뜨는중", "5_뜬직후_흐림" };
System.Collections.IEnumerator Snap(int i) {
  bool wasPlaying = video.isPlaying; video.Pause(); Time.timeScale = 0;
  string line = $"{names[i]} cut={lower.CurrentCut} t={lower.CutTime01:0.000} lid={Lid():0.00} blur={Blur():0.00} time={Time.time:0.00}";
  yield return new WaitForEndOfFrame();
  ScreenCapture.CaptureScreenshot(dir + names[i] + ".png");
  for (int k = 0; k < 6; k++) yield return null;
  log.AppendLine(line); System.IO.File.WriteAllText(dir + "log.txt", log.ToString());
  Time.timeScale = 1; if (wasPlaying) video.Play();   // 끝나서 멈춰 있던 영상은 다시 틀지 않음 (처음부터 다시 돌아감)
}
System.Collections.IEnumerator Watch() {
  while (!(Blur() > 0.3f && Lid() <= 0f)) yield return null; yield return Snap(0);
  while (!(Lid() >= 0.5f)) yield return null; yield return Snap(1);
  while (!(Lid() >= 1f)) yield return null; yield return Snap(2);
  while (!(Lid() <= 0.5f)) yield return null; yield return Snap(3);
  while (!(Lid() <= 0f && Blur() < 0.35f && Blur() > 0.05f)) yield return null; yield return Snap(4);
}
float maxLid = 0; string maxAt = "";
System.Collections.IEnumerator Track() { while (true) { if (Lid() > maxLid) { maxLid = Lid(); maxAt = lower.CurrentCut; } yield return null; } }
System.Collections.IEnumerator Route() {
  foreach (var c in new[] { "M1-3w", "K0b-1" }) { log.AppendLine($"start {c} @ {Time.time:0.00}"); yield return lower.PlayCut(c); }
  log.AppendLine($"done, 가장 많이 감은 정도 {maxLid:0.00} ({maxAt})"); System.IO.File.WriteAllText(dir + "log.txt", log.ToString());
}
lower.StartCoroutine(Track());
lower.StartCoroutine(Watch());
lower.StartCoroutine(Route());
return "started";
