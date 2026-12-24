using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

// Batch mode: Unity.exe -batchmode -quit -nographics -projectPath Unity -executeMethod BuildRooms.Build
// Input: Assets/<Room>, exported from Blender. Output: Bundles/<room>, one bundle per room.
public static class BuildRooms
{
    static readonly string[] Rooms = { "Office", "Salvage", "Pizzeria", "Pizzeria2", "Pizzeria3", "Items" };   // 2 and 3: the upgrades. Items: what can be bought for the pizzeria
    const string ShadeShader = "GtagPizzaSim/Shade";   // for the material named Shade
    // Blender watts to Unity intensity; a first guess, tuned in game.
    const float IntensityPerWatt = 0.1f;

    [Serializable] class Mat { public string name, image; public float metallic, roughness, emission; public float[] emissionColor; public bool emissionMapped, hollow; }
    [Serializable] class Lit { public string name, type; public float energy, spot, blend, range; public float[] color; }
    [Serializable] class Config { public Mat[] materials; public Lit[] lights; public string[] colliders; }

    public static void Build()
    {
        SetupPipeline();
        foreach (string room in Rooms)
        {
            string dir = "Assets/" + room, name = room.ToLowerInvariant();
            var cfg = JsonUtility.FromJson<Config>(File.ReadAllText($"{dir}/{name}.json"));
            ImportTextures(dir);
            ImportModel(dir, name, MakeMaterials(dir, cfg));
            MakePrefab(dir, name, room, cfg);
        }
        BundleTools.Bundle("ROOM", "Assets", Rooms);
    }

    // The game needs URP materials and single-pass instanced XR variants, or a room draws nothing or in one eye only.
    static void SetupPipeline()
    {
        Directory.CreateDirectory("Assets/Settings");
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP.asset");
        if (urp == null)
        {
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, "Assets/Settings/URP_Renderer.asset");
            urp = UniversalRenderPipelineAsset.Create(data);
            AssetDatabase.CreateAsset(urp, "Assets/Settings/URP.asset");
        }
        GraphicsSettings.defaultRenderPipeline = urp;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }

        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
        if (perTarget == null)
        {
            Directory.CreateDirectory("Assets/XR");
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }
        if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Standalone)) perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Standalone);
        if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Standalone)) perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Standalone);
        XRPackageMetadataStore.AssignLoader(perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Standalone), "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Standalone);
        OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone).renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        AssetDatabase.SaveAssets();
    }

    static void ImportTextures(string dir)
    {
        AssetDatabase.Refresh();
        foreach (var file in Directory.GetFiles(dir + "/Textures", "*.png"))
            BundleTools.ImportTexture(file.Replace('\\', '/'), TextureImporterType.Default, true, TextureWrapMode.Repeat, 2048);   // box-projected UVs run past 0..1
    }

    static Dictionary<string, Material> MakeMaterials(string dir, Config cfg)
    {
        Shader lit = BundleTools.Find(BundleTools.RoomShader), shade = BundleTools.Find(ShadeShader);
        var result = new Dictionary<string, Material>();
        foreach (var m in cfg.materials)
        {
            var mat = BundleTools.Material(dir, m.name, m.name == "Shade" ? shade : lit, m.image, m.roughness);
            result[m.name] = mat;
            if (mat.shader == shade) continue;
            mat.SetFloat("_Hollow", m.hollow ? 1f : 0f);
            mat.SetFloat("_Cull", (float)(m.hollow ? CullMode.Off : CullMode.Back));
            if (m.hollow) mat.EnableKeyword("_HOLLOW");
            else mat.DisableKeyword("_HOLLOW");
            mat.SetTexture("_EmissionMap", m.emissionMapped ? mat.GetTexture("_BaseMap") : null);   // null falls back to the shader's white
            mat.SetColor("_EmissionColor", m.emission <= 0f ? Color.black
                : m.emissionMapped ? Color.white * m.emission
                : new Color(m.emissionColor[0], m.emissionColor[1], m.emissionColor[2]) * m.emission);
        }
        AssetDatabase.SaveAssets();
        return result;
    }

    static void ImportModel(string dir, string name, Dictionary<string, Material> mats) => BundleTools.ImportModel($"{dir}/{name}.fbx", mats, mi =>
    {
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importBlendShapeNormals = ModelImporterNormals.None;   // their light is painted on
        mi.isReadable = true;   // mesh colliders on instances spawned from a bundle
        mi.importTangents = ModelImporterTangents.None;
    });

    static void MakePrefab(string dir, string name, string room, Config cfg)
    {
        GameObject go = BundleTools.Open($"{dir}/{name}.fbx", room);
        var byName = new Dictionary<string, Transform>();
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;

        // Without an animation type Unity imports a mesh with a blend shape as a still one. Its bounds must hold both ends of the move.
        foreach (var f in go.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = f.sharedMesh;
            if (mesh.blendShapeCount == 0) continue;
            GameObject part = f.gameObject;
            Material look = part.GetComponent<MeshRenderer>().sharedMaterial;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
            UnityEngine.Object.DestroyImmediate(f);
            var by = new Vector3[mesh.vertexCount];
            mesh.GetBlendShapeFrameVertices(0, mesh.GetBlendShapeFrameCount(0) - 1, by, null, null);
            Vector3[] at = mesh.vertices;
            Bounds both = mesh.bounds;
            for (int i = 0; i < at.Length; i++) both.Encapsulate(at[i] + by[i]);
            var moving = part.AddComponent<SkinnedMeshRenderer>();
            moving.sharedMesh = mesh;
            moving.sharedMaterial = look;
            moving.localBounds = both;
            Debug.Log($"ROOM moves {part.name}: {mesh.GetBlendShapeName(0)}, {at.Length} points, size {both.size}");
        }

        int colliders = 0;
        foreach (var n in cfg.colliders)
        {
            if (!byName.TryGetValue(n, out var t)) throw new Exception("collider object not in the model: " + n);
            var solid = t.gameObject.AddComponent<MeshCollider>();
            if (t.TryGetComponent(out SkinnedMeshRenderer moving)) solid.sharedMesh = moving.sharedMesh;
            colliders++;
        }
        // invisible walls: the collider stays, the drawing goes
        foreach (var t in byName.Values)
            if (t.name.StartsWith("Barrier")) UnityEngine.Object.DestroyImmediate(t.GetComponent<MeshRenderer>());

        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) BundleTools.NoProbes(r, BundleTools.RoomShader, ShadeShader);

        foreach (var l in cfg.lights)
        {
            var at = byName["LightPos_" + l.name];
            var aim = byName["LightPos_" + l.name + "_Aim"];
            var light = at.gameObject.AddComponent<Light>();
            light.type = l.type == "SPOT" ? LightType.Spot : LightType.Point;   // area lights have no realtime URP version
            light.color = new Color(l.color[0], l.color[1], l.color[2]);
            light.intensity = l.energy * IntensityPerWatt;
            // the salvage lamp hangs 3.4 m up: its range must reach the floor or the light pool there fades out
            light.range = l.range > 0f ? l.range : l.type == "SPOT" ? 8f : 6f;
            light.shadows = LightShadows.None;
            if (light.type == LightType.Spot)
            {
                light.spotAngle = l.spot;
                light.innerSpotAngle = l.spot * (1f - l.blend);
                at.rotation = Quaternion.LookRotation(aim.position - at.position);
            }
            if (l.name.StartsWith("L_Vent")) light.enabled = false;   // the vent buttons turn these on
            UnityEngine.Object.DestroyImmediate(aim.gameObject);
        }

        BundleTools.SavePrefab(go, $"{dir}/{room}.prefab", $"ROOM prefab {room}: {byName.Count} objects, {colliders} colliders, {cfg.lights.Length} lights");
    }
}
