using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // One of FNAF 6's minigames played from the inside, off a machine in the pizzeria. All of it is made in code, in a dark nowhere.
    public abstract class Minigame
    {
        const float Dark = 66f;   // the black box around the player; its corners stay inside the far clip

        protected readonly Transform root;
        protected readonly Pictures pictures;
        protected readonly AudioSource music;
        readonly Transform dark;
        readonly List<Object> made = new List<Object>();
        protected Vector3 leftHand, rightHand;   // where they are this frame

        // where the player's head starts, and where it looks; known once it is loaded
        public Vector3 Start { get; protected set; }
        public Quaternion Facing { get; protected set; } = Quaternion.identity;

        public abstract string Status { get; }

        protected Minigame(string name, string folder, Vector3 corner)
        {
            root = new GameObject("GtagPizzaSim_" + name).transform;
            root.position = corner;
            pictures = new Pictures(folder);
            music = Voices.Source(root.gameObject, true);
            music.volume = 0.5f;
            Material black = Paint(Color.black);
            black.renderQueue = 1000;        // under everything else, however far that is
            black.SetFloat("_Cull", 0f);     // seen from inside
            black.SetFloat("_ZWrite", 0f);   // or what is farther than its sides would hide behind them
            dark = MaterialUtilities.Primitive(PrimitiveType.Cube, black, root);
            dark.localScale = Vector3.one * Dark;
        }

        // while the screen is black
        public abstract IEnumerator Load();

        // Once a frame while the player is in it; true once it is over.
        public bool Tick()
        {
            Vector3 head = PlayerUtilities.Head.position;
            leftHand = GorillaTagger.Instance.leftHandTriggerCollider.transform.position;
            rightHand = GorillaTagger.Instance.rightHandTriggerCollider.transform.position;
            dark.position = head;
            return Play(head);
        }

        // Tick's own, with where the head is
        protected abstract bool Play(Vector3 head);

        // on to its end, as if it was played
        public abstract void DevSkip();

        public virtual void Dispose()
        {
            Object.Destroy(root.gameObject);
            pictures.Dispose();
            MaterialUtilities.Destroy(made.ToArray());
        }

        // the head by how far it is along the floor, or either hand
        protected bool Touching(Vector3 head, Vector3 at, float reach, float handReach) =>
            (head - at).Flat().magnitude <= reach || Vector3.Distance(leftHand, at) <= handReach || Vector3.Distance(rightHand, at) <= handReach;

        protected static BoxCollider Solid(GameObject on, Vector3 middle, Vector3 size)
        {
            BoxCollider box = on.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = size;
            return box;
        }

        // four corners each, clockwise
        protected Mesh Quads(IList<Vector3> at, IList<Vector2> uv)
        {
            Mesh mesh = Keep(new Mesh());
            if (at.Count > ushort.MaxValue) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = at.ToArray();
            mesh.uv = uv.ToArray();
            mesh.triangles = Enumerable.Range(0, at.Count / 4).SelectMany(q => new[] { 0, 1, 2, 0, 2, 3 }.Select(c => q * 4 + c)).ToArray();
            return mesh;
        }

        // an upright one on the floor, seen from its right when going from a to b
        protected static Vector3[] Upright(Vector3 a, Vector3 b, float height) => new[] { a, a + Vector3.up * height, b + Vector3.up * height, b };

        protected static Renderer Show(string name, Mesh mesh, Material material, Transform parent)
        {
            GameObject go = parent.Child(name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        // solid too; `often`: how many of its picture there are in a metre
        protected Renderer Ground(Transform on, float wide, float far, Material floor, float often)
        {
            Solid(on.gameObject, new Vector3(wide / 2f, -0.5f, far / 2f), new Vector3(wide + 2f, 1f, far + 2f));
            return Show("Floor", Quads(new[] { Vector3.zero, Vector3.forward * far, new Vector3(wide, 0f, far), Vector3.right * wide },
                new[] { Vector2.zero, Vector2.up * far * often, new Vector2(wide, far) * often, Vector2.right * wide * often }), floor, on);
        }

        protected static TextMeshPro Label(Transform on, string text, float size, Vector2 box, Vector3 at, Color color)
        {
            TextMeshPro label = TextUtilities.Label(on, text, size, box, at, color: color);
            label.font = TextUtilities.Pixel;
            return label;
        }

        protected Material Paint(Color color, bool clear = false) => Keep(MaterialUtilities.Unlit(color, clear));

        // it goes with the minigame
        protected T Keep<T>(T thing) where T : Object
        {
            made.Add(thing);
            return thing;
        }
    }
}
