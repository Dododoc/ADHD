using UnityEditor; using UnityEditor.SceneManagement; using System.Reflection;
var gvT = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
var gv = EditorWindow.GetWindow(gvT, false, null, false);
var p = gvT.GetProperty("selectedSizeIndex", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
int before = (int)p.GetValue(gv);
gvT.GetMethod("SizeSelectionCallback", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(gv, new object[]{ 7, null });
var sc = EditorSceneManager.GetActiveScene();
string r = "size " + before + "->" + p.GetValue(gv) + " scene " + sc.path + " dirty " + sc.isDirty;
if (sc.path != "Assets/_Project/Scenes/FlowFinal.unity") { EditorSceneManager.OpenScene("Assets/_Project/Scenes/FlowFinal.unity"); r += " opened"; }
return r;
