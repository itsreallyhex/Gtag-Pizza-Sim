using System.Collections;
using UnityEngine;

namespace GtagPizzaSim
{
    // One attack: its clip, made for the player's head where Game.Die puts it.
    public sealed class Jumpscare
    {
        public string Clip = "SalvageJumpscare";
        public float Back;       // metres it stands behind the spot 2.3 m from the player
        public float EyeLitAt;   // seconds into the clip; only for a model with an emission map
        public Color EyeGlow;
    }

    // An animatronic from its bundle in the mod's folder, like the voice lines: the found models stay out of the DLL.
    // Loaded once and kept, shown only while it stands in a room. What sets each one apart is filled in by Cast.
    public sealed class Animatronic
    {
        public const string Rest = "DefaultPose";   // how it stands until it moves

        // a guess, to be set by ear: FNAF 6's 3 to 5 out of 100 would be lost in a headset
        const float PresenceVolume = 0.15f;
        const float CreepSeconds = 5f;   // a guess: slow enough that the corner of the eye never catches it
        const float LungeRoom = 8f;      // metres across: no lunge leaves it
        const float LiftSeconds = 0.2f;  // up before it is over the table
        const float LightAbove = 0.4f;   // metres over the head: at the eyes it glares off a face this close
        static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        public readonly string Name;
        public float Scale;                  // model units to room metres
        // the desktop's picture of the attack over the table: degrees from top to bottom, and metres over the player's eyes
        public float SalvageView = 80f;
        public float SalvageRise;
        public string[] Shifts;              // the poses it can move to on the table; one at random before each attack
        public float MeanWait;               // average seconds of reading before it moves, and again before it attacks
        public string Presence;              // the sound that gives it away once the player has missed its move; null for none
        public string AfterSalvage;          // its line in the dark once kept; null for none
        public string[] SalvageDeathLines;
        public string[] NightDeathLines;
        public Jumpscare SalvageAttack = new Jumpscare();
        public Jumpscare NightAttack;        // null: the salvage one serves the night too
        public float AttackLight;            // the strength of a light over the player's head while it attacks; 0 for none

        AssetBundle bundle;
        GameObject body;
        Animation animation;
        string playing;
        Transform[] eyes;
        Quaternion[] eyesFrom, eyesTo;   // local, at the look clip's first and last frame
        Renderer glowing;                // the one with an emission map; null for most
        AudioSource presence;
        Jumpscare attack;   // the one it stands ready for
        bool attacking;
        Vector3 struckHead;
        float struckY;   // its feet's height as it attacks
        float lift;

        public Animatronic(string name)
        {
            Name = name;
        }

        public string Title => TextUtilities.Spaced(Name);

        public bool Loaded => body != null;

        public bool Shown => body != null && body.activeSelf;

        public Vector3 Position => body.transform.position;

        public Renderer[] Renderers { get; private set; }

        // on only while it attacks; null for one without
        public Light Light { get; private set; }

        // on its way to a new pose, whether it moves right now or waits for the player to read on
        public bool Creeping { get; private set; }

        // still playing a clip, so her pose is changing; a held pose or a finished jumpscare is not
        public bool Moving => Creeping || Shown && playing != null && animation.IsPlaying(playing) && animation[playing].time <= animation[playing].length;

        public IEnumerator Load()
        {
            if (Loaded) yield break;
            yield return BundleUtilities.SpawnModel(Name, (b, copy) =>
            {
                bundle = b;
                body = copy;
            });
            if (body == null) yield break;
            body.SetActive(false);
            animation = body.GetComponent<Animation>();
            animation.wrapMode = WrapMode.ClampForever;   // a pose or a jumpscare holds its last frame
            Renderers = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer skin in Renderers)
            {
                // GT never redraws a mesh where a clip moves its root bone: the limbs moved but the body stayed behind the table.
                // A root that no clip moves leaves the whole move to the bones; its bounds must then hold the whole lunge.
                skin.rootBone = body.transform;
                skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (LungeRoom / Scale));
            }
            glowing = System.Array.Find(Renderers, r => r.sharedMaterial.GetTexture(EmissionMapId) != null);
            if (AttackLight > 0f)
            {
                Light = new GameObject("AttackLight").AddComponent<Light>();
                Light.transform.SetParent(body.transform, false);
                Light.type = LightType.Point;
                Light.color = new Color(1f, 0.8f, 0.6f);
                Light.intensity = AttackLight;
                Light.range = 4f;
                Light.enabled = false;
            }
            if (Presence != null) presence = Voices.Loop(body, Name, Presence, PresenceVolume);
        }

        // Not parented, so unloading the room never takes her with it. She and the room leave Blender with the
        // same axis conversion, so turned like the room she faces the player as she does in Blender.
        public void StandAt(Transform spot)
        {
            Transform room = spot.root;
            Stand(spot.position, room.rotation, room.localScale.x, SalvageAttack);
        }

        // At night, out of nowhere, for its attack. facing turns its +Z, the way it faces in Blender.
        public void Appear(Vector3 feet, Quaternion facing, float roomScale) => Stand(feet, facing, roomScale, NightAttack ?? SalvageAttack);

        void Stand(Vector3 feet, Quaternion facing, float roomScale, Jumpscare ready)
        {
            attack = ready;
            body.transform.SetPositionAndRotation(feet - facing * Vector3.forward * (ready.Back * roomScale), facing);
            body.transform.localScale = Vector3.one * (roomScale * Scale);
            body.SetActive(true);
        }

        // From its first frame. speed 0 holds that frame until the clip is played again.
        public void Play(string action, float speed = 1f)
        {
            // Play still says true for a clip the bundle lost, so check its state
            if (!Has(action, out AnimationState state)) return;
            attacking = false;
            Creeping = false;
            state.time = 0f;
            state.speed = speed;
            state.weight = 1f;   // a creep may have left it at less
            animation.Play(action);
            playing = action;
        }

        // false, and logged, if the bundle has no such clip
        bool Has(string clip, out AnimationState state)
        {
            state = animation[clip];
            if (state == null) LogManager.Warn(Name + " has no clip " + clip);
            return state != null;
        }

        // Starts toward a pose from whatever pose it is in; CreepOn moves it.
        public void Creep(string pose)
        {
            if (!Has(pose, out AnimationState state)) return;
            if (!state.enabled)
            {
                state.weight = 0f;
                state.enabled = true;
            }
            state.time = state.length;
            playing = pose;
            Creeping = true;
        }

        public void CreepOn(float seconds)
        {
            if (!Creeping) return;
            AnimationState to = animation[playing];
            float from = to.weight;
            float weight = Mathf.MoveTowards(from, 1f, seconds / CreepSeconds);
            // the poses it comes from share what is left, so the weights always add up to 1
            foreach (AnimationState state in animation)
                if (state.enabled && state != to) state.weight *= from < 1f ? (1f - weight) / (1f - from) : 0f;
            to.weight = weight;
            Creeping = weight < 1f;
        }

        // up: metres it rises over the clip, for a player who sits higher than the clip was made for
        public void Strike(Vector3 head, float up)
        {
            struckHead = head;
            struckY = Position.y;
            lift = up;
            Play(attack.Clip);
            attacking = playing == attack.Clip;
        }

        // Call after the Animation has posed it this frame.
        public void LateTick()
        {
            if (!Shown) return;
            float time = attacking ? animation[playing].time : 0f;
            if (Light != null)
            {
                Light.enabled = attacking;
                Light.transform.position = struckHead + Vector3.up * LightAbove;
            }
            if (attacking)
            {
                Vector3 at = Position;
                at.y = struckY + lift * Mathf.SmoothStep(0f, 1f, time / LiftSeconds);
                body.transform.position = at;
            }
            // FNAF 6's eye is dark on the table and lights up as it lunges
            if (glowing != null) MaterialUtilities.Glow(glowing, attacking && time >= attack.EyeLitAt ? attack.EyeGlow : Color.black);
        }

        public void Lurk(bool on)
        {
            if (presence != null) Voices.Run(presence, on && Shown);
        }

        // A look clip (BabySee) turns the eyes at Blender's camera; this keeps its timing but turns them at `at`.
        // Call after the Animation has posed her this frame. A bone looks down its +Y, as in Blender.
        public void AimEyes(string clip, Vector3 at)
        {
            if (!Shown || playing != clip) return;
            if (eyes == null) SampleEyes(clip);
            for (int i = 0; i < eyes.Length; i++)
            {
                Transform eye = eyes[i];
                if (eye == null) continue;
                float turn = Quaternion.Angle(eyesFrom[i], eyesTo[i]);
                float done = turn > 0f ? Mathf.Clamp01(Quaternion.Angle(eyesFrom[i], eye.localRotation) / turn) : 1f;
                Quaternion from = eye.parent.rotation * eyesFrom[i];
                Quaternion aimed = Quaternion.FromToRotation(from * Vector3.up, at - eye.position) * from;
                eye.rotation = Quaternion.Slerp(from, aimed, done);
            }
        }

        void SampleEyes(string clip)
        {
            eyes = new[] { body.transform.FindDeep("Eye.L"), body.transform.FindDeep("Eye.R") };
            if (eyes[0] == null || eyes[1] == null) LogManager.Warn(Name + " has no Eye.L or Eye.R");
            AnimationState state = animation[clip];
            float time = state.time;
            eyesFrom = SampleEyesAt(state, 0f);
            eyesTo = SampleEyesAt(state, state.length);
            state.time = time;
        }

        Quaternion[] SampleEyesAt(AnimationState state, float time)
        {
            state.time = time;
            animation.Sample();
            var rotations = new Quaternion[eyes.Length];
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] != null) rotations[i] = eyes[i].localRotation;
            return rotations;
        }

        public void Hide()
        {
            if (body != null) body.SetActive(false);
        }

        public void Unload()
        {
            MaterialUtilities.Destroy(body);
            body = null;
            animation = null;
            Renderers = null;
            playing = null;
            eyes = null;
            glowing = null;
            presence = null;
            Light = null;
            if (bundle != null) bundle.Unload(true);
            bundle = null;
        }
    }
}
