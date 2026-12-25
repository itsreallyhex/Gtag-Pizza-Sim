using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// What the build scripts share.
public static class BundleTools
{
    // rooms and characters share it, so the room's light globals light both with no second lighting path
    public const string RoomShader = "GtagPizzaSim/OfficeLit";
    const string Out = "Bundles";

    // One bundle per name, from <folder>/<name>/<name>.prefab, each with its own copy of the shader so it loads alone.
    public static void Bundle(string log, string folder, string[] names) =>
        Bundle(log, names.Select(n => new AssetBundleBuild { assetBundleName = n.ToLowerInvariant(), assetNames = new[] { $"{folder}/{n}/{n}.prefab" } }).ToArray());

    public static void Bundle(string log, AssetBundleBuild[] builds, BuildAssetBundleOptions compression = BuildAssetBundleOptions.ChunkBasedCompression)
    {
        Directory.CreateDirectory(Out);
        if (BuildPipeline.BuildAssetBundles(Out, builds, compression, BuildTarget.StandaloneWindows64) == null)
            throw new Exception("bundle build failed");
        foreach (var b in builds) Debug.Log($"{log} bundle {b.assetBundleName} bytes {new FileInfo(Out + "/" + b.assetBundleName).Length}");
    }

    public static Shader Find(string shader) => Shader.Find(shader) ?? throw new Exception("shader not found: " + shader);

    // null when there is no such map: the shader has its own default for each
    public static Texture2D Texture(string dir, string file) =>
        string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/Textures/{file}")
            ?? throw new Exception("missing texture " + file);

    public static void ImportTexture(string path, TextureImporterType type, bool srgb, TextureWrapMode wrap, int size)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) throw new Exception("missing texture " + path);
        ti.textureType = type;
        ti.wrapMode = wrap;
        ti.maxTextureSize = size;
        ti.mipmapEnabled = true;
        ti.sRGBTexture = srgb;
        ti.anisoLevel = 4;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.SaveAndReimport();
    }

    // The one saved before, so its id stays the same, or a new one. With its picture and shine set.
    public static Material Material(string dir, string name, Shader shader, string image, float roughness)
    {
        string path = $"{dir}/Materials/{name}.mat";
        Directory.CreateDirectory(dir + "/Materials");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", Texture(dir, image) ?? throw new Exception(name + " has no picture"));
        if (shader.name == RoomShader) mat.SetFloat("_Shine", Mathf.Clamp01(1f - roughness) * 0.5f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // set: what a room and a character want differently
    public static void ImportModel(string path, Dictionary<string, Material> materials, Action<ModelImporter> set)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(path);
        mi.importCameras = false;
        mi.importLights = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        foreach (var kv in materials) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        set(mi);
        mi.SaveAndReimport();
    }

    public static GameObject Open(string path, string name)
    {
        var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.name = name;
        return go;
    }

    public static void NoProbes(Renderer r, params string[] shaders)
    {
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        if (r.sharedMaterial == null || !shaders.Contains(r.sharedMaterial.shader.name)) throw new Exception("not remapped: " + r.name);
    }

    // log: what to say about it, before its bounds
    public static void SavePrefab(GameObject go, string path, string log)
    {
        var b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
        Debug.Log($"{log}, bounds {b.center} size {b.size}");
        PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
    }
}
