using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace ADHD.Pixelfx
{
    // Folder 안에 같은 이름의 .json이 있는 PNG를 pixelfx 시트로 보고
    // 프레임 분할·피벗·픽셀 설정을 적용하고, 같은 이름의 .anim 클립을 만든다.
    // (같은 이름의 .json을 PNG보다 먼저 폴더에 넣어야 한다.)
    public class PixelfxSheetImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Art/VFX/pixelfx/";
        public const float PixelsPerUnit = 16f; // 이펙트 기준 PPU. 프로젝트에 맞게 바꾼다

        static string JsonPathFor(string assetPath) => Path.ChangeExtension(assetPath, ".json");

        static bool IsPixelfxSheet(string assetPath) =>
            assetPath.Replace('\\', '/').StartsWith(Folder)
            && assetPath.EndsWith(".png")
            && File.Exists(JsonPathFor(assetPath));

        void OnPreprocessTexture()
        {
            if (!IsPixelfxSheet(assetPath)) return;
            PfxFile sheet = PixelfxSheet.Parse(File.ReadAllText(JsonPathFor(assetPath)));

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = PixelsPerUnit;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(ti);
            provider.InitSpriteEditorDataProvider();

            // 다시 임포트해도 기존 스프라이트 ID를 유지해야 프리팹·클립 참조가 안 깨진다.
            var oldIds = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            SheetFrame[] frames = PixelfxSheet.Frames(sheet);
            var rects = new SpriteRect[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                string name = $"{baseName}_{i:D3}";
                rects[i] = new SpriteRect
                {
                    name = name,
                    rect = frames[i].rect,
                    alignment = SpriteAlignment.Custom,
                    pivot = frames[i].pivot,
                    spriteID = oldIds.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                };
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
        }

        // 임포트가 모두 끝난 뒤에 불리므로 스프라이트를 안전하게 읽을 수 있다.
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (!IsPixelfxSheet(path)) continue;
                PfxMeta meta = PixelfxSheet.Parse(File.ReadAllText(JsonPathFor(path))).meta.pixelfx;
                WriteClip(path, Path.ChangeExtension(path, ".anim"), meta);
            }
        }

        static void WriteClip(string sheetPath, string clipPath, PfxMeta meta)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().OrderBy(s => s.name).ToArray();
            if (sprites.Length == 0) return;

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.frameRate = meta.fps;

            // 마지막 프레임도 한 프레임만큼 보이도록 끝에 키를 하나 더 둔다.
            var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
            for (int i = 0; i < sprites.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = (float)i / meta.fps, value = sprites[i] };
            keys[sprites.Length] = new ObjectReferenceKeyframe { time = (float)sprites.Length / meta.fps, value = sprites[sprites.Length - 1] };

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = meta.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew) AssetDatabase.CreateAsset(clip, clipPath);
            else EditorUtility.SetDirty(clip);
        }
    }
}
