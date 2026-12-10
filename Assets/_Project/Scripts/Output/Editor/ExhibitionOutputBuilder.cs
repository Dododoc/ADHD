using Klak.Spout;
using UnityEditor;
using UnityEngine;

namespace ADHD.Output.EditorTools
{
    /// Resources/ExhibitionOutput.prefab을 만든다 (12/10). 실행 때 ExhibitionOutput.Boot가 이것을 띄운다.
    /// SpoutSender는 실행 중에 AddComponent하면 셰이더 자원(SpoutResources)이 비므로 프리팹에 미리 붙여 둔다.
    public static class ExhibitionOutputBuilder
    {
        const string Dir = "Assets/_Project/Resources";
        const string PrefabPath = Dir + "/ExhibitionOutput.prefab";
        const string ResourcesAsset = "Packages/jp.keijiro.klak.spout/Editor/SpoutResources.asset";

        [MenuItem("ADHD/전시 출력 (Spout) 프리팹 만들기")]
        public static string Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            var res = AssetDatabase.LoadAssetAtPath<SpoutResources>(ResourcesAsset);
            if (!res) return "SpoutResources 없음: " + ResourcesAsset;

            var go = new GameObject("ExhibitionOutput");
            try
            {
                var sender = go.AddComponent<SpoutSender>();
                sender.SetResources(res);
                sender.captureMethod = CaptureMethod.GameView;
                sender.keepAlpha = false;
                sender.spoutName = "ADHD_Main";
                var output = go.AddComponent<ExhibitionOutput>();
                var so = new SerializedObject(output);
                so.FindProperty("sender").objectReferenceValue = sender;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            }
            finally { Object.DestroyImmediate(go); }
            return "만듦: " + PrefabPath;
        }
    }
}
