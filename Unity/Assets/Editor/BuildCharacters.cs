using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Batch mode: Unity.exe -batchmode -quit -nographics -projectPath Unity -executeMethod BuildCharacters.Build
// Input: Assets/Characters/<Name>, exported from Blender. Output: Bundles/<name>, one bundle each.
//
// Separate from BuildRooms because a character is skinned and animated: rooms import with animation off,
// a None rig, mesh colliders and MeshRenderers, and a character fails all four.
public static class BuildCharacters
{
    static readonly string[] Characters = { "ScrapBaby", "MoltenFreddy", "Lefty", "Scraptrap" };

    [Serializable] class Mat { public string name, image, emissionImage, normalImage, ormImage; public float metallic, roughness, emission; }
    [Serializable] class Config { public Mat[] materials; public string[] actions; public int bones; }

    public static void Build()
    {
        foreach (string character in Characters)
        {
            string dir = "Assets/Characters/" + character, name = character.ToLowerInvariant();
            var cfg = JsonUtility.FromJson<Config>(File.ReadAllText($"{dir}/{name}.json"));
            ImportTextures(dir, cfg);
            ImportModel(dir, name, MakeMaterials(dir, cfg));
            MakePrefab(dir, name, character, cfg);
        }
        BundleTools.Bundle("CHARACTER", "Assets/Characters", Characters);
    }

    // Only the maps a material actually names, so a stray file in Textures stays out of the bundle.
    static void ImportTextures(string dir, Config cfg)
    {
        AssetDatabase.Refresh();
        var colour = new HashSet<string>();
        var data = new HashSet<string>();
        foreach (var m in cfg.materials)
        {
            if (!string.IsNullOrEmpty(m.image)) colour.Add(m.image);
            if (!string.IsNullOrEmpty(m.emissionImage)) colour.Add(m.emissionImage);
            if (!string.IsNullOrEmpty(m.ormImage)) data.Add(m.ormImage);
        }
        foreach (var m in cfg.materials)
            if (!string.IsNullOrEmpty(m.normalImage)) Import($"{dir}/Textures/{m.normalImage}", TextureImporterType.NormalMap, false);
        foreach (string file in colour) Import($"{dir}/Textures/{file}", TextureImporterType.Default, true);
        foreach (string file in data) Import($"{dir}/Textures/{file}", TextureImporterType.Default, false);
    }

    // clamped: character UVs stay inside 0..1
    // normal and ORM at half size: she is seen from 2 m in a dark room, and it saves VRAM
    static void Import(string path, TextureImporterType type, bool srgb) =>
        BundleTools.ImportTexture(path, type, srgb, TextureWrapMode.Clamp, srgb ? 2048 : 1024);

    static Dictionary<string, Material> MakeMaterials(string dir, Config cfg)
    {
        Shader lit = BundleTools.Find(BundleTools.RoomShader);
        var result = new Dictionary<string, Material>();
        foreach (var m in cfg.materials)
        {
            var mat = BundleTools.Material(dir, m.name, lit, m.image, m.roughness);
            Texture2D emit = BundleTools.Texture(dir, m.emissionImage);
            mat.SetTexture("_EmissionMap", emit);
            mat.SetColor("_EmissionColor", emit == null ? Color.black : Color.white * m.emission);
            mat.SetTexture("_NormalMap", BundleTools.Texture(dir, m.normalImage));
            mat.SetTexture("_OrmMap", BundleTools.Texture(dir, m.ormImage));
            mat.SetFloat("_Character", 1f);
            mat.EnableKeyword("_CHARACTER");
            result[m.name] = mat;
        }
        AssetDatabase.SaveAssets();
        return result;
    }

    static void ImportModel(string dir, string name, Dictionary<string, Material> mats) => BundleTools.ImportModel($"{dir}/{name}.fbx", mats, mi =>
    {
        mi.importAnimation = true;
        // Legacy, not Generic: legacy clips play by name off an Animation component, with no
        // AnimatorController asset to build and ship in the bundle.
        mi.animationType = ModelImporterAnimationType.Legacy;
        mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        // Blender's FBX names takes "Armature|<action>"; the mod plays them by action name. Renamed here, at import:
        // Animation.AddClip under another name makes an unsaved copy, which the prefab saves as a missing clip.
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips) c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
        mi.clipAnimations = clips;
        mi.isReadable = false;      // no mesh colliders on a character
        mi.importTangents = ModelImporterTangents.CalculateMikk;   // MikkTSpace, as Blender baked the normal maps
    });

    static void MakePrefab(string dir, string name, string character, Config cfg)
    {
        GameObject go = BundleTools.Open($"{dir}/{name}.fbx", character);

        var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (skins.Length == 0) throw new Exception("no SkinnedMeshRenderer: the rig did not come across");
        foreach (var r in skins)
        {
            BundleTools.NoProbes(r, BundleTools.RoomShader);
            r.shadowCastingMode = ShadowCastingMode.Off;   // GT's pipeline draws no realtime shadows
            r.receiveShadows = false;
            r.updateWhenOffscreen = false;
        }

        // every clip the FBX carries, by its Blender action name, on one Animation component
        var anim = go.GetComponent<Animation>() ?? go.AddComponent<Animation>();
        anim.playAutomatically = false;
        anim.cullingType = AnimationCullingType.AlwaysAnimate;
        var added = new List<string>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath($"{dir}/{name}.fbx"))
        {
            if (!(asset is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
            anim.AddClip(clip, clip.name);
            added.Add(clip.name);
        }
        // a clip that is not a saved asset reaches the bundle as missing, though it plays here
        foreach (string action in cfg.actions)
            if (anim.GetClip(action) == null || !AssetDatabase.Contains(anim.GetClip(action)))
                throw new Exception($"action {action} has no clip in {name}.fbx; came across: {string.Join(", ", added)}");

        BundleTools.SavePrefab(go, $"{dir}/{character}.prefab", $"CHARACTER prefab {character}: {skins.Length} skinned meshes, {cfg.bones} bones, "
            + $"{added.Count} clips of {cfg.actions.Length} actions ({string.Join(", ", added)})");
    }
}
