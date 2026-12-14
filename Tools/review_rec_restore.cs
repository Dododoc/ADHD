using UnityEditor; using UnityEditor.SceneManagement; using System.Reflection;
var gvT = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
var gv = EditorWindow.GetWindow(gvT, false, null, false);
gvT.GetMethod("SizeSelectionCallback", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(gv, new object[]{ 0, null });
EditorSceneManager.OpenScene("Assets/_Project/Scenes/ExhibitionCalibration.unity");
return "restored";
