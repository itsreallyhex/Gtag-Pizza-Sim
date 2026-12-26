using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // A minigame that goes through scenes, one iterator each, with flat pictures that turn to the player.
    public abstract class SceneMinigame : Minigame
    {
        protected sealed class Sprite
        {
            public Transform At;
            public Renderer Shown;
            public Material[] Looks;
            public float Every = 1f;   // seconds a look
            public bool Flip;
        }

        protected static readonly Vector2[] Whole = { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };

        protected readonly ScreenFade black = new ScreenFade(Color.black, 3990);   // under the game's own
        protected readonly List<Sprite> sprites = new List<Sprite>();
        protected bool skip;
        readonly Dictionary<string, Material> looks = new Dictionary<string, Material>();
        readonly Stack<IEnumerator> scenes = new Stack<IEnumerator>();
        Mesh standing;   // a picture on its feet

        protected SceneMinigame(string name, string folder, Vector3 corner) : base(name, folder, corner) { }

        // A scene goes on once a frame; one it yields plays in between.
        protected void Begin(IEnumerator scene) => scenes.Push(scene);

        protected override bool Play(Vector3 head)
        {
            bool over = Advance();
            Step(head);
            foreach (Sprite s in sprites)
            {
                if (!s.At.gameObject.activeInHierarchy) continue;
                Vector3 to = (s.At.position - head).Flat();
                if (to != Vector3.zero) s.At.rotation = Quaternion.LookRotation(to);
                if (s.Looks.Length > 1) s.Shown.sharedMaterial = s.Looks[(int)(Time.time / s.Every) % s.Looks.Length];
            }
            return over;
        }

        bool Advance()
        {
            while (scenes.Count > 0)
            {
                IEnumerator now = scenes.Peek();
                if (!now.MoveNext()) scenes.Pop();
                else if (now.Current is IEnumerator next) scenes.Push(next);
                else return false;
            }
            return true;
        }

        // what moves whatever the scene, once a frame after it
        protected virtual void Step(Vector3 head) { }

        public override void DevSkip() => skip = true;

        public override void Dispose()
        {
            black.Dispose();
            base.Dispose();
        }

        // How long it has been, once a frame for this many seconds.
        protected IEnumerable<float> Over(float seconds, bool skippable = true)
        {
            for (float t = 0f; t < seconds && !(skippable && skip); t += Time.deltaTime) yield return t;
        }

        // Standing on `at`, in the parent's units; pixel is how many metres one of its is.
        protected Sprite Add(Transform on, Vector3 at, float pixel, params string[] names)
        {
            Transform t = on.Child(names[0], at);
            var s = new Sprite { At = t, Looks = names.Select(Look).ToArray() };
            if (standing == null) standing = Quads(Upright(Vector3.left / 2f, Vector3.right / 2f, 1f), Whole);
            s.Shown = Show("Picture", standing, s.Looks[0], t);
            sprites.Add(s);
            Resize(s, pixel);
            return s;
        }

        protected static void Resize(Sprite s, float pixel)
        {
            Texture picture = s.Looks[0].mainTexture;
            s.At.localScale = picture == null ? Vector3.one : new Vector3(picture.width * pixel, picture.height * pixel, 1f);
            s.Shown.sharedMaterial = s.Looks[0];
        }

        protected void Remove(Sprite s)
        {
            sprites.Remove(s);
            Object.Destroy(s.At.gameObject);
        }

        protected Material Full(string name, bool clear = false)
        {
            Material look = Paint(Color.white, clear);
            look.mainTexture = pictures[name];
            return look;
        }

        // one with clear parts
        protected Material Look(string name) => looks.TryGetValue(name, out Material made) ? made : looks[name] = Full(name, true);

        // seen over whatever is in front of it
        protected void OnTop(TextMeshPro label, int queue = 3100)
        {
            Material ink = Keep(label.fontMaterial);
            ink.renderQueue = queue;
            ink.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
        }

        // A block of rain: streaks of solid little squares, two across each other, so they show from every side and hide behind
        // what is in front of them. None fall within `dry` metres of the middle, sideways and ahead.
        protected Mesh Drops(int streaks, Vector3 from, Vector3 to, float drop, Vector2 dry = default)
        {
            var at = new List<Vector3>();
            for (int i = 0; i < streaks; i++)
            {
                Vector3 now = new Vector3(Random.Range(from.x, to.x), Random.Range(from.y, to.y), Random.Range(from.z, to.z));
                if (Mathf.Abs(now.x) < dry.x && Mathf.Abs(now.z) < dry.y) continue;
                for (int d = Random.Range(4, 10); d > 0; d--)
                {
                    foreach (Vector3 side in new[] { Vector3.right, Vector3.forward })
                        at.AddRange(new[] { now, now + Vector3.up * drop, now + Vector3.up * drop + side * drop, now + side * drop });
                    now += new Vector3(d % 2, 1f, 0f) * drop;
                }
            }
            return Quads(at, new Vector2[at.Count]);
        }

        protected Material RainPaint()
        {
            Material rain = Paint(new Color32(150, 155, 150, 255));
            rain.SetFloat("_Cull", 0f);
            return rain;
        }
    }
}
