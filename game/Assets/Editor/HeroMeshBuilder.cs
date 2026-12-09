using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Builds the hero's skinned mesh asset for the existing player skeleton.
    /// The Blender pipeline (tools/blender) exports <c>Hero_Rigged.fbx</c> with the new body
    /// bound to the same rig, in the same rest pose, as <c>Character_retargeted_textured_sword.fbx</c>.
    /// This copies that mesh and remaps its bone indices, by bone name, to the bone order of the
    /// original renderer, so the player's skeleton, animator and clips stay untouched.
    /// </summary>
    public static class HeroMeshBuilder
    {
        private const string SourceFbx = "Assets/Art/Models/Characters/Hero/Hero_Rigged.fbx";
        private const string SourceMeshName = "Hero_Body";
        private const string TemplateFbx = "Assets/Art/Models/Characters/Character_retargeted_textured_sword.fbx";
        private const string OutputAsset = "Assets/Art/Models/Characters/Hero/Hero_Body.asset";

        [MenuItem("Game/Art/Build Hero Mesh")]
        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceFbx)
                .GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == SourceMeshName);
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplateFbx)
                .GetComponentsInChildren<SkinnedMeshRenderer>(true)[0];

            var targetIndex = new Dictionary<string, int>();
            for (int i = 0; i < template.bones.Length; i++)
            {
                targetIndex[template.bones[i].name] = i;
            }

            int[] remap = source.bones.Select(b => targetIndex.TryGetValue(b.name, out int i) ? i : -1).ToArray();

            Mesh mesh = Object.Instantiate(source.sharedMesh);
            mesh.name = "Hero_Body";
            BoneWeight[] weights = mesh.boneWeights;
            int dropped = 0;
            for (int v = 0; v < weights.Length; v++)
            {
                weights[v] = Remap(weights[v], remap, ref dropped);
            }

            mesh.boneWeights = weights;
            mesh.bindposes = template.sharedMesh.bindposes;
            mesh.RecalculateBounds();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(OutputAsset);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, OutputAsset);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"{nameof(HeroMeshBuilder)}: wrote {OutputAsset} ({mesh.vertexCount} verts, {mesh.triangles.Length / 3} tris); influences on bones missing from the template: {dropped}.");
        }

        private static BoneWeight Remap(BoneWeight w, int[] remap, ref int dropped)
        {
            var pairs = new (int index, float weight)[]
            {
                (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3),
            };

            float total = 0f;
            for (int i = 0; i < 4; i++)
            {
                int mapped = remap[pairs[i].index];
                if (mapped < 0)
                {
                    if (pairs[i].weight > 0f)
                    {
                        dropped++;
                    }

                    pairs[i] = (0, 0f);
                    continue;
                }

                pairs[i] = (mapped, pairs[i].weight);
                total += pairs[i].weight;
            }

            if (total > 0f)
            {
                for (int i = 0; i < 4; i++)
                {
                    pairs[i].weight /= total;
                }
            }

            return new BoneWeight
            {
                boneIndex0 = pairs[0].index, weight0 = pairs[0].weight,
                boneIndex1 = pairs[1].index, weight1 = pairs[1].weight,
                boneIndex2 = pairs[2].index, weight2 = pairs[2].weight,
                boneIndex3 = pairs[3].index, weight3 = pairs[3].weight,
            };
        }
    }
}
