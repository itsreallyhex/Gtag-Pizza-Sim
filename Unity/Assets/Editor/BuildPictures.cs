using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Batch mode: Unity.exe -batchmode -quit -nographics -projectPath Unity -executeMethod BuildPictures.Build
// Input: Pictures/<Folder>/<name>.jpg. Output: Bundles/pictures/<folder>.bundle, its pictures ready for the graphics card.
public static class BuildPictures
{
    const string Made = "Assets/Pictures";

    public static void Build()
    {
        string[] folders = Directory.GetDirectories("Pictures").Select(Path.GetFileName).ToArray();
        AssetDatabase.DeleteAsset(Made);
        BundleTools.Bundle("PICTURES", folders.Select(folder => new AssetBundleBuild
        {
            assetBundleName = "pictures/" + folder.ToLowerInvariant() + ".bundle",
            assetNames = Directory.GetFiles("Pictures/" + folder, "*.jpg").Select(file => Make(folder, file)).ToArray(),
        }).ToArray(), BuildAssetBundleOptions.None);   // the strongest: half the download, and it opens 0.7 s slower
    }

    // Not imported: Unity leaves a picture with mipmaps uncompressed unless its sides are powers of two.
    static string Make(string folder, string file)
    {
        var picture = new Texture2D(4, 4, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp };
        picture.LoadImage(File.ReadAllBytes(file));
        picture.Compress(true);
        if (picture.format != TextureFormat.DXT1) throw new System.Exception($"{file} is {picture.format}, not compressed");
        var saved = new SerializedObject(picture);
        saved.FindProperty("m_IsReadable").boolValue = false;   // or the game keeps a second copy in memory
        saved.ApplyModifiedPropertiesWithoutUndo();
        Directory.CreateDirectory(Made + "/" + folder);
        string path = $"{Made}/{folder}/{Path.GetFileNameWithoutExtension(file)}.asset";
        AssetDatabase.CreateAsset(picture, path);
        return path;
    }
}
