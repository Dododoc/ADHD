var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>()) {
  var t = mb.GetType(); if (t.Name != "ExhibitionCalibration") continue;
  t.GetMethod("ContinueWithMouse", F).Invoke(mb, null); return "skipped (= 오른쪽 화살표)";
}
return "no calibration";
