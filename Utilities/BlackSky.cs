using System.Collections.Generic;
using UnityEngine;

namespace GtagPizzaSim
{
    // Black where nothing is, for every camera: the desktop's draws the game's sky there, and the headset's plain blue.
    public static class BlackSky
    {
        static readonly Dictionary<Camera, (CameraClearFlags Flags, Color Color)> own = new Dictionary<Camera, (CameraClearFlags, Color)>();

        public static void Show()
        {
            foreach (Camera cam in Camera.allCameras)
            {
                if (!own.ContainsKey(cam)) own[cam] = (cam.clearFlags, cam.backgroundColor);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
        }

        public static void Restore()
        {
            foreach (var cam in own)
            {
                if (cam.Key == null) continue;
                cam.Key.clearFlags = cam.Value.Flags;
                cam.Key.backgroundColor = cam.Value.Color;
            }
            own.Clear();
        }
    }
}
