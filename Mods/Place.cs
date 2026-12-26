using System.Collections;
using UnityEngine;

namespace GtagPizzaSim
{
    // A room from an embedded bundle. It exists only while the player is in it, so it costs nothing otherwise.
    public sealed class Place
    {
        const int MaxLights = 8;   // matches MAX_LIGHTS in OfficeLit.shader

        static readonly int LightPosId = Shader.PropertyToID("_OfficeLightPos");
        static readonly int LightColorId = Shader.PropertyToID("_OfficeLightColor");
        static readonly int LightDirId = Shader.PropertyToID("_OfficeLightDir");
        static readonly int LightConeId = Shader.PropertyToID("_OfficeLightCone");
        static readonly int LightCountId = Shader.PropertyToID("_OfficeLightCount");
        static readonly int AmbientId = Shader.PropertyToID("_OfficeAmbient");
        static readonly int FillId = Shader.PropertyToID("_CharacterFill");
        static readonly int GlowId = Shader.PropertyToID("_OfficeGlow");
        static readonly int GlowColorId = Shader.PropertyToID("_OfficeGlowColor");

        // Shared: only the room the player is in sets the globals.
        static readonly Vector4[] lightPos = new Vector4[MaxLights];
        static readonly Vector4[] lightColor = new Vector4[MaxLights];
        static readonly Vector4[] lightDir = new Vector4[MaxLights];
        static readonly Vector4[] lightCone = new Vector4[MaxLights];

        readonly string resource;
        readonly string prefabName;
        readonly Vector3 where;
        readonly float scale;
        readonly float lightGain;
        readonly Vector4 ambient;
        readonly Vector4 fill;
        readonly string lampName;
        readonly Color glow;
        readonly float glowRadius;

        AssetBundle bundle;
        GameObject root;
        Light[] lights;
        Light clipLight;   // the clipboard's own, null in a room without one
        Renderer bulb;     // glows by itself, so it has to be dimmed with the lamp; null in a room without one
        Color bulbGlow;

        // scale: rooms are modelled at human size. In VR the eyes judge real size, so 1 looks right; less only lifts a
        // floor-standing gorilla's eyes (about 0.7 m up) to a desk.
        // fill: a soft light from the viewer on the animatronics only, so they read in a room kept black.
        // lamp: the light that casts the animatronic's shadow and glows in the haze (glow: its colour there; glowRadius: metres); null for none.
        public Place(string resource, string prefabName, Vector3 where, float scale, float lightGain, Vector4 ambient, Vector4 fill,
            string lamp = null, Color glow = default, float glowRadius = 0f)
        {
            this.resource = resource;
            this.prefabName = prefabName;
            this.where = where;
            this.scale = scale;
            this.lightGain = lightGain;
            this.ambient = ambient;
            this.fill = fill;
            lampName = lamp;
            this.glow = glow;
            this.glowRadius = glowRadius;
        }

        public bool Loaded => root != null;

        // the lamp's index in the shader's light arrays, -1 when the room has none
        public int LampIndex { get; private set; } = -1;

        public Light Lamp => LampIndex >= 0 ? lights[LampIndex] : null;

        // 0..1 on all the room's light, so at 0 whoever stands in it can't be seen; only the clipboard's own light stays
        public float LampLevel { get; set; } = 1f;

        // whoever is in the room: its own light is added to the room's, if there is a slot left
        public Animatronic Visitor { get; set; }

        public Transform Find(string name) => root.transform.FindDeep(name);

        // where the player lands
        public Transform PlayerSpawn => Find("PlayerSpawn");

        // along the floor, from the middle of a pizzeria
        public Vector3 TowardDoor => (PlayerSpawn.position - Find("Ahead").position).Flat().normalized;

        public float Floor => root.transform.position.y;

        public T Find<T>(string name) where T : Component => Find(name).GetComponent<T>();

        // Makes a part pressable by hand; logged if the room has no such part.
        public void Attach(string part, System.Action onPress, float atLeast = 0f, Vector3 outward = default)
        {
            Transform found = Find(part);
            if (found == null)
            {
                LogManager.Error(prefabName + " has no " + part);
                return;
            }
            ModButton.Attach(found, onPress, atLeast, outward);
        }

        public IEnumerator Load()
        {
            if (Loaded) yield break;
            yield return BundleUtilities.Spawn(AssetBundle.LoadFromMemoryAsync(ModFiles.Resource(resource)), prefabName, (b, copy) =>
            {
                bundle = b;
                if (copy != null) Spawn(copy);
            });
        }

        // GT's pipeline draws no realtime lights, so the room's shader lights itself from these.
        public void Tick()
        {
            if (!Loaded) return;
            Light extra = Visitor?.Light;
            int count = Mathf.Min(lights.Length + (extra != null ? 1 : 0), MaxLights);
            for (int i = 0; i < count; i++)
            {
                Light light = i < lights.Length ? lights[i] : extra;
                // a light can leave with its object, as the clipboard's does
                if (light == null)
                {
                    lightColor[i] = Vector4.zero;
                    continue;
                }
                Vector3 p = light.transform.position;
                lightPos[i] = new Vector4(p.x, p.y, p.z, 1f / (light.range * light.range));
                float level = light == clipLight ? 1f : LampLevel;
                lightColor[i] = light.isActiveAndEnabled ? (Vector4)(light.color * (light.intensity * lightGain * level)) : Vector4.zero;
                lightDir[i] = light.transform.forward;
                lightCone[i] = Cone(light);
            }
            Shader.SetGlobalVectorArray(LightPosId, lightPos);
            Shader.SetGlobalVectorArray(LightColorId, lightColor);
            Shader.SetGlobalVectorArray(LightDirId, lightDir);
            Shader.SetGlobalVectorArray(LightConeId, lightCone);
            Shader.SetGlobalFloat(LightCountId, count);
            Shader.SetGlobalVector(AmbientId, ambient * LampLevel);
            Shader.SetGlobalVector(FillId, fill * LampLevel);
            if (bulb != null) MaterialUtilities.Glow(bulb, bulbGlow * LampLevel);
            bool lit = Lamp != null && Lamp.enabled;
            Haze(lit ? Lamp.transform.position : Vector3.zero, lit ? glowRadius * scale : 0f, glow * LampLevel);
        }

        // A ball of glowing haze. A room's own lamp has it every Tick; one set later in the frame takes its place.
        public static void Haze(Vector3 at, float radius, Color color)
        {
            Shader.SetGlobalVector(GlowId, new Vector4(at.x, at.y, at.z, radius));
            Shader.SetGlobalVector(GlowColorId, color);
        }

        public void Unload()
        {
            MaterialUtilities.Destroy(root);
            root = null;
            lights = null;
            LampIndex = -1;
            LampLevel = 1f;
            if (bundle != null) bundle.Unload(true);
            bundle = null;
        }

        void Spawn(GameObject copy)
        {
            root = copy;
            root.transform.position = where;
            root.transform.localScale = Vector3.one * scale;
            lights = root.GetComponentsInChildren<Light>(true);
            clipLight = System.Array.Find(lights, l => l.name == "LightPos_L_ClipLight");
            bulb = root.transform.FindDeep("Lamp_Bulb")?.GetComponentInChildren<Renderer>();
            if (bulb != null) bulbGlow = bulb.sharedMaterial.GetColor("_EmissionColor");
            // light falls off with distance squared, so scaling the room keeps its look only if both scale
            foreach (Light light in lights)
            {
                light.range *= scale;
                light.intensity *= scale * scale;
            }
            if (lampName != null)
            {
                LampIndex = System.Array.FindIndex(lights, l => l.name == "LightPos_" + lampName);
                if (LampIndex < 0 || LampIndex >= MaxLights) LogManager.Error(prefabName + " has no light " + lampName);
                if (LampIndex >= MaxLights) LampIndex = -1;
            }
        }

        static Vector4 Cone(Light light)
        {
            if (light.type != LightType.Spot) return new Vector4(0f, 1f, 0f, 0f);
            float outer = Mathf.Cos(light.spotAngle * 0.5f * Mathf.Deg2Rad);
            float inner = Mathf.Cos(light.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
            float x = 1f / Mathf.Max(inner - outer, 0.001f);
            return new Vector4(x, -outer * x, 0f, 0f);
        }
    }
}
