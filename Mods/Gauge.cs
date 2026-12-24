using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // The temperature and noise gauge on the switch box, always lit: FNAF 6 shows both whether the computer is on or not.
    public sealed class Gauge
    {
        public static readonly Vector2 Size = new Vector2(0.16f, 0.09f);
        const float NoiseWidth = 0.14f;
        const float HotFlashesPerSecond = 2f;
        static readonly Color Hot = new Color(1f, 0.2f, 0.1f);

        readonly Material dark = MaterialUtilities.Unlit(Crt.Off);
        readonly Material dim = MaterialUtilities.Unlit(Crt.Dim);
        readonly Material line = MaterialUtilities.Unlit(Crt.Line);
        readonly TextMeshPro temperature;
        readonly Transform noise;

        public Gauge(Transform switchBox, Quaternion facing)
        {
            Bounds box = switchBox.GetComponent<Renderer>().bounds;
            Root = switchBox.root.ChildInMetres("Gauge", new Vector3(box.center.x, box.max.y + Size.y / 2f + 0.01f, box.center.z), facing);
            Root.gameObject.AddComponent<TouchScreen>();   // for night 1's MUTE CALL
            MaterialUtilities.Quad(Root, dark, Vector3.zero, Size);
            temperature = TextUtilities.Label(Root, "", 0.18f, new Vector2(Size.x, 0.03f), new Vector3(0f, 0.022f, -0.001f), FontStyles.Bold);
            TextUtilities.Label(Root, "NOISE", 0.1f, new Vector2(Size.x, 0.02f), new Vector3(0f, -0.005f, -0.001f), color: Crt.Ink);
            MaterialUtilities.Quad(Root, dim, new Vector3(0f, -0.028f, -0.0005f), new Vector2(NoiseWidth, 0.016f));
            noise = MaterialUtilities.Quad(Root, line, new Vector3(0f, -0.028f, -0.001f), new Vector2(NoiseWidth, 0.016f));
        }

        public Transform Root { get; }

        // loudness: 0..1
        public void Show(float heat, float loudness)
        {
            temperature.text = "TEMP " + Mathf.RoundToInt(heat) + "\u00B0";
            temperature.color = heat >= Night.HotHeat && Mathf.Repeat(Time.time * HotFlashesPerSecond, 1f) < 0.5f ? Hot : Crt.Ink;
            MaterialUtilities.FillFromLeft(noise, loudness, -NoiseWidth / 2f, NoiseWidth);
        }

        public void Dispose()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            MaterialUtilities.Destroy(dark, dim, line);
        }
    }
}
