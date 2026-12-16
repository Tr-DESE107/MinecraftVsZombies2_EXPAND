using System.IO;
using MVZ2.Sprites;
using UnityEditor;
using UnityEngine;

namespace MVZ2.Editor
{
    [CustomEditor(typeof(GeneratedResourceManifest))]  // 使用 CustomEditor 而不是 CreateAssetMenu  
    public class GeneratedSpriteManifestEditor : UnityEditor.Editor  // 继承 Editor 而不是 ScriptableObject  
    {
        public override void OnInspectorGUI()
        {
            // 绘制默认Inspector    
            DrawDefaultInspector();

            EditorGUILayout.Space();

            // 添加"Export All Sprites"按钮    
            if (GUILayout.Button("Export All Sprites", GUILayout.Height(30)))
            {
                ExportAllSprites();
            }
        }

        private void ExportAllSprites()
        {
            var manifest = (GeneratedResourceManifest)target;

            // 选择导出目录    
            string folderPath = EditorUtility.OpenFolderPanel(
                "Select Export Folder",
                Application.dataPath,
                ""
            );

            if (string.IsNullOrEmpty(folderPath))
                return;

            int exportedCount = 0;

            var categories = manifest.categories;

            if (categories == null || categories.Count == 0)
            {
                EditorUtility.DisplayDialog("Export Failed", "No sprites to export.", "OK");
                return;
            }

            // 遍历所有分类
            foreach (var category in categories)
            {
                var categoryName = category.name;

                // 创建分类子目录
                string categoryPath = Path.Combine(folderPath, SanitizeFileName(categoryName));
                Directory.CreateDirectory(categoryPath);

                // 获取该分类下的所有精灵图
                var sprites = category.sprites;

                if (sprites == null)
                    continue;

                // 导出每个精灵图
                foreach (var generatedSprite in sprites)
                {
                    var sprite = generatedSprite.sprite;
                    var name = generatedSprite.name;

                    if (sprite == null || string.IsNullOrEmpty(name))
                        continue;

                    // 导出PNG
                    string fileName = SanitizeFileName(name) + ".png";
                    string filePath = Path.Combine(categoryPath, fileName);

                    var bytes = sprite.texture.EncodeToPNG();
                    File.WriteAllBytes(filePath, bytes);

                    exportedCount++;
                }
            }

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Successfully exported {exportedCount} sprites to:\n{folderPath}",
                "OK"
            );

            // 在文件浏览器中打开导出目录    
            EditorUtility.RevealInFinder(folderPath);
        }

        private string SanitizeFileName(string name)
        {
            foreach (var chr in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(chr, '_');
            }
            return name;
        }
    }
}
