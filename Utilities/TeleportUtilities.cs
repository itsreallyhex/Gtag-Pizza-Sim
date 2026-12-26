using System.Collections;
using System.Linq;
using GorillaLocomotion;
using UnityEngine;

namespace GtagPizzaSim
{
    // The game's own teleport order: hold the player, switch maps, wait for them to load, then TeleportTo.
    // Teleporting before the map has loaded drops the player into the quit box, which closes the game.
    public static class TeleportUtilities
    {
        const float Settle = 0.3f;
        static Playspace follower;
        static LayerMask handLayers;
        static bool held;

        public static void Hold()
        {
            GTPlayer player = GTPlayer.Instance;
            held = true;
            player.disableMovement = true;
            // that only stops jumps: a hand on a surface still pushes the player off it, so hands touch nothing until Release
            if (player.locomotionEnabledLayers != 0)
            {
                handLayers = player.locomotionEnabledLayers;
                player.locomotionEnabledLayers = 0;
            }
            player.SetGravityOverride(Plugin.Instance, null);
            player.SetPlayerVelocity(Vector3.zero);
        }

        // Every frame: a held player has no gravity or grip, so one nudge from the furniture would slide them on.
        public static void KeepStill()
        {
            if (held && GTPlayer.Instance != null) GTPlayer.Instance.SetPlayerVelocity(Vector3.zero);
        }

        public static void Release()
        {
            held = false;
            GTPlayer player = GTPlayer.Instance;
            if (player == null) return;
            player.UnsetGravityOverride(Plugin.Instance);
            player.disableMovement = false;
            if (handLayers != 0) player.locomotionEnabledLayers = handLayers;
        }

        // Puts the player's head at a point, turning their play space.
        // center measures the head's offset before turning the player, so in VR, with the head off the play space's
        // centre, it lands off target, even outside the room. The first call turns the player; the second, with no turn left,
        // puts the head on the point.
        public static void PutHead(Vector3 at, Quaternion turn)
        {
            GTPlayer.Instance.TeleportTo(at, turn, false, true);
            GTPlayer.Instance.TeleportTo(at, turn, false, true);
            // the game's Playspace trails the player and jumps along only on a long teleport; on a short one it drags them back
            if (follower == null) follower = Object.FindFirstObjectByType<Playspace>();
            if (follower != null) follower.transform.position = GTPlayer.Instance.transform.position;
        }

        // Turns the view to a point at once, like a snap turn (a smooth one makes people sick in VR); the head stays where it is.
        // Not GTPlayer.Turn: it turns around a hand that is touching something. Nothing happens within `allowed` degrees.
        public static void Face(Vector3 at, float allowed = 0f)
        {
            Transform head = PlayerUtilities.Head;
            float off = Vector3.SignedAngle(head.forward.Flat(), (at - head.position).Flat(), Vector3.up);
            if (Mathf.Abs(off) > allowed) PutHead(head.position, Quaternion.AngleAxis(off, Vector3.up) * GTPlayer.Instance.transform.rotation);
        }

        // Between Hold and Release. GTZone.none has no map, so switching to it unloads every map;
        // the game then sets the camera's far clip to 0 (camera errors every frame), so pass one for that case.
        public static IEnumerator SwitchZones(GTZone[] zones, float farClip = 0f)
        {
            ZoneManagement.SetActiveZones(zones);
            if (farClip > 0f)
            {
                Camera.main.farClipPlane = farClip;
                BlackSky.Show();
            }
            float settled = 0f;
            while (settled < Settle)
            {
                GTPlayer.Instance.SetPlayerVelocity(Vector3.zero);
                settled = Loaded(zones) ? settled + Time.unscaledDeltaTime : 0f;
                yield return null;
            }
        }

        static bool Loaded(GTZone[] zones) =>
            !ZoneManagement.instance.AnyActiveLoadOps() && zones.All(z => z == GTZone.none || ZoneManagement.instance.IsZoneActive(z));
    }
}
