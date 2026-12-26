using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GtagPizzaSim
{
    // A morning in the pizzeria: what the day before made, then the catalog sells more, and in blueprint mode the player moves
    // the tables and what was bought and says who is on stage. What fits finds a place by itself, so none of that has to be done.
    public sealed class Morning
    {
        // the narrator's tutorial01, cut where the next part waits for the player: the cash; the catalogs; blueprint mode, once
        // something is bought; the way out, once something is moved
        static readonly string[] Speech = { "tutorial01_1", "tutorial01_2", "tutorial01_3", "tutorial01_4" };
        static readonly string[] Cups = { "PaperCups", "ColorfulCups" };   // a set on every table
        static readonly Vector3 PlaySize = new Vector3(0.16f, 0.055f, 0.02f);

        readonly Place room;
        readonly Progress saved;
        readonly Catalog catalog;
        readonly Action playMaze, playPuppet, playMotorist;
        readonly Material playRed = MaterialUtilities.Unlit(new Color32(200, 20, 20, 255));
        readonly Dictionary<string, List<GameObject>> fixtures = new Dictionary<string, List<GameObject>>();   // bought, with one place only
        AssetBundle items;
        Floorplan plan;
        CandyCadet cadet;
        Narrator narrator;   // the first morning's only
        int said;
        bool bought;
        bool moved;

        public Morning(Place room, Progress saved, Action upgrade, Action bankrupt, Action playMaze, Action playPuppet, Action playMotorist)
        {
            this.playMaze = playMaze;
            this.playPuppet = playPuppet;
            this.playMotorist = playMotorist;
            this.room = room;
            this.saved = saved;
            catalog = new Catalog(saved, good =>
            {
                bought = true;
                plan?.Bought(good);
                ShowFixtures();
            }, Mute, () => plan?.PutBack(), upgrade, good =>
            {
                moved = true;
                plan?.Stand(good);
            }, bankrupt);
            if (saved.Night == 1 && saved.Owned.Count == 0 && saved.Room == 0) narrator = new Narrator(room.Find("Ahead").gameObject);
        }

        public IEnumerator Load()
        {
            yield return BundleUtilities.SpawnModel("Items", (b, copy) =>
            {
                items = b;
                if (b != null) copy.transform.SetParent(room.PlayerSpawn.root, false);   // it goes with the room
            });
            if (items != null)
            {
                AddPlay("FruityMazeArcade", new Vector2(0.345f, 0.71f), Vector3.down, playMaze);
                AddPlay("SecurityPuppet", new Vector2(0.5f, 0.35f), Vector3.zero, playPuppet);
                AddPlay("MidnightMotoristArcade", new Vector2(0.345f, 0.71f), Vector3.down, playMotorist);
                Transform candy = room.Find("CandyCadet");
                if (candy != null)
                {
                    cadet = new CandyCadet(candy.gameObject);
                    AddPlay(candy.name, new Vector2(0.24f, 0.355f), Vector3.zero, cadet.Press, "TALK");
                }
                plan = new Floorplan(room, saved);
                foreach (string cups in Cups)
                {
                    Transform set = room.Find(cups);
                    fixtures[cups] = new List<GameObject>();
                    foreach (Transform table in plan.Tables)
                        fixtures[cups].Add(Object.Instantiate(set.gameObject, table.position, set.rotation, table));   // it moves with its table
                    set.gameObject.SetActive(false);
                }
                Transform pals = room.Find("PaperPals"), wall = room.Find("Spot_PaperPals");
                if (wall != null) pals.position = wall.position;
                fixtures[pals.name] = new List<GameObject> { pals.gameObject };
                plan.Arrange();
                ShowFixtures();
            }
            foreach (string line in narrator != null ? Speech : new string[0]) Voices.Clip("Narrator", line);
            yield return catalog.Load();
        }

        public bool Suing => catalog.Suing;
        public bool Silent => catalog.Silent || cadet != null && cadet.Telling;

        public void Tick(ControllerInputPoller poller, Pointer pointer)
        {
            catalog.Tick(poller, pointer, narrator != null && narrator.CanMute);
            if (plan != null)
            {
                bool blueprint = pointer != null && catalog.Blueprint;
                if (!blueprint || catalog.Aimed && !plan.Holding) plan.Rest();
                else if (plan.Tick(pointer, catalog.Clicked, poller)) moved = true;
                plan.ShowPlaces(blueprint);
                plan.Animate();
                if (blueprint) catalog.Tell(plan.Aimed, plan.Standing, plan.Choices);
            }
            Speak();
        }

        public void Dispose()
        {
            catalog.Dispose();
            plan?.Dispose();
            MaterialUtilities.Destroy(playRed);
            if (items != null) items.Unload(true);
        }

        // PLAY, or another word, on a machine, on the side of the door; it goes where the machine goes. at: from its middle, and
        // over the floor; into: the way a press goes, or zero for one on its front
        void AddPlay(string name, Vector2 at, Vector3 into, Action play, string word = "PLAY")
        {
            Transform machine = room.Find(name);
            if (machine == null) return;
            Vector3 door = room.TowardDoor;
            Quaternion turned = into == Vector3.zero ? Quaternion.LookRotation(-door) : Quaternion.LookRotation(into, -door);
            Transform rim = machine.ChildInMetres("Play", machine.position + door * at.x + Vector3.up * at.y, turned);
            Transform button = MaterialUtilities.Primitive(PrimitiveType.Cube, playRed, rim);
            button.name = "Play_Button";
            button.localScale = PlaySize;
            TextUtilities.Label(rim, word, 0.4f, PlaySize, Vector3.back * (PlaySize.z / 2f + 0.001f), FontStyles.Bold);
            ModButton.Attach(button, play, 0.09f, into == Vector3.zero ? door * 0.05f : default);
        }

        void ShowFixtures()
        {
            foreach (var f in fixtures)
                foreach (GameObject thing in f.Value) thing.SetActive(saved.Owned.Contains(f.Key) && !saved.Owned.Contains(Good.Find(f.Key).Better));
        }

        void Speak()
        {
            if (narrator == null || narrator.Talking || said == Speech.Length) return;
            if (said == 2 && catalog.Blueprint) said = 3;   // already where that part sends the player
            if (said == 2 && !bought || said == 3 && !moved) return;
            LogManager.Info("narrator: " + Speech[said]);
            narrator.Say(Speech[said++]);
        }

        // for the whole morning, as in FNAF 6
        void Mute()
        {
            narrator?.Mute();
            narrator = null;
        }
    }
}
