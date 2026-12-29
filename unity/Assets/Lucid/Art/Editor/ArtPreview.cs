using System;
using System.Collections.Generic;
using System.IO;
using Lucid.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LucidArtEditor
{
    /// Stills of a painting's place, drawn without a headset: one from each spot to stand on,
    /// one framed like the painting, and the card open. Run in batchmode but without `-nographics`, so the
    /// Mac draws them. `scene` and `out` in EQ_UNITY_PARAMS (a JSON object) pick the place and the folder.
    /// A still says nothing about frame rate; only a run on the headset does.
    public static class ArtPreview
    {
        [Serializable]
        class Params
        {
            public string scene, @out;
            /// How many frames of a moving clip to draw after the stills; 0 for none.
            public int clip;
            /// How many frames of a walk down the path to draw, with what lives there; 0 for none.
            public int walk;
            /// A walk all the way around the cypress and another through the village: draw one frame of so many; 0 for none.
            public int round;
            /// A film of hands on what is alive there, or of the sky while walking under it: "touch" or "sky".
            public string film;
            /// Leave out the trials of what moves, for a quick look at the land and the village.
            public bool still;
            /// The lighter level, as a phone or a tablet gets it.
            public bool light;
            /// Leave the gallery out, for a quick look at one place.
            public bool only;
            /// Raise the place somewhere else and turned, as a world that holds several does: x, height, z, degrees.
            public float[] stand;
            /// Only these pictures: for each, where the eyes are, what they look at (both in the place's meters, heights above its ground) and how wide.
            public float[] seen;
            /// Only the people: each one's head from close by, every one from another side.
            public int faces;
            /// Only these animals, by the names their builders give them.
            public string[] beasts;
            /// With `beasts`: somebody has come and stands before each of them.
            public bool visited;
        }

        public static void Stills()
        {
            // One editor start instead of two, when the materials changed as well.
            if (Environment.GetEnvironmentVariable("LUCID_ART_SETUP") == "1") ArtSetup.Run();
            var raw = Environment.GetEnvironmentVariable("EQ_UNITY_PARAMS");
            var given = string.IsNullOrEmpty(raw) ? new Params() : JsonUtility.FromJson<Params>(raw);
            var id = string.IsNullOrEmpty(given.scene) ? StarryNight.SceneId : given.scene;
            var folder = string.IsNullOrEmpty(given.@out) ? "../../shots" : given.@out;
            Directory.CreateDirectory(folder);

            var data = ArtLibrary.Scene(id);
            if (data == null || !ArtPlace.CanBuild(id))
            {
                Debug.LogError("LUCID art: no scene called " + id);
                EditorApplication.Exit(3);
                return;
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = new GameObject("Rig").transform;
            var head = new GameObject("Head").transform;
            head.SetParent(rig, false);
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            var camera = head.gameObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 4000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            var place = new ArtPlace(data);
            if (given.stand != null && given.stand.Length == 4)
            {
                place.Origin = new Vector3(given.stand[0], given.stand[1], given.stand[2]);
                place.Turn = given.stand[3];
            }
            ArtLevel.Light = given.light;
            var ctx = new ArtContext { rig = rig, head = head };
            var started = DateTime.Now;
            place.Enter(ctx);
            Debug.Log("LUCID art: built " + id + " in " + (DateTime.Now - started).TotalSeconds.ToString("0.00") + " s");

            long corners = 0, faces = 0;
            var each = new System.Collections.Generic.Dictionary<string, long>();
            var parts = 0;
            var lost = new System.Collections.Generic.HashSet<string>();
            foreach (var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (filter.sharedMesh == null) continue;
                parts++;
                corners += filter.sharedMesh.vertexCount;
                // One corner that is not a number, and nothing can touch the whole shape: Unity gives up on its collider.
                if (filter.sharedMesh.isReadable)
                    foreach (var v in filter.sharedMesh.vertices)
                        if (!float.IsFinite(v.x + v.y + v.z)) { lost.Add(filter.name); break; }
                long own = 0;
                for (var i = 0; i < filter.sharedMesh.subMeshCount; i++) own += filter.sharedMesh.GetIndexCount(i) / 3;
                faces += own;
                each.TryGetValue(filter.name, out var before);
                each[filter.name] = before + own;
            }
            var most = new System.Collections.Generic.List<string>(each.Keys);
            most.Sort((a, b) => each[b].CompareTo(each[a]));
            for (var i = 0; i < 14 && i < most.Count; i++) Debug.Log("LUCID art faces: " + most[i] + " " + each[most[i]] / 1000 + " thousand");
            Debug.Log("LUCID art life: " + (lost.Count == 0 ? "ok " : "FAIL ") + "every corner of every shape is somewhere" + (lost.Count == 0 ? "" : ": not in " + string.Join(", ", lost)));
            Debug.Log("LUCID art: " + parts + " meshes, " + corners / 1000 + " thousand corners, " + faces / 1000 + " thousand faces");

            if (given.seen != null && given.seen.Length >= 7)
            {
                for (var i = 0; i + 6 < given.seen.Length; i += 7)
                {
                    Vector3 At(int k) => place.Root.TransformPoint(place.World.Settle(new Vector3(given.seen[k], given.seen[k + 1], given.seen[k + 2])));
                    Vector3 from = At(i), to = At(i + 3);
                    ctx.deltaTime = 1f / 30f;
                    for (var n = 0; n < 40; n++)
                    {
                        rig.position = from - Vector3.up * 1.62f;
                        head.position = from;
                        head.LookAt(to);
                        place.Tick(ctx);
                    }
                    head.position = from;
                    head.LookAt(to);
                    Shot(camera, folder, id + "-seen-" + i / 7, 1800, 1200, given.seen[i + 6]);
                }
                return;
            }

            if (given.beasts != null && given.beasts.Length > 0)
            {
                // Each animal named, from four sides and once close to its head.
                ctx.deltaTime = 1f / 30f;
                for (var n = 0; n < 8; n++) place.Tick(ctx);
                foreach (var asked in given.beasts)
                {
                    // `Crow` is the first of them, `Crow#5` the fifth after it.
                    var name = asked.Split('#')[0];
                    var skip = asked.Contains("#") ? int.Parse(asked.Split('#')[1]) : 0;
                    Transform one = null;
                    foreach (var t in place.Root.GetComponentsInChildren<Transform>()) if (one == null && t.name == name && skip-- == 0) one = t;
                    if (one == null) { Debug.LogError("LUCID art: no animal called " + name); continue; }
                    if (given.visited)
                    {
                        var before = one.position + Quaternion.Euler(0f, one.eulerAngles.y + 20f, 0f) * Vector3.forward * 1.3f;
                        ctx.rig.position = new Vector3(before.x, one.position.y, before.z);
                        head.localPosition = Vector3.up * 1.3f;
                        head.LookAt(one.position);
                        for (var n = 0; n < 75; n++) place.Tick(ctx);
                        // As the visitor sees it, looking down at its face.
                        head.LookAt((one.Find("Neck/Skull") ?? one.Find("Head") ?? one.Find("Spine/Head") ?? one).position);
                        place.Face(head.position);
                        Shot(camera, folder, id + "-" + name + "-met", 900, 900, 16f);
                    }
                    var bounds = new Bounds(one.position, Vector3.zero);
                    foreach (var r in one.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                    var top = one.Find("Neck/Skull") ?? one.Find("Head") ?? one.Find("Spine/Head");
                    // A duck turns its head at the foot of its neck: look at the middle of the head itself.
                    var over = Vector3.zero;
                    if (top != null && name == "Duck") { var whole = new Bounds(top.position, Vector3.zero); foreach (var r in top.GetComponentsInChildren<Renderer>()) whole.Encapsulate(r.bounds); over = Vector3.up * whole.extents.y * 1.3f; }
                    float[] sides = { 35f, 90f, 160f, -90f, 0f };
                    for (var i = 0; i < 5; i++)
                    {
                        var near = i == 4 && top != null;
                        var middle = near ? top.position + over : bounds.center;
                        var way = Quaternion.Euler(-14f, one.eulerAngles.y + (near ? 48f : sides[i]), 0f) * Vector3.forward;
                        head.position = middle + way * (near ? Mathf.Max(0.2f, bounds.extents.magnitude * 0.85f) : bounds.extents.magnitude * 2.9f);
                        head.LookAt(middle);
                        place.Face(head.position);
                        Shot(camera, folder, id + "-" + name + "-" + i, 900, 900, 42f);
                    }
                    // A frog is all of one piece: its face is looked at around the middle of the whole of it.
                    if (top == null) { top = one; over = bounds.center - one.position; }
                    // Its face, near enough to see the eyes: from the front, half to the side, and from the side.
                    var face = new Bounds(top.position, Vector3.zero);
                    foreach (var r in top.GetComponentsInChildren<Renderer>()) face.Encapsulate(r.bounds);
                    camera.nearClipPlane = 0.005f;
                    foreach (var turn in new[] { 0f, 45f, 88f })
                    {
                        head.position = top.position + over + Quaternion.Euler(-8f, top.eulerAngles.y + turn, 0f) * Vector3.forward * (face.extents.magnitude * 1.25f);
                        head.LookAt(top.position + over);
                        place.Face(head.position);
                        Shot(camera, folder, id + "-" + name + "-face-" + turn, 900, 900, 42f);
                    }
                    // And as its eyes close, if it can close them: the lids lie on the eye all the way, and nothing shows through them.
                    foreach (var lids in ArtLids.All)
                    {
                        if (!lids.On(one)) continue;
                        head.position = top.position + over + Quaternion.Euler(-8f, top.eulerAngles.y + 55f, 0f) * Vector3.forward * (face.extents.magnitude * 1.25f);
                        head.LookAt(top.position + over);
                        place.Face(head.position);
                        foreach (var shut in new[] { 30, 60, 100 })
                        {
                            lids.Set(shut / 100f);
                            Shot(camera, folder, id + "-" + name + "-shut-" + shut, 900, 900, 42f);
                        }
                    }
                    camera.nearClipPlane = 0.05f;
                }
                return;
            }

            if (given.faces > 0)
            {
                ctx.deltaTime = 1f / 30f;
                var all = new List<Transform>();
                foreach (var t in place.Root.GetComponentsInChildren<Transform>()) if (t.name == "Face") all.Add(t);
                float[] round = { 20f, -50f, 0f, 75f, -20f, 50f, 150f, -90f };
                for (var i = 0; i < all.Count && i < given.faces; i++)
                {
                    for (var n = 0; n < 6; n++) place.Tick(ctx);
                    var way = Quaternion.Euler(0f, all[i].eulerAngles.y + round[i % round.Length], 0f) * Vector3.forward;
                    head.position = all[i].position + way * 0.85f + Vector3.up * 0.04f;
                    head.LookAt(all[i].position + Vector3.down * 0.05f);
                    Shot(camera, folder, id + "-face-" + i.ToString("00"), 900, 900, 42f);
                }
                return;
            }

            foreach (var spot in data.viewpoints)
            {
                head.localRotation = Quaternion.identity;
                place.Go(spot, ctx);
                place.Tick(ctx);
                Shot(camera, folder, id + "-" + spot.id, 1600, 1200, 100f);
            }

            var point = "lantern";
            if (id == StarryNight.SceneId && !string.IsNullOrEmpty(given.film))
            {
                StarryTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            if (id == StarryNight.SceneId)
            {
                point = "morning-star";
                Starry(place, data, ctx, camera, folder, given.clip);
                if (!given.still) Heard(place, data, ctx);
                if (!given.still) Alive(place, data, ctx, camera, folder, given.walk);
                Around(place, data, ctx, camera, folder, given.round);
            }
            else if (id == Scream.SceneId)
            {
                point = "figure";
                Screamed(place, data, ctx, camera, folder, given);
            }
            else if (id == CafeTerrace.SceneId)
            {
                point = "lantern";
                Cafe(place, data, ctx, camera, folder, given);
            }
            else if (id == YellowHouse.SceneId)
            {
                point = "house";
                House(place, data, ctx, camera, folder, given);
            }
            else if (id == NightCafe.SceneId)
            {
                point = "billiard";
                Gaslight(place, data, ctx, camera, folder, given);
            }
            else if (id == Rhone.SceneId)
            {
                point = "gaslight";
                River(place, data, ctx, camera, folder, given);
            }
            else if (id == OliveTrees.SceneId)
            {
                point = "trunks";
                Olives(place, data, ctx, camera, folder, given);
            }
            else if (id == PoetsGarden.SceneId)
            {
                point = "weeping-tree";
                Garden(place, data, ctx, camera, folder, given);
            }
            else if (id == RisingSun.SceneId)
            {
                point = "sun";
                GreenField(place, data, ctx, camera, folder, given);
            }
            else if (id == NightRoad.SceneId)
            {
                point = "cypress";
                Road(place, data, ctx, camera, folder, given);
            }
            else if (id == MonaLisa.SceneId)
            {
                point = "painting";
                Loggia(place, data, ctx, camera, folder, given);
            }
            else if (id == FirstLandscape.SceneId)
            {
                point = "painting";
                Ridge(place, data, ctx, camera, folder, given);
            }
            else
            {
                // Framed like the canvas: from a step past the easel (its own canvas would fill the view), upright,
                // a little above the horizon.
                rig.SetPositionAndRotation(data.At("easel") + new Vector3(0f, -data.At("easel").y, -0.3f), Quaternion.Euler(0f, 180f, 0f));
                head.localPosition = new Vector3(0f, 1.5f, 0f);
                head.localRotation = Quaternion.Euler(-7f, 0f, 0f);
                place.Tick(ctx);
                Shot(camera, folder, id + "-as-painted", 1306, 1614, 54f);
            }

            // Pointing at a thing, then its card, then the card's sources.
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            head.localRotation = Quaternion.identity;
            place.Go(data.Start(), ctx);
            var thing = place.Where(point);
            ctx.pointing = true;
            ctx.pointerOrigin = head.position + head.right * 0.25f - head.up * 0.35f;
            ctx.pointerDirection = (thing - ctx.pointerOrigin).normalized;
            head.LookAt(thing);
            place.Tick(ctx);
            Shot(camera, folder, id + "-pointing", 1600, 1200, 100f);
            foreach (var face in new[] { "card", "sources" })
            {
                ctx.select = true;
                place.Tick(ctx);
                ctx.select = false;
                head.LookAt(place.Panel.transform.position);
                Shot(camera, folder, id + "-" + face, 1600, 1200, 70f);
            }

            if (!given.still) OnGlass(place, data, ctx, camera, folder);
            place.Leave();
            if (id == StarryNight.SceneId && !given.still) Arrive(data, ctx, camera, folder);
            if (!given.only) Hall(camera, rig, head, folder);
            Debug.Log("LUCID art stills done: " + Path.GetFullPath(folder));
        }

        /// The Scream: the view the canvas frames, all the way around, the figure near to, and the scream as it comes.
        /// What is alive there, tried for real: feet, ways through, the dog, the waiter, the candle.
        static void CafeLived(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder)
        {
            var world = place.World as CafeTerrace;
            Transform head = ctx.head;
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            void Step(float dt) { ctx.deltaTime = dt; place.Tick(ctx); Physics.Simulate(dt); }
            void For(float seconds) { for (var t = 0f; t < seconds; t += 1f / 30f) Step(1f / 30f); }
            void Go(string to)
            {
                ctx.walk = Vector2.zero;
                ctx.left = ctx.right = default;
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == to) place.Go(v, ctx);
            }
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            For(1f);
            foreach (var at in data.viewpoints)
            {
                Go(at.id);
                Step(1f / 30f);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id);
            }
            // On foot from the easel one can come to every one of them, and all the way around by the lane.
            const float Cell = 0.2f;
            var seen = new HashSet<Vector2Int>();
            var next = new Queue<Vector2Int>();
            Vector2Int At(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.z / Cell));
            var start = At(data.At("painting") + new Vector3(2.3f, 0f, 0.9f));
            seen.Add(start);
            next.Enqueue(start);
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (world.Open((c + d).x * Cell, (c + d).y * Cell) && seen.Add(c + d)) next.Enqueue(c + d);
            }
            foreach (var at in data.viewpoints) Say(seen.Contains(At(new Vector3(at.position[0], 0f, at.position[2]))), "one can walk to " + at.id);
            // Down the lane with the street shut: still a way to the fountain.
            Say(seen.Contains(At(new Vector3(-22.5f, 0f, -50f))) && seen.Contains(At(new Vector3(-12f, 0f, -60f))), "the lane and the alley join: " + seen.Count * Cell * Cell + " square meters to walk");
            // Whoever walks here walks around tables, chairs and trees too.
            var n = 0;
            foreach (var way in world.Ways)
            {
                var bad = "";
                for (var i = 0; i + 1 < way.Length; i++)
                    for (var f = 0f; f <= 1f; f += 0.02f)
                    {
                        var p = Vector2.Lerp(way[i], way[i + 1], f);
                        if (!world.Open(p.x, p.y) && bad.Length < 60) bad += " " + p.x.ToString("0.0") + "," + p.y.ToString("0.0");
                    }
                Say(bad == "", "walker " + n++ + " has a clear way" + bad);
            }
            // The dog gets up and comes along, on open ground.
            Go("easel");
            var dog = world.Dog;
            head.rotation = Quaternion.Euler(0f, 205f, 0f);
            For(0.5f);
            ctx.walk = new Vector2(0f, 1f);
            For(2f);
            head.rotation = Quaternion.Euler(0f, 262f, 0f);
            var through = false;
            for (var t = 0f; t < 9f; t += 1f / 30f) { Step(1f / 30f); through |= !world.Open(world.Dog.x, world.Dog.z); }
            ctx.walk = Vector2.zero;
            For(5f);
            var by = (world.Dog - ArtWalk.Feet(ctx)).magnitude;
            Say((world.Dog - dog).magnitude > 3f && by < 2.2f && !through, "the dog comes along: " + (world.Dog - dog).magnitude.ToString("0.0") + " m, and stops " + by.ToString("0.0") + " m off");
            head.LookAt(world.Dog + Vector3.up * 0.3f);
            Step(0f);
            Shot(camera, folder, data.id + "-dog-by", 1400, 1200, 50f);
            // The waiter never walks into anyone: stand in the middle of his round for two minutes.
            Go("table");
            float nearest = float.MaxValue, went = 0f;
            var last = world.Waiter;
            for (var t = 0f; t < 120f; t += 1f / 30f)
            {
                Step(1f / 30f);
                nearest = Mathf.Min(nearest, (world.Waiter - ArtWalk.Feet(ctx)).magnitude);
                went += (world.Waiter - last).magnitude;
                last = world.Waiter;
            }
            Say(nearest > 0.45f && went > 10f, "the waiter goes his round, " + went.ToString("0") + " m, never nearer than " + nearest.ToString("0.00") + " m");
            // The candle: taken, carried into the dark, and it lights what is there.
            Go("easel");
            var candle = world.Candle;
            ctx.right = new ArtHand { tracked = true, position = candle.Position, rotation = Quaternion.identity };
            Step(1f / 30f);
            ctx.right.grip = 1f;
            For(0.3f);
            Say(candle.Held, "the candle is in the hand");
            foreach (var v in data.viewpoints) if (v.id == "street") place.Go(v, ctx);
            head.rotation = Quaternion.Euler(6f, 110f, 0f);
            for (var t = 0f; t < 1f; t += 1f / 30f)
            {
                ctx.right.position = head.TransformPoint(new Vector3(0.14f, -0.22f, 0.6f));
                Step(1f / 30f);
            }
            Say(candle.Held && (candle.Position - head.position).magnitude < 1.2f, "and comes along into the street");
            Shot(camera, folder, data.id + "-candle", 1600, 1200, 85f);
            ctx.right.grip = 0f;
            For(3f);
            Say(!candle.Held && candle.Position.y < 0.4f && candle.Position.y > 0f, "let go, it lies on the stones at " + candle.Position.y.ToString("0.00") + " m");
            For(60f);
            ctx.right = default;
            ctx.deltaTime = 0f;
            Physics.simulationMode = was;
        }

        /// The app's own hand, so that a picture shows what the headset would. It lives in the app, which this part may not
        /// name, so it is asked for by name; without it the pictures have no hand.
        sealed class Glove
        {
            readonly object hand;
            readonly System.Reflection.MethodInfo pose;
            readonly Transform at;

            public Glove()
            {
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var type = a.GetType("Lucid.World.Hand");
                    if (type == null) continue;
                    var form = type.GetMethod("Make").Invoke(null, null);
                    var look = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.10f, 0.13f, 0.30f) };
                    look.SetFloat("_Smoothness", 0.75f);
                    look.EnableKeyword("_EMISSION");
                    look.SetColor("_EmissionColor", new Color(0.035f, 0.05f, 0.12f));
                    hand = type.GetConstructors()[0].Invoke(new[] { new GameObject("Glove").transform, false, form, look });
                    pose = type.GetMethod("Pose");
                    var state = type.GetField("State").GetValue(hand);
                    state.GetType().GetField("Tracked").SetValue(state, true);
                    at = (Transform)state.GetType().GetField("At").GetValue(state);
                    return;
                }
                Debug.Log("LUCID art: the app's hand is not here");
            }

            /// Palm down over a thing, fingers ahead.
            public void Lay(Vector3 where, Vector3 ahead, Vector3 up)
            {
                if (hand == null) return;
                pose.Invoke(hand, new object[] { 1f / 30f });
                at.SetPositionAndRotation(where + up * 0.012f, Quaternion.LookRotation(ahead, Vector3.Cross(ahead, up)));
            }
        }

        /// The cat called and stroked, or a walk under the sky.
        static void StarryTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (StarryNight)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            int felt = 0, frame = 0;
            var (feel, play) = (ctx.feel, ctx.play);
            ctx.feel = (h, strong, long_) => felt++;
            ctx.play = (clip, at, loud, pitch, near) => { if (film != null) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 74f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                Physics.Simulate(1f / 30f);
                if (film != null) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide);
                frame++;
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            ctx.left = ctx.right = default;
            head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
            head.localRotation = Quaternion.identity;
            place.Go(data.Start(), ctx);
            if (film == "breeze")
            {
                // Still on the hill between grass and wheat, while the breeze comes over the field, goes by and is gone.
                ctx.rig.position = new Vector3(7.2f, world.Ground(7.2f, -9.5f), -9.5f);
                Vector3 from;
                var was_ = 1f;
                for (var i = 0; i < 1500; i++)
                {
                    ctx.deltaTime = 1f / 30f;
                    place.Tick(ctx);
                    var now = world.Breeze.Heard(head.position, out from);
                    if (i > 90 && now > was_ && now > 0.02f && now < 0.1f) break;
                    was_ = now;
                }
                for (var i = 0; i < 390; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 330f, i));
                    head.rotation = Quaternion.Euler(Mathf.Lerp(12f, 7f, k), Mathf.Lerp(-44f, 42f, k), 0f);
                    Next(80f);
                    var loud = world.Breeze.Heard(head.position, out from);
                    var toward = head.InverseTransformPoint(from);
                    Debug.Log("LUCID film breeze " + frame + " " + loud.ToString("0.000") + " " + toward.normalized.x.ToString("0.000") + " " + toward.magnitude.ToString("0.0") + " " + world.Breeze.At(head.position).ToString("0.000"));
                }
                Physics.simulationMode = was;
                return;
            }
            if (film == "sky")
            {
                // The picture as he had it, then to the side and down the path with the eyes on the swirl.
                var from = ctx.rig.position;
                for (var i = 0; i < 60; i++) { ctx.deltaTime = 0.05f; place.Tick(ctx); }
                for (var i = 0; i < 390; i++)
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 380f, i)), x = 30f * k, z = -3.2f * Mathf.Sin(k * Mathf.PI * 0.5f);
                    ctx.rig.position = new Vector3(from.x + x, world.Ground(from.x + x, from.z + z), from.z + z);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-22f, -36f, k), Mathf.Lerp(91f, 97f, k), 0f);
                    Next(86f);
                }
                Physics.simulationMode = was;
                return;
            }
            Say(world.HeavensHold(out var why), "the sky's strokes hang where they should: " + why);
            Vector3 Toward() { var d = place.Now("cat") - head.position; d.y = 0f; return d.normalized; }
            head.rotation = Quaternion.Euler(12f, 90f, 0f);
            for (var i = 0; i < 100; i++) { Face(place.Now("cat"), 0.06f); Next(); }
            // Back a little from where it sits: not so far that it comes along by itself.
            var back = place.Now("cat") - head.position;
            back.y = 0f;
            var spot = ctx.rig.position + back - back.normalized * 2.2f;
            ctx.rig.position = new Vector3(spot.x, world.Ground(spot.x, spot.z), spot.z);
            for (var i = 0; i < 40; i++) { Face(place.Now("cat"), 0.1f); Next(); }
            var stood = (world.Cat - ArtWalk.Feet(ctx)).magnitude;
            void Hold(Vector3 at, Vector3 ahead)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead) };
                glove.Lay(at, ahead, Vector3.up);
            }
            for (var i = 0; i < 110; i++)
            {
                var k = Mathf.SmoothStep(0f, 1f, i / 40f);
                head.localPosition = new Vector3(0f, Mathf.Lerp(data.Layout("eye_height"), 0.92f, k), 0f);
                Hold(new Vector3(head.position.x, ctx.rig.position.y + Mathf.Lerp(0.8f, 0.42f, k), head.position.z) + Toward() * Mathf.Lerp(0.2f, 0.40f, k) + Vector3.Cross(Vector3.up, Toward()) * 0.10f, Toward());
                Face(place.Now("cat"), 0.1f);
                Next();
            }
            var came = (world.Cat - ArtWalk.Feet(ctx)).magnitude;
            Say(stood > 1.5f && came < 0.95f, "the cat comes to an open hand: from " + stood.ToString("0.00") + " to " + came.ToString("0.00") + " m");
            void Stroke(string id, int frames, float from, float to)
            {
                var s = world.Softs.Find(id);
                var hand = ctx.right.position;
                for (var i = 0; i < frames; i++)
                {
                    float t = i / 30f * 0.62f, k = t % 1f, along = k < 0.68f ? Mathf.SmoothStep(from, to, k / 0.68f) : Mathf.SmoothStep(to, from, (k - 0.68f) / 0.32f), lift = k < 0.68f ? 0f : 0.04f * Mathf.Sin((k - 0.68f) / 0.32f * Mathf.PI);
                    var on = s.on.TransformPoint(Vector3.LerpUnclamped(s.from, s.to, along)) + Vector3.up * (s.radius + 0.018f + lift);
                    hand = Vector3.Lerp(hand, on, i < 14 ? 0.22f : 0.85f);
                    Hold(hand, Toward());
                    Face(place.Now("cat"), 0.08f);
                    Next();
                }
            }
            felt = 0;
            Stroke("cat-head", 100, 0.9f, -0.4f);
            if (film == null) Shot(camera, folder, data.id + "-petted", 1600, 1200, 50f);
            Say(world.Softs.Find("cat-head").Pet > 0.6f && felt > 20, "a hand on its head: petted " + world.Softs.Find("cat-head").Pet.ToString("0.00") + ", felt " + felt + " times");
            var there = world.Cat;
            Stroke("cat-back", 130, 1f, 0f);
            Stroke("cat-head", 60, 0.9f, -0.4f);
            if (film == null) Shot(camera, folder, data.id + "-petted-back", 1600, 1200, 50f);
            Say(world.Softs.Find("cat-back").Stroked > 0.8f && (world.Cat - there).magnitude < 0.15f, "stroked " + world.Softs.Find("cat-back").Stroked.ToString("0.0") + " m along its back, and it stays");
            ctx.right = default;
            glove.Lay(Vector3.down * 9f, Vector3.forward, Vector3.up);
            (ctx.feel, ctx.play) = (feel, play);
            Physics.simulationMode = was;
        }

        /// A hand on the dog, the horse, a guest and the water: that each notices and answers. Or a film of it.
        static void CafeTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (CafeTerrace)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            var felt = 0;
            var frame = 0;
            var heard = new Dictionary<string, int>();
            ctx.feel = (h, strong, long_) => felt++;
            ctx.play = (clip, at, loud, pitch, near) => { heard.TryGetValue(clip.name, out var n); heard[clip.name] = n + 1; if (film != null) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 74f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                if (film != null) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide);
                frame++;
            }
            void Hand(Vector3 at, Vector3 ahead, Vector3 up)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead) };
                glove.Lay(at, ahead, up);
            }
            void Stand(Vector3 feet, float tall)
            {
                ctx.rig.SetPositionAndRotation(new Vector3(feet.x, world.Ground(feet.x, feet.z), feet.z), Quaternion.identity);
                head.localPosition = new Vector3(0f, tall, 0f);
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            var start = data.Start().Position;
            if (film == "sky")
            {
                // Down the square and across it with the eyes on the stars over the street, then a turn overhead.
                Stand(start, 1.6f);
                for (var i = 0; i < 330; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, i / 329f);
                    Stand(start + new Vector3(-7.5f * Mathf.Sin(k * Mathf.PI * 0.5f), 0f, -6.5f * k), 1.6f);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-22f, -46f, Mathf.SmoothStep(0f, 1f, k * 1.6f - 0.5f)), Mathf.Lerp(182f, 160f, k), 0f);
                    Next(88f);
                }
                return;
            }
            // The dog comes along first, then to a hand held low.
            var wait = start + new Vector3(0f, 0f, -1.6f);
            for (var k = 0; k < 24 && film == null; k++)
            {
                // It may have wandered off with someone before: then the trial goes to it.
                var off = Quaternion.Euler(0f, k * 45f, 0f) * new Vector3(0f, 0f, 2.2f + k / 8) + world.Dog;
                if (!world.Open(off.x, off.z)) continue;
                wait = off;
                break;
            }
            Stand(wait, 1.6f);
            Face(world.Dog + Vector3.up * 0.3f, 0f);
            for (var i = 0; i < 110; i++)
            {
                Face(world.Dog + Vector3.up * 0.35f, 0.08f);
                Next();
            }
            var stood = (world.Dog - ArtWalk.Feet(ctx)).magnitude;
            Vector3 Toward() { var d = world.Dog - head.position; d.y = 0f; return d.normalized; }
            for (var i = 0; i < (film == null ? 75 : 135); i++)
            {
                // Down on one knee, and a hand out.
                head.localPosition = new Vector3(0f, Mathf.Lerp(1.6f, 1.0f, Mathf.SmoothStep(0f, 1f, i / 40f)), 0f);
                Hand(new Vector3(head.position.x, Mathf.Lerp(0.85f, 0.56f, i / 40f), head.position.z) + Toward() * Mathf.Lerp(0.2f, 0.42f, i / 40f) + Vector3.Cross(Vector3.up, Toward()) * 0.12f, Toward(), Vector3.up);
                Face(world.Dog + Vector3.up * 0.4f, 0.1f);
                Next();
            }
            var came = (world.Dog - ArtWalk.Feet(ctx)).magnitude;
            // What matters is that its head is at the hand, wherever that hand is.
            var to_ = (world.Touch.Find("dog-head").on.position - ctx.right.position).magnitude;
            Say(to_ < 0.30f && came < 1f && came < stood - 0.25f, "the dog comes to an open hand: from " + stood.ToString("0.00") + " to " + came.ToString("0.00") + " m, its head " + to_.ToString("0.00") + " m from the hand");
            void Stroke(string id, int frames, float from, float to, Vector3 eyes, System.Func<Vector3> up, bool upward = false)
            {
                var s = world.Touch.Find(id);
                var hand = ctx.right.position;
                for (var i = 0; i < frames; i++)
                {
                    // Along it and back, lifted for the way back as people do.
                    float t = i / 30f * 0.62f, k = t % 1f, along = k < 0.68f ? Mathf.SmoothStep(from, to, k / 0.68f) : Mathf.SmoothStep(to, from, (k - 0.68f) / 0.32f), lift = k < 0.68f ? 0f : 0.05f * Mathf.Sin((k - 0.68f) / 0.32f * Mathf.PI);
                    var u = up().normalized;
                    var on = s.on.TransformPoint(Vector3.LerpUnclamped(s.from, s.to, along)) + u * (s.radius + 0.018f + lift);
                    hand = Vector3.Lerp(hand, on, i < 14 ? 0.22f : 0.85f);
                    var ahead = Vector3.ProjectOnPlane(upward ? Vector3.up : on - head.position, u).normalized;
                    Hand(hand, ahead, u);
                    Face(s.on.TransformPoint(eyes), 0.08f);
                    Next();
                }
            }
            felt = 0;
            Stroke("dog-head", 100, 0.65f, -0.5f, new Vector3(0f, 0f, 0f), () => Vector3.up);
            if (film == null) { Shot(camera, folder, data.id + "-petted", 1600, 1200, 60f); }
            var crown = world.Touch.Find("dog-head");
            Say(crown.Pet > 0.6f && felt >= 15, "a hand on its head: petted " + crown.Pet.ToString("0.00") + ", felt " + felt + " times");
            Stroke("dog-back", film == null ? 170 : 105, 1f, 0f, new Vector3(0f, 0.42f, 0.12f), () => Vector3.up);
            if (film == null) { Shot(camera, folder, data.id + "-petted-sits", 1600, 1200, 60f); }
            Say(world.Touch.Find("dog-back").Stroked > 1f && world.DogSits > 0.9f, "stroked " + world.Touch.Find("dog-back").Stroked.ToString("0.0") + " m along its back, and it sits down");
            if (film != null) Stroke("dog-head", 130, 0.65f, -0.5f, Vector3.zero, () => Vector3.up);
            // The horse: from its shoulder to its nose.
            var neck = world.Touch.Find("horse-neck");
            var by = neck.on.position + new Vector3(0.80f, 0f, 0.95f);
            Say(world.Open(by.x, by.z), "one can stand by the horse's head");
            Stand(by, 1.62f);
            ctx.right = default;
            glove.Lay(Vector3.down * 9f, Vector3.forward, Vector3.up);
            Face(neck.on.position + new Vector3(0f, 0.35f, 0.3f), 0f);
            for (var i = 0; i < 70; i++) { Face(neck.on.TransformPoint(new Vector3(0f, 0.4f, 0.4f)), 0.08f); Next(); }
            ctx.right.position = head.position + head.forward * 0.3f - Vector3.up * 0.5f;
            Stroke("horse-neck", 90, 1f, 0.45f, new Vector3(0f, 0.42f, 0.35f), () => neck.on.right, true);
            Stroke("horse-face", 150, 0.1f, 0.85f, new Vector3(0f, 0f, 0.26f), () => world.Touch.Find("horse-face").on.TransformDirection(new Vector3(0.45f, 0.9f, 0f)));
            if (film == null) Shot(camera, folder, data.id + "-horse", 1600, 1200, 60f);
            heard.TryGetValue("horse-0", out var a0);
            heard.TryGetValue("horse-1", out var a1);
            heard.TryGetValue("horse-2", out var a2);
            Say(world.Touch.Find("horse-face").Pet > 0.6f && a0 + a1 + a2 > 0, "the horse takes a hand on its nose, and blows " + (a0 + a1 + a2) + " times");
            if (film != null) return;
            // On glass a tap does it.
            ctx.right = default;
            ArtLevel.Flat = true;
            for (var i = 0; i < 90; i++) Next();
            var face = world.Touch.Find("horse-face");
            var before = face.Pet;
            ctx.pointing = ctx.select = true;
            ctx.pointerOrigin = head.position;
            ctx.pointerDirection = (face.on.TransformPoint((face.from + face.to) * 0.5f) - head.position).normalized;
            Next();
            ctx.pointing = ctx.select = false;
            for (var i = 0; i < 30; i++) Next();
            Say(before < 0.1f && face.Pet > 0.5f, "a tap on glass strokes it too: " + face.Pet.ToString("0.00"));
            ArtLevel.Flat = false;
            place.Read("cab", head.position, head);
            place.Go(data.Start(), ctx);
            // A guest's shoulder, and the water.
            var guest = world.Touch.Find("guest");
            Hand(guest.on.TransformPoint(guest.from), Vector3.forward, Vector3.up);
            Next();
            Say(guest.Touched, "a guest feels a hand on the shoulder");
            var pool = place.Where("fountain");
            Stand(new Vector3(-3f, 0f, -66.15f), 1.6f);
            Say(world.Open(-3f, -66.15f), "one can stand at the fountain's edge");
            Hand(new Vector3(-3f, 0.54f, -66.9f), Vector3.back, Vector3.up);
            for (var i = 0; i < 40; i++) Next();
            Face(new Vector3(-3f, 0.55f, -67f), 0f);
            Shot(camera, folder, data.id + "-water", 1600, 1200, 70f);
            Say(world.Rings > 0, "rings go out from it: " + world.Rings);
            ctx.right = default;
            glove.Lay(Vector3.down * 9f, Vector3.forward, Vector3.up);
        }

        /// Café Terrace at Night: as he framed it, around the square, inside, and back up the street from the dark.
        static void Cafe(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            void Look(string from, float yaw, float up)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
                place.Tick(ctx);
            }
            void Take(string name, string from, float yaw, float up, int w = 1600, int h = 1200, float wide = 95f)
            {
                Look(from, yaw, up);
                Shot(camera, folder, id + "-" + name, w, h, wide);
            }
            if (!string.IsNullOrEmpty(given.film))
            {
                CafeTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            // 55 degrees across and taller than wide; the street's end lies a little right of the middle.
            Take("as-painted", "easel", 177f, 3.4f, 1130, 1400, 66f);
            Take("square-west", "easel", 255f, 8f);
            Take("square-north", "easel", 340f, 10f);
            Take("tables", "table", 190f, 4f);
            Take("tables-back", "table", 20f, 6f);
            Take("inside", "counter", 300f, 2f);
            Take("counter", "counter", 90f, 0f);
            Take("tree", "tree", 110f, 8f);
            Take("street", "street", 0f, 8f);
            Take("street-on", "street", 180f, 8f);
            Take("fountain", "fountain", 200f, 12f);
            Take("lane", "lane", 0f, 8f);
            Take("overhead", "easel", 180f, 80f, 1600, 1200, 100f);
            var it = place.Where("dog");
            head.position = it + new Vector3(-1.3f, 0.5f, 0.9f);
            head.LookAt(it - Vector3.up * 0.15f);
            place.Tick(ctx);
            Shot(camera, folder, id + "-dog", 1400, 1200, 50f);
            foreach (var (name, at, to) in new[] { ("way-out", new Vector3(-10.5f, 1.6f, -4f), new Vector3(-12f, 2.6f, 19f)), ("way-out-near", new Vector3(-11.8f, 1.6f, 9.4f), new Vector3(-12f, 1.9f, 30f)) })
            {
                Look("easel", 340f, 0f);
                head.position = at;
                head.LookAt(to);
                place.Tick(ctx);
                Shot(camera, folder, id + "-" + name, 1400, 1200, 85f);
            }
            if (given.clip > 0)
            {
                // In from the square to the lantern and along the tables, then a look up at the stars down the street.
                ctx.deltaTime = 1f / 30f;
                Look("easel", 200f, 4f);
                var from = head.position;
                var along = new[] { from, from + new Vector3(-0.9f, 0f, -3.2f), from + new Vector3(-0.95f, 0f, -7.5f), from + new Vector3(-1.9f, 0f, -12.5f) };
                for (var i = 0; i < given.clip; i++)
                {
                    float k = Mathf.SmoothStep(0f, 1f, i / (given.clip - 1f)) * 2.999f, f = k % 1f;
                    var n = (int)k;
                    Vector3 P(int q) => along[Mathf.Clamp(q, 0, 3)];
                    head.position = 0.5f * (2f * P(n) + (P(n + 1) - P(n - 1)) * f + (2f * P(n - 1) - 5f * P(n) + 4f * P(n + 1) - P(n + 2)) * f * f + (3f * P(n) - P(n - 1) - 3f * P(n + 1) + P(n + 2)) * f * f * f);
                    head.rotation = Quaternion.Euler(-4f - 14f * Mathf.SmoothStep(0f, 1f, (k - 2f)), 178f - 28f * Mathf.Sin(Mathf.Clamp01(k / 2.4f) * Mathf.PI) + 6f * Mathf.Clamp01(k - 2f), 0f);
                    place.Tick(ctx);
                    Shot(camera, folder, "clip-" + i.ToString("0000"), 1280, 960, 84f);
                }
                ctx.deltaTime = 0f;
                return;
            }
            if (!given.still) CafeLived(place, data, ctx, camera, folder);
            if (!given.still) CafeTouched(place, data, ctx, camera, folder, null);
        }

        /// The Yellow House: as he framed it, the square, the street beyond the bridge, and every room; as he framed his bedroom too.
        static void House(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            var world = (YellowHouse)place.World;
            void Take(string name, string from, float yaw, float up, int w = 1600, int h = 1200, float wide = 95f)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
                place.Tick(ctx);
                Shot(camera, folder, id + "-" + name, w, h, wide);
            }
            void From(string name, Vector3 at, Vector3 to, float wide = 60f)
            {
                foreach (var v in data.viewpoints) if (v.id == (at.x < -11f && at.z > 22f ? "studio" : "easel")) place.Go(v, ctx);
                place.Tick(ctx);
                head.position = at;
                head.LookAt(to);
                place.Tick(ctx);
                Shot(camera, folder, id + "-" + name, 1400, 1200, wide);
            }
            if (!string.IsNullOrEmpty(given.film))
            {
                HouseTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            var dt = ctx.deltaTime;
            ctx.deltaTime = 1f / 30f;
            for (var i = 0; i < 90; i++) place.Tick(ctx);
            // Until the engine is where the canvas has it.
            for (var i = 0; i < 6000 && !(world.TrainRuns && world.TrainAt < 16f && world.TrainAt > 13f); i++) place.Tick(ctx);
            ctx.deltaTime = 0f;
            Take("as-painted", "easel", 336f, 5f, 1600, 1270, 88f);
            Take("square-west", "easel", 285f, 6f);
            Take("square-south", "easel", 200f, 10f);
            Take("square-east", "easel", 80f, 10f);
            From("way-out", new Vector3(8f, 1.6f, -5.5f), new Vector3(30f, 2.4f, -7f), 80f);
            From("way-out-near", new Vector3(20.6f, 1.6f, -6.6f), new Vector3(40f, 1.9f, -7f), 90f);
            Take("sun", "easel", 217f, 42f);
            Take("overhead", "easel", 336f, 80f, 1600, 1200, 100f);
            Take("door", "corner", 10f, 8f);
            Take("bridge", "avenue", 180f, 6f);
            Take("beyond", "avenue", 0f, 6f);
            Take("postman-street", "postman", 200f, 6f);
            Take("garden", "garden", 20f, 6f);
            Take("garden-on", "garden", 200f, 4f);
            Take("studio-back", "studio", 20f, -4f);
            Take("bedroom-as-painted", "bedroom", 181f, -8f, 1600, 1250, 84f);
            Take("bedroom-back", "bedroom", 330f, -6f);
            Take("guest-on", "guest", 60f, 0f);
            From("roulin", new Vector3(-3.3f, 1.6f, 96.0f), new Vector3(-4.7f, 1.45f, 96.2f), 60f);
            From("cart", new Vector3(5.6f, 1.7f, 8.4f), new Vector3(9.2f, 1.1f, 12.9f), 65f);
            From("hen", world.NearestHen(Vector3.zero) + new Vector3(0.7f, 0.55f, -0.8f), world.NearestHen(Vector3.zero) + Vector3.up * 0.22f, 50f);
            From("engine", new Vector3(world.TrainAt - 14f, 5f, 70f), new Vector3(world.TrainAt + 2f, 9.8f, 84f), 60f);
            From("canvas", new Vector3(-12.1f, 1.62f, 24.2f), new Vector3(-12.4f, 1.0f, 23.0f), 65f);
            ctx.deltaTime = dt;
            if (given.still) return;
            HouseLived(place, data, ctx, camera, folder);
            HouseTouched(place, data, ctx, camera, folder, null);
        }

        static void River(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            var world = (Rhone)place.World;
            void Take(string name, string from, float yaw, float up, int w = 1600, int h = 1200, float wide = 95f)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.rotation = place.Root.rotation * Quaternion.Euler(-up, yaw, 0f);
                place.Tick(ctx);
                Shot(camera, folder, id + "-" + name, w, h, wide);
            }
            void From(string name, Vector3 at, Vector3 to, float wide = 60f)
            {
                place.Tick(ctx);
                ctx.rig.position = place.Root.TransformPoint(new Vector3(at.x, world.Ground(at.x, at.z), at.z));
                head.position = place.Root.TransformPoint(at);
                head.LookAt(place.Root.TransformPoint(to));
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 40; i++) place.Tick(ctx);
                ctx.deltaTime = 0f;
                Shot(camera, folder, id + "-" + name, 1400, 1200, wide);
            }
            if (!string.IsNullOrEmpty(given.film))
            {
                RiverTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            var dt = ctx.deltaTime;
            ctx.deltaTime = 1f / 30f;
            for (var i = 0; i < 60; i++) place.Tick(ctx);
            ctx.deltaTime = 0f;
            Take("as-painted", "easel", 0f, -2.86f, 1900, 1468, 62f);
            Take("left", "easel", 290f, 0f);
            Take("behind", "easel", 180f, 4f);
            Take("right", "easel", 75f, 2f);
            Take("overhead", "easel", 0f, 55f);
            Take("bank-water", "bank", 330f, -4f);
            Take("back-up", "bank", 190f, 6f);
            Take("boats-near", "boats", 330f, -12f);
            Take("quay-walk", "quay", 60f, 0f);
            Take("true-bear", "north", 120f, 13f, 1600, 1200, 70f);
            From("couple", world.Couple + new Vector3(-0.35f, 1.55f, -2.2f), world.Couple + Vector3.up * 1.05f, 60f);
            From("frog", world.FrogAt(0) + new Vector3(-0.22f, 0.16f, -0.30f), world.FrogAt(0) + Vector3.up * 0.03f, 45f);
            From("frog-face", world.FrogAt(1) + new Vector3(0.02f, 0.13f, -0.30f), world.FrogAt(1) + Vector3.up * 0.03f, 30f);
            From("heron", world.Heron + new Vector3(2.6f, 0.9f, -4.0f), world.Heron + Vector3.up * 0.6f, 24f);
            From("stones", new Vector3(7.2f, -2.3f, 14.2f), place.Root.InverseTransformPoint(world.Stone(0).Position), 45f);
            From("lamp", new Vector3(-0.4f, 1.9f, 1.0f), new Vector3(-1.9f, 3.0f, -1.1f), 60f);
            From("tower", new Vector3(-30f, 6f, 60f), new Vector3(-52f, 9f, 118f), 40f);
            ctx.deltaTime = dt;
            if (given.still) return;
            RiverLived(place, data, ctx);
            RiverTouched(place, data, ctx, camera, folder, null);
            RiverSailed(place, data, ctx, camera, folder);
        }

        /// The grove as he framed it, then from inside it, and who lets a hand near.
        static void Olives(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var world = (OliveTrees)place.World;
            var head = ctx.head;
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Look(string from, string name, float pitch, float yaw, float wide, int w = 1400, int h = 1000)
            {
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Tick(ctx);
                head.rotation = Quaternion.Euler(pitch, yaw, 0f);
                place.Tick(ctx);
                Shot(camera, folder, name, w, h, wide);
            }
            // The horizon lies above the middle of the canvas: the lowest 1156 rows of this are his picture.
            Look("easel", "olive-trees-as-painted", 0f, 0f, 55.0f, 1500, 1652);
            if (given.still) return;
            Look("twisted", "olive-trees-trunks", 0f, 300f, 65f);
            Look("dark", "olive-trees-up", -14f, 10f, 75f);
            Look("meadow", "olive-trees-meadow", 6f, 200f, 65f);
            Look("wall", "olive-trees-grove", 0f, 10f, 65f);
            foreach (var at in data.viewpoints)
            {
                place.Go(at, ctx);
                place.Tick(ctx);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
            }
            // A cicada, from two steps away and then close by.
            var bug = world.SingerAt(0);
            void By(Vector3 at, float far, float eye) { var from = new Vector3(at.x + far * 0.45f, 0f, at.z - far * 0.9f); ctx.rig.position = new Vector3(from.x, world.Ground(from.x, from.z), from.z); head.localPosition = new Vector3(0f, eye, 0f); head.LookAt(at); }
            By(bug, 2.6f, 1.4f);
            For(5f);
            Say(!world.SingerHushed(0), "a cicada sings to someone two steps off");
            By(bug, 0.32f, bug.y - world.Ground(bug.x, bug.z) + 0.06f);
            For(1f);
            Say(world.SingerHushed(0), "it stops for someone close by");
            Shot(camera, folder, "olive-trees-cicada", 1200, 1000, 24f);
            for (var t = 0f; t < 0.4f && !world.SingerFlies(0); t += 1f / 30f) { ctx.right = new ArtHand { tracked = true, position = world.SingerAt(0), rotation = Quaternion.identity }; For(1f / 30f); }
            Say(world.SingerFlies(0), "touched, it flies");
            ctx.right = default;
            For(4f);
            Say(!world.SingerFlies(0) && (world.SingerAt(0) - bug).magnitude > 1f, "and settles on another tree: " + world.SingerAt(0));
            // An open hand held still.
            ctx.rig.position = new Vector3(0f, world.Ground(0f, 4.2f), 4.2f);
            head.localPosition = new Vector3(0f, 1.62f, 0f);
            head.rotation = Quaternion.Euler(20f, 0f, 0f);
            var palm = new Vector3(0.1f, world.Ground(0f, 4.2f) + 1.15f, 4.75f);
            for (var t = 0f; t < 14f && world.Landed == 0; t += 1f / 30f) { ctx.right = new ArtHand { tracked = true, position = palm, rotation = Quaternion.identity }; For(1f / 30f); }
            Say(world.Landed > 0, "green beetles on a still hand: " + world.Landed);
            head.LookAt(palm);
            Shot(camera, folder, "olive-trees-beetle", 1200, 1000, 18f);
            ctx.right = default;
            // The goat, who looks up, and then a hand on its back.
            ctx.rig.position = new Vector3(4.6f, world.Ground(4.6f, -3.0f), -3.0f);
            head.localPosition = new Vector3(0f, 1.15f, 0f);
            For(3f);
            head.LookAt(world.KidBack);
            Shot(camera, folder, "olive-trees-goat", 1200, 1000, 48f);
            for (var t = 0f; t < 3f; t += 1f / 30f) { ctx.right = new ArtHand { tracked = true, position = world.KidBack + new Vector3(0f, 0.03f, 0.05f * Mathf.Sin(t * 5f)), rotation = Quaternion.identity }; For(1f / 30f); }
            Say(world.KidCalm > 0.5f, "the goat is calm under a hand: " + world.KidCalm.ToString("0.00"));
            Shot(camera, folder, "olive-trees-goat-calm", 1200, 1000, 48f);
            ctx.right = default;
        }

        /// The garden as he framed it, then from inside it, and who lets a hand near.
        static void Garden(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var world = (PoetsGarden)place.World;
            var head = ctx.head;
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Look(string from, string name, float pitch, float yaw, float wide, int w = 1400, int h = 1000)
            {
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Tick(ctx);
                head.rotation = Quaternion.Euler(pitch, yaw, 0f);
                place.Tick(ctx);
                Shot(camera, folder, name, w, h, wide);
            }
            Look("easel", "poets-garden-as-painted", 1.27f, 0f, 50.2f, 1500, 1191);
            if (given.still) return;
            Look("easel", "poets-garden-behind", 2f, 160f, 65f);
            Look("weeping", "poets-garden-under", -8f, 200f, 75f);
            Look("lawn", "poets-garden-lawn", 0f, 300f, 60f);
            Look("bench", "poets-garden-bench", 0f, 350f, 65f);
            foreach (var at in data.viewpoints)
            {
                place.Go(at, ctx);
                place.Tick(ctx);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
            }
            void Near(Vector3 at, float low) { ctx.rig.position = new Vector3(at.x - 0.35f, world.Ground(at.x, at.z), at.z - 0.55f); head.localPosition = new Vector3(0f, low, 0f); head.LookAt(at + Vector3.up * 0.07f); }
            var dove = world.DoveAt(0);
            Near(dove, 0.75f);
            For(0.2f);
            dove = world.DoveAt(0);
            head.LookAt(dove + Vector3.up * 0.08f);
            Shot(camera, folder, "poets-garden-dove", 1200, 1000, 30f);
            for (var t = 0f; t < 3f; t += 1f / 30f)
            {
                dove = world.DoveAt(0);
                ctx.right = new ArtHand { tracked = true, position = dove + new Vector3(0f, 0.13f, 0.04f * Mathf.Sin(t * 5f)), rotation = Quaternion.identity };
                For(1f / 30f);
            }
            Say(world.DoveCalm(0) > 0.5f && !world.DoveFlies(0), "a dove under a hand is calm: " + world.DoveCalm(0).ToString("0.00"));
            ctx.right = default;
            var hog = world.HogAt;
            Near(hog, 0.34f);
            For(0.1f);
            hog = world.HogAt;
            head.LookAt(hog + Vector3.up * 0.06f);
            Shot(camera, folder, "poets-garden-hedgehog", 1200, 1000, 28f);
            for (var t = 0f; t < 0.4f; t += 1f / 30f) { ctx.right = new ArtHand { tracked = true, position = world.HogAt + Vector3.up * 0.12f, rotation = Quaternion.identity }; For(1f / 30f); }
            Say(world.HogBall > 0.8f, "the hedgehog rolls up at a touch: " + world.HogBall.ToString("0.00"));
            Shot(camera, folder, "poets-garden-hedgehog-ball", 1200, 1000, 28f);
            ctx.right = default;
            // An open hand held still over the flowers.
            ctx.rig.position = new Vector3(1.0f, world.Ground(1f, 5.4f), 5.4f);
            head.localPosition = new Vector3(0f, 1.62f, 0f);
            head.rotation = Quaternion.Euler(20f, 10f, 0f);
            var palm = new Vector3(1.1f, 1.0f, 6.2f);
            for (var t = 0f; t < 14f && world.Landed == 0; t += 1f / 30f) { ctx.right = new ArtHand { tracked = true, position = palm, rotation = Quaternion.identity }; For(1f / 30f); }
            Say(world.Landed > 0, "butterflies on a still hand: " + world.Landed);
            ctx.right = default;
            // Another place that wears the same shapes goes, and takes none of them along.
            Mesh grass = null;
            foreach (var part in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (part.name == "soft grass patch") grass = part.sharedMesh;
            ArtFaces.Come();
            var face = ArtFaces.Put(head, 0, 1f).GetComponent<MeshFilter>();
            var other = new GameObject("another place");
            other.AddComponent<MeshFilter>().sharedMesh = grass;
            var person = new GameObject("a person");
            person.transform.SetParent(other.transform, false);
            person.AddComponent<MeshFilter>().sharedMesh = face.sharedMesh;
            ArtRig.RemoveWhole(other);
            Say(grass != null && face.sharedMesh != null, "a place that goes leaves the grass and the faces to the others");
            UnityEngine.Object.DestroyImmediate(face.gameObject);
            ArtFaces.Leave();
            // Someone who runs at the doves puts them up.
            dove = world.DoveAt(1);
            var flew = false;
            for (var k = 0; k < 45; k++) { var x = Mathf.Clamp(dove.x - 3f + k * 0.075f, -6f, 6f); ctx.rig.position = new Vector3(x, world.Ground(x, dove.z), dove.z); For(1f / 30f); for (var i = 0; i < world.Doves; i++) flew |= world.DoveFlies(i); }
            Say(flew, "a runner puts the doves up");
        }

        /// The walled field as he framed it, and from inside it; then where one can walk.
        static void GreenField(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var world = (RisingSun)place.World;
            var head = ctx.head;
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Look(string from, string name, float pitch, float yaw, float wide, int w = 1400, int h = 1000)
            {
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Tick(ctx);
                head.rotation = Quaternion.Euler(pitch, yaw, 0f);
                place.Tick(ctx);
                Shot(camera, folder, name, w, h, wide);
            }
            // His eye was level, and the canvas is cut out below it: the lower part of this drawing is his picture.
            Look("easel", "green-field-as-painted", 0f, 0f, 48.2f, 1500, 2124);
            if (given.still) return;
            Look("easel", "green-field-window", 4f, 180f, 60f);
            Look("wheat", "green-field-wheat", 6f, 330f, 60f);
            Look("gate", "green-field-gate", 2f, 10f, 60f);
            Look("olives", "green-field-olives", 0f, 250f, 60f);
            Look("corner", "green-field-corner", 2f, 150f, 60f);
            const float Cell = 0.2f;
            var seen = new HashSet<Vector2Int>();
            var next = new Queue<Vector2Int>();
            seen.Add(Vector2Int.zero);
            next.Enqueue(Vector2Int.zero);
            var drop = 0f;
            foreach (var v in data.viewpoints) if (v.id == "easel") { next.Clear(); seen.Clear(); var c = new Vector2Int(Mathf.RoundToInt(v.position[0] / Cell), Mathf.RoundToInt(v.position[2] / Cell)); seen.Add(c); next.Enqueue(c); }
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var o = c + d;
                    if (!world.Open(o.x * Cell, o.y * Cell)) continue;
                    drop = Mathf.Max(drop, Mathf.Abs(world.Ground(o.x * Cell, o.y * Cell) - world.Ground(c.x * Cell, c.y * Cell)));
                    if (seen.Add(o)) next.Enqueue(o);
                }
            }
            foreach (var at in data.viewpoints)
            {
                place.Go(at, ctx);
                place.Tick(ctx);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
                Say(seen.Contains(new Vector2Int(Mathf.RoundToInt(at.position[0] / Cell), Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
            }
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Stand(float x, float z, Vector3 at) { ctx.rig.position = new Vector3(x, world.Ground(x, z), z); head.localPosition = new Vector3(0f, 1.15f, 0f); head.LookAt(at); }
            // The hare stays for someone who comes slowly, and is calm under a hand.
            var hare = world.HareAt;
            Stand(hare.x - 0.5f, hare.z - 0.75f, hare + Vector3.up * 0.18f);
            For(2.5f);
            Say(!world.HareRuns, "the hare stays for a slow guest");
            Shot(camera, folder, "green-field-hare", 1200, 1200, 40f);
            for (var t = 0f; t < 4f; t += 1f / 30f)
            {
                ctx.right = new ArtHand { tracked = true, position = hare + new Vector3(0.02f, 0.29f, 0.05f * Mathf.Sin(t * 5f)), rotation = Quaternion.identity };
                For(1f / 30f);
            }
            Say(world.HareCalm > 0.5f, "the hare under a hand is calm: " + world.HareCalm.ToString("0.00"));
            Shot(camera, folder, "green-field-hare-calm", 1200, 1200, 40f);
            ctx.right = default;
            For(5f);
            // Someone who runs at it sees it go ahead, along the way through the wheat.
            for (var k = 0; k < 40; k++) { var x = hare.x - 2.6f + k * 0.07f; ctx.rig.position = new Vector3(x, world.Ground(x, hare.z - 1f), hare.z - 1f); For(1f / 30f); }
            For(6f);
            Say((world.HareAt - hare).magnitude > 4f && Mathf.Abs(world.HareAt.y - world.Ground(world.HareAt.x, world.HareAt.z)) < 0.02f, "a runner sends the hare " + (world.HareAt - hare).magnitude.ToString("0.0") + " m on");
            // The gate goes with a hand.
            Stand(11.2f, 44.6f, world.GateRail);
            head.localPosition = new Vector3(0f, 1.62f, 0f);
            For(4f);
            var stood = world.GateStands;
            var rail = world.GateRail;
            var post = new Vector3(rail.x, rail.y, rail.z);
            for (var t = 0f; t < 1.5f; t += 1f / 30f)
            {
                post = Vector3.MoveTowards(post, new Vector3(12.0f, rail.y, 46.1f), 0.03f);
                ctx.right = new ArtHand { tracked = true, position = post, rotation = Quaternion.identity };
                For(1f / 30f);
            }
            Say(world.GateStands < stood - 25f, "the gate goes with a hand, from " + stood.ToString("0") + " to " + world.GateStands.ToString("0") + " degrees");
            ctx.right = default;
            var snail = world.SnailAt(0);
            Stand(snail.x, snail.z - 0.55f, snail);
            head.position = snail + new Vector3(0.08f, 0.10f, -0.34f);
            head.LookAt(snail);
            For(0.1f);
            head.position = snail + new Vector3(0.08f, 0.10f, -0.34f);
            Shot(camera, folder, "green-field-snail", 1200, 900, 22f);
            Say(drop < 0.35f, "no step is higher than " + drop.ToString("0.00") + " m");
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters to walk");
        }

        /// The road as he framed it, and then what lives on it: the way is walked, the cart goes round, the owl and the horse are petted,
        /// and fireflies come to a hand.
        static void Road(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var world = (NightRoad)place.World;
            var head = ctx.head;
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            foreach (var v in data.viewpoints) if (v.id == "easel") place.Go(v, ctx);
            head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
            place.Tick(ctx);
            head.rotation = Quaternion.Euler(-3.3f, -10f, 0f);
            place.Tick(ctx);
            Shot(camera, folder, "night-road-as-painted", 1110, 1399, 43.3f);
            if (given.still) return;
            Say(world.HeavenHolds(out var sky), "the sky: " + sky);
            const float Cell = 0.2f;
            var seen = new HashSet<Vector2Int>();
            var next = new Queue<Vector2Int>();
            var first = new Vector2Int(Mathf.RoundToInt(2f / Cell), Mathf.RoundToInt(-20f / Cell));
            seen.Add(first);
            next.Enqueue(first);
            var drop = 0f;
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var o = c + d;
                    if (!world.Open(o.x * Cell, o.y * Cell)) continue;
                    drop = Mathf.Max(drop, Mathf.Abs(world.Ground(o.x * Cell, o.y * Cell) - world.Ground(c.x * Cell, c.y * Cell)));
                    if (seen.Add(o)) next.Enqueue(o);
                }
            }
            foreach (var at in data.viewpoints)
            {
                place.Go(at, ctx);
                For(0.1f);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
                Say(seen.Contains(new Vector2Int(Mathf.RoundToInt(at.position[0] / Cell), Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
            }
            Say(drop < 0.35f, "no step is higher than " + drop.ToString("0.00") + " m");
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters to walk");
            // Four minutes from the bank: the cart goes all the way round, on the road, and never through the two walkers.
            foreach (var v in data.viewpoints) if (v.id == "easel") place.Go(v, ctx);
            float off = 0f, nearest = 99f, most = 0f, last = world.Rolled, gone = 0f;
            for (var t = 0; t < 240; t++)
            {
                For(1f);
                off = Mathf.Max(off, Mathf.Abs(world.CartAt.y - world.Ground(world.CartAt.x, world.CartAt.z)));
                gone += Mathf.Max(0f, world.Rolled - last);
                last = world.Rolled;
                most = Mathf.Max(most, world.CartPace);
                for (var i = 0; i < 2; i++) nearest = Mathf.Min(nearest, Mathf.Min((world.CartAt - world.WalkerAt(i)).magnitude, (world.HorseAt - world.WalkerAt(i)).magnitude));
            }
            Say(gone > 60f && off < 0.1f && nearest > 0.75f, "the cart went " + gone.ToString("0") + " m at up to " + most.ToString("0.00") + " m/s, " + off.ToString("0.00") + " m off the ground, nearest to a walker " + nearest.ToString("0.0") + " m");
            // An open hand by the owl, and then fireflies.
            var owl = world.OwlAt;
            ctx.rig.position = new Vector3(owl.x - 0.55f, world.Ground(owl.x - 0.55f, owl.z - 0.2f), owl.z - 0.2f);
            head.localPosition = new Vector3(0f, 1.5f, 0f);
            head.LookAt(owl + Vector3.up * 0.12f);
            For(1f);
            Shot(camera, folder, "night-road-owl", 1200, 1200, 40f);
            for (var t = 0f; t < 5f; t += 1f / 30f)
            {
                ctx.right = new ArtHand { tracked = true, position = owl + new Vector3(-0.05f, 0.12f + 0.06f * Mathf.Sin(t * 5f), 0f), rotation = Quaternion.identity };
                For(1f / 30f);
            }
            Say(world.OwlCalm > 0.5f, "the owl under a hand is calm: " + world.OwlCalm.ToString("0.00"));
            Shot(camera, folder, "night-road-owl-calm", 1200, 1200, 40f);
            ctx.right = default;
        }

        static void RiverLived(ArtPlace place, ArtScene data, ArtContext ctx)
        {
            var world = (Rhone)place.World;
            var head = ctx.head;
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            const float Cell = 0.2f;
            var seen = new HashSet<Vector2Int>();
            var next = new Queue<Vector2Int>();
            seen.Add(Vector2Int.zero);
            next.Enqueue(Vector2Int.zero);
            float drop = 0f;
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var o = c + d;
                    if (!world.Open(o.x * Cell, o.y * Cell)) continue;
                    // One comes down by the stairs, and never off the wall.
                    drop = Mathf.Max(drop, Mathf.Abs(world.Ground(o.x * Cell, o.y * Cell) - world.Ground(c.x * Cell, c.y * Cell)));
                    if (seen.Add(o)) next.Enqueue(o);
                }
            }
            foreach (var at in data.viewpoints)
            {
                // That one is the boat: `RiverSailed` looks at it.
                if (at.id == "afloat") continue;
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Go(at, ctx);
                For(0.1f);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
                Say(seen.Contains(new Vector2Int(Mathf.RoundToInt(at.position[0] / Cell), Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
            }
            Say(drop < 0.6f, "no step is higher than " + drop.ToString("0.00") + " m on the way down");
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters to walk");
            // Three minutes alone by the river: the couple keeps to the bank, and nothing leaves its place.
            var wet = 0;
            var far = 0f;
            head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
            foreach (var v in data.viewpoints) if (v.id == "easel") place.Go(v, ctx);
            for (var t = 0; t < 180; t++)
            {
                For(1f);
                if (Rhone.OverWater(world.Couple)) wet++;
                far = Mathf.Max(far, (world.Couple - new Vector3(3.1f, world.Couple.y, 9.8f)).magnitude);
                for (var i = 0; i < 5; i++) if (!world.FrogUnder(i) && Mathf.Abs(world.FrogAt(i).y - world.Ground(world.FrogAt(i).x, world.FrogAt(i).z)) > 0.5f) wet++;
            }
            Say(wet == 0 && far > 4f, "three minutes: " + wet + " times out of place, the couple went " + far.ToString("0.0") + " m");
        }

        /// Past the two on foot, over the plank and into the boat, rowed to the middle, by hand, home, and somewhere by a press on the water.
        static void RiverSailed(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder)
        {
            var world = (Rhone)place.World;
            var head = ctx.head;
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Board()
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                foreach (var v in data.viewpoints) if (v.id == "afloat") place.Go(v, ctx);
                ctx.deltaTime = 1f / 72f;
                place.Tick(ctx);
            }
            void Look(string name, float yaw, float up, float wide)
            {
                head.rotation = place.Root.rotation * Quaternion.Euler(-up, yaw, 0f);
                ctx.deltaTime = 0f;
                place.Tick(ctx);
                Shot(camera, folder, data.id + "-" + name, 1600, 1200, wide);
                ctx.deltaTime = 1f / 72f;
            }
            // On foot: down on the bank, past the two out walking, over the plank and into the boat, all with the stick.
            foreach (var v in data.viewpoints) if (v.id == "bank") place.Go(v, ctx);
            head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
            ctx.deltaTime = 1f / 72f;
            place.Tick(ctx);
            Vector3 was = head.position, went = Vector3.zero;
            float walked = 0f, drop = 0f, met = 0f, near = 99f, longest = 0f;
            var crossed = false;
            void Toward(Vector3 at, float until, float push)
            {
                for (var k = 0; k < 72 * 40 && !world.Afloat; k++)
                {
                    var from = ArtWalk.Feet(ctx);
                    var gap = new Vector3(at.x - from.x, 0f, at.z - from.z);
                    if (gap.magnitude < until) return;
                    head.rotation = Quaternion.LookRotation(gap);
                    ctx.walk = new Vector2(0f, push);
                    place.Tick(ctx);
                    walked += 1f / 72f;
                    crossed |= world.OnTheWay;
                    met = Mathf.Max(met, world.CoupleSees);
                    near = Mathf.Min(near, (place.Root.InverseTransformPoint(ArtWalk.Feet(ctx)) - world.Couple).magnitude);
                    drop = Mathf.Max(drop, Mathf.Abs(head.position.y - was.y));
                    longest = Mathf.Max(longest, (head.position - was).magnitude);
                    was = head.position;
                }
            }
            Toward(place.Root.TransformPoint(world.Couple + new Vector3(-1.7f, 0f, 0.4f)), 0.2f, 1f);
            var fromThem = near;
            Toward(place.Root.TransformPoint(new Vector3(-1.35f, 0f, 14.6f)), 0.3f, 1f);
            Look("plank", 0f, -14f, 80f);
            Toward(place.Root.TransformPoint(world.PlankFoot), 0.12f, 1f);
            Toward(place.Root.TransformPoint(world.Spot), 0.05f, 1f);
            ctx.walk = Vector2.zero;
            for (var k = 0; k < 72; k++) place.Tick(ctx);
            Say(crossed && world.Afloat && world.Moored, "one walks past the two and over the plank into the boat in " + walked.ToString("0") + " s");
            Say(met > 0.5f && fromThem > 1f && fromThem < 2.6f, "passing " + fromThem.ToString("0.0") + " m from them, they look up: " + met.ToString("0.00"));
            Say(longest < 0.035f && drop < 0.02f, "with no jolt on the way: at most " + (longest * 100f).ToString("0.0") + " cm in a frame, " + (drop * 100f).ToString("0.0") + " of them up or down");
            var turnedBack = (place.Root.InverseTransformPoint(ArtWalk.Feet(ctx)) - world.Spot).magnitude;
            Say(turnedBack < 0.15f, "and stands at the spot: " + turnedBack.ToString("0.00") + " m off");
            head.rotation = Quaternion.LookRotation(place.Root.TransformDirection(new Vector3(0.6f, 0f, -0.8f)));
            ctx.walk = Vector2.up;
            for (var k = 0; k < 72 * 8; k++) { if (k > 72 * 2) head.rotation = Quaternion.LookRotation(place.Root.TransformDirection(new Vector3(0.24f, 0f, -0.97f))); place.Tick(ctx); }
            ctx.walk = Vector2.zero;
            place.Tick(ctx);
            var back_ = place.Root.InverseTransformPoint(ArtWalk.Feet(ctx));
            Say(!world.Afloat && !world.OnTheWay && world.Open(back_.x, back_.z), "a push toward the bank takes one ashore again: " + back_);
            // Halfway over the plank, two steps to the side in one's own room: out over the water, and still on the way aboard.
            Toward(place.Root.TransformPoint(world.PlankFoot), 0.12f, 1f);
            var plank = world.Spot - world.PlankFoot;
            for (var k = 0; k < 72 * 6 && (place.Root.InverseTransformPoint(ArtWalk.Feet(ctx)) - world.PlankFoot).magnitude < 1.4f; k++) { head.rotation = Quaternion.LookRotation(place.Root.TransformDirection(new Vector3(plank.x, 0f, plank.z))); ctx.walk = Vector2.up; place.Tick(ctx); }
            ctx.walk = Vector2.zero;
            place.Tick(ctx);
            var on_ = world.OnTheWay;
            head.position += place.Root.TransformDirection(new Vector3(-1.1f, 0f, -0.2f));
            for (var k = 0; k < 36; k++) place.Tick(ctx);
            on_ &= world.OnTheWay;
            for (var k = 0; k < 72 * 12 && !world.Afloat; k++) { ctx.walk = Vector2.up; place.Tick(ctx); }
            ctx.walk = Vector2.zero;
            place.Tick(ctx);
            Say(on_ && world.Afloat, "a step off the plank in one's own room leaves nobody in the river");
            Board();
            Say(world.Afloat && world.Moored, "aboard, and still tied up");
            float high = head.position.y, sway = 0f, fast = 0f, jolt = 0f, off = 0f, turned = 0f, most = 0f, still = 0f;
            var facing = head.rotation;
            var shots = 0;
            var dips = 0;
            var wet = false;
            was = head.position;
            went = Vector3.zero;
            var t = 0f;
            void Ride(System.Func<bool> until, float limit)
            {
                for (t = 0f; t < limit && !until(); t += 1f / 72f)
                {
                    place.Tick(ctx);
                    var by = (head.position - was) * 72f;
                    was = head.position;
                    fast = Mathf.Max(fast, by.magnitude);
                    jolt = Mathf.Max(jolt, (by - went).magnitude * 72f);
                    went = by;
                    sway = Mathf.Max(sway, Mathf.Abs(head.position.y - high));
                    turned = Mathf.Max(turned, Quaternion.Angle(facing, head.rotation));
                    var under = place.Root.InverseTransformPoint(head.position) - world.Spot;
                    off = Mathf.Max(off, new Vector2(under.x, under.z).magnitude);
                    most = Mathf.Max(most, world.Reflects);
                    var dips_ = place.Root.InverseTransformPoint(world.BladeOf(0)).y < Rhone.WaterHeight;
                    if (dips_ && !wet) dips++;
                    wet = dips_;
                }
            }
            void Around(string at)
            {
                Look(at + "-ahead", 0f, -8f, 95f);
                Look(at + "-stars", 10f, 34f, 95f);
                Look(at + "-down", 330f, -62f, 95f);
                Look(at + "-behind", 180f, -6f, 95f);
                Look(at + "-boat", 90f, -40f, 95f);
                head.rotation = facing;
                was = head.position;
            }
            Ride(() => t > 3.5f, 9f);
            Say(world.OarsOut > 0.99f && world.Moored, "the oars are out before she leaves");
            Look("afloat-oars", 275f, -38f, 95f);
            head.rotation = facing;
            Ride(() => t > 30f, 40f);
            Around("rowed");
            Ride(() => !world.Moored && world.Sails < 0.005f && t > 5f, 150f);
            var mid = new Vector2(world.Spot.x - 2f, world.Spot.z - 51f).magnitude;
            Say(mid < 0.2f, "she is rowed to the middle of the river, " + (34f + t).ToString("0") + " s from the bank, " + mid.ToString("0.00") + " m off it, with " + dips + " strokes");
            Say(dips > 10, "the oars dip all the way");
            Ride(() => t > 30f, 40f);
            for (var k = 0; k < 72 * 60; k++) { place.Tick(ctx); still = Mathf.Max(still, world.Sails); }
            Say(still < 0.001f && !world.Moored, "and lies still there for as long as one likes");
            was = head.position;
            Around("middle");
            // A hand on an oar, drawn to and fro: she goes where one looks, faster than by herself.
            var sat = new Vector2(world.Spot.x, world.Spot.z);
            var own = fast;
            head.rotation = place.Root.rotation * Quaternion.Euler(0f, 20f, 0f);
            facing = head.rotation;
            var grip = world.Grip(1);
            for (var k = 0; k < 72 * 14; k++)
            {
                // The hand rides in the boat, as the person's does.
                var with = place.Root.TransformPoint(world.Spot);
                if (k == 0) grip -= with;
                var a = k / 72f * 2.2f;
                ctx.right = new ArtHand { tracked = true, grip = k < 5 ? 0f : 1f, rotation = Quaternion.identity, position = k < 12 ? world.Grip(1) : with + grip + head.forward * (0.20f * Mathf.Sin(a)) + Vector3.up * (0.09f * Mathf.Cos(a)) };
                Ride(() => t > 0f, 1f / 72f);
                if (k == 72 * 9) { Look("rowing-hand", 45f, -30f, 95f); head.rotation = facing; was = head.position; }
            }
            var rowed = new Vector2(world.Spot.x, world.Spot.z) - sat;
            Say(rowed.magnitude > 5f && Vector2.Angle(rowed, new Vector2(Mathf.Sin(20f * Mathf.Deg2Rad), Mathf.Cos(20f * Mathf.Deg2Rad))) < 25f, "a hand on an oar rows her where one looks: " + rowed.magnitude.ToString("0.0") + " m");
            ctx.right = default;
            head.rotation = facing = place.Root.rotation;
            Ride(() => t > 0.1f, 1f);
            // And home, by a press near the bank.
            var bank = place.Root.TransformPoint(new Vector3(-2.2f, Rhone.WaterHeight, 21.4f));
            ctx.pointing = ctx.select = true;
            ctx.pointerOrigin = head.position;
            ctx.pointerDirection = (bank - head.position).normalized;
            place.Tick(ctx);
            ctx.pointing = ctx.select = false;
            was = head.position;
            var slow = fast;
            Ride(() => world.Moored, 260f);
            Say(world.Moored && world.Afloat, "a press near the bank brings her home in " + t.ToString("0") + " s");
            Say(own < 0.8f && slow < 1.1f && jolt < 0.6f, "at most " + own.ToString("0.00") + " m/s by herself and " + slow.ToString("0.00") + " rowed, gathered at " + jolt.ToString("0.00") + " m/s2");
            Say(sway < 0.01f && turned < 0.1f, "the eyes stay level: " + (sway * 1000f).ToString("0") + " mm up or down, turned " + turned.ToString("0.0") + " degrees");
            Say(off < 0.05f, "she stays under the feet: " + (off * 100f).ToString("0.0") + " cm");
            Say(most > 0.99f, "the stars came onto the water: " + most.ToString("0.00"));
            // A press on the water far out.
            var to = place.Root.TransformPoint(new Vector3(10f, Rhone.WaterHeight, 50f));
            ctx.pointing = ctx.select = true;
            ctx.pointerOrigin = head.position;
            ctx.pointerDirection = (to - head.position).normalized;
            place.Tick(ctx);
            ctx.pointing = ctx.select = false;
            for (t = 0f; t < 120f; t += 1f / 72f) place.Tick(ctx);
            var short_ = (world.Spot - new Vector3(10f, world.Spot.y, 50f)).magnitude;
            Say(short_ < 0.5f && world.Sails < 0.01f, "she went where the hand pointed and lies still there: " + short_.ToString("0.00") + " m off");
            // The headset finds its place anew, two meters over: nobody is put in the river for it.
            var stands = head.position;
            head.position += place.Root.TransformDirection(new Vector3(1.6f, 0f, 1.2f));
            for (t = 0f; t < 0.2f; t += 1f / 72f) place.Tick(ctx);
            Say(world.Afloat && (head.position - stands).magnitude < 0.1f, "still aboard after the headset jumped: " + (head.position - stands).magnitude.ToString("0.00") + " m off");
            // The stick, held a minute each way, never takes her out of the open river, and always takes her back in.
            var middle = new Vector2(2f, 51f);
            float farthest = 0f, back = float.MaxValue;
            ctx.deltaTime = 1f / 30f;
            for (var way = 0; way < 10; way++)
            {
                head.rotation = place.Root.rotation * Quaternion.Euler(0f, 36f * way + 6f, 0f);
                ctx.walk = Vector2.up;
                for (t = 0f; t < 60f; t += 1f / 30f)
                {
                    place.Tick(ctx);
                    farthest = Mathf.Max(farthest, (new Vector2(world.Spot.x, world.Spot.z) - middle).magnitude);
                }
                var there = new Vector2(world.Spot.x, world.Spot.z);
                head.rotation = place.Root.rotation * Quaternion.LookRotation(new Vector3(middle.x - there.x, 0f, middle.y - there.y));
                for (t = 0f; t < 20f; t += 1f / 30f) place.Tick(ctx);
                back = Mathf.Min(back, (there - middle).magnitude - (new Vector2(world.Spot.x, world.Spot.z) - middle).magnitude);
            }
            ctx.walk = Vector2.zero;
            ctx.deltaTime = 1f / 72f;
            Say(farthest < 21.5f && back > 3f, "the stick keeps her in the open river, at most " + farthest.ToString("0.0") + " m out, and brings her back by " + back.ToString("0.0") + " m");
            // Ashore, by a spot on the bank.
            foreach (var v in data.viewpoints) if (v.id == "boats") place.Go(v, ctx);
            place.Tick(ctx);
            Say(!world.Afloat && world.Moored && world.Reflects == 0f, "ashore, she is back at her post and the river is as he painted it");
        }

        /// The stones, the frogs, a boat, the couple, the fish, the heron and the Bears. Or a film of it.
        static void RiverTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (Rhone)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            var frame = 0;
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            ctx.play = (clip, at, loud, pitch, near) => { if (film != null) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 78f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                Physics.Simulate(1f / 30f);
                if (film != null) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide, false);
                frame++;
            }
            void Hand(Vector3 at, Vector3 ahead, Vector3 up, float grip = 0f)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead, up), grip = grip, velocity = (at - ctx.right.position) * 30f };
                glove.Lay(at, ahead, up);
            }
            void Away() { ctx.right = default; glove.Lay(Vector3.down * 9f, Vector3.forward, Vector3.up); }
            void Stand(Vector3 feet, float tall)
            {
                ctx.rig.SetPositionAndRotation(new Vector3(feet.x, world.Ground(feet.x, feet.z), feet.z), Quaternion.identity);
                head.localPosition = new Vector3(0f, tall, 0f);
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            Away();
            if (film == "walk")
            {
                // From where he stood, down the stairs' side of the picture and out along the bank.
                for (var i = 0; i < 90; i++) { Stand(new Vector3(-0.6f + 1.2f * i / 89f, 0f, 0.2f), 1.62f); head.rotation = Quaternion.Euler(2.86f, -3f + 6f * i / 89f, 0f); Next(66f); }
                for (var i = 0; i < 170; i++)
                {
                    var k = i / 169f;
                    Stand(new Vector3(Mathf.Lerp(-4.5f, 1.4f, k), 0f, Mathf.Lerp(5.5f, 14.5f, k)), 1.62f);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-4f, 0f, k), Mathf.Lerp(40f, -18f, Mathf.SmoothStep(0f, 1f, k)), 0f);
                    Next(84f);
                }
            }
            if (film == "row" || film == "row-out")
            {
                // One visit as one would make it: along the bank, past the two, over the plank, out to the middle, and then only looking.
                // In two halves: Unity once crashed after some 1780 pictures drawn in one run.
                var out_ = film == "row-out";
                var looks = Quaternion.identity;
                bool shown = true, cut = false;
                Stand(new Vector3(0.3f, 0f, 5.2f), 1.62f);
                void On(Vector3 look, float ease, float wide)
                {
                    var want = Quaternion.LookRotation(look - head.position);
                    looks = ease <= 0f ? want : Quaternion.Slerp(looks, want, ease);
                    head.rotation = looks;
                    ctx.deltaTime = 1f / 30f;
                    place.Tick(ctx);
                    Physics.Simulate(1f / 30f);
                    if (shown) { if (out_ == cut) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide, false); frame++; }
                }
                // Walked as the stick walks, whichever way one looks meanwhile.
                void Go(Vector3 at, float until, float push, System.Func<Vector3> look, float ease)
                {
                    for (var i = 0; i < 900 && !world.Afloat; i++)
                    {
                        var from = ArtWalk.Feet(ctx);
                        var gap = new Vector3(at.x - from.x, 0f, at.z - from.z);
                        if (gap.magnitude < until) break;
                        var way = Quaternion.Inverse(Quaternion.Euler(0f, head.eulerAngles.y, 0f)) * gap.normalized;
                        ctx.walk = new Vector2(way.x, way.z) * push;
                        On(look(), ease, 78f);
                    }
                    ctx.walk = Vector2.zero;
                }
                var two = world.Couple;
                Vector3 Faces() => world.Couple + Vector3.up * 1.45f;
                On(Faces(), 0f, 78f);
                Go(new Vector3(two.x - 1.65f, 0f, two.z - 1.2f), 0.2f, 0.75f, Faces, 0.05f);
                for (var i = 0; i < 45; i++) On(Faces(), 0.06f, 78f);
                var boat = new Vector3(-1.8f, Rhone.WaterHeight + 1.0f, 22f);
                Go(new Vector3(two.x - 2.6f, 0f, two.z + 2.2f), 0.25f, 0.75f, () => boat, 0.035f);
                Go(new Vector3(-1.35f, 0f, 14.8f), 0.3f, 0.8f, () => boat, 0.05f);
                Go(world.PlankFoot, 0.12f, 0.75f, () => new Vector3(-1.7f, Rhone.WaterHeight + 0.5f, 21.2f), 0.05f);
                Go(world.Spot, 0.05f, 0.8f, () => new Vector3(-2.6f, Rhone.WaterHeight + 0.4f, 23.5f), 0.04f);
                Say(world.Afloat, "the film walks aboard");
                Vector3 Way(float yaw, float up) => head.position + Quaternion.Euler(-up, yaw, 0f) * Vector3.forward * 9f;
                // The oars come out, she leaves; back over the shoulder to the two on the bank.
                for (var i = 0; i < 150; i++) On(Way(285f, -28f), 0.05f, 84f);
                for (var i = 0; i < 150; i++) On(Way(300f, -12f), 0.035f, 84f);
                for (var i = 0; i < 130; i++) On(world.Couple + Vector3.up * 1.2f, 0.035f, 80f);
                for (var i = 0; i < 170; i++) On(Way(325f, 2f), 0.035f, 84f);
                // The rest of the way out, unseen.
                Debug.Log("LUCID film cut " + frame);
                shown = false;
                for (var i = 0; i < 30 * 200 && (world.Sails > 0.55f || i < 60); i++) On(Way(20f, -16f), 0.05f, 84f);
                shown = cut = true;
                if (!out_) return;
                for (var i = 0; i < 200; i++) On(Way(20f, -14f), 0.04f, 84f);
                // In the middle: all the way around, then up, and down into the stars on the water.
                for (var i = 0; i < 420; i++) On(Way(20f + 360f * Mathf.SmoothStep(0f, 1f, i / 419f), 3f), 0.12f, 84f);
                for (var i = 0; i < 240; i++) On(Way(10f - 10f * i / 239f, Mathf.Lerp(3f, 52f, Mathf.SmoothStep(0f, 1f, i / 150f))), 0.08f, 84f);
                for (var i = 0; i < 230; i++) On(Way(0f, Mathf.Lerp(52f, -26f, Mathf.SmoothStep(0f, 1f, i / 170f))), 0.08f, 84f);
            }
            if (film == "sky")
            {
                Stand(new Vector3(3f, 0f, 6f), 1.62f);
                for (var i = 0; i < 210; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, i / 60f);
                    Stand(new Vector3(3f + 1.2f * i / 209f, 0f, 6f), 1.62f);
                    head.rotation = Quaternion.Slerp(Quaternion.Euler(4f, 20f, 0f), Quaternion.LookRotation(world.BearAt(0) - head.position), k);
                    Next(74f);
                }
            }
            if (film == null || film == "skip")
            {
                var stone = world.Stone(0);
                Stand(new Vector3(6.7f, 0f, 14.9f), 1.45f);
                Face(stone.Position, 0f);
                for (var i = 0; i < 10; i++) Next();
                var lies = stone.Position;
                for (var i = 0; i < 26; i++) { Hand(Vector3.Lerp(head.position + new Vector3(0.25f, -0.4f, 0.35f), lies + Vector3.up * 0.03f, Mathf.SmoothStep(0f, 1f, i / 20f)), new Vector3(0.2f, -0.6f, 0.8f).normalized, Vector3.up, i > 22 ? 1f : 0f); Next(); }
                Say(stone.Held, "a stone is in the hand");
                var aim = new Vector3(-0.42f, 0f, 1f).normalized;
                var side = Vector3.Cross(Vector3.up, aim);
                var from = ctx.right.position;
                for (var i = 0; i < 24; i++) { var k = Mathf.SmoothStep(0f, 1f, i / 23f); Hand(Vector3.Lerp(from, head.position + side * 0.55f - aim * 0.25f + Vector3.down * 0.75f, k), aim, Vector3.up, 1f); Face(head.position + aim * 8f + Vector3.down * 1.6f, 0.12f); Next(); }
                var start = ctx.right.position;
                for (var i = 1; i <= 4; i++) { Hand(start + aim * (0.36f * i) + Vector3.down * 0.012f * i, aim, Vector3.up, i == 4 ? 0f : 1f); Next(); }
                for (var i = 0; i < 6; i++) { Hand(ctx.right.position + aim * 0.02f, aim, Vector3.up); Next(); }
                Away();
                for (var i = 0; i < 120; i++) { if (stone.body.gameObject.activeSelf && !stone.Held) Face(stone.Position, 0.14f); Next(); }
                Say(world.Hops >= 3, "the stone skipped " + world.Hops + " times");
                if (film == null) for (var i = 0; i < 120; i++) Next();
                Say((stone.Position - lies).magnitude < 0.2f, "and the river gave it back");
            }
            if (film == null || film == "frog")
            {
                var spot = world.FrogAt(1);
                Stand(new Vector3(spot.x - 0.35f, 0f, spot.z - 0.75f), 0.95f);
                Face(spot, 0f);
                for (var i = 0; i < 12; i++) { spot = world.FrogAt(1); Next(66f); }
                var inHand = false;
                for (var i = 0; i < 150; i++)
                {
                    if (world.FrogInHand(1)) { inHand = true; break; }
                    spot = world.FrogAt(1);
                    Hand(Vector3.Lerp(head.position + new Vector3(0.2f, -0.35f, 0.3f), spot + new Vector3(-0.10f, 0.06f, -0.16f), Mathf.SmoothStep(0f, 1f, i / 24f)), new Vector3(0.3f, 0f, 1f).normalized, Vector3.up);
                    Face(spot, 0.08f);
                    Next(66f);
                }
                Say(inHand, "a frog climbs into the hand");
                var held = ctx.right.position;
                for (var i = 0; i < 130; i++) { Hand(Vector3.Lerp(held, head.position + new Vector3(0.05f, -0.22f, 0.42f), Mathf.SmoothStep(0f, 1f, i / 60f)), new Vector3(0.1f, 0f, 1f).normalized, Vector3.up); Face(ctx.right.position + Vector3.up * 0.03f, 0.1f); Next(66f); }
                Say(world.FrogInHand(1), "and stays there while it is lifted");
                for (var i = 0; i < 12; i++) { Hand(ctx.right.position, new Vector3(0.1f, 0f, 1f), Vector3.up, 1f); Next(66f); }
                Away();
                for (var i = 0; i < 45; i++) { if (!world.FrogUnder(1)) Face(world.FrogAt(1), 0.14f); Next(66f); }
                Say(world.FrogUnder(1), "and leaps into the river when it closes");
            }
            if (film == null || film == "boat")
            {
                Stand(new Vector3(-0.9f, 0f, 19.6f), 1.35f);
                var rim = world.Gunwale(0);
                Face(rim, 0f);
                for (var i = 0; i < 20; i++) Next();
                var calm = world.Rocked(0);
                var most = 0f;
                for (var i = 0; i < 40; i++) { rim = world.Gunwale(0); Hand(Vector3.Lerp(head.position + new Vector3(0.2f, -0.4f, 0.3f), rim + Vector3.up * 0.05f, Mathf.SmoothStep(0f, 1f, i / 20f)), Vector3.forward, Vector3.up); Face(rim + Vector3.up * 0.4f, 0.06f); Next(); }
                Away();
                for (var i = 0; i < 90; i++) { most = Mathf.Max(most, world.Rocked(0)); Face(world.Gunwale(0) + Vector3.up * 0.7f, 0.05f); Next(); }
                Say(most > calm + 3f, "a boat rocks: " + calm.ToString("0.0") + " degrees, then " + most.ToString("0.0"));
            }
            if (film == null || film == "fish")
            {
                Stand(new Vector3(8.0f, 0f, 14.2f), 0.85f);
                var at = new Vector3(8.35f, Rhone.WaterHeight + 0.02f, 14.95f);
                Face(at, 0f);
                for (var i = 0; i < 150; i++) { Hand(Vector3.Lerp(head.position + new Vector3(0.2f, -0.3f, 0.3f), at, Mathf.SmoothStep(0f, 1f, i / 24f)), new Vector3(0.2f, -0.4f, 1f).normalized, Vector3.up); Face(at, 0.08f); Next(70f); }
                var near = 9f;
                for (var i = 0; i < 3; i++) near = Mathf.Min(near, (world.FishAt(i) - at).magnitude);
                Say(world.Dipped > 0.95f && near < 0.3f, "fish come to a hand in the water, to " + near.ToString("0.00") + " m");
                Away();
                for (var i = 0; i < 20; i++) Next(70f);
            }
            if (film == null || film == "couple")
            {
                foreach (var v in data.viewpoints) if (v.id == "bank" && film == null) place.Go(v, ctx);
                for (var i = 0; i < 100; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, i / 80f);
                    var by = world.Couple;
                    Stand(Vector3.Lerp(new Vector3(by.x - 2.2f, 0f, by.z - 5.5f), new Vector3(by.x - 0.5f, 0f, by.z - 1.9f), k), 1.6f);
                    Face(by + Vector3.up * 1.35f, i == 0 ? 0f : 0.2f);
                    Next(66f);
                }
                Say(world.CoupleSees > 0.8f, "the two look at who has come: " + world.CoupleSees.ToString("0.00"));
                for (var i = 0; i < 40; i++) Next(66f);
            }
            if (film == null || film == "heron")
            {
                var from = new Vector3(-9.0f, 0f, 6.2f);
                Stand(from, 1.6f);
                Face(world.Heron + Vector3.up * 0.6f, 0f);
                for (var i = 0; i < 40; i++) Next(60f);
                Say(!world.HeronFlies, "the heron stands while one keeps away");
                for (var i = 0; i < 60; i++) { Stand(Vector3.Lerp(from, new Vector3(-10.4f, 0f, 8.0f), i / 50f), 1.6f); Face(world.Heron + Vector3.up * 0.6f, 0.12f); Next(60f); }
                Say(world.HeronFlies, "and flies when one comes near");
                for (var i = 0; i < 200; i++) { Face(world.Heron + Vector3.up * 0.3f, 0.12f); Next(60f); }
                if (film == null)
                {
                    for (var i = 0; i < 300; i++) Next();
                    Say(!world.HeronFlies && world.Heron.x > 14f, "and comes down at the other reeds: " + world.Heron);
                }
            }
            if (film == null)
            {
                for (var n = 0; n < 2; n++)
                {
                    foreach (var v in data.viewpoints) if (v.id == (n == 0 ? "easel" : "north")) place.Go(v, ctx);
                    for (var i = 0; i < 180; i++) { Face(world.BearAt(n), 0f); Next(); }
                    Say(world.Bear(n) > 0.95f, (n == 0 ? "his" : "the true") + " Bear comes out under a gaze: " + world.Bear(n).ToString("0.00"));
                    Shot(camera, folder, data.id + "-bear-" + n, 1600, 1200, 80f);
                }
            }
            Physics.simulationMode = was;
        }

        static void Loggia(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            var world = (MonaLisa)place.World;
            var signs = new System.Collections.Generic.List<GameObject>();
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == "signs") signs.Add(t.gameObject);
            void From(string name, Vector3 at, Vector3 to, float wide = 60f, int w = 1400, int h = 1200, int ticks = 60)
            {
                ctx.rig.position = new Vector3(at.x, at.y - 1.62f, at.z);
                head.position = at;
                head.LookAt(to);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < ticks; i++) { place.Tick(ctx); head.position = at; }
                ctx.deltaTime = 0f;
                // The place shows its markers again at every tick; the pictures are of her and the place.
                foreach (var one in signs) one.SetActive(false);
                Shot(camera, folder, id + "-" + name, w, h, wide);
            }
            Vector3 Up(float x, float z, float y = 1.62f) => new Vector3(x, world.Ground(x, z) + y, z);
            if (!string.IsNullOrEmpty(given.film))
            {
                LoggiaTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            var eye = new Vector3(0f, 1.62f, 0f);
            // As the panel shows it: 1490 of its pixels high, with the horizon at 395.
            var down = Mathf.Atan((745f - 395f) / 3193f) * Mathf.Rad2Deg;
            From("as-painted", eye, eye + Quaternion.Euler(down, 0f, 0f) * Vector3.forward, 2f * Mathf.Atan(500f / 3193f) * Mathf.Rad2Deg, 1000, 1490);
            // The same, sharp enough to lay beside the panel.
            From("likeness", eye, eye + Quaternion.Euler(down, 0f, 0f) * Vector3.forward, 2f * Mathf.Atan(500f / 3193f) * Mathf.Rad2Deg, 3000, 4470);
            var mouth = world.LisaMouth;
            From("face", new Vector3(-0.10f, 1.60f, 1.10f), mouth + Vector3.up * 0.07f, 24f, 1200, 1400);
            foreach (var (name, x, z) in new[] { ("left", -0.75f, 0.95f), ("right", 0.75f, 0.95f), ("far-left", -1.15f, 1.62f), ("far-right", 1.15f, 1.62f), ("mid-right", 1.0f, 1.25f) }) From("face-" + name, new Vector3(x, 1.60f, z), mouth + Vector3.up * 0.05f, 26f, 1200, 1400, 118);
            From("mouth", new Vector3(-0.10f, 1.60f, 1.10f), mouth, 24f, 1200, 1400, 150);
            From("hands", new Vector3(-0.10f, 1.45f, 0.95f), new Vector3(-0.05f, 1.06f, 1.68f), 34f);
            From("lisa-side", new Vector3(-1.5f, 1.5f, 1.2f), new Vector3(0f, 1.15f, 1.95f), 48f);
            From("lisa-behind", new Vector3(1.6f, 1.6f, 2.7f), new Vector3(0f, 1.2f, 1.95f), 50f);
            From("lisa-left", new Vector3(1.75f, 1.5f, 1.5f), new Vector3(-0.05f, 1.15f, 1.95f), 48f);
            From("lisa-profile", new Vector3(-1.7f, 1.5f, 2.05f), new Vector3(0f, 1.2f, 1.97f), 46f);
            From("lisa-back", new Vector3(-0.5f, 1.65f, 3.5f), new Vector3(0f, 1.2f, 1.97f), 46f);
            From("loggia", new Vector3(3.4f, 1.62f, -2.4f), new Vector3(-0.9f, 1.3f, 2.4f), 80f);
            From("loggia-back", new Vector3(-3.4f, 1.62f, 2.6f), new Vector3(1.0f, 1.2f, -2.8f), 80f);
            From("workroom", new Vector3(2.6f, 1.62f, -4.2f), new Vector3(-2f, 1.0f, -7.8f), 78f);
            From("leonardo", new Vector3(-0.45f, 1.62f, 0.45f), new Vector3(1.1f, 1.35f, 0.15f), 60f);
            From("leonardo-near", new Vector3(0.35f, 1.62f, 0.75f), new Vector3(1.04f, 1.68f, -0.02f), 36f);
            From("player", new Vector3(1.35f, 1.35f, 1.55f), new Vector3(2.7f, 0.92f, 1.25f), 60f);
            From("player-near", new Vector3(2.0f, 1.25f, 1.30f), new Vector3(2.65f, 1.0f, 1.2f), 62f);
            From("dog-far", new Vector3(-2.6f, 0.80f, 0.75f), world.Dog + Vector3.up * 0.15f, 40f);
            From("dog", new Vector3(-2.6f, 0.60f, 0.75f), world.Dog + Vector3.up * 0.18f, 46f);
            From("ducks", Up(MonaLisa.Bank.x, MonaLisa.Bank.z), world.DuckAt(2), 50f);
            From("company", new Vector3(-3.2f, 1.62f, -1.6f), new Vector3(1.2f, 1.0f, 1.4f), 70f);
            From("view", new Vector3(1.6f, 1.75f, 2.95f), new Vector3(1.6f, -7f, 60f), 80f, 1900, 1200);
            From("view-right", new Vector3(1.9f, 1.75f, 2.95f), Seen(780f, 520f), 24f);
            From("view-left", new Vector3(-1.9f, 1.75f, 2.95f), Seen(220f, 560f), 24f);
            foreach (var (name, z, to) in new[] { ("way", 5, 7), ("road", 9, 6), ("rocks", 13, 14), ("shore", 16, 20) }) { var a = MonaLisa.Way[z]; var b = MonaLisa.Way[to]; From(name, Up(a.x, a.z), Up(b.x, b.z, 1f), 75f); }
            From("bridge", Up(MonaLisa.Bridge.x, MonaLisa.Bridge.z), new Vector3(0f, 1f, 0f), 75f);
            From("bridge-side", Up(12f, 244f), MonaLisa.Bridge, 60f);
            From("house", Up(-13.6f, 32f), new Vector3(0f, 2f, 0f), 60f);
            From("lake", Up(-13f, 234f), new Vector3(-160f, 0f, 700f), 80f, 1900, 1200);
            Vector3 Seen(float px, float py) => eye + new Vector3((px - 500f) / 3193f, -(py - 395f) / 3193f, 1f) * 200f;
            From("twin", new Vector3(0.9f, 1.55f, -5.0f), MonaLisa.Twin, 50f);
            foreach (var one in signs) one.SetActive(true);
            if (given.still) return;
            ctx.deltaTime = 1f / 30f;
            LoggiaLived(place, data, ctx);
            LoggiaTouched(place, data, ctx, camera, folder, null);
        }

        static void LoggiaLived(ArtPlace place, ArtScene data, ArtContext ctx)
        {
            var world = (MonaLisa)place.World;
            var head = ctx.head;
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            const float Cell = 0.2f;
            // Only near the way, the rooms and the bank: the land goes on for much longer than one would wait for.
            bool Near(float x, float z)
            {
                if (Mathf.Abs(x) < 6f && z > -9f && z < 5f || x > 10f && x < 34f && z > 230f && z < 268f) return true;
                for (var i = 1; i < MonaLisa.Way.Count; i++)
                {
                    Vector3 a = MonaLisa.Way[i - 1], d = MonaLisa.Way[i] - a;
                    float t = Mathf.Clamp01(((x - a.x) * d.x + (z - a.z) * d.z) / (d.x * d.x + d.z * d.z)), px = a.x + d.x * t - x, pz = a.z + d.z * t - z;
                    if (px * px + pz * pz < 9f) return true;
                }
                return false;
            }
            var seen = new HashSet<(int, int)>();
            var next = new Queue<(int, int)>();
            seen.Add((0, 0));
            next.Enqueue((0, 0));
            var drop = 0f;
            var steep = Vector3.zero;
            while (next.Count > 0 && seen.Count < 200000)
            {
                var (x, z) = next.Dequeue();
                foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = x + d.Item1, b = z + d.Item2;
                    if (seen.Contains((a, b)) || !Near(a * Cell, b * Cell) || !world.Open(a * Cell, b * Cell)) continue;
                    var step = Mathf.Abs(world.Ground(a * Cell, b * Cell) - world.Ground(x * Cell, z * Cell));
                    if (step > 0.45f) continue;
                    if (step > drop) { drop = step; steep = new Vector3(a * Cell, world.Ground(a * Cell, b * Cell), b * Cell); }
                    seen.Add((a, b));
                    next.Enqueue((a, b));
                }
            }
            foreach (var at in data.viewpoints)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Go(at, ctx);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 3; i++) place.Tick(ctx);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.05f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
                Say(seen.Contains((Mathf.RoundToInt(at.position[0] / Cell), Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
            }
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters tried; the steepest step is " + drop.ToString("0.00") + " m in 0.2 at " + steep);
        }

        /// Her smile, a hand on her shoulder and on Leonardo's, the lute, the dog, the ducks. Or a film of one of them.
        static void LoggiaTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (MonaLisa)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            var frame = 0;
            Physics.simulationMode = SimulationMode.Script;
            ctx.play = (clip, at, loud, pitch, near) => { if (film != null) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 74f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                Physics.Simulate(1f / 30f);
                if (film != null) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide, false);
                frame++;
            }
            void Hand(Vector3 at, Vector3 ahead, Vector3 up, float grip = 0f)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead, up), grip = grip, velocity = ctx.right.tracked ? (at - ctx.right.position) * 30f : Vector3.zero };
                glove.Lay(at, ahead, up);
            }
            void Away() { ctx.right = ctx.left = default; glove.Lay(Vector3.down * 90f, Vector3.forward, Vector3.up); }
            void Stand(float x, float z, float tall)
            {
                ctx.rig.SetPositionAndRotation(new Vector3(x, world.Ground(x, z), z), Quaternion.identity);
                head.localPosition = new Vector3(0f, tall, 0f);
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            Vector3 Rest() => head.position + head.right * 0.22f + Vector3.down * 0.38f + head.forward * 0.32f;
            float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
            Away();
            Stand(0f, 0f, 1.62f);
            Face(new Vector3(0f, 1.5f, 3f), 0f);
            if (film == null || film == "smile")
            {
                Stand(-0.10f, 0f, 1.62f);
                var far = new Vector3(0.0f, 1.45f, 3f);
                Face(far, 0f);
                for (var i = 0; i < 90; i++) Next(Mathf.Lerp(30f, 24f, Ease(i / 90f)));
                for (var i = 0; i < 50; i++) { Stand(-0.10f, Mathf.Lerp(0f, 0.65f, Ease(i / 50f)), 1.60f); Face(world.LisaMouth + Vector3.up * 0.07f, 0.12f); Next(26f); }
                // To the eyes, above; then to the mouth; then to the eyes again.
                for (var i = 0; i < 80; i++) { Face(world.LisaMouth + new Vector3(0.10f, 0.20f, 0f), 0.10f); Next(26f); }
                var glad = world.Smile;
                for (var i = 0; i < 110; i++) { Face(world.LisaMouth, 0.10f); Next(26f); }
                var sober = world.Smile;
                for (var i = 0; i < 120; i++) { Face(world.LisaMouth + new Vector3(0.10f, 0.20f, 0f), 0.10f); Next(26f); }
                Say(glad > 0.9f && sober < 0.1f && world.Smile > 0.9f, "her smile goes when it is looked at and comes back: " + glad.ToString("0.00") + ", " + sober.ToString("0.00") + ", " + world.Smile.ToString("0.00"));
            }
            if (film == "meet" || film == "behind")
            {
                // Round her as a visitor goes: up to her, to her right, across to her left and back. Or on past the benches.
                var path = film == "meet"
                    ? new[] { new Vector3(0f, 1.62f, -0.4f), new Vector3(-0.05f, 1.60f, 0.75f), new Vector3(-0.80f, 1.60f, 1.05f), new Vector3(-1.20f, 1.60f, 1.66f), new Vector3(-0.80f, 1.60f, 1.05f), new Vector3(0f, 1.60f, 0.80f), new Vector3(0.80f, 1.60f, 1.05f), new Vector3(1.20f, 1.60f, 1.66f), new Vector3(0.80f, 1.60f, 1.05f), new Vector3(0f, 1.62f, 0.55f), new Vector3(0f, 1.62f, 0.55f) }
                    : new[] { new Vector3(1.10f, 1.60f, 1.40f), new Vector3(1.25f, 1.60f, 1.78f), new Vector3(1.30f, 1.60f, 2.10f), new Vector3(1.20f, 1.60f, 2.50f), new Vector3(0.80f, 1.60f, 2.90f), new Vector3(0f, 1.60f, 3.00f), new Vector3(-0.80f, 1.60f, 2.80f), new Vector3(-1.25f, 1.60f, 2.30f), new Vector3(-1.25f, 1.60f, 1.78f), new Vector3(-1.10f, 1.60f, 1.40f) };
                const int Leg = 75;
                Vector3 Place(float t) => ArtMesh.Through(path, t);
                Vector3 Eyes() => world.LisaMouth + Vector3.up * 0.06f;
                void To(Vector3 at) => Stand(at.x, at.z, at.y);
                To(Place(0f));
                Face(Eyes(), 0f);
                for (var i = 0; i < 60; i++) { ctx.deltaTime = 1f / 30f; place.Tick(ctx); }
                for (var i = 0; i < Leg * (path.Length - 1); i++) { To(Place(i / (float)Leg)); Face(Eyes(), 0.2f); Next(Mathf.Lerp(46f, 40f, Ease(i / 120f))); }
                return;
            }
            if (film == "around")
            {
                // All the way round her at arm's length and a half, so that every side of her is seen.
                Vector3 mid = new Vector3(-0.06f, 1.24f, 1.97f);
                for (var i = -60; i < 540; i++)
                {
                    float a = Mathf.Max(i, 0) / 540f * 6.28318f;
                    Stand(mid.x - 1.62f * Mathf.Sin(a), mid.z - 1.62f * Mathf.Cos(a), 1.58f);
                    Face(mid, i == -60 ? 0f : 1f);
                    if (i < 0) { ctx.deltaTime = 1f / 30f; place.Tick(ctx); }
                    else Next(50f);
                }
                return;
            }
            if (film == "valley")
            {
                // From the arches down his road, the land going over from his paint into itself.
                for (var i = 0; i < 600; i++)
                {
                    var t = i / 599f * 6.2f;
                    var at = ArtMesh.Through(System.Linq.Enumerable.ToArray(MonaLisa.Way), t);
                    Stand(at.x, at.z, 1.62f);
                    var to = ArtMesh.Through(System.Linq.Enumerable.ToArray(MonaLisa.Way), t + 1.2f);
                    Face(new Vector3(to.x + 6f, world.Ground(to.x, to.z) + 1.2f, to.z + 30f), i == 0 ? 0f : 0.05f);
                    Next(76f);
                }
                return;
            }
            if (film == null || film == "leonardo")
            {
                Stand(0.55f, -0.75f, 1.62f);
                Face(world.MasterHead.position + new Vector3(0.1f, -0.25f, 0.4f), 0f);
                // Until he is at the panel and has forgotten anyone who came by.
                for (var i = 0; i < 2400 && (i < 760 || world.MasterMet > 0f || (world.BrushTip - data.At("painting")).magnitude > 0.24f); i++) { ctx.deltaTime = 1f / 30f; place.Tick(ctx); }
                Say((world.BrushTip - data.At("painting")).magnitude < 0.24f, "his brush is at the panel: " + (world.BrushTip - data.At("painting")).magnitude.ToString("0.00") + " m from its middle");
                for (var i = 0; i < 80; i++) { Face(Vector3.Lerp(world.BrushTip, world.MasterHead.position, 0.4f), 0.08f); Next(60f); }
                var before = world.MasterMet;
                for (var i = 0; i < 60; i++) { Hand(Vector3.Lerp(Rest(), world.MasterShoulder + new Vector3(0f, 0.05f, -0.02f), Ease(i / 26f)), Vector3.forward, Vector3.up); Face(world.MasterHead.position + Vector3.down * 0.05f, 0.1f); Next(60f); }
                Say(before < 0.1f && world.MasterMet > 0.8f, "Leonardo turns at a hand on his shoulder: " + before.ToString("0.00") + " to " + world.MasterMet.ToString("0.00"));
                Away();
                for (var i = 0; i < 90; i++) { Face(world.MasterHead.position + Vector3.down * 0.05f, 0.1f); Next(50f); }
            }
            if (film == null || film == "lute")
            {
                Stand(1.95f, 1.30f, 1.36f);
                Face(world.Lute.position + Vector3.up * 0.10f, 0f);
                for (var i = 0; i < 90; i++) Next(66f);
                Say(world.MusicWanted > 0.5f, "he plays when nobody touches his strings");
                var had = world.Plucked;
                for (var n = 0; n < 3; n++)
                    for (var i = 0; i < 46; i++)
                    {
                        Vector3 top = world.String(-3), low = world.String(8), out_ = world.Lute.forward * 0.03f, down = world.Lute.up * -0.02f;
                        var t = Ease((i - 8) / 34f);
                        var at = Vector3.Lerp(n % 2 == 0 ? top : low, n % 2 == 0 ? low : top, t) + out_ + down;
                        Hand(n == 0 ? Vector3.Lerp(Rest(), at, Ease(i / 8f)) : at, -world.Lute.forward, world.Lute.up);
                        Face(world.Lute.position + Vector3.up * 0.10f, 0.08f);
                        Next(66f);
                    }
                Say(world.Plucked - had >= 15 && world.MusicWanted < 0.5f, "three strokes over the strings sound " + (world.Plucked - had) + " times, and he stops to listen");
                Away();
                for (var i = 0; i < 200; i++) { Face(i < 100 ? world.Lute.position + Vector3.up * 0.42f : world.Lute.position + Vector3.up * 0.10f, 0.08f); Next(66f); }
                Say(world.MusicWanted > 0.5f, "and plays on");
            }
            if (film == null || film == "dog")
            {
                Stand(-2.5f, 0.2f, 1.62f);
                Face(world.Dog, 0f);
                for (var i = 0; i < 40; i++) Next();
                var stood = (world.Dog - ArtWalk.Feet(ctx)).magnitude;
                Vector3 Low() => head.position + new Vector3(0.18f, -0.42f, 0.48f);
                for (var i = 0; i < 130; i++) { Stand(-2.5f, 0.2f, Mathf.Lerp(1.62f, 0.85f, Ease(i / 40f))); Hand(Vector3.Lerp(Rest(), Low(), Ease(i / 40f)), Vector3.forward, Vector3.up); Face(world.Dog + Vector3.up * 0.2f, 0.10f); Next(); }
                var came = (world.Dog - ArtWalk.Feet(ctx)).magnitude;
                Say(stood > 1.2f && came < 0.85f, "the dog comes to an open hand: from " + stood.ToString("0.00") + " to " + came.ToString("0.00") + " m");
                var back = world.DogBack;
                var most = 0f;
                for (var i = 0; i < 230; i++)
                {
                    Vector3 a = back.on.TransformPoint(back.from), b = back.on.TransformPoint(back.to);
                    var on = Vector3.Lerp(b, a, Mathf.PingPong(i / 24f, 1f)) + Vector3.up * 0.11f;
                    Hand(Vector3.Lerp(ctx.right.position, on, 0.35f), Vector3.ProjectOnPlane(on - head.position, Vector3.up).normalized, Vector3.up);
                    Face(world.Dog + Vector3.up * 0.2f, 0.10f);
                    Next(64f);
                    most = Mathf.Max(most, world.DogRolled);
                }
                Say(most > 0.9f, "petted a while, it rolls over: " + most.ToString("0.00"));
                Away();
                for (var i = 0; i < 90; i++) { Face(world.Dog + Vector3.up * 0.2f, 0.10f); Next(64f); }
                if (film == null) { Stand(1.75f, -2.0f, 1.62f); Face(new Vector3(3f, 1f, -2f), 0f); for (var i = 0; i < 900; i++) Next(); Say((world.Dog - new Vector3(-1.45f, 0f, 1.72f)).magnitude < 0.25f, "and goes back to its place by her chair: " + world.Dog); }
            }
            if (film == null || film == "ducks")
            {
                var bank = MonaLisa.Bank;
                Stand(bank.x, bank.z, 1.62f);
                Face(world.DuckAt(0), 0f);
                for (var i = 0; i < 60; i++) { Face(world.DuckAt(2), 0.05f); Next(80f); }
                var best = 9f;
                for (var i = 0; i < 700 && (film == null ? best > 0.45f : i < 420); i++)
                {
                    Stand(bank.x, bank.z, Mathf.Lerp(1.62f, 0.95f, Ease(i / 40f)));
                    var over = new Vector3(bank.x + 0.78f, world.DuckAt(0).y + 0.28f, bank.z + 0.05f);
                    Hand(Vector3.Lerp(Rest(), over, Ease(i / 40f)), Vector3.right, Vector3.up);
                    var near = 0;
                    for (var k = 1; k < 6; k++) if ((world.DuckAt(k) - over).magnitude < (world.DuckAt(near) - over).magnitude) near = k;
                    best = Mathf.Min(best, (world.DuckAt(near) - over).magnitude);
                    Face(Vector3.Lerp(world.DuckAt(near), over, 0.4f), 0.06f);
                    Next(72f);
                }
                Say(best < 0.6f, "a duck comes to a hand held out over the water: to " + best.ToString("0.00") + " m");
                Away();
                for (var i = 0; i < 6; i++) Say(world.DuckAt(i).y > world.Ground(world.DuckAt(i).x, world.DuckAt(i).z) + 0.05f, "duck " + i + " swims and does not walk");
            }
            if (film == "walk")
            {
                var line = new List<Vector2> { new Vector2(-1.2f, -1.2f), new Vector2(-3.0f, -0.6f), new Vector2(-4.2f, 0.3f) };
                foreach (var p in MonaLisa.Way) line.Add(new Vector2(p.x, p.z));
                Vector2 On(float m) { for (var i = 1; i < line.Count; i++) { var l = (line[i] - line[i - 1]).magnitude; if (m <= l) return Vector2.Lerp(line[i - 1], line[i], m / Mathf.Max(l, 0.01f)); m -= l; } return line[line.Count - 1]; }
                // Three stretches: out of the loggia, past the rocks, and over the bridge.
                foreach (var (from, to) in new[] { (0f, 22f), (112f, 146f), (318f, 352f) })
                    for (var i = 0; i < 210; i++)
                    {
                        float m = Mathf.Lerp(from, to, i / 209f);
                        Vector2 p = Vector2.zero, q = Vector2.zero;
                        for (var k = -5; k <= 5; k++) { p += On(Mathf.Max(0f, m + k * 0.3f)) / 11f; q += On(m + 8f + k * 0.5f) / 11f; }
                        Stand(p.x, p.y, 1.62f);
                        Face(new Vector3(q.x, world.Ground(q.x, q.y) + 1.6f, q.y), i == 0 ? 0f : 0.05f);
                        Next(84f);
                    }
            }
            Physics.simulationMode = SimulationMode.FixedUpdate;
        }

        static void Ridge(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            var world = (FirstLandscape)place.World;
            void Take(string name, string from, float yaw, float up, int w = 1600, int h = 1200, float wide = 95f)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 6; i++) place.Tick(ctx);
                ctx.deltaTime = 0f;
                Shot(camera, folder, id + "-" + name, w, h, wide);
            }
            void From(string name, Vector3 at, Vector3 to, float wide = 60f)
            {
                ctx.rig.position = new Vector3(at.x, at.y - 0.8f, at.z);
                head.position = at;
                head.LookAt(to);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 40; i++) { place.Tick(ctx); head.position = at; }
                ctx.deltaTime = 0f;
                Shot(camera, folder, id + "-" + name, 1400, 1200, wide);
            }
            if (!string.IsNullOrEmpty(given.film))
            {
                RidgeTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            var dt = ctx.deltaTime;
            Take("as-drawn", "brink", 0f, -13f, 1900, 1290, 46f);
            Take("ink-brink", "brink", 0f, -4f);
            Take("ink-pool", "pool", 55f, 6f);
            world.Show(75f);
            Take("coming", "brink", 0f, -10f, 1900, 1290, 60f);
            world.Show(3600f);
            Take("as-colored", "brink", 0f, -13f, 1900, 1290, 46f);
            Take("brink", "brink", 0f, -4f);
            Take("left", "brink", 290f, -2f);
            Take("back", "brink", 180f, 4f);
            Take("way", "way", 330f, -8f);
            Take("pool", "pool", 55f, 6f);
            Take("pool-out", "pool", 300f, 4f);
            Take("behind", "behind", 180f, 2f);
            Take("cave", "behind", 20f, 8f);
            Take("brow", "brow", 300f, -14f);
            From("above", new Vector3(-20f, 34f, -34f), new Vector3(4f, -14f, 50f), 70f);
            From("leonardo", world.YouthHead.position + new Vector3(1.25f, 0.05f, 1.0f), world.YouthHead.position + Vector3.down * 0.35f, 60f);
            From("leonardo-face", world.YouthHead.position + new Vector3(0.18f, -0.02f, 0.66f), world.YouthHead.position + Vector3.up * 0.03f, 38f);
            From("leonardo-side", world.YouthHead.position + new Vector3(0.64f, -0.02f, 0.20f), world.YouthHead.position + Vector3.up * 0.03f, 40f);
            From("sheet", world.YouthHead.position + new Vector3(0.35f, 0.18f, -0.10f), FirstLandscape.Seat + new Vector3(0.06f, 0.66f, 0.42f), 50f);
            From("horse", FirstLandscape.HorseAt + new Vector3(-2.6f, 1.7f, 2.2f), FirstLandscape.HorseAt + Vector3.up * 1.0f, 62f);
            ctx.deltaTime = dt;
            if (given.still) return;
            RidgeLived(place, data, ctx);
            RidgeTouched(place, data, ctx, camera, folder, null);
        }

        static void RidgeLived(ArtPlace place, ArtScene data, ArtContext ctx)
        {
            var world = (FirstLandscape)place.World;
            var head = ctx.head;
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            const float Cell = 0.2f;
            var seen = new HashSet<(int, int)>();
            var next = new Queue<(int, int)>();
            seen.Add((0, 0));
            next.Enqueue((0, 0));
            var drop = 0f;
            var steep = Vector3.zero;
            while (next.Count > 0 && seen.Count < 400000)
            {
                var (x, z) = next.Dequeue();
                foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = x + d.Item1, b = z + d.Item2;
                    if (seen.Contains((a, b)) || !world.Open(a * Cell, b * Cell)) continue;
                    var step = Mathf.Abs(world.Ground(a * Cell, b * Cell) - world.Ground(x * Cell, z * Cell));
                    if (step > 0.45f) continue;
                    if (step > drop) { drop = step; steep = new Vector3(a * Cell, world.Ground(a * Cell, b * Cell), b * Cell); }
                    seen.Add((a, b));
                    next.Enqueue((a, b));
                }
            }
            foreach (var at in data.viewpoints)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Go(at, ctx);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 3; i++) place.Tick(ctx);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.05f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
                // Above the fall one comes only by the list of places, and there is room to walk there too.
                if (at.id != "brow") Say(seen.Contains((Mathf.RoundToInt(at.position[0] / Cell), Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
                else { var room = 0; for (var x = -40; x <= 40; x++) for (var z = -40; z <= 40; z++) if (world.Open(feet.x + x * Cell, feet.z + z * Cell) && Mathf.Abs(world.Ground(feet.x + x * Cell, feet.z + z * Cell) - feet.y) < 4f) room++; Say(room * Cell * Cell > 60f, "above the fall there are " + (int)(room * Cell * Cell) + " square meters close by to walk"); }
            }
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters to walk; the steepest step is " + drop.ToString("0.00") + " m in 0.2 at " + steep);
        }

        /// The writing and the water, Leonardo, the horse, the kite, a dragonfly, a stone in the pool and an arm in the fall. Or a film of it.
        static void RidgeTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (FirstLandscape)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            var frame = 0;
            Physics.simulationMode = SimulationMode.Script;
            ctx.play = (clip, at, loud, pitch, near) => { if (film != null) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 78f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                Physics.Simulate(1f / 30f);
                if (film != null) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide, false);
                frame++;
            }
            void Hand(Vector3 at, Vector3 ahead, Vector3 up, float grip = 0f)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead, up), grip = grip, velocity = ctx.right.tracked ? (at - ctx.right.position) * 30f : Vector3.zero };
                glove.Lay(at, ahead, up);
            }
            void Away() { ctx.right = ctx.left = default; glove.Lay(Vector3.down * 90f, Vector3.forward, Vector3.up); }
            void Stand(float x, float z, float tall)
            {
                ctx.rig.SetPositionAndRotation(new Vector3(x, world.Ground(x, z), z), Quaternion.identity);
                head.localPosition = new Vector3(0f, tall, 0f);
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            Vector3 Rest() => head.position + head.right * 0.22f + Vector3.down * 0.38f + head.forward * 0.32f;
            float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
            var fall = new Vector3(9f, -11.6f, 62.6f);
            Away();
            if (film == null || film == "color")
            {
                world.Show(0f);
                Stand(0f, 0f, 1.62f);
                var words = head.position + Quaternion.Euler(-8f, -22.8f, 0f) * Vector3.forward * 300f;
                Face(words + new Vector3(60f, -20f, 0f), 0f);
                for (var i = 0; i < 30; i++) { Face(words, 0.06f); Next(66f); }
                for (var i = 0; i < 160; i++) { Face(words, 0.08f); Next(66f); }
                Say(world.Turned < -0.9f, "the writing turns to be read: " + world.Turned.ToString("0.00"));
                // The eyes have to have been elsewhere since Show: a glance at the words was that.
                var n = 0;
                for (; n < 240 && world.Colored <= 0f; n++) { Face(fall, 0.07f); Next(66f); }
                Say(world.Colored > 0f, "a look at the water starts the color, in " + (n / 30f).ToString("0.0") + " s");
                for (n = 0; n < 700 && world.Colored < 3600f; n++) { Face(fall + new Vector3(-6f, 5f, 0f) * Ease(n / 150f), 0.05f); Next(66f); }
                Say(world.Colored >= 3600f, "and it reaches the mountains in " + (n / 30f).ToString("0.0") + " s");
                for (var i = 0; i < 40; i++) Next(66f);
            }
            world.Show(3600f);
            if (film == "walk")
            {
                var way = new[] { new Vector2(0.4f, 0f), new Vector2(0.8f, 3f) };
                var line = new List<Vector2>(way);
                foreach (var p in FirstLandscape.Way) line.Add(new Vector2(p.x, p.z));
                var total = 0f;
                for (var i = 1; i < line.Count; i++) total += (line[i] - line[i - 1]).magnitude;
                Vector2 On(float m) { for (var i = 1; i < line.Count; i++) { var l = (line[i] - line[i - 1]).magnitude; if (m <= l) return Vector2.Lerp(line[i - 1], line[i], m / Mathf.Max(l, 0.01f)); m -= l; } return line[line.Count - 1]; }
                const int Long = 540;
                for (var i = 0; i < Long; i++)
                {
                    float m = total * i / (Long - 1f);
                    Vector2 p = Vector2.zero, q = Vector2.zero;
                    for (var k = -5; k <= 5; k++) { p += On(Mathf.Clamp(m + k * 0.4f, 0f, total)) / 11f; q += On(Mathf.Clamp(m + 6f + k * 0.5f, 0f, total)) / 11f; }
                    Stand(p.x, p.y, 1.62f);
                    var to = new Vector3(q.x, world.Ground(q.x, q.y) + 1.5f, q.y);
                    if (m < total - 5f) Face(Vector3.Lerp(to, fall, 0.45f), i == 0 ? 0f : 0.06f); else Face(new Vector3(9f, -17.6f, 60f), 0.05f);
                    Next(84f);
                }
                for (var i = 0; i < 60; i++) { Face(new Vector3(9f, -17.6f, 55f), 0.05f); Next(84f); }
            }
            if (film == null || film == "leonardo")
            {
                var seat = FirstLandscape.Seat;
                Stand(seat.x + 1.05f, seat.z + 0.75f, 1.45f);
                Face(world.YouthHead.position + Vector3.down * 0.25f, 0f);
                for (var i = 0; i < 400 && (i < 10 || world.YouthMet > 0f); i++) { ctx.deltaTime = 1f / 30f; place.Tick(ctx); }
                for (var i = 0; i < 40; i++) Next(60f);
                var before = world.YouthMet;
                for (var i = 0; i < 60; i++) { Hand(Vector3.Lerp(Rest(), world.YouthShoulder + new Vector3(0.02f, 0.05f, 0f), Ease(i / 26f)), Vector3.left, Vector3.up); Face(world.YouthHead.position + Vector3.down * 0.05f, 0.1f); Next(60f); }
                Say(before < 0.1f && world.YouthMet > 0.8f, "Leonardo looks up at a hand on his shoulder: " + before.ToString("0.00") + " to " + world.YouthMet.ToString("0.00"));
                Away();
                for (var i = 0; i < 80; i++) { Face(world.YouthHead.position + Vector3.down * 0.08f, 0.1f); Next(60f); }
            }
            if (film == null || film == "horse")
            {
                Vector3 A() => world.Horse.neck.on.TransformPoint(world.Horse.neck.from);
                Vector3 Z() => world.Horse.neck.on.TransformPoint(world.Horse.neck.to);
                var at = FirstLandscape.HorseAt;
                Stand(at.x - 1.35f, at.z + 1.25f, 1.62f);
                Face(at + Vector3.up * 1.35f, 0f);
                for (var i = 0; i < 20; i++) Next(74f);
                for (var i = 0; i < 170; i++)
                {
                    var on = Vector3.Lerp(A(), Z(), 0.25f + 0.5f * Mathf.PingPong(i / 28f, 1f));
                    var side = Vector3.ProjectOnPlane(head.position - on, Z() - A()).normalized;
                    Hand(Vector3.Lerp(Rest(), on + side * 0.17f, Ease(i / 26f)), (on - head.position).normalized, Vector3.up);
                    Face(on, 0.08f);
                    Next(74f);
                }
                Say(world.Horse.calm > 0.5f, "the horse likes it: " + world.Horse.calm.ToString("0.00"));
                Away();
                for (var i = 0; i < 20; i++) Next(74f);
            }
            if (film == null || film == "kite")
            {
                Stand(0.4f, 0.8f, 1.62f);
                Face(world.KiteAt, 0f);
                for (var i = 0; i < 25; i++) { Face(world.KiteAt, 0.15f); Next(80f); }
                var up = head.position + new Vector3(0.24f, 0.30f, 0.55f);
                var n = 0;
                for (; n < 600 && !world.KitePerched; n++) { Hand(Vector3.Lerp(Rest(), up, Ease(n / 25f)), Vector3.up, Vector3.back); Face(world.KiteAt, 0.12f); Next(80f); }
                Say(world.KitePerched, "the kite comes to a raised hand in " + (n / 30f).ToString("0.0") + " s");
                for (var i = 0; i < 100; i++) { Hand(Vector3.Lerp(up, head.position + new Vector3(0.20f, -0.08f, 0.52f), Ease(i / 40f)), Vector3.up, Vector3.back); Face(world.KiteHead.position, 0.10f); Next(62f); }
                Say(world.KitePerched, "and sits while the hand comes down");
                for (var i = 0; i < 14; i++) { Hand(ctx.right.position + Vector3.down * 0.07f + Vector3.back * 0.02f, Vector3.up, Vector3.back); Next(62f); }
                Away();
                for (var i = 0; i < 80; i++) { Face(world.KiteAt, 0.10f); Next(74f); }
                Say((world.KiteAt - head.position).magnitude > 4f, "and flies off when the hand drops: " + (world.KiteAt - head.position).magnitude.ToString("0.0") + " m");
            }
            if (film == null || film == "stone")
            {
                Stand(-2.0f, 48.9f, 1.62f);
                var stone = world.Pebble(0);
                Face(stone.Position, 0f);
                var lies = stone.Position;
                Stand(-2.0f, 48.9f, 0.95f);
                for (var i = 0; i < 26; i++) { Hand(Vector3.Lerp(Rest(), lies + Vector3.up * 0.01f, Ease(i / 20f)), new Vector3(0f, -0.8f, 0.5f).normalized, Vector3.up, i > 22 ? 1f : 0f); Next(); }
                Say(stone.Held, "a stone is in the hand");
                var into = new Vector3(5.5f, FirstLandscape.PoolHeight, 52f);
                var at = ctx.right.position;
                for (var i = 0; i < 36; i++) { Stand(-2.0f, 48.9f, Mathf.Lerp(0.95f, 1.62f, Ease(i / 26f))); Hand(Vector3.Lerp(at, head.position + new Vector3(-0.05f, 0.02f, 0.10f), Ease(i / 30f)), Vector3.forward, Vector3.up, 1f); Face(into, 0.10f); Next(); }
                var had = world.Ringed;
                at = ctx.right.position;
                var throw_ = (into - at).normalized;
                for (var i = 0; i < 6; i++) { Hand(at + (throw_ * 0.9f + Vector3.up * 0.42f) * (0.034f * (i + 1) * (1f + i * 0.35f)), Vector3.forward, Vector3.up, i < 5 ? 1f : 0f); Next(); }
                Away();
                for (var i = 0; i < 120; i++) { Face(into, 0.08f); Next(); }
                Say(world.Ringed > had, "it falls into the pool and makes rings: " + stone.Position);
                if (film == null) { for (var i = 0; i < 480; i++) Next(); Say((stone.Position - lies).magnitude < 0.4f, "and another lies there again"); }
            }
            if (film == null || film == "fall")
            {
                Stand(8.6f, 65.6f, 1.6f);
                Say(world.Open(8.6f, 65.6f), "there is a place to stand behind the water");
                Face(new Vector3(8.8f, head.position.y - 0.1f, 62f), 0f);
                for (var i = 0; i < 20; i++) Next(80f);
                Stand(8.6f, 64.3f, 1.6f);
                Face(new Vector3(8.8f, head.position.y - 0.1f, 61f), 0f);
                for (var i = 0; i < 100; i++) { Hand(Vector3.Lerp(Rest(), new Vector3(8.75f + 0.35f * Mathf.Sin(i * 0.05f), head.position.y - 0.12f, 62.75f + 0.75f * (1f - Ease(i / 30f))), Ease(i / 26f)), Vector3.back, Vector3.up); Next(80f); }
                Say(world.Parted > 0.8f, "the falling water parts around a hand");
                Away();
                for (var i = 0; i < 30; i++) Next(80f);
                Say(world.Parted < 0.1f, "and closes again");
            }
            if (film == null || film == "dragonfly")
            {
                Stand(-1.4f, 50.2f, 1.3f);
                Face(world.DragonflyAt(0), 0f);
                var rested = false;
                var n = 0;
                for (; n < 900 && !rested; n++)
                {
                    var near = 0;
                    for (var k = 1; k < 4; k++) if ((world.DragonflyAt(k) - head.position).magnitude < (world.DragonflyAt(near) - head.position).magnitude) near = k;
                    var out_ = head.position + new Vector3(0.55f, -0.28f, 0.35f);
                    Hand(Vector3.Lerp(Rest(), out_, Ease(n / 26f)), new Vector3(0.8f, 0f, 0.6f), Vector3.up);
                    Face(out_, 0.08f);
                    Next(66f);
                    for (var k = 0; k < 4; k++) rested |= world.DragonflyRests(k) && (world.DragonflyAt(k) - ctx.right.position).magnitude < 0.09f;
                }
                Say(rested, "a dragonfly sits down on a hand after " + (n / 30f).ToString("0.0") + " s");
                for (var i = 0; i < 60; i++) { Hand(ctx.right.position, new Vector3(0.8f, 0f, 0.6f), Vector3.up); Next(50f); }
                Away();
            }
            Physics.simulationMode = SimulationMode.FixedUpdate;
        }

        static void Gaslight(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            var world = (NightCafe)place.World;
            void Take(string name, string from, float yaw, float up, int w = 1600, int h = 1200, float wide = 95f)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
                place.Tick(ctx);
                Shot(camera, folder, id + "-" + name, w, h, wide);
            }
            void From(string name, Vector3 at, Vector3 to, float wide = 60f)
            {
                place.Tick(ctx);
                head.position = at;
                head.LookAt(to);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 60; i++) place.Tick(ctx);
                ctx.deltaTime = 0f;
                Shot(camera, folder, id + "-" + name, 1400, 1200, wide);
            }
            if (!string.IsNullOrEmpty(given.film))
            {
                GaslightTouched(place, data, ctx, camera, folder, given.film);
                return;
            }
            var dt = ctx.deltaTime;
            ctx.deltaTime = 1f / 30f;
            for (var i = 0; i < 60; i++) place.Tick(ctx);
            ctx.deltaTime = 0f;
            Take("as-painted", "easel", 25.5f, -13f, 1600, 1263, 76f);
            Take("front", "easel", 180f, -4f);
            Take("left", "easel", 320f, -8f);
            Take("overhead", "easel", 25f, 60f);
            Take("play", "billiard", 348f, -25f);
            Take("bar", "bar", 20f, -4f);
            Take("corner", "corner", 290f, -20f);
            Take("back", "back-room", 180f, -4f);
            Take("outside", "square", 0f, 6f);
            Take("across", "square", 200f, 8f);
            From("host", new Vector3(2.35f, 1.6f, 3.0f), new Vector3(3.02f, 1.35f, 5.05f), 55f);
            From("couple", new Vector3(1.1f, 1.45f, 5.6f), new Vector3(-0.2f, 1.0f, 6.5f), 60f);
            From("right", new Vector3(2.9f, 1.6f, 1.2f), new Vector3(3.8f, 0.9f, 3.0f), 75f);
            From("lamp", new Vector3(2.3f, 1.6f, 4.9f), new Vector3(3.05f, 2.2f, 6.05f), 70f);
            From("balls", new Vector3(2.1f, 1.35f, 2.0f), new Vector3(1.8f, 0.83f, 2.8f), 50f);
            From("mouse", world.Mouse + new Vector3(0.45f, 0.20f, -0.12f), world.Mouse + Vector3.up * 0.03f, 26f);
            ctx.deltaTime = dt;
            if (given.still) return;
            GaslightLived(place, data, ctx);
            GaslightTouched(place, data, ctx, camera, folder, null);
        }

        static void GaslightLived(ArtPlace place, ArtScene data, ArtContext ctx)
        {
            var world = (NightCafe)place.World;
            var head = ctx.head;
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            const float Cell = 0.1f;
            var seen = new HashSet<Vector2Int>();
            var next = new Queue<Vector2Int>();
            seen.Add(Vector2Int.zero);
            next.Enqueue(Vector2Int.zero);
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                    if (world.Open((c + d).x * Cell, (c + d).y * Cell) && seen.Add(c + d)) next.Enqueue(c + d);
            }
            foreach (var at in data.viewpoints)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Go(at, ctx);
                For(0.1f);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z), "feet on open ground at " + at.id + ": " + feet);
                Say(seen.Contains(new Vector2Int(Mathf.RoundToInt(at.position[0] / Cell), Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
            }
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters to walk, " + world.People + " people");
            // Nothing the balls do may take them off the cloth, and all of it comes to rest.
            var off = 0;
            var restless = 0;
            for (var k = 0; k < 40; k++)
            {
                world.Shoot(k % 3, Quaternion.Euler(0f, k * 73f, 0f) * Vector3.forward, 1f + k % 4);
                for (var t = 0; t < 45; t++)
                {
                    For(1f / 31f);
                    for (var i = 0; i < 3; i++) if (!NightCafe.OnTable(world.Ball(i))) off++;
                }
            }
            For(14f);
            for (var i = 0; i < 3; i++) if (world.BallSpeed(i) > 0f) restless++;
            Say(off == 0 && restless == 0, "forty strokes: " + off + " times off the cloth, " + restless + " still rolling");
            world.Rack();
        }

        /// The cue and the balls, the landlord, a sleeper, a lamp and the mouse. Or a film of it.
        static void GaslightTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (NightCafe)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            var frame = 0;
            var rolling = true;
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            ctx.play = (clip, at, loud, pitch, near) => { if (film != null && rolling) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 78f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                Physics.Simulate(1f / 30f);
                if (film != null && rolling) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide);
                if (rolling) frame++;
            }
            void Hand(Vector3 at, Vector3 ahead, Vector3 up, float grip = 0f)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead, up), grip = grip, velocity = (at - ctx.right.position) * 30f };
                glove.Lay(at, ahead, up);
            }
            void Away() { ctx.right = default; glove.Lay(Vector3.down * 9f, Vector3.forward, Vector3.up); }
            void Stand(Vector3 feet, float tall)
            {
                ctx.rig.SetPositionAndRotation(new Vector3(feet.x, world.Ground(feet.x, feet.z), feet.z), Quaternion.identity);
                head.localPosition = new Vector3(0f, tall, 0f);
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            Away();
            if (film == "room")
            {
                // From where he stood, slowly across the room.
                for (var i = 0; i < 150; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, i / 149f);
                    Stand(Vector3.Lerp(new Vector3(-0.05f, 0f, -0.4f), new Vector3(0.55f, 0f, 1.3f), k), 1.6f);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(12f, 6f, k), Mathf.Lerp(25f, 33f, k), 0f);
                    Next(84f);
                }
            }
            if (film == null || film == "play")
            {
                // Which way to send the first ball so that it touches both others, tried out beforehand.
                rolling = false;
                float best = 999f, most = 0f, run = 0f;
                for (var a = 0f; a < 180f; a += 1f)
                {
                    world.Rack();
                    var c0 = world.Caroms;
                    world.Shoot(0, Quaternion.Euler(0f, a, 0f) * Vector3.forward, 1.9f);
                    for (var t = 0; t < 110 && world.Caroms == c0; t++) { ctx.deltaTime = 1f / 30f; place.Tick(ctx); }
                    run = world.Caroms > c0 ? run + 1f : 0f;
                    if (run > most) { most = run; best = a - (run - 1f) * 0.5f; }
                }
                Say(best < 900f, "a stroke at " + best + " degrees touches both others, with " + most + " degrees to spare");
                world.Rack();
                Stand(new Vector3(0.62f, 0f, 1.45f), 1.6f);
                Face(world.Cue.Position, 0f);
                for (var i = 0; i < 30; i++) Next();
                rolling = true;
                for (var i = 0; i < 15; i++) Next();
                var butt = world.Cue.body.worldCenterOfMass;
                for (var i = 0; i < 34; i++) { Hand(Vector3.Lerp(head.position + new Vector3(0.2f, -0.5f, 0.3f), butt + Vector3.up * 0.03f, Mathf.SmoothStep(0f, 1f, i / 26f)), Vector3.ProjectOnPlane(butt - head.position, Vector3.up).normalized, Vector3.up, i > 30 ? 1f : 0f); Face(Vector3.Lerp(butt, world.Ball(0), 0.4f), 0.06f); Next(); }
                Say(world.Cue.Held, "the cue is in the hand");
                var flat = Quaternion.Euler(0f, best, 0f) * Vector3.forward;
                var down = Quaternion.AngleAxis(7f, Vector3.Cross(Vector3.up, flat)) * flat;
                const float Length = 1.22f;
                var ball = world.Ball(0);
                Vector3 For(float back) => ball - down * (0.031f + back + Length);
                var from = ctx.right.position;
                var turn = ctx.right.rotation;
                for (var i = 1; i <= 40; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, i / 34f);
                    var q = Quaternion.Slerp(turn, Quaternion.LookRotation(down), k);
                    // Up and over, so that the stick does not sweep the cloth.
                    Hand(Vector3.Lerp(from, For(0.10f), k) + Vector3.up * (0.30f * Mathf.Sin(k * Mathf.PI)), q * Vector3.forward, Vector3.up, 1f);
                    Face(ball, 0.08f);
                    Next();
                }
                var c1 = world.Caroms;
                Debug.Log("LUCID art life: ok before the stroke the tip is " + (world.Tip - ball).ToString("0.000") + " from the ball, which has moved " + (world.Ball(0) - ball).magnitude.ToString("0.000") + "; the aim is " + flat.ToString("0.00"));
                for (var i = 0; i < 26; i++) { Hand(For(0.10f + 0.05f * Mathf.Sin(i * 0.45f)), down, Vector3.up, 1f); Next(); }
                var hit = 0f;
                for (var i = 0; i <= 6; i++) { Hand(For(Mathf.Lerp(0.18f, -0.073f, i / 6f)), down, Vector3.up, 1f); Next(); hit = Mathf.Max(hit, world.BallSpeed(0)); }
                Say(hit > 0.5f, "the cue sends the ball off at " + hit.ToString("0.0") + " m a second");
                for (var i = 0; i < 100; i++) { Hand(For(Mathf.Lerp(-0.073f, 0.35f, Mathf.SmoothStep(0f, 1f, i / 30f))) + Vector3.up * 0.25f * Mathf.SmoothStep(0f, 1f, i / 30f), down, Vector3.up, 1f); Face(i < 55 ? world.Ball(0) : new Vector3(3.02f, 1.45f, 5.05f), 0.05f); Next(); }
                Say(world.Caroms == c1 + 1, "and it is a point");
                Say(world.HostSees > 0.5f, "which the landlord has seen: " + world.HostSees.ToString("0.00"));
                if (film == null) Shot(camera, folder, data.id + "-point", 1600, 1200, 78f);
                Hand(ctx.right.position, down, Vector3.up, 0f);
                Next();
                Away();
            }
            if (film == null || film == "people")
            {
                // A lamp turned down and up again.
                var lamp = world.LampAt(1);
                Stand(new Vector3(2.45f, 0f, 5.75f), 1.62f);
                Face(lamp, 0f);
                for (var i = 0; i < 20; i++) Next(84f);
                for (var turnTo = 0; turnTo < 2; turnTo++)
                {
                    for (var i = 0; i < 70; i++)
                    {
                        var k = i < 26 ? Mathf.SmoothStep(0f, 1f, i / 22f) : 1f - Mathf.SmoothStep(0f, 1f, (i - 26) / 14f);
                        Hand(Vector3.Lerp(head.position + new Vector3(0.25f, -0.45f, 0.35f), lamp + new Vector3(-0.17f, -0.04f, -0.05f), k), (lamp - head.position).normalized, Vector3.up);
                        Face(lamp, 0.08f);
                        Next(84f);
                    }
                    Say(turnTo == 0 ? world.Burns(1) < 0.2f : world.Burns(1) > 0.95f, (turnTo == 0 ? "a touch turns the lamp down: " : "and up again: ") + world.Burns(1).ToString("0.00"));
                    if (film == null && turnTo == 0) Shot(camera, folder, data.id + "-lamp-low", 1600, 1200, 84f);
                }
                Away();
                // One who sleeps, and a hand on the shoulder.
                Stand(new Vector3(0.42f, 0f, 5.15f), 1.5f);
                var back = world.Touch.Near("sleeper", new Vector3(-0.5f, 0.9f, 5.1f));
                Face(back.Core(head.position), 0f);
                for (var i = 0; i < 50; i++) Next();
                Say(world.Stirred(0) < 0.01f, "he sleeps");
                for (var i = 0; i < 80; i++)
                {
                    var on = back.Core(head.position) + new Vector3(0.03f, back.radius + 0.01f, -0.02f + 0.03f * Mathf.Sin(i * 0.25f));
                    Hand(Vector3.Lerp(i == 0 ? head.position + new Vector3(0.1f, -0.4f, 0f) : ctx.right.position, on, i < 20 ? 0.18f : 0.8f), Vector3.ProjectOnPlane(on - head.position, Vector3.up).normalized, Vector3.up);
                    Next();
                }
                Say(world.Stirred(0) > 0.8f, "and stirs under a hand: " + world.Stirred(0).ToString("0.00"));
                Away();
                for (var i = 0; i < 40; i++) Next();
            }
            if (film == null || film == "mouse")
            {
                // The mouse, called with an open hand from low down.
                var me = new Vector3(0.62f, 0f, 5.30f);
                Stand(me, 0.5f);
                Face(world.Mouse + Vector3.up * 0.05f, 0f);
                for (var i = 0; i < 30; i++) Next(66f);
                var d0 = (world.Mouse - me).magnitude;
                var palm = new Vector3(0.12f, 0.055f, 5.50f);
                for (var i = 0; i < 150; i++) { Hand(Vector3.Lerp(new Vector3(0.45f, 0.4f, 5.4f), palm, Mathf.SmoothStep(0f, 1f, i / 25f)), new Vector3(-0.9f, -0.1f, 0.4f).normalized, Vector3.up); Face(Vector3.Lerp(world.Mouse, palm, 0.4f), 0.07f); Next(60f); }
                Say((world.Mouse - palm).magnitude < 0.2f, "the mouse comes to a low hand: from " + d0.ToString("0.00") + " to " + (world.Mouse - palm).magnitude.ToString("0.00") + " m of it");
                var fur = world.Touch.Find("mouse");
                for (var i = 0; i < 110; i++)
                {
                    var k = 0.5f + 0.5f * Mathf.Sin(i * 0.16f);
                    var on = fur.on.TransformPoint(Vector3.Lerp(fur.from, fur.to, k)) + new Vector3(0.05f, 0.05f, 0.03f);
                    Hand(Vector3.Lerp(ctx.right.position, on, i < 16 ? 0.2f : 0.8f), new Vector3(-0.8f, -0.45f, -0.3f).normalized, Vector3.up);
                    Face(fur.Core(on), 0.08f);
                    Next(48f);
                }
                Say(fur.Pet > 0.5f, "and is petted: " + fur.Pet.ToString("0.00"));
                if (film == null) Shot(camera, folder, data.id + "-mouse-petted", 1600, 1200, 48f);
                Away();
            }
            if (film == "square")
            {
                // Out of the door, and a look back.
                for (var i = 0; i < 210; i++)
                {
                    var k = i / 209f;
                    var z = Mathf.Lerp(-3.2f, -9.6f, Mathf.SmoothStep(0f, 1f, k * 1.25f));
                    Stand(new Vector3(2.15f + 0.4f * k, 0f, z), 1.6f);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-4f, -26f, Mathf.SmoothStep(0f, 1f, k * 1.8f)) + 22f * Mathf.SmoothStep(0f, 1f, (k - 0.6f) * 2.8f), Mathf.Lerp(182f, 358f, Mathf.SmoothStep(0f, 1f, (k - 0.35f) * 1.7f)), 0f);
                    Next(86f);
                }
            }
            Physics.simulationMode = was;
        }

        /// What is alive there and whether one can come to it, on both floors.
        static void HouseLived(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder)
        {
            var world = (YellowHouse)place.World;
            Transform head = ctx.head;
            void For(float seconds) { ctx.deltaTime = 1f / 30f; for (var t = 0f; t < seconds; t += 1f / 30f) place.Tick(ctx); }
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            bool Above(ArtViewpoint v) => v.position[1] > 1.6f;
            foreach (var at in data.viewpoints)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                place.Go(at, ctx);
                For(0.1f);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f && world.Open(feet.x, feet.z, Above(at)) && feet.y > 2.5f == Above(at), "feet on open ground at " + at.id + ": " + feet);
            }
            // On foot from the easel to every one of them; the floor changes only at the head of the stairs.
            const float Cell = 0.1f;
            var seen = new HashSet<Vector3Int>();
            var next = new Queue<Vector3Int>();
            var start = Vector3Int.zero;
            seen.Add(start);
            next.Enqueue(start);
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector3Int.right, Vector3Int.left, Vector3Int.forward, Vector3Int.back, Vector3Int.up })
                {
                    var n = d == Vector3Int.up ? new Vector3Int(c.x, 1 - c.y, c.z) : c + d;
                    float x = n.x * Cell, z = n.z * Cell;
                    if (d == Vector3Int.up && !(world.Open(x, z, true) && world.Open(x, z, false) && x > -15.33f && x < -14.4f && z > 28.2f && z < 30.4f)) continue;
                    if (world.Open(x, z, n.y == 1) && seen.Add(n)) next.Enqueue(n);
                }
            }
            foreach (var at in data.viewpoints) Say(seen.Contains(new Vector3Int(Mathf.RoundToInt(at.position[0] / Cell), Above(at) ? 1 : 0, Mathf.RoundToInt(at.position[2] / Cell))), "one can walk to " + at.id);
            Debug.Log("LUCID art life: ok " + (int)(seen.Count * Cell * Cell) + " square meters to walk");
            var n_ = 0;
            foreach (var way in world.Ways)
            {
                var bad = "";
                for (var i = 0; i + 1 < way.Length; i++)
                    for (var f = 0f; f <= 1f; f += 0.01f)
                    {
                        var p = Vector2.Lerp(way[i], way[i + 1], f);
                        if (!world.Open(p.x, p.y, false) && bad.Length < 60) bad += " " + p.x.ToString("0.0") + "," + p.y.ToString("0.0");
                    }
                Say(bad == "", "walker " + n_++ + " has a clear way" + bad);
            }
            Say(world.HeavenHolds(out var why), "the sky hangs: " + why);
            // The train comes, crosses and goes, and comes again.
            var crossed = 0;
            var last = world.TrainAt;
            for (var t = 0f; t < 260f; t += 1f / 30f)
            {
                For(1f / 30f - 0.001f);
                if (world.TrainRuns && last > 0f && world.TrainAt <= 0f && last < 100f) crossed++;
                last = world.TrainAt;
            }
            Say(crossed >= 2, "the train crosses the bridge " + crossed + " times in four minutes");
        }

        /// A hand on the hens, the horse, the window, the postman and the brush. Or a film of it.
        static void HouseTouched(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, string film)
        {
            var world = (YellowHouse)place.World;
            Transform head = ctx.head;
            var glove = new Glove();
            var frame = 0;
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            ctx.play = (clip, at, loud, pitch, near) => { if (film != null) Debug.Log("LUCID film sound " + frame + " " + clip.name + " " + loud.ToString("0.00") + " " + pitch.ToString("0.00") + " " + (at - head.position).magnitude.ToString("0.00")); };
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);
            void Next(float wide = 78f)
            {
                ctx.deltaTime = 1f / 30f;
                place.Tick(ctx);
                Physics.Simulate(1f / 30f);
                if (film != null) Shot(camera, folder, "clip-" + frame.ToString("0000"), 1280, 960, wide);
                frame++;
            }
            void Hand(Vector3 at, Vector3 ahead, Vector3 up, float grip = 0f)
            {
                ctx.right = new ArtHand { tracked = true, position = at, rotation = Quaternion.LookRotation(ahead), grip = grip };
                glove.Lay(at, ahead, up);
            }
            void Away() { ctx.right = default; glove.Lay(Vector3.down * 9f, Vector3.forward, Vector3.up); }
            void Stand(Vector3 feet, float floor, float tall)
            {
                ctx.rig.SetPositionAndRotation(new Vector3(feet.x, floor, feet.z), Quaternion.identity);
                head.localPosition = new Vector3(0f, tall, 0f);
            }
            void Face(Vector3 at, float soft)
            {
                var to = Quaternion.LookRotation(at - head.position);
                head.rotation = soft <= 0f ? to : Quaternion.Slerp(head.rotation, to, soft);
            }
            Away();
            if (film == null || film == "touch")
            {
                // The hens, to a hand held low.
                var hen = world.NearestHen(new Vector3(-19f, 0f, 12f));
                var by = hen + new Vector3(1.3f, 0f, -1.5f);
                Stand(by, 0f, 1.0f);
                Face(hen, 0f);
                for (var i = 0; i < 25; i++) Next();
                var d0 = (world.NearestHen(ArtWalk.Feet(ctx)) - ArtWalk.Feet(ctx)).magnitude;
                Vector3 To() { var d = world.NearestHen(ArtWalk.Feet(ctx)) - ArtWalk.Feet(ctx); d.y = 0f; return d.normalized; }
                for (var i = 0; i < 110; i++)
                {
                    Hand(new Vector3(head.position.x, 0.42f, head.position.z) + To() * 0.5f, To(), Vector3.up);
                    Face(world.NearestHen(ArtWalk.Feet(ctx)) + Vector3.up * 0.2f, 0.08f);
                    Next();
                }
                var d1 = (world.NearestHen(ArtWalk.Feet(ctx)) - ArtWalk.Feet(ctx)).magnitude;
                Say(d1 < 0.8f, "a hen comes to a low hand: from " + d0.ToString("0.00") + " to " + d1.ToString("0.00") + " m");
                var back = world.Touch.Near("hen", ctx.right.position);
                for (var i = 0; i < 110; i++)
                {
                    float k = i / 30f * 0.8f % 1f, along = k < 0.65f ? Mathf.SmoothStep(1.2f, -0.3f, k / 0.65f) : Mathf.SmoothStep(-0.3f, 1.2f, (k - 0.65f) / 0.35f), lift = k < 0.65f ? 0f : 0.04f * Mathf.Sin((k - 0.65f) / 0.35f * Mathf.PI);
                    var on = back.on.TransformPoint(Vector3.LerpUnclamped(back.from, back.to, along)) + Vector3.up * (back.radius + 0.016f + lift);
                    Hand(Vector3.Lerp(ctx.right.position, on, i < 14 ? 0.25f : 0.85f), Vector3.ProjectOnPlane(on - head.position, Vector3.up).normalized, Vector3.up);
                    Face(back.Core(on), 0.08f);
                    Next(70f);
                }
                Say(back.Pet > 0.6f, "a hand on its back: petted " + back.Pet.ToString("0.00"));
                if (film == null) Shot(camera, folder, data.id + "-hen-petted", 1600, 1200, 60f);

                // An apple out of the crate, and to the horse.
                Away();
                var apple = world.Fruit;
                Stand(apple.Position + new Vector3(0.25f, 0f, -0.75f), 0.1f, 1.62f);
                Face(apple.Position, 0f);
                for (var i = 0; i < 20; i++) Next();
                for (var i = 0; i < 34; i++) { Hand(Vector3.Lerp(head.position + new Vector3(0.1f, -0.5f, 0.3f), apple.Position + Vector3.up * 0.02f, Mathf.SmoothStep(0f, 1f, i / 24f)), Vector3.forward, Vector3.up, i > 28 ? 1f : 0f); Next(); }
                Say(apple.Held, "an apple is in the hand");
                for (var i = 0; i < 20; i++) { Hand(ctx.right.position + new Vector3(0.004f, 0.006f, -0.012f), Vector3.forward, Vector3.up, 1f); Next(); }
                var lips = world.Muzzle;
                var nose = lips - world.Touch.Find("horse-neck").on.position;
                nose.y = 0f;
                var stand = lips + nose.normalized * 0.75f + Vector3.Cross(Vector3.up, nose.normalized) * 0.35f;
                Say(world.Open(stand.x, stand.z, false), "one can stand before the horse at " + stand);
                Stand(stand, world.Ground(stand.x, stand.z), 1.62f);
                Face(lips + Vector3.up * 0.15f, 0f);
                var ate = world.Eaten;
                for (var i = 0; i < 75; i++) { Hand(Vector3.Lerp(head.position + head.forward * 0.3f - Vector3.up * 0.4f, world.Muzzle, Mathf.SmoothStep(0f, 1f, i / 50f)), -nose.normalized, Vector3.up, 1f); Face(world.Muzzle + Vector3.up * 0.15f, 0.08f); Next(); }
                Say(world.Eaten == ate + 1 && !apple.Held, "the horse takes it");
                var face = world.Touch.Find("horse-face");
                for (var i = 0; i < 110; i++)
                {
                    float k = i / 30f * 0.6f % 1f, along = k < 0.65f ? Mathf.SmoothStep(0.1f, 0.85f, k / 0.65f) : Mathf.SmoothStep(0.85f, 0.1f, (k - 0.65f) / 0.35f);
                    var u = face.on.TransformDirection(new Vector3(0.35f, 0.9f, 0f)).normalized;
                    var on = face.on.TransformPoint(Vector3.Lerp(face.from, face.to, along)) + u * (face.radius + 0.018f + (k < 0.65f ? 0f : 0.05f * Mathf.Sin((k - 0.65f) / 0.35f * Mathf.PI)));
                    Hand(Vector3.Lerp(ctx.right.position, on, i < 14 ? 0.22f : 0.85f), Vector3.ProjectOnPlane(on - head.position, u).normalized, u);
                    Face(face.Core(on), 0.08f);
                    Next();
                }
                Say(face.Pet > 0.6f, "and a hand on its nose: " + face.Pet.ToString("0.00"));
                if (film == null) Shot(camera, folder, data.id + "-horse", 1600, 1200, 65f);
                Away();
            }
            if (film == null || film == "rooms")
            {
                // Upstairs the window opens by itself for whoever steps up to it.
                Stand(new Vector3(-11.75f, 0f, 26.3f), 3.15f, 1.6f);
                head.rotation = Quaternion.Euler(8f, 182f, 0f);
                for (var i = 0; i < 40; i++) Next(84f);
                Say(world.WindowOpen(0) < 0.1f, "the bedroom window is closed: " + world.WindowOpen(0).ToString("0.00"));
                for (var i = 0; i < 90; i++)
                {
                    var k = Mathf.SmoothStep(0f, 1f, i / 89f);
                    Stand(Vector3.Lerp(new Vector3(-11.75f, 0f, 26.3f), new Vector3(-11.9f, 0f, 24.3f), Mathf.Min(1f, k * 1.2f)), 3.15f, 1.6f);
                    if (k > 0.8f) Stand(Vector3.Lerp(new Vector3(-11.9f, 0f, 24.3f), new Vector3(-11.85f, 0f, 23.1f), (k - 0.8f) * 5f), 3.15f, 1.6f);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(8f, 3f, k), Mathf.Lerp(182f, 176f, k), 0f);
                    Next(84f);
                }
                var feet = ArtWalk.Feet(ctx);
                Say(world.Open(feet.x, feet.z, true), "one can stand at the window: " + feet);
                for (var i = 0; i < 100; i++) { head.rotation = Quaternion.Euler(4f, 176f + 14f * Mathf.Sin(i * 0.03f), 0f); Next(84f); }
                Say(world.WindowOpen(0) > 0.95f, "it opens: " + world.WindowOpen(0).ToString("0.00"));
                if (film == null) Shot(camera, folder, data.id + "-window", 1600, 1200, 84f);

                // The brush: a color, then a sun and its rays.
                Stand(new Vector3(-12.2f, 0f, 24.0f), 0.1f, 1.6f);
                Face(world.CanvasAt(0.2f, -0.2f, 0f), 0f);
                for (var i = 0; i < 15; i++) Next(70f);
                var turn = Quaternion.LookRotation(world.CanvasAt(0f, 0f, 0f) - world.CanvasAt(0f, 0f, 1f));
                var at = world.Brush.Position;
                for (var i = 0; i < 24; i++) { Hand(Vector3.Lerp(at + new Vector3(0.1f, 0.25f, 0.2f), at, i / 18f), Vector3.back, Vector3.up, i > 20 ? 1f : 0f); Next(70f); }
                Say(world.Brush.Held, "the brush is in the hand");
                Vector3 Tip() => world.Brush.body.transform.TransformPoint(YellowHouse.BrushTip);
                void Draw(Vector3 to, int frames, Quaternion held)
                {
                    var from = Tip();
                    for (var i = 1; i <= frames; i++)
                    {
                        // Where the hand must be for the tip to be there.
                        var want = Vector3.Lerp(from, to, i / (float)frames);
                        ctx.right.rotation = Quaternion.Slerp(ctx.right.rotation, held, 0.3f);
                        ctx.right.position += want - Tip();
                        glove.Lay(ctx.right.position - held * Vector3.forward * 0.06f, held * Vector3.forward, held * Vector3.up);
                        Face(Vector3.Lerp(to, world.CanvasAt(0f, 0f, 0f), 0.6f), 0.05f);
                        Next(70f);
                    }
                }
                var down = Quaternion.LookRotation(new Vector3(-0.1f, -0.9f, -0.4f), Vector3.back);
                void Dip(int k) { Draw(world.PaletteAt(k) + Vector3.up * 0.12f, 9, down); Draw(world.PaletteAt(k) + Vector3.up * 0.004f, 6, down); Draw(world.PaletteAt(k) + Vector3.up * 0.12f, 6, down); }
                Dip(0);
                Draw(world.CanvasAt(0.1f, 0.3f, 0.06f), 12, turn);
                for (var i = 0; i <= 40; i++) { var a = i * 0.32f; var r = 0.05f + 0.0045f * i; Draw(world.CanvasAt(r * Mathf.Cos(a), 0.2f + r * 1.29f * Mathf.Sin(a), 0.006f), 2, turn); }
                Dip(1);
                for (var row = 0; row < 3; row++)
                {
                    Draw(world.CanvasAt(-0.85f, -0.55f - 0.13f * row, 0.05f), 7, turn);
                    for (var i = 0; i <= 14; i++) Draw(world.CanvasAt(-0.85f + 0.12f * i, -0.55f - 0.13f * row + 0.05f * Mathf.Sin(i * 1.1f), 0.006f), 2, turn);
                }
                Draw(world.CanvasAt(0.3f, -0.2f, 0.25f), 10, turn);
                Say(world.Dabbed > 60, "it leaves paint: " + world.Dabbed + " strokes");
                if (film == null) Shot(camera, folder, data.id + "-painted", 1600, 1200, 60f);
                Away();
                for (var i = 0; i < 20; i++) Next(70f);
            }
            if (film == "sky")
            {
                // Across the square with the train going over, up to the blue, and around to the sun.
                for (var i = 0; i < 6000 && !(world.TrainRuns && world.TrainAt < 34f && world.TrainAt > 32f); i++) { ctx.deltaTime = 1f / 30f; place.Tick(ctx); }
                frame = 0;
                for (var i = 0; i < 360; i++)
                {
                    var k = i / 359f;
                    Stand(new Vector3(0.6f - 9f * Mathf.SmoothStep(0f, 1f, k), 0f, 1f + 3.2f * Mathf.SmoothStep(0f, 1f, k)), 0f, 1.6f);
                    var t = Mathf.SmoothStep(0f, 1f, (k - 0.35f) / 0.6f);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-6f, -40f, Mathf.SmoothStep(0f, 1f, (k - 0.25f) * 2.4f)), Mathf.Lerp(338f, 219f, t), 0f);
                    Next(88f);
                }
                return;
            }
            if (film != null) return;
            // The postman, who turns to whoever comes to his door.
            Stand(new Vector3(-2.6f, 0f, 94.6f), 0f, 1.62f);
            Face(new Vector3(-4.7f, 1.5f, 96.2f), 0f);
            for (var i = 0; i < 40; i++) Next();
            Shot(camera, folder, data.id + "-postman-greets", 1400, 1200, 50f);
            Say(world.PostmanSees > 0.9f, "the postman turns to a visitor");
            Physics.simulationMode = was;
        }

        static void Screamed(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, Params given)
        {
            var id = data.id;
            var head = ctx.head;
            void Look(string from, float yaw, float up)
            {
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == from) place.Go(v, ctx);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
                place.Tick(ctx);
            }
            if (given.film == "sky")
            {
                // The picture as he had it, then along the rail with the eyes up, and the scream comes on the way.
                Look("road", 270f, 14f);
                var from = ctx.rig.position;
                ctx.deltaTime = 0.05f;
                for (var i = 0; i < 60; i++) place.Tick(ctx);
                ctx.deltaTime = 1f / 30f;
                for (var i = 0; i < 540; i++)
                {
                    if (i == 190) (place.World as Scream).Call();
                    var k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 480f, i));
                    var at = from + new Vector3(0.669f, 0f, 0.743f) * (17f * k);
                    ctx.rig.position = new Vector3(at.x, ((Scream)place.World).Ground(at.x, at.z), at.z);
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-14f, -30f, Mathf.Sin(k * Mathf.PI)), Mathf.Lerp(270f, 282f, k), 0f);
                    place.Tick(ctx);
                    Shot(camera, folder, "clip-" + i.ToString("0000"), 1280, 960, 88f);
                }
                return;
            }
            // The canvas is taller than wide: 80 degrees across, its horizon a third of the way down.
            Look("road", 270f, -16f);
            Shot(camera, folder, id + "-as-painted", 1130, 1400, 80f);
            foreach (var way in new[] { 0f, 90f, 180f, 225f, 315f })
            {
                Look("road", way, 6f);
                Shot(camera, folder, id + "-from-road-" + way, 1600, 1200, 95f);
            }
            Look("road", 270f, 88f);
            Shot(camera, folder, id + "-overhead", 1600, 1200, 110f);
            var it = place.Where("figure");
            head.position = it + (ctx.rig.position + Vector3.up * 1.5f - it).normalized * 1.95f;
            head.LookAt(it - Vector3.up * 0.1f);
            place.Tick(ctx);
            Shot(camera, folder, id + "-figure", 1200, 1400, 38f);
            // The pier from the water, and the house.
            Look("pier", 90f, 8f);
            Shot(camera, folder, id + "-house", 1600, 1200, 90f);
            var world = place.World as Scream;
            ctx.deltaTime = 1f / 30f;
            if (given.clip > 0)
            {
                // From the friends along the rail to the figure, and there as the scream comes and goes.
                Look("road", 236f, 2f);
                for (var i = 0; i < given.clip; i++)
                {
                    if (i == 90) world.Call();
                    var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(i / 200f));
                    head.rotation = Quaternion.Euler(Mathf.Lerp(-2f, 1f, k), Mathf.Lerp(236f, 278f, k), 0f);
                    place.Tick(ctx);
                    Shot(camera, folder, "clip-" + i.ToString("0000"), 1280, 960, 88f);
                }
                return;
            }
            Look("road", 270f, -4f);
            world.Call();
            for (var i = 0; i < 330; i++)
            {
                place.Tick(ctx);
                if (i == 120 || i == 180 || i == 222 || i == 290) Shot(camera, folder, id + "-cry-" + i, 1600, 1200, 95f);
            }
            ctx.deltaTime = 0f;
            if (!given.still) Heard(place, data, ctx, camera, folder);
        }

        /// What happens in The Scream, tried without a headset. Each trial writes a line that starts "LUCID art life:".
        static void Heard(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder)
        {
            var world = place.World as Scream;
            Transform head = ctx.head, rig = ctx.rig;
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            void Step(float dt) { ctx.deltaTime = dt; place.Tick(ctx); Physics.Simulate(dt); }
            void For(float seconds) { for (var t = 0f; t < seconds; t += 1f / 30f) Step(1f / 30f); }
            void Go(string to)
            {
                ctx.walk = Vector2.zero;
                ctx.left = ctx.right = default;
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                foreach (var v in data.viewpoints) if (v.id == to) place.Go(v, ctx);
            }
            void Say(bool ok, string what) => Debug.Log("LUCID art life: " + (ok ? "ok " : "FAIL ") + what);

            For(60f);
            Go("road");
            For(1f);
            Say(world.FigureGone < 0.01f, "the figure stands there, seen from the road");
            // Everything that is painted is where its card says it is.
            foreach (var at in data.viewpoints)
            {
                Go(at.id);
                Step(1f / 30f);
                var feet = ArtWalk.Feet(ctx);
                Say(Mathf.Abs(feet.y - world.Ground(feet.x, feet.z)) < 0.03f, "feet on the ground at " + at.id + ", " + (feet.y - world.Ground(feet.x, feet.z)).ToString("0.000") + " m off");
            }
            var calls = world.Cries;
            Go("his-place");
            For(0.5f);
            Say(world.FigureGone > 0.99f, "in its place the figure is gone");
            float height = 0f, before = -1f;
            for (var t = 0f; t < 24f; t += 1f / 30f)
            {
                Step(1f / 30f);
                if (world.CryLevel > height) { height = world.CryLevel; before = t; }
            }
            Say(world.Cries == calls + 1 && height > 0.95f, "standing there brings the scream: " + (world.Cries - calls) + " of them, " + height.ToString("0.00") + " strong after " + before.ToString("0.0") + " s");
            Say(world.CryLevel < 0.01f, "and it passes");
            Say(world.HeavenHolds(out var why), "the sky's strokes hang where they should: " + why);
            // A hand on the rail: next to nothing while it is quiet, and it carries the scream.
            Go("his-place");
            For(0.2f);
            var felt = 0;
            var feel = ctx.feel;
            ctx.feel = (h, strong, long_) => felt++;
            var rail = world.Softs.Find("rail");
            var on = rail.Core(head.position) + Vector3.up * 0.08f;
            void Lay(float seconds, out float most, out float first)
            {
                most = 0f;
                first = -1f;
                for (var t = 0f; t < seconds; t += 1f / 30f)
                {
                    ctx.right = new ArtHand { tracked = true, position = on, rotation = Quaternion.identity };
                    Step(1f / 30f);
                    most = Mathf.Max(most, world.Hum);
                    if (first < 0f && world.Hum > 0.12f) first = t;
                }
            }
            Lay(1f, out var quiet, out _);
            felt = 0;
            world.Call();
            Lay(16f, out var loud, out var came);
            Say(quiet < 0.06f && loud > 0.6f && felt > 60, "the rail in the hand: " + quiet.ToString("0.00") + " while it is quiet, " + loud.ToString("0.00") + " in the scream, first felt after " + came.ToString("0.0") + " s, " + felt + " times");
            ctx.right = default;
            ctx.feel = feel;
            For(2f);
            // Both hands to the ears, as the figure has them.
            Go("road");
            For(60f);
            calls = world.Cries;
            for (var t = 0f; t < 3f; t += 1f / 30f)
            {
                ctx.left = new ArtHand { tracked = true, position = head.TransformPoint(new Vector3(-0.12f, -0.04f, 0f)), rotation = Quaternion.identity };
                ctx.right = new ArtHand { tracked = true, position = head.TransformPoint(new Vector3(0.12f, -0.04f, 0f)), rotation = Quaternion.identity };
                Step(1f / 30f);
            }
            Say(world.EarsCovered > 0.95f && world.Cries == calls + 1, "ears covered, the scream answers: " + (world.Cries - calls));
            ctx.left = ctx.right = default;
            For(16f);
            // After the friends, along the road: they go on, and never come nearer than a few steps.
            Go("road");
            For(1f);
            var first = world.Friend;
            var near = float.MaxValue;
            ctx.walk = new Vector2(0f, 1f);
            for (var t = 0f; t < 30f; t += 1f / 30f)
            {
                var to = world.Friend - ArtWalk.Feet(ctx);
                head.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
                Step(1f / 30f);
                near = Mathf.Min(near, (world.Friend - ArtWalk.Feet(ctx)).magnitude);
            }
            ctx.walk = Vector2.zero;
            Say((world.Friend - first).magnitude > 15f && near > 3f, "the friends walk on: " + (world.Friend - first).magnitude.ToString("0") + " m, never nearer than " + near.ToString("0.0") + " m");
            Shot(camera, folder, data.id + "-friends", 1600, 1200, 70f);
            // Against the rail: it holds. Through the gate and down: it does not.
            Go("his-place");
            head.rotation = Quaternion.Euler(0f, 312f, 0f);
            var foot = ArtWalk.Feet(ctx);
            ctx.walk = new Vector2(0f, 1f);
            For(4f);
            ctx.walk = Vector2.zero;
            var at_ = ArtWalk.Feet(ctx);
            Say(foot.y - at_.y < 0.5f, "the rail holds: " + (foot.y - at_.y).ToString("0.00") + " m lower after walking into it");
            foreach (var g in new[] { 2.2f, 5f })
            {
                Go("slope");
                ctx.walk = new Vector2(0f, 1f);
                var off = 0f;
                for (var t = 0f; t < g * 4f; t += 1f / 30f)
                {
                    Step(1f / 30f);
                    var f = ArtWalk.Feet(ctx);
                    off = Mathf.Max(off, Mathf.Abs(f.y - world.Ground(f.x, f.z)));
                }
                ctx.walk = Vector2.zero;
                Say(off < 0.06f, "down the hillside, never more than " + off.ToString("0.000") + " m off the ground");
            }
            ctx.deltaTime = 0f;
            Physics.simulationMode = was;
        }

        /// The Starry Night: the view the canvas frames, the sky in every direction (to find a seam if there is
        /// one), paint seen from a hand's width away, and a few seconds of it moving.
        static void Starry(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, int clip)
        {
            var id = data.id;
            var head = ctx.head;
            void Look(float yaw, float up)
            {
                // The head back over the rig first: the place sets the rig down so that the head is on the spot.
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                place.Go(data.Start(), ctx);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
                place.Tick(ctx);
            }
            // The canvas takes in 100 degrees across, from 23 below eye level to 56 above.
            Look(90f, 16.7f);
            Shot(camera, folder, id + "-as-painted", 1600, 1267, 100f);
            Look(90f, 28f);
            Shot(camera, folder, id + "-swirl", 1600, 1200, 60f);
            Look(121f, 42f);
            Shot(camera, folder, id + "-moon", 1600, 1200, 40f);
            Look(75f, 14f);
            Shot(camera, folder, id + "-morning-star", 1600, 1200, 30f);
            Look(0f, 25f);
            Shot(camera, folder, id + "-north", 1600, 1200, 100f);
            Look(180f, 25f);
            Shot(camera, folder, id + "-south", 1600, 1200, 100f);
            Look(270f, 25f);
            Shot(camera, folder, id + "-west", 1600, 1200, 100f);
            Look(90f, 89f);
            Shot(camera, folder, id + "-overhead", 1600, 1200, 110f);
            Look(60f, -38f);
            Shot(camera, folder, id + "-at-your-feet", 1600, 1200, 80f);

            // Leaning in to the cypress, to see what the paint is made of up close.
            place.Go(data.viewpoints[1], ctx);
            var trunk = place.Where("cypress");
            var from = trunk + (ctx.rig.position - trunk).normalized * 3.4f;
            head.position = new Vector3(from.x, ctx.rig.position.y + 1.5f, from.z);
            head.LookAt(new Vector3(trunk.x, head.position.y + 0.6f, trunk.z));
            place.Tick(ctx);
            Shot(camera, folder, id + "-leaning-in", 1600, 1200, 70f);
            // The painting on its easel, from where a person stops to look at it.
            var hangs = place.Where("painting");
            var before = new Vector3(-hangs.x, 0f, -hangs.z).normalized;
            camera.transform.position = hangs + before * 1.1f + Vector3.up * 0.15f;
            camera.transform.LookAt(hangs);
            place.Face(camera.transform.position);
            Shot(camera, folder, id + "-easel", 1600, 1200, 60f);

            for (var frame = 0; frame < clip; frame++)
            {
                ctx.deltaTime = 1f / 24f;
                var along = clip > 1 ? frame / (clip - 1f) : 0f;
                Look(Mathf.Lerp(72f, 104f, Mathf.SmoothStep(0f, 1f, along)), Mathf.Lerp(13f, 19f, along));
                Shot(camera, folder + "/clip", "f" + frame.ToString("0000"), 1280, 720, 96f, false);
            }
            ctx.deltaTime = 0f;
        }

        /// The cypress from four sides and the village from inside it, then a walk around the one and through the
        /// other, on foot: the same walking a person does, so a place it cannot get past shows up in the log.
        static void Around(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, int every)
        {
            var world = place.World as StarryNight;
            if (world == null) return;
            var id = data.id;
            Transform head = ctx.head, rig = ctx.rig;
            var eye = data.Layout("eye_height");
            Vector3 On(Vector2 p) => new Vector3(p.x, world.Ground(p.x, p.y), p.y);
            void Stand(Vector2 at, Vector3 look)
            {
                rig.SetPositionAndRotation(On(at), Quaternion.identity);
                head.localPosition = new Vector3(0f, eye, 0f);
                head.LookAt(look);
                place.Tick(ctx);
            }
            void Fly(string name, Vector3 from, Vector3 look, float across)
            {
                Stand(new Vector2(look.x, look.z), look + Vector3.right);
                head.position = from;
                head.LookAt(look);
                Shot(camera, folder, id + "-" + name, 1600, 1000, across);
            }
            var ring = world.AroundThePeak;
            var peak = Vector2.zero;
            for (var i = 0; i < 24; i++) peak += ring[i] / 24f;
            Vector3 tree = On(peak), church = On(world.InLane(1, 0f));
            church = new Vector3(data.At("steeple").x, church.y, data.At("steeple").z);
            for (var i = 0; i < 4; i++)
            {
                Stand(ring[i * 6 + 2], tree + Vector3.up * 4.5f);
                Shot(camera, folder, id + "-peak-" + i, 1600, 1200, 95f);
            }
            Vector2 C(float x, float z) => new Vector2(church.x + x, church.z + z);
            Stand(C(-15f, -8f), church + new Vector3(0f, 5f, -4f));
            Shot(camera, folder, id + "-town-church", 1600, 1200, 95f);
            Stand(C(7.5f, 7f), church + new Vector3(-4f, 5f, -4f));
            Shot(camera, folder, id + "-town-square", 1600, 1200, 95f);
            Stand(world.InLane(1, -34f), On(world.InLane(1, -60f)) + Vector3.up * 2f);
            Shot(camera, folder, id + "-town-lane", 1600, 1200, 95f);
            Stand(world.InLane(0, 22f), On(world.InLane(0, -10f)) + Vector3.up * 2f);
            Shot(camera, folder, id + "-town-lane-north", 1600, 1200, 95f);
            Stand(world.InLane(2, -20f), On(world.InLane(2, 10f)) + Vector3.up * 2f);
            Shot(camera, folder, id + "-town-lane-east", 1600, 1200, 95f);
            Fly("town-above", church + new Vector3(-46f, 26f, 30f), church + new Vector3(0f, 2f, -14f), 70f);
            Fly("peak-above", tree + new Vector3(-26f, 13f, -20f), tree + Vector3.up * 5f, 70f);
            if (every <= 0) return;

            var frame = 0;
            // Along a line of points on foot. `look` says what to look at from where the person is; the head turns to it gently.
            void Along(string what, List<Vector2> route, float pace, Func<Vector3, Vector3, Vector3> look)
            {
                Stand(route[0], look(On(route[0]), On(route[1])));
                world.Walk.Pace = pace;
                float before = world.Walk.Walked, stuck = 0f, worst = 0f;
                var last = ArtWalk.Feet(ctx);
                var step = 0;
                for (var to = 1; to < route.Count && step < 24 * 120; step++)
                {
                    var feet = ArtWalk.Feet(ctx);
                    var way = On(route[to]) - feet;
                    way.y = 0f;
                    if (way.magnitude < 0.7f || stuck > 1.5f)
                    {
                        if (stuck > 1.5f) Debug.LogError("LUCID art walk: " + what + ": could not get to " + route[to].ToString("0.0") + ", stopped at " + feet.ToString("0.0"));
                        stuck = 0f;
                        to++;
                        continue;
                    }
                    // Turned as a neck turns: around and up, never tilted.
                    var target = Quaternion.LookRotation(look(feet, On(route[to])) - head.position).eulerAngles;
                    var now_ = head.eulerAngles;
                    head.rotation = Quaternion.Euler(Mathf.LerpAngle(now_.x, target.x, 0.05f), Mathf.LerpAngle(now_.y, target.y, 0.05f), 0f);
                    // The eyes rest on nothing, so no name comes up in the picture.
                    ctx.gazing = true;
                    ctx.gazeOrigin = head.position;
                    ctx.gazeDirection = -head.up;
                    var ahead = head.forward;
                    ahead.y = 0f;
                    ahead.Normalize();
                    way.Normalize();
                    ctx.walk = new Vector2(Vector3.Dot(way, new Vector3(ahead.z, 0f, -ahead.x)), Vector3.Dot(way, ahead));
                    ctx.deltaTime = 1f / 24f;
                    place.Tick(ctx);
                    var now = ArtWalk.Feet(ctx);
                    worst = Mathf.Max(worst, Mathf.Abs(now.y - world.Ground(now.x, now.z)));
                    stuck = (now - last).magnitude < pace / 24f * 0.2f ? stuck + 1f / 24f : 0f;
                    last = now;
                    if (step % every == 0) Shot(camera, folder + "/round", "f" + (frame++).ToString("0000"), 1280, 720, 96f, false);
                }
                ctx.walk = Vector2.zero;
                ctx.gazing = false;
                Debug.Log("LUCID art walk: " + what + ": " + (world.Walk.Walked - before).ToString("0.0") + " m on foot in " + (step / 24f).ToString("0.0") + " s, feet never more than "
                    + worst.ToString("0.000") + " m from the ground");
            }
            var pace_ = world.Walk.Pace;
            var circle = new List<Vector2>();
            for (var i = 0; i <= 24; i++) circle.Add(ring[(i + 22) % 24]);
            Along("around the peak", circle, 3.0f, (feet, next) => Vector3.Lerp(tree + Vector3.up * 5.2f, next + Vector3.up * 2.4f, 0.22f));
            var round = new List<Vector2> { C(-22f, -5f), C(-15f, -8f), C(-9.4f, -6f), C(-8.2f, 1.5f), C(-5f, 6.5f), C(3f, 7f), C(8f, 2f), C(8.2f, -5f), C(8.4f, -18f), C(4f, -26.5f), world.InLane(1, -32f) };
            for (var z = -38f; z >= -66f; z -= 5f) round.Add(world.InLane(1, z));
            Along("through the village", round, 3.0f, (feet, next) =>
            {
                var by = Mathf.Clamp01(1f - ((feet - church).magnitude - 16f) / 12f) * 0.42f;
                return Vector3.Lerp(next + (next - feet).normalized * 9f + Vector3.up * 2f, church + new Vector3(0f, 8f, -7f), by);
            });
            world.Walk.Pace = pace_;
            ctx.deltaTime = 0f;
        }

        /// Coming in as a visitor does: the sky at once, the land built around the person a little each frame, a blink, and
        /// the color spreading out. It says how long the whole of it took and the slowest single step.
        static void Arrive(ArtScene data, ArtContext ctx, Camera camera, string folder)
        {
            var place = new ArtPlace(data);
            Vector3 to = default;
            var yaw = 0f;
            var blink = -1;
            ctx.move = (feet, way) =>
            {
                to = feet;
                yaw = way;
                blink = 4;
            };
            ctx.rig.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            ctx.head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
            ctx.head.localRotation = Quaternion.identity;
            void Land()
            {
                var mover = ctx;
                mover.move = null;
                ArtRig.Stand(mover, to, yaw);
                blink = -1;
            }
            var began = Time.realtimeSinceStartupAsDouble;
            double Spent() => (Time.realtimeSinceStartupAsDouble - began) * 1000.0;
            place.Begin(ctx);
            Land();
            var first = Spent();
            ctx.deltaTime = 1f / 90f;
            var frames = 0;
            double worst = 0.0, last = 0.0;
            var seen = false;
            while (!place.Whole && frames < 9000)
            {
                if (blink > 0 && --blink == 0) Land();
                var before = Spent();
                place.Tick(ctx);
                var took = Spent() - before;
                if (place.Whole) last = took;
                if (!place.Whole) worst = System.Math.Max(worst, took);
                frames++;
                if (!seen && frames == 60)
                {
                    seen = true;
                    ctx.head.rotation = Quaternion.Euler(24f, yaw, 0f);
                    Shot(camera, folder, data.id + "-arrive-sky", 1600, 1000, 95f);
                    ctx.head.rotation = Quaternion.Euler(0f, yaw, 0f);
                }
                System.Threading.Thread.Sleep(System.Math.Max(0, 11 - (int)took));
            }
            Debug.Log("LUCID art arrive: the sky after " + first.ToString("0") + " ms, whole " + place.Whole + " after " + (Spent() / 1000).ToString("0.0") + " s and " + frames
                + " frames, the longest frame " + worst.ToString("0") + " ms, the frame behind the blink " + last.ToString("0") + " ms, the slowest step " + place.Slowest);
            ctx.deltaTime = 1f / 30f;
            for (var i = 0; i < 216; i++)
            {
                place.Tick(ctx);
                if (i == 45 || i == 90 || i == 130 || i == 170 || i == 215) Shot(camera, folder, data.id + "-arrive-" + i, 1600, 1000, 95f);
            }
            ctx.move = null;
            ctx.deltaTime = 0f;
            place.Leave();
            var whole = ArtPiles.Held;
            // And left while it is still being painted: the threads finish what they are at, then give everything back.
            var early = new ArtPlace(data);
            ctx.deltaTime = 1f / 90f;
            early.Begin(ctx);
            for (var i = 0; i < 40; i++)
            {
                early.Tick(ctx);
                System.Threading.Thread.Sleep(11);
            }
            var most = ArtPiles.Held;
            early.Leave();
            ctx.deltaTime = 0f;
            for (var i = 0; i < 100 && ArtPiles.Held > 0; i++) System.Threading.Thread.Sleep(100);
            Debug.Log("LUCID art arrive: piles of memory not given back: " + whole + " after a whole visit, " + ArtPiles.Held + " after leaving early, when there were " + most);
            if (whole != 0 || ArtPiles.Held != 0 || most == 0) Debug.LogError("LUCID art arrive: memory was not given back, or the early leaving was not early");
        }

        /// What would be heard and from where. No sound comes out here: the calls are written down, and each line
        /// starts "LUCID art sound:". It leaves the place without its sounds again, so the later trials run as before.
        static void Heard(ArtPlace place, ArtScene data, ArtContext ctx)
        {
            var world = place.World as StarryNight;
            if (world == null) return;
            Transform head = ctx.head, rig = ctx.rig;
            var loops = new Dictionary<string, AudioSource>();
            var calls = new List<string>();
            var clock = 0f;
            Vector3 last = default;
            ctx.loop = (clip, on, volume, near) =>
            {
                var s = new GameObject("Loop " + clip.name).AddComponent<AudioSource>();
                s.transform.SetParent(on != null ? on : rig, false);
                s.clip = clip;
                s.loop = true;
                s.volume = volume;
                s.spatialBlend = on != null ? 1f : 0f;
                s.minDistance = Mathf.Max(near, 0.1f);
                loops[clip.name] = s;
                return s;
            };
            ctx.play = (clip, at, volume, pitch, near) =>
            {
                calls.Add(clip.name + " at " + clock.ToString("0.0") + " s, " + (at - head.position).magnitude.ToString("0") + " m away");
            };
            void Step(float seconds)
            {
                for (var i = 0; i < seconds * 30f; i++)
                {
                    ctx.deltaTime = 1f / 30f;
                    clock += ctx.deltaTime;
                    place.Tick(ctx);
                }
            }
            void Say(string where)
            {
                var line = "";
                foreach (var one in loops) line += ", " + one.Key + " " + one.Value.volume.ToString("0.00") + (one.Value.spatialBlend > 0f ? " from " + (one.Value.transform.position - head.position).magnitude.ToString("0") + " m" : "");
                Debug.Log("LUCID art sound: " + where + line);
            }
            void Stand(Vector2 at, float yaw, float up)
            {
                rig.SetPositionAndRotation(new Vector3(at.x, world.Ground(at.x, at.y), at.y), Quaternion.identity);
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.rotation = Quaternion.Euler(-up, yaw, 0f);
            }
            head.localRotation = Quaternion.identity;
            place.Go(data.Start(), ctx);
            head.rotation = Quaternion.Euler(8f, 90f, 0f);
            Step(12f);
            Say("on the hill, looking down");
            head.rotation = Quaternion.Euler(-32f, 90f, 0f);
            Step(14f);
            Say("on the hill, looking at the sky");
            Stand(world.InLane(1, -31f), 180f, 0f);
            Step(10f);
            Say("in the lane by the lit window");
            var before = calls.Count;
            Step(120f);
            Debug.Log("LUCID art sound: in two minutes in the lane, " + (calls.Count - before) + " calls: " + string.Join("; ", calls.GetRange(before, Mathf.Min(calls.Count - before, 12))));
            // Every step on what it lands on: three walks of five seconds. The one through the grass ends on the path around
            // the cypress, so the sound has to change on the way.
            void Pace(string on, Vector2 at, float yaw, string then = null)
            {
                Stand(at, yaw, 0f);
                Step(1f);
                var from = calls.Count;
                ctx.walk = new Vector2(0f, 1f);
                Step(5f);
                ctx.walk = Vector2.zero;
                Step(1f);
                var heard = calls.GetRange(from, calls.Count - from).FindAll(c => c.StartsWith("grass-") || c.StartsWith("path-") || c.StartsWith("stone-")).ConvertAll(c => c.Substring(0, c.IndexOf(' ')));
                Debug.Log("LUCID art sound: five seconds on " + on + ": " + string.Join(" ", heard));
                var twice = false;
                var turn = then != null ? heard.FindIndex(c => c.StartsWith(then)) : heard.Count;
                for (var i = 1; i < heard.Count; i++) twice |= heard[i] == heard[i - 1];
                if (heard.Count < 7 || heard.Count > 11 || twice || turn < 4 || !heard.GetRange(0, turn).TrueForAll(c => c.StartsWith(on)) || !heard.GetRange(turn, heard.Count - turn).TrueForAll(c => c.StartsWith(then))) Debug.LogError("LUCID art sound: wrong steps on " + on);
            }
            Pace("path", new Vector2(4f, -0.46f), 97f);
            Pace("grass", new Vector2(-8f, 6f), 0f, "path");
            Pace("stone", world.InLane(1, -31f), 180f);
            // The cat with a hand by its head, then a crow put up by walking at it.
            head.localRotation = Quaternion.identity;
            place.Go(data.Start(), ctx);
            head.rotation = Quaternion.Euler(0f, 90f, 0f);
            Step(8f);
            ctx.right = new ArtHand { tracked = true, position = place.Now("cat") + Vector3.up * 0.12f, rotation = Quaternion.identity };
            Step(2f);
            Say("a hand by the cat's head");
            ctx.right = default;
            Step(3f);
            Say("the hand taken away");
            int up = world.CrowRises;
            before = calls.Count;
            // To a crow that sits low enough to be walked up on, wherever one has come down by now.
            for (var wait = 0; wait < 60 && !world.CrowSits(4f, out last); wait++) Step(1f);
            Stand(new Vector2(last.x + 2f, last.z), 270f, 0f);
            Step(2f);
            Debug.Log("LUCID art sound: walked in on the crows, " + (world.CrowRises - up) + " rose and these were heard: " + string.Join("; ", calls.GetRange(before, calls.Count - before)));
            if (world.CrowRises == up) Debug.LogError("LUCID art sound: no crow rose, so its wings and call were not tried");
            ctx.play = null;
            ctx.loop = null;
            world.Quiet();
            var left = 0;
            foreach (var one in loops) if (one.Value != null) left++;
            Debug.Log("LUCID art sound: left the place, " + left + " of " + loops.Count + " loops still there");
            ctx.deltaTime = 0f;
        }

        /// What moves in The Starry Night, tried without a headset: the cat, a crow in the wheat, a hand that takes
        /// the lantern and sets it down, a thrown stone, a walk down the path, a wall. Each trial writes a line
        /// to the log that starts "LUCID art life:", so a run can be judged by reading them.
        static void Alive(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder, int walkFrames)
        {
            var world = place.World as StarryNight;
            if (world == null) return;
            var id = data.id;
            Transform head = ctx.head, rig = ctx.rig;
            // The editor does not run the physics by itself outside play: each step here is asked for.
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            void Step(float dt)
            {
                ctx.deltaTime = dt;
                place.Tick(ctx);
                Physics.Simulate(dt);
            }
            void Start(float yaw)
            {
                ctx.walk = Vector2.zero;
                ctx.left = ctx.right = default;
                head.localPosition = new Vector3(0f, data.Layout("eye_height"), 0f);
                head.localRotation = Quaternion.identity;
                place.Go(data.Start(), ctx);
                head.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            // The eye alone goes somewhere, to look closely at a thing; the person stays where they are.
            void Close(string name, Vector3 at, Vector3 from, float across)
            {
                Vector3 keptAt = head.position;
                var keptTurn = head.rotation;
                head.position = from;
                head.LookAt(at);
                place.Face(from);
                Shot(camera, folder, id + "-" + name, 1600, 1200, across);
                head.position = keptAt;
                head.rotation = keptTurn;
                place.Face(keptAt);
            }
            float Above(Vector3 at) => at.y - world.Ground(at.x, at.z);
            Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

            // The cat, a while after the person arrives: it has come near and sat down.
            Start(90f);
            for (var i = 0; i < 240; i++) Step(1f / 30f);
            var cat = place.Now("cat");
            head.LookAt(cat);
            Step(0f);
            Shot(camera, folder, id + "-cat", 1600, 1200, 40f);
            var toMe = Flat(head.position - cat);
            Close("cat-close", cat - Vector3.up * 0.06f, cat + toMe * 0.8f + Vector3.up * 0.1f, 44f);
            Close("cat-side", cat - Vector3.up * 0.08f, cat + (toMe + Vector3.Cross(toMe, Vector3.up) * 0.8f).normalized * 0.9f + Vector3.up * 0.05f, 44f);
            Debug.Log("LUCID art life: the cat sits " + world.CatSits.ToString("0.00") + ", " + (world.Cat - ArtWalk.Feet(ctx)).magnitude.ToString("0.0") + " m from the person");
            // A hand held by its head.
            ctx.right = new ArtHand { tracked = true, position = cat + Vector3.up * 0.12f, rotation = Quaternion.identity };
            for (var i = 0; i < 40; i++) Step(1f / 30f);
            Close("cat-greets", cat, cat + (toMe - Vector3.Cross(toMe, Vector3.up) * 0.6f).normalized * 0.8f + Vector3.up * 0.22f, 50f);
            ctx.right = default;

            StarryTouched(place, data, ctx, camera, folder, null);
            Start(90f);
            for (var i = 0; i < 240; i++) Step(1f / 30f);
            // Looked at for a while, the cat answers with a slow blink; and a thing the eyes rest on is named.
            var blinks = world.SlowBlinks;
            for (var i = 0; i < 40; i++) Step(1f / 30f);
            for (var i = 0; i < 90; i++)
            {
                ctx.gazing = true;
                ctx.gazeOrigin = head.position;
                ctx.gazeDirection = (place.Now("cat") - head.position).normalized;
                Step(1f / 30f);
            }
            Debug.Log("LUCID art life: looked at the cat for 3 s, it blinked slowly " + (world.SlowBlinks - blinks) + " time(s), and the name shown is " + (place.Named ?? "none"));

            // The eyes settle on one star, while the head stays where it was.
            var venus = place.Where("morning-star");
            head.LookAt(venus);
            ctx.gazing = false;
            var keep = ctx.pointing;
            ctx.pointing = false;
            foreach (var on in new[] { false, true })
            {
                for (var i = 0; i < 60; i++)
                {
                    ctx.gazing = true;
                    ctx.gazeDirection = on ? (venus - head.position).normalized : -head.up;
                    Step(1f / 30f);
                }
                Shot(camera, folder, id + (on ? "-star-seen" : "-star-unseen"), 1000, 750, 50f);
            }
            Debug.Log("LUCID art life: looked at the morning star for 2 s, the name shown is " + (place.Named ?? "none"));
            ctx.gazing = false;
            ctx.pointing = keep;

            // A hand closes on the lantern's ring, lifts it, and lets it go.
            var lantern = world.Loose.Find("lantern");
            Start(90f);
            ctx.right = new ArtHand { tracked = true, position = lantern.Position + Vector3.up * 0.33f, rotation = head.rotation, grip = 1f };
            Step(1f / 30f);
            Debug.Log("LUCID art life: lantern taken " + lantern.Held);
            for (var i = 0; i < 90; i++)
            {
                ctx.right.position = head.position + Flat(head.forward) * 0.5f + head.right * 0.22f - Vector3.up * 0.1f;
                ctx.right.rotation = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
                Step(1f / 30f);
            }
            head.rotation = Quaternion.Euler(22f, 96f, 0f);
            Step(0f);
            Shot(camera, folder, id + "-lantern", 1600, 1200, 90f);
            var moth = place.Now("moths");
            Close("moth", moth, moth + new Vector3(-0.22f, 0.2f, -0.16f), 50f);
            Debug.Log("LUCID art life: lantern carried " + Above(lantern.Position).ToString("0.00") + " m above the ground, a moth "
                + (moth - lantern.Position).magnitude.ToString("0.00") + " m from it");
            ctx.right.grip = 0f;
            ctx.right.velocity = Vector3.zero;
            for (var i = 0; i < 120; i++) Step(1f / 60f);
            Debug.Log("LUCID art life: lantern let go, now " + Above(lantern.Position).ToString("0.000") + " m above the ground, moving "
                + lantern.body.linearVelocity.magnitude.ToString("0.000") + " m/s, upright " + Vector3.Dot(lantern.body.transform.up, Vector3.up).ToString("0.00"));

            // A stone thrown toward the wheat where a crow hides: it lands, the crow goes up, the cat goes after it.
            Start(90f);
            for (var i = 0; i < 20; i++) Step(1f / 30f);
            var stone = world.Loose.Find("stone-0");
            ctx.right = new ArtHand { tracked = true, position = stone.Position, rotation = head.rotation, grip = 1f };
            Step(1f / 30f);
            var held = stone.Held;
            ctx.right.position = head.position + Flat(head.forward) * 0.4f + head.right * 0.2f;
            Step(1f / 30f);
            int flying = world.CrowRises, near = 0;
            var catWas = world.Cat;
            var aim = (new Vector3(9.3f, 0f, 1.5f) - new Vector3(head.position.x, 0f, head.position.z)).normalized;
            ctx.right.grip = 0f;
            ctx.right.velocity = aim * 7.2f + Vector3.up * 4.2f;
            var rose = -1;
            for (var i = 0; i < 300; i++)
            {
                Step(1f / 60f);
                ctx.right.velocity = Vector3.zero;
                if (rose < 0) near = world.CrowsDown(stone.Position, 8f);
                if (rose < 0 && world.CrowRises > flying) rose = i;
                // Just after it goes up, with its wings open.
                if (rose >= 0 && i == rose + 30) Close("crow-rising", place.Now("crows"), place.Now("crows") + new Vector3(-1.6f, -0.2f, -1.1f), 40f);
            }
            Debug.Log("LUCID art life: stone taken " + held + ", thrown to " + stone.Position.ToString("0.0") + ", now " + Above(stone.Position).ToString("0.000")
                + " m above the ground, crows down within 8 m of where it was going " + near + ", went up " + (world.CrowRises - flying) + (rose >= 0 ? ", the first rose " + (rose / 60f).ToString("0.00") + " s after the throw" : "")
                + ", the cat went " + (world.Cat - catWas).magnitude.ToString("0.0") + " m");

            // Down the path with the lantern in hand. The head turns toward the next bend of the path.
            Start(90f);
            ctx.right = new ArtHand { tracked = true, position = lantern.Position + Vector3.up * 0.33f, rotation = head.rotation, grip = 1f };
            Step(1f / 30f);
            var bends = new[] { new Vector3(26f, 0f, -3f), new Vector3(60f, 0f, -10f) };
            int up = world.CrowsInAir, most = 0;
            var before = world.Walk.Walked;
            ctx.walk = new Vector2(0f, 1f);
            for (var frame = 0; frame < walkFrames; frame++)
            {
                var feet = ArtWalk.Feet(ctx);
                var to = bends[feet.x < 24f ? 0 : 1] - feet;
                var yaw = Mathf.MoveTowardsAngle(head.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 2f);
                // The head rises to follow the birds when they go up, as anyone's would.
                var pitch = Mathf.Lerp(7f, -9f, Mathf.Clamp01((world.CrowsInAir - up) / 2f) * Mathf.Clamp01((frame - 100) / 60f));
                head.rotation = Quaternion.Euler(pitch, yaw, 0f);
                ctx.right.position = head.position + Flat(head.forward) * 0.5f + head.right * 0.24f - Vector3.up * 0.12f;
                ctx.right.rotation = Quaternion.Euler(0f, yaw, 0f);
                Step(1f / 24f);
                most = Mathf.Max(most, world.CrowsInAir);
                Shot(camera, folder + "/walk", "f" + frame.ToString("0000"), 1280, 720, 96f, false);
            }
            ctx.walk = Vector2.zero;
            if (walkFrames > 0)
            {
                var feet = ArtWalk.Feet(ctx);
                Debug.Log("LUCID art life: walked " + (world.Walk.Walked - before).ToString("0.0") + " m in " + (walkFrames / 24f).ToString("0.0")
                    + " s to " + feet.ToString("0.0") + ", feet " + Above(feet).ToString("0.000") + " m above the ground, crows in the air " + up + " at the start and at most "
                    + most + " of " + world.CrowCount + ", the cat " + (world.Cat - feet).magnitude.ToString("0.0") + " m away");
                head.LookAt(place.Now("crows"));
                Step(0f);
                Shot(camera, folder, id + "-crows", 1600, 1200, 30f);
            }
            ctx.right.grip = 0f;
            Step(1f / 30f);

            // Into a wall in the village: the walk stops at it.
            foreach (var spot in data.viewpoints)
            {
                if (spot.id != "lane") continue;
                head.localRotation = Quaternion.identity;
                place.Go(spot, ctx);
                var best = 40f;
                var toward = Vector3.forward;
                for (var a = 0; a < 360; a += 15)
                {
                    var way = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    if (!Physics.Raycast(head.position - Vector3.up * 0.5f, way, out var hit, best) || Mathf.Abs(hit.normal.y) > 0.3f) continue;
                    best = hit.distance;
                    toward = way;
                }
                head.rotation = Quaternion.LookRotation(toward);
                ctx.walk = new Vector2(0f, 1f);
                var from = ArtWalk.Feet(ctx);
                for (var i = 0; i < Mathf.CeilToInt((best + 5.7f) / world.Walk.Pace * 30f); i++) Step(1f / 30f);
                ctx.walk = Vector2.zero;
                var left = Physics.Raycast(head.position - Vector3.up * 0.5f, toward, out var wall, 40f) ? wall.distance : -1f;
                Debug.Log("LUCID art life: a wall " + best.ToString("0.00") + " m away, walked " + (ArtWalk.Feet(ctx) - from).magnitude.ToString("0.00")
                    + " m toward it, stopped " + left.ToString("0.00") + " m from it");
            }

            // Under the almond tree, looking up through it; a spray of it from a hand's breadth; the irises and the poppies.
            foreach (var spot in data.viewpoints)
            {
                if (spot.id != "almond") continue;
                head.localRotation = Quaternion.identity;
                place.Go(spot, ctx);
                head.rotation = Quaternion.Euler(-28f, spot.yaw, 0f);
                Step(0f);
                Shot(camera, folder, id + "-under-the-almond", 1600, 1200, 80f);
                var tree = place.Where("almond-tree");
                Close("almond-spray", tree + new Vector3(0.9f, 0.2f, 0.6f), tree + new Vector3(1.5f, -0.9f, 1.6f), 50f);
            }
            Start(90f);
            var bed = place.Where("irises");
            Close("irises", bed - Vector3.up * 0.15f, new Vector3(bed.x - 1.5f, head.position.y, bed.z + 1.3f), 60f);
            var poppies = place.Where("poppies");
            Close("poppies", poppies - Vector3.up * 0.1f, new Vector3(poppies.x - 1.3f, poppies.y + 0.5f, poppies.z - 1.0f), 60f);

            ctx.deltaTime = 0f;
            Physics.simulationMode = was;
        }

        /// The room the paintings hang in, then through a frame and back, with each arrival written to the log.
        static void Hall(Camera camera, Transform rig, Transform head, string folder)
        {
            rig.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            head.localRotation = Quaternion.identity;
            var hall = new ArtHall();
            var ctx = new ArtContext { rig = rig, head = head };
            hall.Enter(ctx);
            hall.Tick(ctx);
            Shot(camera, folder, "gallery", 1600, 1200, 100f);
            if (hall.Count == 0)
            {
                Debug.LogError("LUCID art hall: nothing hangs");
                hall.Leave();
                return;
            }

            ctx.pointing = true;
            ctx.pointerOrigin = head.position + head.right * 0.25f - head.up * 0.35f;
            ctx.pointerDirection = (hall.Hung(0) - ctx.pointerOrigin).normalized;
            hall.Tick(ctx);
            Shot(camera, folder, "gallery-pointing", 1600, 1200, 70f);

            // One press, then enough time for the light to go and come back.
            ctx.select = true;
            hall.Tick(ctx);
            ctx.select = false;
            ctx.deltaTime = 0.2f;
            hall.Tick(ctx);
            Shot(camera, folder, "gallery-darkening", 800, 600, 70f);
            ctx.deltaTime = 1f;
            for (var i = 0; i < 3; i++) hall.Tick(ctx);
            Debug.Log("LUCID art hall: through the frame, now in " + (hall.Place != null ? hall.Place.Id : "the gallery"));

            if (hall.WayBack(out var ring))
            {
                ctx.pointerOrigin = head.position + head.right * 0.25f - head.up * 0.35f;
                ctx.pointerDirection = (ring - ctx.pointerOrigin).normalized;
                head.LookAt(ring + Vector3.up * 0.9f);
                hall.Tick(ctx);
                Shot(camera, folder, "way-back", 1600, 1200, 100f);
                ctx.select = true;
                hall.Tick(ctx);
                ctx.select = false;
                for (var i = 0; i < 3; i++) hall.Tick(ctx);
            }
            Debug.Log("LUCID art hall: after the way back, now in " + (hall.Place != null ? hall.Place.Id : "the gallery")
                + ", standing at " + head.position.ToString("0.00"));
            hall.Leave();
        }

        /// Every card and its sources on a phone held both ways and on a tablet: whole, however the person has turned. The
        /// angles are the app's own for each screen. Letters are given in points, as they come out on that screen.
        static void OnGlass(ArtPlace place, ArtScene data, ArtContext ctx, Camera camera, string folder)
        {
            var turned = ctx.head.localRotation;
            ArtLevel.Flat = true;
            var corners = new Vector3[4];
            foreach (var (name, wide, high, up) in new[] { ("phone", 852, 393, 62f), ("tall", 393, 852, 78f), ("pad", 1210, 834, 62f) })
            {
                camera.targetTexture = null;
                camera.aspect = (float)wide / high;
                camera.fieldOfView = up;
                int seen = 0, off = 0;
                float letters = 99f;
                var least = "";
                ArtCard longest = null;
                foreach (var card in data.cards)
                {
                    for (var face = 0; face < 2; face++)
                    {
                        ctx.head.localRotation = Quaternion.Euler(8f * (seen % 5) - 16f, 47f * seen, 0f);
                        place.Panel.Show(card, face == 1, place.Where(card.element), ctx.head, true);
                        ctx.head.localRotation *= Quaternion.Euler(0f, 30f, 0f);
                        place.Panel.Follow();
                        ((RectTransform)place.Panel.transform).GetWorldCorners(corners);
                        var whole = true;
                        foreach (var corner in corners)
                        {
                            var at = camera.WorldToViewportPoint(corner);
                            whole &= at.z > 0f && at.x > 0.06f && at.x < 0.94f && at.y > 0.14f && at.y < 0.86f;
                        }
                        seen++;
                        if (!whole) off++;
                        var one = camera.WorldToViewportPoint(corners[1]).y - camera.WorldToViewportPoint(corners[0]).y;
                        var size = 42f * one * high / ((RectTransform)place.Panel.transform).rect.height;
                        if (size >= letters) continue;
                        letters = size;
                        least = card.id + (face == 1 ? ", sources" : "");
                        longest = card;
                    }
                }
                Debug.Log("LUCID art glass: " + name + ": " + (seen - off) + " of " + seen + " faces whole, the smallest letters " + letters.ToString("0.0") + " points, on " + least);
                if (off > 0 || letters < 11f) Debug.LogError("LUCID art glass: on the " + name + " " + off + " faces run off, or the letters are too small to read");
                place.Go(data.Start(), ctx);
                ctx.head.localRotation = Quaternion.identity;
                place.Panel.Show(longest, least.EndsWith("sources"), place.Where(longest.element), ctx.head, true);
                Shot(camera, folder, data.id + "-glass-" + name, wide * 2, high * 2, Camera.VerticalToHorizontalFieldOfView(up, (float)wide / high));
            }
            place.Panel.Hide();
            ArtLevel.Flat = false;
            ctx.head.localRotation = turned;
            camera.ResetAspect();
        }

        static void Shot(Camera camera, string folder, string name, int width, int height, float across, bool say = true)
        {
            Directory.CreateDirectory(folder);
            Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.aspect = (float)width / height;
            camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(across, camera.aspect);
            for (var pass = 0; pass < 2; pass++) camera.Render();
            RenderTexture.active = target;
            var still = new Texture2D(width, height, TextureFormat.RGB24, false);
            still.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            // Frames of a clip are many and end up in a film: a light file each. A still keeps every pixel.
            if (say) File.WriteAllBytes(Path.Combine(folder, name + ".png"), still.EncodeToPNG());
            else File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), still.EncodeToJPG(95));
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(still);
            if (say) Debug.Log("LUCID art still: " + name);
        }
    }
}
