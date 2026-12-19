using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Points the Kenney Retro Fantasy Kit's embedded materials at the project's toon
    /// materials (<c>Assets/Art/Materials/Toon/Kenney_&lt;name&gt;.mat</c>).
    /// The kit folder is not in version control, so the remap cannot live in its .meta
    /// files: this postprocessor re-applies it whenever a kit model is imported, and the
    /// menu item re-imports the whole kit after a fresh download.
    /// </summary>
    public sealed class KenneyToonRemap : AssetPostprocessor
    {
        private const string KitModelsFolder = "Assets/Art/Thirdparty/kenney-retro-fantasy-kit/Models/FBX format";
        private const string ToonFolder = "Assets/Art/Materials/Toon";
        private const string Prefix = "Kenney_";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(KitModelsFolder))
            {
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Material " + Prefix, new[] { ToonFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || !material.name.StartsWith(Prefix))
                {
                    continue;
                }

                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name.Substring(Prefix.Length));
                assetImporter.AddRemap(id, material);
            }
        }

        [MenuItem("Game/Art/Re-import Kenney Kit With Toon Materials")]
        private static void ReimportKit()
        {
            AssetDatabase.ImportAsset(KitModelsFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
