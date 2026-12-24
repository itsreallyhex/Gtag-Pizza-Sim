using UnityEngine;
using UnityEngine.Rendering;

namespace GtagPizzaSim
{
    // GT draws no realtime shadows, so a room's lamp casts the animatronic's shadow on herself (the hair on her face, the head
    // on her chest): her distance from the lamp is drawn into a small map, which the character shader reads for that light.
    // Redrawn only while her pose changes, so a held pose costs nothing per frame.
    public sealed class LampShadow
    {
        const int Size = 512;
        const float Near = 0.05f;
        const float Margin = 10f;   // degrees past the spot's cone, so the soft edge is in the map too

        static readonly int MapId = Shader.PropertyToID("_LampShadowMap");
        static readonly int MatrixId = Shader.PropertyToID("_LampShadowMatrix");
        static readonly int PosId = Shader.PropertyToID("_LampShadowPos");
        static readonly int LightId = Shader.PropertyToID("_LampShadowLight");

        RenderTexture map;
        CommandBuffer draw;
        bool drawn;

        public void Tick(Place room, Animatronic who)
        {
            Light lamp = room.Lamp;
            if (lamp == null || !who.Shown)
            {
                Off();
                return;
            }
            // one more draw after she stops, for the pose she settles in
            bool moving = who.Moving;
            if (drawn && !moving) return;
            Draw(lamp, room.LampIndex, who.Renderers);
            drawn = !moving;
        }

        void Off()
        {
            Shader.SetGlobalFloat(LightId, -1f);
            drawn = false;
        }

        public void Dispose()
        {
            Off();
            if (map != null) Object.Destroy(map);
            map = null;
            draw?.Release();
            draw = null;
        }

        void Draw(Light lamp, int lightIndex, Renderer[] casters)
        {
            if (map == null)
            {
                map = new RenderTexture(Size, Size, 16, RenderTextureFormat.RHalf) { name = "LampShadow", filterMode = FilterMode.Point };
                draw = new CommandBuffer { name = "LampShadow" };
            }
            Vector3 at = lamp.transform.position;
            // as a camera at the lamp: Unity's view space looks down -z
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(at, lamp.transform.rotation, Vector3.one).inverse;
            Matrix4x4 projection = Matrix4x4.Perspective(lamp.spotAngle + Margin, 1f, Near, lamp.range);
            var pos = new Vector4(at.x, at.y, at.z, 1.2f / Size);

            draw.Clear();
            draw.SetRenderTarget(map);
            draw.ClearRenderTarget(true, true, new Color(1000f, 0f, 0f, 0f));
            draw.SetViewProjectionMatrices(view, projection);
            draw.SetGlobalVector(PosId, pos);
            foreach (Renderer r in casters)
            {
                Material[] materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    int pass = materials[i].FindPass("LampDepth");
                    if (pass >= 0) draw.DrawRenderer(r, materials[i], i, pass);
                }
            }
            Graphics.ExecuteCommandBuffer(draw);

            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalMatrix(MatrixId, projection * view);
            Shader.SetGlobalVector(PosId, pos);
            Shader.SetGlobalFloat(LightId, lightIndex);
        }
    }
}
