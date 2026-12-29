using System;
using Lucid.Art;
using Lucid.Wonder;
using UnityEngine;

namespace LucidArtEditor
{
    /// Someone who is not there goes through the land as a person would with a headset on: reads the map, jumps, climbs on,
    /// rides, gets off, walks. Each step is checked. It says nothing of comfort or frame rate, which only a headset can.
    static class LandRehearsal
    {
        sealed class Host : IWonderHost
        {
            public Transform Rig, Head;
            public float Fastest, Dt = 1f / 72f;
            public int Refused;
            Vector3 Feet => new Vector3(Head.position.x, Rig.position.y, Head.position.z);
            // The app's own blink, when it is asked for: black in a ninth of a second, the move in the first black frame, and open again.
            public bool Blinks;
            public float Black { get; private set; }
            Action whenBlack;
            float blackTo, blackSpeed;
            public void Eyes()
            {
                Black = Mathf.MoveTowards(Black, blackTo, Dt * blackSpeed);
                if (Black < 1f || whenBlack == null) return;
                var act = whenBlack;
                whenBlack = null;
                act();
                (blackTo, blackSpeed) = (0f, 5f);
            }
            public bool Move(Vector3 feet, float yaw)
            {
                if (!Blinks) return Put(feet, yaw);
                if (whenBlack != null) return false;
                whenBlack = () => Put(feet, yaw);
                (blackTo, blackSpeed) = (1f, 9f);
                return true;
            }
            public bool Put(Vector3 feet, float yaw)
            {
                Rig.rotation = Quaternion.Euler(0f, yaw - (Head.eulerAngles.y - Rig.eulerAngles.y), 0f);
                Rig.position += feet - Feet;
                return true;
            }
            // The app's own limits: three meters a second for a walk, half a meter up or down.
            public bool Walk(Vector3 feet)
            {
                if (whenBlack != null) return false;
                var by = feet - Feet;
                if (new Vector2(by.x, by.z).magnitude / Dt > WonderContext.WalkSpeed * 1.05f || Mathf.Abs(by.y) > 0.5f) { Refused++; return false; }
                Rig.position += by;
                return true;
            }
            public bool Fly(Vector3 feet, float height)
            {
                if (whenBlack != null) return false;
                var by = feet - Feet;
                Fastest = Mathf.Max(Fastest, by.magnitude / Dt);
                Rig.position += by;
                return true;
            }
            public bool Rushing(Vector3 velocity, float height) => true;
            public void Feel(bool leftHand, float strength, float seconds, float hz) { }
            public void Resist(bool leftHand, TriggerFeel feel, float from, float strength) { }
            public void Music(float[][] chords, float bright, bool melody) { }
            public void Air(float sea, float wind) { }
            public void See(float far) { }
            public int Hooves;
            public float Astray;
            // Where a hoof is heard, against the road under it.
            public System.Func<Vector3, float> Off;
            public void Play(AudioClip clip, Vector3 at, float volume, float pitch, float near)
            {
                if (!clip.name.StartsWith("hoof-")) return;
                Hooves++;
                Astray = Mathf.Max(Astray, Off(at));
            }
            public void Note(Vector3 at, int note, float volume) { }
            public AudioSource Loop(AudioClip clip, Transform on, float volume, float near)
            {
                var s = new GameObject("Loop " + clip.name).AddComponent<AudioSource>();
                s.transform.SetParent(on != null ? on : Head, false);
                s.clip = clip;
                s.volume = volume;
                return s;
            }
            public AudioSource Speak(AudioClip clip, Transform on, float volume, float near) => null;
        }

        public static void Run(string folder, Action<Camera, string, string, int, int, float, bool> shot, bool paintings = false)
        {
            void Is(string what, bool ok) => Debug.Log("LUCID land: " + (ok ? "ok " : "FAIL ") + what);
            var host = new Host { Rig = new GameObject("Rig").transform, Head = new GameObject("Head").transform };
            host.Head.SetParent(host.Rig, false);
            host.Head.localPosition = new Vector3(0.3f, 1.65f, -0.2f);      // not in the middle of the room, as nobody ever is
            var camera = host.Head.gameObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 4000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            var at = new WonderContext(host.Rig, host.Head, host);
            // The land is gone through with the river as its only painting; the paintings have a round of their own.
            LandStage.Only = paintings ? null : "rhone";
            // In the app a painting's looks are read from disk between frames. Here there are no frames, and waiting for one would never end.
            foreach (var look in Resources.LoadAll<Material>(ArtMaterials.Folder.TrimEnd('/'))) ArtMaterials.Get(look.name);
            // The faces likewise. They are let go with the last place that has people, so they are looked after before every step.
            var faces = typeof(ArtFaces).GetField("read", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var shapes = Resources.Load<TextAsset>("LucidArtShapes/faces");
            if (faces == null || shapes == null) throw new Exception("LUCID land: FAIL where the faces are read has changed; without them every painting would be waited for in vain");
            var drawn = shapes.bytes;
            var world = new LandWorld();
            var began = DateTime.Now;
            world.Enter(at);
            Debug.Log("LUCID land: entered in " + (DateTime.Now - began).TotalSeconds.ToString("0.0") + " s");
            var land = world.Land;
            // The last few meters are left out: the wagon stops at its spot, and the horse then stands past it.
            host.Off = at_ => world.Carriage.Left < 6f ? 0f : Mathf.Max(land.FromRoad(at_.x, at_.z), Mathf.Abs(at_.y - land.Ground(at_.x, at_.z)));
            began = DateTime.Now;
            var swept = GC.CollectionCount(0);
            at.Left.Origin = at.Right.Origin = Vector3.zero;
            while (!world.Whole && (DateTime.Now - began).TotalSeconds < 120) { world.Tick(host.Dt, at); System.Threading.Thread.Sleep(8); }
            Is("the land grows around one in " + (DateTime.Now - began).TotalSeconds.ToString("0.0") + " s; slowest step " + world.Slowest, world.Whole);
            Debug.Log("LUCID land: long steps: " + string.Join("; ", world.Long));
            Debug.Log("LUCID land: memory was swept " + (GC.CollectionCount(0) - swept) + " times while it grew");

            // Where the left hand is, when it is not simply held in front.
            Func<Vector3> holds = null;
            void Hands()
            {
                var h = host.Head;
                at.Left.Tracked = at.Right.Tracked = true;
                at.Left.Origin = h.position + h.right * -0.24f - Vector3.up * 0.42f + h.forward * 0.42f;
                at.Left.Direction = h.forward;
                if (holds != null) at.Left.Origin = holds();
            }
            void Point(Vector3 to)
            {
                at.Right.Origin = host.Head.position + host.Head.right * 0.24f - Vector3.up * 0.35f + host.Head.forward * 0.28f;
                at.Right.Direction = (to - at.Right.Origin).normalized;
            }
            int changes = 0, unseen = 0;
            void Tick()
            {
                Hands();
                host.Eyes();
                var before = In() ? world.Stage.Spot.id : "";
                if (faces.GetValue(null) == null) faces.SetValue(null, drawn);
                var stood = host.Rig.position;
                world.Tick(host.Dt, at);
                // Whoever is carried takes their hand along. A jump is another matter: after one, they point anew.
                var carried = host.Rig.position - stood;
                if (carried.magnitude < 0.2f) at.Right.Origin += carried;
                at.Left.Select = at.Right.Select = false;
                if (!host.Blinks || before == (In() ? world.Stage.Spot.id : "")) return;
                changes++;
                if (host.Black >= 1f) unseen++;
                else Debug.Log("LUCID land: from '" + before + "' to '" + (In() ? world.Stage.Spot.id : "") + "' in the open, " + (host.Black * 100f).ToString("0") + "% black");
            }
            // Where on the map a name is: found by feeling over it, as a finger would.
            bool Find(string id)
            {
                for (var y = -0.24f; y <= 0.24f; y += 0.012f)
                    for (var x = -0.41f; x <= 0.41f; x += 0.012f)
                    {
                        Point(world.Map.Root.TransformPoint(new Vector3(x, y, 0f)));
                        Tick();
                        if (world.Map.Over != null && world.Map.Over.id == id) return true;
                    }
                return false;
            }
            // The grass comes on other threads: it is waited for, as someone standing there would wait.
            void Grows(string where)
            {
                var until = DateTime.Now.AddSeconds(30);
                Vector2 Off() => new Vector2(host.Head.position.x, host.Head.position.z) - (world.Grass?.Middle ?? Vector2.positiveInfinity);
                do { world.Tick(host.Dt, at); System.Threading.Thread.Sleep(4); } while (Off().magnitude > 30f && DateTime.Now < until);
                Is("grass stands around one " + where + ": " + (world.Grass?.Blades ?? 0) + " blades, " + (30.0 - (until - DateTime.Now).TotalSeconds).ToString("0.0") + " s; longest part " + world.Grass?.Longest.ToString("0.0") + " ms, " + world.Grass?.LongestPart, Off().magnitude <= 30f);
            }
            void Press() { at.Right.Select = true; Tick(); }
            void See(string name, float across = 95f) { Tick(); shot(camera, folder, "land-" + name, 1600, 1000, across, true); }
            void Turn(Vector3 to) { host.Rig.rotation *= Quaternion.Euler(0f, Quaternion.LookRotation(to - host.Head.position).eulerAngles.y - host.Head.eulerAngles.y, 0f); }
            Vector2 Here() => new Vector2(host.Head.position.x, host.Head.position.z);

            // Each finished painting in its own spot: by the map, how the wagon stands there, and out of it on foot.
            void Paintings()
            {
                void Walk(Func<bool> done, float most) { at.Left.Stick = new Vector2(0f, 1f); Until(done, most); at.Left.Stick = Vector2.zero; Rest(3); }
                void Put(Vector3 feet, Vector3 toward) { host.Put(feet, Mathf.Atan2(toward.x - feet.x, toward.z - feet.z) * Mathf.Rad2Deg); Rest(3); }
                bool Bare() => !In() && GameObject.Find("Plain land") != null;
                // Everyone still has a head, and the color is there at once.
                void Through(string door)
                {
                    int all = 0, bare = 0;
                    foreach (var worn in world.Stage.Place.Root.GetComponentsInChildren<MeshFilter>(true))
                        if (worn.name == "Face") { all++; if (worn.sharedMesh == null) bare++; }
                    Is(door + ", " + all + " people have heads and " + bare + " have none, and nothing has lost its color", all > 0 && bare == 0 && Shader.GetGlobalVector("_ArtWake") == Vector4.zero);
                }
                host.Blinks = true;
                var n = 60;
                foreach (var id in new[] { "yellow-house", "cafe-terrace", "night-cafe", "night-road", "starry-night", "rising-sun", "olive-trees", "poets-garden", "rhone" })
                {
                    world.Map.Open = true;
                    Is("the map finds " + id, Find(id));
                    Press();
                    var pressed = DateTime.Now;
                    Until(() => In() && world.Stage.Spot.id == id, 90f);
                    Is(id + " comes, " + (DateTime.Now - pressed).TotalSeconds.ToString("0.0") + " s after the press; slowest step " + world.Stage?.Place.Slowest, In() && world.Stage.Spot.id == id);
                    if (!In()) continue;
                    world.Map.Open = false;
                    host.Head.localRotation = Quaternion.identity;
                    Point(host.Head.position + host.Head.up * 9f);
                    Rest(72 * 9);
                    var start = world.Stage.Start().position;
                    Is("one stands where he stood, " + Vector3.Distance(new Vector3(Here().x, host.Rig.position.y, Here().y), start).ToString("0.00") + " m off, and the land is out of sight", Vector3.Distance(new Vector3(Here().x, host.Rig.position.y, Here().y), start) < 0.3f && GameObject.Find("Plain land") == null);
                    See(n++ + "-" + id, 80f);
                    var wagon = world.Carriage.Root.position;
                    var under = world.Stage.On(wagon).y;
                    if (id != "night-cafe") Is("the wagon stands on its ground there, within " + Mathf.Abs(wagon.y - under).ToString("0.00") + " m", Mathf.Abs(wagon.y - under) < 0.2f);
                    var moon = Shader.GetGlobalVector("_ArtMoon").y;
                    if (id == "starry-night") Is("his crescent is in the sky there", moon > 0f);
                    Turn(wagon);
                    See(n++ + "-" + id + "-wagon");
                    var spot = land.Of(id);
                    if (id == "night-cafe")
                    {
                        Until(() => world.Beyond != null && world.Beyond.Ready, 90f);
                        // Out by its door, onto the terrace that the other painting is of, and in again.
                        var step = PainterLand.Out(spot, 2.15f, -4.1f);
                        var street = PainterLand.Out(spot, 2.15f, -9f);
                        Put(new Vector3(step.x, start.y, step.y), new Vector3(street.x, 0f, street.y));
                        Walk(() => world.Stage != null && world.Stage.Spot.id == "cafe-terrace", 8f);
                        var off = PainterLand.Own(spot, Here().x, Here().y);
                        Is("one walks out of its door onto the terrace, " + off.x.ToString("0.0") + ", " + off.y.ToString("0.0"), In() && world.Stage.Spot.id == "cafe-terrace" && Mathf.Abs(off.x - 2.15f) < 0.5f && off.y > -6f);
                        Through("on the terrace");
                        See(n++ + "-out-of-the-door");
                        Until(() => world.Beyond != null && world.Beyond.Ready, 90f);
                        var outside = In() && world.Stage.Spot.id == "cafe-terrace";
                        var room = PainterLand.Out(spot, 2.15f, 2f);
                        Put(new Vector3(Here().x, host.Rig.position.y, Here().y), new Vector3(room.x, 0f, room.y));
                        Walk(() => world.Stage != null && world.Stage.Spot.id == "night-cafe", 8f);
                        Is("and back in by it, feet " + (host.Rig.position.y - start.y).ToString("0.00") + " m from the floor", outside && In() && world.Stage.Spot.id == "night-cafe" && Mathf.Abs(host.Rig.position.y - start.y) < 0.03f);
                        Through("back in the Night Café");
                        See(n++ + "-in-by-the-door");
                        continue;
                    }
                    // To the edge where the road comes in, and over it.
                    var stop = Array.Find(land.stops, s => s.id == id);
                    Vector2 edge, far;
                    if (spot.radius > 0f)
                    {
                        var out_ = (new Vector2(stop.x, stop.z) - new Vector2(spot.x, spot.z)).normalized;
                        edge = new Vector2(spot.x, spot.z) + out_ * (spot.radius - 4f);
                        far = edge + out_ * 30f;
                    }
                    else if (spot.doors.Length > 0)
                    {
                        // Each way out is tried but the last, which is left for below.
                        var many = spot.doors.Length / 4;
                        edge = far = default;
                        for (var i = 0; i < many; i++)
                        {
                            var turn = spot.doors[i * 4 + 2] * Mathf.Deg2Rad;
                            Vector2 by_ = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), at_ = new Vector2(spot.doors[i * 4], spot.doors[i * 4 + 1]);
                            edge = PainterLand.Out(spot, at_.x - by_.x * 2.5f, at_.y - by_.y * 2.5f);
                            far = PainterLand.Out(spot, at_.x + by_.x * 30f, at_.y + by_.y * 30f);
                            if (i == many - 1) break;
                            Put(world.Stage.On(new Vector3(edge.x, 0f, edge.y)), new Vector3(far.x, 0f, far.y));
                            Walk(Bare, 20f);
                            Is("one walks out of " + id + " by one side, " + PainterLand.Off(spot, Here().x, Here().y).ToString("0.0") + " m from it", Bare() && PainterLand.Off(spot, Here().x, Here().y) > 5f);
                            Rest(40);
                            Is("and is not at once back in it", Bare());
                            world.Map.Open = true;
                            Find(id);
                            Press();
                            Until(() => In() && world.Stage.Spot.id == id, 90f);
                            world.Map.Open = false;
                        }
                    }
                    else
                    {
                        var o = PainterLand.Own(spot, stop.x, stop.z);
                        var b = spot.bounds;
                        var in_ = new Vector2(Mathf.Clamp(o.x, b[0] + 3.5f, b[1] - 3.5f), Mathf.Clamp(o.y, b[2] + 3.5f, b[3] - 3.5f));
                        edge = PainterLand.Out(spot, in_.x, in_.y);
                        var on = new Vector2(Mathf.Clamp(o.x, b[0], b[1]), Mathf.Clamp(o.y, b[2], b[3]));
                        var way = Mathf.Abs(on.x - in_.x) > Mathf.Abs(on.y - in_.y) ? new Vector2(on.x - in_.x, 0f) : new Vector2(0f, on.y - in_.y);
                        far = PainterLand.Out(spot, in_.x + way.normalized.x * 30f, in_.y + way.normalized.y * 30f);
                    }
                    Put(world.Stage.On(new Vector3(edge.x, 0f, edge.y)), new Vector3(far.x, 0f, far.y));
                    if (id != "rhone") Walk(Bare, 20f);
                    else { var quay = world.Stage.Place.Root.TransformPoint(new Vector3(-0.8f, 0f, -30f)); Turn(new Vector3(quay.x, host.Head.position.y, quay.z)); Walk(Bare, 20f); }
                    Is("one walks out of " + id + " onto the land, " + PainterLand.Off(spot, Here().x, Here().y).ToString("0.0") + " m from it, feet " + (host.Rig.position.y - land.Ground(Here().x, Here().y)).ToString("0.00") + " m over the ground", Bare() && !land.Wet(Here().x, Here().y));
                    Is("and the land has its own sky", Shader.GetGlobalVector("_ArtShadeOver") == Vector4.zero && Shader.GetGlobalVector("_ArtMoon").y < 0f);
                    Until(() => world.Grass != null && (world.Grass.Middle - Here()).magnitude < 30f, 30f);
                    int blades = 0, lost = 0;
                    foreach (var f in GameObject.Find("Van Gogh's land").GetComponentsInChildren<MeshFilter>())
                    {
                        if (f.sharedMesh == null) lost++;
                        else if (f.sharedMesh.name == "grass") blades++;
                    }
                    Is("the land has all its shapes after " + id + ", " + blades + " of them grass", lost == 0 && blades > 0 == (id != "cafe-terrace"));      // none grows in the streets of a town
                    See(n++ + "-" + id + "-left");
                    if (spot.radius <= 0f) continue;
                    // Back up the hill on foot: it goes on from where one is.
                    Until(() => world.Stage != null && world.Stage.Ready, 90f);
                    Turn(new Vector3(spot.x, host.Head.position.y, spot.z));
                    var before = Here();
                    Walk(In, 20f);
                    Is("one walks back into it and on from there, " + Vector2.Distance(before, Here()).ToString("0.0") + " m on", In() && Vector2.Distance(before, Here()) < 12f);
                    Turn(new Vector3(spot.x, host.Head.position.y, spot.z));
                    Rest(72 * 8);
                    See(n++ + "-" + id + "-foot");
                }
                // Out on the river in his boat, back to the quay by the map, and from the boat straight to another painting.
                world.Map.Open = true;
                Find("rhone");
                Press();
                Until(() => In() && world.Stage.Spot.id == "rhone", 90f);
                Rest(72 * 9);
                if (In() && world.Stage.Place.World is Rhone river)
                {
                    var quay = world.Stage.Start().position;
                    Vector3 Boards() => world.Stage.Place.Root.TransformPoint(river.Spot);
                    float Astray() { var b = Boards(); return new Vector3(Here().x - b.x, host.Rig.position.y - b.y, Here().y - b.z).magnitude; }
                    void Aboard(string how)
                    {
                        world.Map.Open = false;
                        Turn(Boards());
                        Point(Boards());
                        Rest(3);
                        Press();
                        Rest(40);
                        Is("one gets into the boat " + how + ", " + Astray().ToString("0.00") + " m from its spot", world.Stage.Afloat && Astray() < 0.3f);
                        Point(host.Head.position + host.Head.up * 9f);
                    }
                    // On foot: from the bank over the plank to the boat's spot, and back ashore, all by the stick.
                    var painted = world.Stage.Place.Root;
                    var no = host.Refused;
                    Put(painted.TransformPoint(new Vector3(-1.35f, river.Ground(-1.35f, 15.2f), 15.2f)), painted.TransformPoint(river.PlankFoot));
                    Walk(() => Vector2.Distance(Here(), new Vector2(painted.TransformPoint(river.PlankFoot).x, painted.TransformPoint(river.PlankFoot).z)) < 0.15f, 20f);
                    var crossed = false;
                    Turn(Boards());
                    Walk(() => { crossed |= river.OnTheWay; return world.Stage.Afloat; }, 20f);
                    Is("one walks over the plank into the boat, " + Astray().ToString("0.00") + " m from its spot; " + (host.Refused - no) + " steps refused", In() && crossed && world.Stage.Afloat && river.Moored && Astray() < 0.3f && host.Refused == no);
                    Turn(painted.TransformPoint(river.PlankFoot));
                    Walk(() => !world.Stage.Afloat && !river.OnTheWay && painted.InverseTransformPoint(host.Head.position).z < 18.2f, 20f);
                    var ashore = painted.InverseTransformPoint(host.Head.position);
                    Is("and back over it onto the bank, not out of the painting; " + (host.Refused - no) + " steps refused", In() && !world.Stage.Afloat && river.Open(ashore.x, ashore.z) && host.Refused == no);
                    Put(quay, Boards());
                    Aboard("by its ring, seen from the quay");
                    var from = Here();
                    var refused = host.Refused;
                    var most = 0f;
                    var level = 0f;
                    // Rowed the whole time with the stick, toward where one looks: that would walk one out of a painting on land.
                    at.Left.Stick = new Vector2(0f, 1f);
                    for (var i = 0; i < 72 * 60 && In(); i++) { Tick(); most = Mathf.Max(most, Astray()); level = Mathf.Max(level, Mathf.Abs(host.Rig.position.y - Boards().y)); }
                    at.Left.Stick = Vector2.zero;
                    Is("a minute with the stick takes one " + Vector2.Distance(from, Here()).ToString("0") + " m out on the river, never more than " + most.ToString("0.00") + " m from the boat's spot nor " + level.ToString("0.000") + " m off its boards; " + (host.Refused - refused) + " steps refused",
                        In() && world.Stage.Afloat && Vector2.Distance(from, Here()) > 12f && most < 0.3f && level < 0.02f && host.Refused == refused);
                    // A headset that finds its place anew jumps. The app refuses a step that long, so this needs its blink.
                    Rest(72 * 10);
                    host.Put(new Vector3(Here().x + 3f, host.Rig.position.y, Here().y), host.Head.eulerAngles.y);
                    Rest(72);
                    Is("a headset that jumps three meters on the river is set back in the boat, " + Astray().ToString("0.00") + " m from its spot", In() && world.Stage.Afloat && Astray() < 0.3f);
                    // The left hand has the map everywhere else.
                    holds = () => river.Grip(0);
                    Rest(3);
                    at.Left.Grip = 1f;
                    Rest(6);
                    Is("a hand that closes on the left oar does not take the map out", river.OarsOut >= 1f && !world.Map.Open);
                    at.Left.Grip = 0f;
                    holds = null;
                    Rest(6);
                    at.Left.Grip = 1f; Tick(); at.Left.Grip = 0f; Tick();
                    var out_ = world.Map.Open;
                    at.Left.Grip = 1f; Tick(); at.Left.Grip = 0f; Tick();
                    Is("and closed on nothing it does, and puts it away", out_ && !world.Map.Open);
                    Turn(world.Stage.Place.Root.TransformPoint(new Vector3(0f, 0f, 90f)));
                    See("90-rhone-afloat");
                    Turn(quay);
                    See("91-rhone-afloat-back");
                    var wagon = world.Carriage.Root.position;
                    Point(wagon + Vector3.up);
                    Press();
                    Rest(20);
                    Is("the wagon is not climbed onto from the river", !world.Aboard && In());
                    world.Map.Open = true;
                    Is("the map can be read in the boat", Find("rhone"));
                    Press();
                    Rest(40);
                    Is("the river on the map takes one back to the quay, " + Vector3.Distance(new Vector3(Here().x, host.Rig.position.y, Here().y), quay).ToString("0.00") + " m from where he stood, and the boat is at its post", In() && !world.Stage.Afloat && river.Moored && Vector3.Distance(new Vector3(Here().x, host.Rig.position.y, Here().y), quay) < 0.3f);
                    Aboard("a second time");
                    Rest(72 * 20);
                    Is("the river takes one out by itself", In() && world.Stage.Afloat && !river.Moored);
                }
                else Is("the Rhône is there for a ride", false);
                // From one painting to the next by wagon. The two stand near enough that both could be around one at once.
                world.Map.Open = true;
                Is("the map finds yellow-house from the moving boat", Find("yellow-house"));
                var over = world.Map.Over?.id;
                Press();
                Debug.Log("LUCID land: the press from the boat: over '" + over + "' before it and '" + world.Map.Over?.id + "' in it");
                Until(() => In() && world.Stage.Spot.id == "yellow-house", 90f);
                Is("and from the boat the map takes one to another painting", In() && world.Stage.Spot.id == "yellow-house" && !world.Stage.Afloat);
                Rest(30);
                var by = world.Carriage.Root.TransformPoint(new Vector3(2.4f, 0f, 1f));
                Put(world.Stage.On(by), world.Carriage.Root.position);
                world.Map.Open = false;
                Point(world.Carriage.Root.TransformPoint(new Vector3(0f, 1f, 0.9f)));
                Press();
                Is("one climbs on inside the Yellow House's square", world.Aboard && In());
                world.Map.Open = true;
                Find("rhone");
                Press();
                Rest(20);
                Is("and rides out of it over the land", world.Carriage.Moving && Bare());
                for (var i = 0; world.Carriage.Moving && i < 72 * 400; i++) { Tick(); if (i % 8 == 0) System.Threading.Thread.Sleep(1); }
                Until(In, 60f);
                Is("to the Rhône, and into that", world.Aboard && In() && world.Stage.Spot.id == "rhone");
                Is("a painting is only ever shown or put away while the eyes are closed: " + unseen + " of " + changes + " times", changes > 20 && unseen == changes);
                host.Blinks = false;
            }

            Hands();
            Point(host.Head.position + host.Head.forward * 9f);
            Tick();
            if (paintings) { Paintings(); world.Leave(); Is("the paintings leave nothing behind", GameObject.Find("Van Gogh's land") == null && GameObject.Find("Art place: rhone") == null); return; }
            Is("one starts at the Yellow House, " + PainterLand.Off(land.Of("yellow-house"), Here().x, Here().y).ToString("0") + " m from it", PainterLand.Off(land.Of("yellow-house"), Here().x, Here().y) < 10f);
            Is("the map is out", world.Map.Open);
            Grows("at the Yellow House");
            // A minute and a half of standing still: gusts come and go, and between them it is close to quiet.
            float calm = 0f, gust = 0f, bent = 0f;
            for (var i = 0; i < 72 * 90; i++)
            {
                world.Tick(host.Dt, at);
                var blows = world.Breeze.At(host.Head.position);
                bent = Mathf.Max(bent, blows);
                gust = Mathf.Max(gust, world.Sound.Gust);
                if (i > 720 && blows < 0.01f && world.Breeze.Heard(host.Head.position, out _) < 0.01f) calm = Mathf.Max(calm, world.Sound.Still + world.Sound.Gust);
            }
            Is("a gust bends the grass by " + bent.ToString("0.00") + " and is heard at " + gust.ToString("0.00") + "; between gusts it is never louder than " + calm.ToString("0.000"), bent > 0.4f && gust > 0.08f && calm < 0.06f);
            host.Head.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Is("the map knows The Starry Night", Find("starry-night"));
            See("21-map");
            foreach (var some in new[] { land.places, land.finds })
                foreach (var p in some)
                {
                    if (!Find(p.id)) { Is("the map has " + p.id, false); continue; }
                    Press();
                    float far = PainterLand.Off(p, Here().x, Here().y), up = host.Rig.position.y - land.Ground(Here().x, Here().y);
                    var wagon = world.Carriage.Root.position;
                    if (far > 135f || Mathf.Abs(up) > 0.3f || land.Wet(Here().x, Here().y) || Vector2.Distance(Here(), new Vector2(wagon.x, wagon.z)) > 6f)
                        Is("a jump to " + p.id + ": " + far.ToString("0") + " m off, feet " + up.ToString("0.00") + " m over the ground", false);
                }
            Is("a jump to every place and find was tried", true);
            // Nothing of the fields lies on a road. Beside a place or a find its own ground may.
            Physics.SyncTransforms();
            int spots_ = 0, over_ = 0;
            var first_ = "";
            foreach (var r in land.roads)
                for (var i = 0; i + 3 < r.points.Length; i += 2)
                {
                    Vector2 a = new Vector2(r.points[i], r.points[i + 1]), b = new Vector2(r.points[i + 2], r.points[i + 3]), way = (b - a).normalized;
                    for (var d = 1f; d < (b - a).magnitude; d += 0.7f)
                        for (var w = -2f; w <= 2f; w += 1f)
                        {
                            var p = a + way * d + new Vector2(way.y, -way.x) * w;
                            if (Array.Exists(land.places, o => PainterLand.Off(o, p.x, p.y) < 3f) || Array.Exists(land.finds, o => PainterLand.Off(o, p.x, p.y) < 3f)) continue;
                            if (!Physics.Raycast(new Vector3(p.x, land.Ground(p.x, p.y) + 1.2f, p.y), Vector3.down, out var hit, 3f)) continue;
                            spots_++;
                            // The road cannot be felt, but its height is known.
                            var above = hit.point.y - land.Bed(p.x, p.y) - (0.18f - 0.04f * Mathf.Abs(w));
                            if (above < 0.02f || hit.collider.name.StartsWith("bridge")) continue;
                            if (over_++ == 0) first_ = hit.collider.name + " at " + p + ", " + above.ToString("0.00") + " m over it";
                        }
                }
            Is("the road is on top at " + spots_ + " spots of it, and under something at " + over_ + (over_ > 0 ? ", first " + first_ : ""), spots_ > 5000 && over_ == 0);

            Find("red-vineyard");
            Press();
            Rest(240);
            // Small things far off are left out, and none that is near.
            int gone = 0, wrong = 0;
            foreach (var piece in GameObject.Find("Plain land").GetComponentsInChildren<MeshRenderer>())
                if (piece.forceRenderingOff) { gone++; if (piece.bounds.SqrDistance(host.Head.position) < 250f * 250f) wrong++; }
            Is("of " + world.Far.Count + " small things " + gone + " are too far off to draw, and " + wrong + " of those are near", gone > 0 && gone == world.Far.Hidden && wrong == 0);

            Find("yellow-house");
            Press();
            at.Left.Grip = 1f; Tick(); at.Left.Grip = 0f; Tick();
            Is("a squeeze puts the map away", !world.Map.Open);
            Turn(world.Carriage.Root.position);
            See("22-wagon-waits");
            Point(world.Carriage.Root.TransformPoint(new Vector3(0f, 1f, 0.9f)));
            Press();
            Is("one climbs on", world.Aboard && (host.Rig.position - world.Carriage.Floor.position).magnitude < 1f);
            Is("and the map says how long the ride is", Find("night-road"));
            See("23-aboard");
            Press();
            Is("it sets off", world.Carriage.Moving);
            var ticks = 0;
            float drift = 0f, spot = 0f, loud = 0f, soft = 1f, before = world.Sound.Rolling;
            var hooves = world.Sound.Hooves;
            host.Hooves = 0;
            host.Astray = 0f;
            for (; world.Carriage.Moving && ticks < 72 * 400; ticks++)
            {
                Point(host.Head.position + host.Head.forward * 9f + Vector3.up * 5f);
                Tick();
                var in_ = world.Carriage.Floor.InverseTransformPoint(new Vector3(host.Head.position.x, host.Rig.position.y, host.Head.position.z));
                if (ticks == 0) spot = in_.z;
                drift = Mathf.Max(drift, Mathf.Abs(in_.z - spot) + Mathf.Abs(in_.y));
                if (ticks == 72 * 60) { world.Map.Open = false; See("24-riding"); world.Map.Open = true; }
                if (world.Carriage.Speed > land.speed * 0.9f) { loud = Mathf.Max(loud, world.Sound.Rolling); soft = Mathf.Min(soft, world.Sound.Rolling); }
            }
            Is("it gets there in " + (ticks / 72f).ToString("0") + " s, at most " + host.Fastest.ToString("0.0") + " m a second", !world.Carriage.Moving && PainterLand.Off(land.Of("night-road"), Here().x, Here().y) < 12f && host.Fastest < land.speed * 1.2f);
            hooves = world.Sound.Hooves - hooves;
            for (var i = 0; i < 72; i++) Tick();
            Is("its wheels are heard from " + soft.ToString("0.00") + " to " + loud.ToString("0.00") + " on the way, and not as it stands", before == 0f && soft > 0f && loud > soft * 2f && loud < 0.4f && world.Sound.Rolling == 0f);
            // Four to a stride, and a stride is 2.8 m at a trot and 1.7 at a walk.
            var road_ = world.Carriage.Way.Length;
            Is("each one plays its recording, " + host.Hooves + " in all, at most " + host.Astray.ToString("0.0") + " m from the middle of the road", host.Hooves == hooves && host.Astray < 3f);
            Is("a hoof is heard " + hooves + " times on " + road_.ToString("0") + " m of road", hooves > road_ / 2.8f * 4f * 0.97f && hooves < road_ / 1.7f * 4f);
            Is("one keeps one's spot in the wagon, within " + (drift * 100f).ToString("0.0") + " cm", drift < 0.05f);
            world.Map.Open = false;
            Point(host.Head.position + host.Head.right * 2.5f - Vector3.up * 1.6f);
            Press();
            Is("one gets off", !world.Aboard);
            var from = Here();
            var steps = world.Sound.Steps;
            at.Left.Stick = new Vector2(0f, 1f);
            for (var i = 0; i < 72 * 5; i++) Tick();
            at.Left.Stick = Vector2.zero;
            steps = world.Sound.Steps - steps;
            Is("and hears " + steps + " steps of one's own", steps >= 9 && steps <= 20);
            Is("and walks " + Vector2.Distance(from, Here()).ToString("0.0") + " m in five seconds, " + host.Refused + " steps refused", Vector2.Distance(from, Here()) > 6f && host.Refused == 0);
            See("25-on-foot");
            Grows("at the end of the ride");

            // The Rhône, finished: by the map, on foot, out along the road, and once more by wagon.
            void Until(Func<bool> done, float most)
            {
                var end = DateTime.Now.AddSeconds(most);
                while (!done() && DateTime.Now < end) { Tick(); System.Threading.Thread.Sleep(2); }
            }
            bool In() => world.Stage != null && world.Stage.Shown;
            void Rest(int ticks_) { for (var i = 0; i < ticks_; i++) Tick(); }
            var air = Shader.GetGlobalVector("_ArtAir");
            world.Map.Open = true;
            Find("rhone");
            Press();
            var asked = DateTime.Now;
            Until(In, 90f);
            Is("the painted Rhône comes, " + (DateTime.Now - asked).TotalSeconds.ToString("0.0") + " s after the press; slowest step " + world.Stage?.Place.Slowest, In());
            world.Map.Open = false;
            host.Head.localRotation = Quaternion.identity;
            Point(host.Head.position + host.Head.up * 9f);
            Rest(72 * 9);
            See("26-rhone", 80f);
            Is("the land is out of sight", GameObject.Find("Plain land") == null);
            Turn(world.Carriage.Root.position + world.Carriage.Root.forward * 2f);
            See("27-rhone-wagon");
            var quay = world.Stage.Place.Root.TransformPoint(new Vector3(-0.8f, 0f, -30f));
            Turn(quay);
            at.Left.Stick = new Vector2(0f, 1f);
            Until(() => !In(), 20f);
            at.Left.Stick = Vector2.zero;
            Is("one walks out along the road", !In() && GameObject.Find("Plain land") != null);
            Rest(3);
            Is("and the land has its own light again", Shader.GetGlobalVector("_ArtShadeOver") == Vector4.zero && Shader.GetGlobalVector("_ArtAir") != air);
            See("28-rhone-left");
            world.Map.Open = true;
            Find("yellow-house");
            Press();
            Rest(5);
            world.Map.Open = false;
            Point(world.Carriage.Root.TransformPoint(new Vector3(0f, 1f, 0.9f)));
            Press();
            Is("one climbs on at the Yellow House", world.Aboard);
            Find("rhone");
            Press();
            for (ticks = 0; world.Carriage.Moving && ticks < 72 * 400; ticks++) { Tick(); if (ticks % 8 == 0) System.Threading.Thread.Sleep(1); }
            Until(In, 60f);
            Is("the wagon brings one to it in " + (ticks / 72f).ToString("0") + " s", In() && world.Aboard);
            world.Map.Open = false;
            Rest(72 * 9);
            Is("still standing in the wagon", (host.Rig.position - world.Carriage.Floor.position).magnitude < 1.5f && Mathf.Abs(host.Rig.position.y - world.Carriage.Floor.position.y) < 0.05f);
            Turn(world.Stage.Place.Root.TransformPoint(new Vector3(0f, 0f, 60f)));
            See("29-rhone-by-wagon");
            Point(world.Carriage.Root.TransformPoint(new Vector3(3f, 0f, 1f)));
            Press();
            Rest(3);
            Is("one gets off onto the quay", !world.Aboard && In() && Vector2.Distance(Here(), new Vector2(world.Stage.Start().position.x, world.Stage.Start().position.z)) < 1f);
            world.Map.Open = true;
            Find("starry-night");
            Press();
            Rest(3);
            Is("and a jump leaves it for The Starry Night's hill", !In() && GameObject.Find("Plain land") != null && PainterLand.Off(land.Of("starry-night"), Here().x, Here().y) < 135f);
            world.Leave();
            Is("and leaves nothing behind", GameObject.Find("Van Gogh's land") == null);
            // Someone who changes their mind while the land is still being painted.
            int kept = ArtPiles.Held, most = 0;
            world = new LandWorld();
            world.Enter(at);
            for (var i = 0; i < 90; i++) { world.Tick(host.Dt, at); System.Threading.Thread.Sleep(8); most = Mathf.Max(most, ArtPiles.Held); }
            var half = !world.Whole;
            world.Leave();
            began = DateTime.Now;
            while (ArtPiles.Held > kept && (DateTime.Now - began).TotalSeconds < 30) System.Threading.Thread.Sleep(50);
            Is("one who leaves before it is whole leaves nothing held: " + (ArtPiles.Held - kept) + " of " + (most - kept) + ", " + (DateTime.Now - began).TotalSeconds.ToString("0.0") + " s later", half && most > kept && ArtPiles.Held <= kept);
        }
    }
}
