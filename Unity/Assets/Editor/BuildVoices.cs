using System.Linq;
using UnityEditor;
using UnityEngine;

// Batch mode: Unity.exe -batchmode -quit -nographics -projectPath Unity -executeMethod BuildVoices.Build
// Input: Assets/Voices/<Character>/<line>.wav. Output: Bundles/voices/<character>, one bundle per folder, its sounds compressed.
public sealed class BuildVoices : AssetPostprocessor
{
    const string In = "Assets/Voices";
    const float Quality = 0.7f;

    public static void Build()
    {
        AssetDatabase.Refresh();
        BundleTools.Bundle("VOICES", AssetDatabase.GetSubFolders(In).Select(dir => new AssetBundleBuild
        {
            assetBundleName = "voices/" + dir.Substring(In.Length + 1).ToLowerInvariant(),
            assetNames = AssetDatabase.FindAssets("t:AudioClip", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath).ToArray(),
        }).ToArray());
    }

    // a new Quality imports them all again
    public override uint GetVersion() => (uint)(Quality * 100f);

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(In)) return;
        var importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = Quality;
        settings.preloadAudioData = true;   // or the first play stutters
        importer.defaultSampleSettings = settings;
    }
}
