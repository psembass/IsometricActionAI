using System.IO;
using Game.Audio;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// After a WebGL build, copies the music clips the MusicConfig points at, unchanged, to
    /// StreamingAssets/Music/ in the build output, for <see cref="WebMusic"/> (design D7). Nothing goes into Assets/.
    /// </summary>
    public sealed class MusicBuildCopy : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL)
            {
                return;
            }

            string folder = Path.Combine(report.summary.outputPath, "StreamingAssets", WebMusic.FolderName);
            var config = Resources.Load<MusicConfig>(MusicConfig.ResourcePath);
            if (config == null)
            {
                Debug.LogWarning($"MusicBuildCopy: no MusicConfig at Resources/{MusicConfig.ResourcePath}; no music files copied.");
                return;
            }

            Directory.CreateDirectory(folder);
            Copy(config.Intro, Path.Combine(folder, WebMusic.IntroFileName), "intro");
            Copy(config.Loop, Path.Combine(folder, WebMusic.LoopFileName), "loop");
        }

        private static void Copy(AudioClip clip, string target, string label)
        {
            string source = clip != null ? AssetDatabase.GetAssetPath(clip) : null;
            bool usable = !string.IsNullOrEmpty(source)
                && string.Equals(Path.GetExtension(source), ".ogg", System.StringComparison.OrdinalIgnoreCase)
                && File.Exists(source);

            if (!usable)
            {
                // A stale copy from an earlier build would play the wrong music.
                if (File.Exists(target))
                {
                    File.Delete(target);
                }

                if (clip != null)
                {
                    Debug.LogWarning($"MusicBuildCopy: {label} clip '{source}' is not an .ogg file on disk; the browser build uses Unity audio for the music.");
                }

                return;
            }

            File.Copy(source, target, true);
        }
    }
}
