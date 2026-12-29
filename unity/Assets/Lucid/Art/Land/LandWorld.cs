using Lucid.Wonder;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lucid.Art
{
    /// Van Gogh's places as one open land to walk about in, a wagon that goes by road between them, and a map in the hand that
    /// takes one straight to a picture. On the wheel it is JOURNEY, in his list.
    public sealed class LandWorld : IWonderPlace, IWonderListed
    {
        const float Boards = 5f;                    // how near the wagon must be to climb on, in meters
        const float Brisk = 2f;                     // it is a large land; a brisk walk, and the app allows three

        PainterLand land;
        Transform root, plain;
        PlainLand fields;
        System.Collections.Generic.IEnumerator<string> rising;
        /// True once all of the land is there. One can walk, ride and read the map before that.
        public bool Whole => rising == null;
        /// The slowest step of it so far, for a test to read.
        public string Slowest { get; private set; }
        double slowest;
        /// Every step over 6 ms, with what else went on in it, for a test to read.
        public readonly System.Collections.Generic.List<string> Long = new System.Collections.Generic.List<string>();
        const double Share = 3.0;                    // the most it may add to a frame, in milliseconds

        void Grow()
        {
            var began = Time.realtimeSinceStartupAsDouble;
            double Spent() => (Time.realtimeSinceStartupAsDouble - began) * 1000.0;
            while (rising != null && Spent() < Share)
            {
                var before = Spent();
                var swept = System.GC.CollectionCount(0);
                if (!rising.MoveNext()) { rising = null; return; }
                if (Spent() - before > slowest) { slowest = Spent() - before; Slowest = rising.Current + " " + slowest.ToString("0.0") + " ms"; }
                if (Spent() - before > 6.0) Long.Add(rising.Current + " " + (Spent() - before).ToString("0.0") + " ms, " + (System.GC.CollectionCount(0) - swept) + " sweeps");
                if (rising.Current == "") return;
            }
        }
        LandCarriage carriage;
        LandMap map;
        LandFar far;
        LandSound sound;
        LandGrass grass;
        GameObject blade;
        /// The one breeze that crosses all of the land.
        readonly ArtBreeze breeze = new ArtBreeze();
        /// For a test to read.
        public LandGrass Grass => grass;
        public ArtBreeze Breeze => breeze;
        /// For a test to read.
        public LandSound Sound => sound;
        ArtWalk walk;
        VolumeProfile look;
        ArtContext now;
        bool aboard, gripped, told;
        float clock;

        public string Id => "van-gogh";
        public string Title => "JOURNEY";
        public string List => "VAN GOGH";
        /// For a test to read.
        public bool Aboard => aboard;
        public LandCarriage Carriage => carriage;
        public LandMap Map => map;
        public LandFar Far => far;
        public PainterLand Land => land;
        /// The painting that is near or around the person, if any.
        public LandStage Stage => stage;
        public LandStage Beyond => beyond;

        const float Near_ = 160f, Gone = 240f;       // where a painting begins to be built, and where it is let go, in meters
        LandStage stage;
        LandStage beyond;                            // behind a door of the painting someone is in, or in front of its own
        readonly LandKept bare = new LandKept();
        bool jumped;                                 // they come by the map, and not on foot
        PainterLand.Place wanted;
        float pointedAt, pushed, since;
        System.Action swap;                          // what is done while the eyes are closed
        Vector3 swapAt, rigWas;

        public void Enter(WonderContext at)
        {
            ArtReady.Learn(typeof(LandWorld));
            at.See(4000f);
            at.Air(0f, 0f);
            at.Music(new[] { new float[0] }, 0f, false);
            RenderSettings.skybox = null;
            land = PainterLand.Load("van-gogh");
            root = new GameObject("Van Gogh's land").transform;
            Pigments();
            LandLight.Quiet();
            plain = new GameObject("Plain land").transform;
            plain.SetParent(root, false);
            fields = new PlainLand(land);
            rising = fields.Rise(plain, true).GetEnumerator();
            rising.MoveNext();
            carriage = new LandCarriage(land, root);
            map = new LandMap(land, root) { Open = true };
            walk = new ArtWalk(root, (x, z) => land.Ground(x, z) + Crown(x, z), Dry) { Pace = Brisk };
            now = new ArtContext { rig = at.Rig, head = at.Head, step = to => { if (!aboard) Step(at, to); },
                feel = (hand, strong, seconds) => at.Feel(hand == 0, strong, seconds, seconds < 0.03f ? 60f : 170f),
                play = (clip, where, volume, pitch, near) => at.Play(clip, where, volume, pitch, near),
                speak = clip => at.Speak(clip, null, 0.85f),
                loop = (clip, on, volume, near) => at.Loop(clip, on, volume, near),
                move = (feet, yaw) => at.RequestMove(feet, yaw),
            };
            sound = new LandSound(land, walk, carriage, () => now);
            aboard = gripped = told = false;
            clock = 0f;
            Arrive(at, land.Of("yellow-house"));
            Physics.SyncTransforms();
            Light(at);
            blade = ArtGrass.Meet(root, LandGrass.Look);
        }

        /// A road lies a hand higher than the fields beside it.
        float Crown(float x, float z) => 0.16f * Mathf.Clamp01((2.5f - land.FromRoad(x, z)) / 1.5f);

        bool Dry(float x, float z) => !land.Wet(x, z) || land.FromRoad(x, z) < 2.5f;

        /// Beside the road that leads to a place, on its side of it and facing it, with the wagon waiting there.
        void Arrive(WonderContext at, PainterLand.Place to)
        {
            // A painting that is ready is stepped straight into.
            if (stage != null && stage.Ready && stage.Spot == to)
            {
                Park(to);
                InTo(at, stage.Start());
                return;
            }
            // One that is being built for somewhere else makes way.
            if (stage != null && !stage.Shown && stage.Spot != to && LandStage.Can(to)) Conceal();
            jumped = LandStage.Can(to);
            if (jumped) wanted = to;
            Park(to);
            var aim = Middle(to);
            var side = carriage.Root.InverseTransformPoint(new Vector3(aim.x, 0f, aim.y)).x < 0f ? -1f : 1f;
            Down(at, side, aim);
        }

        /// The wagon waits on the road that leads to a place.
        void Park(PainterLand.Place to)
        {
            // What is inside another place is reached through it.
            var by = string.IsNullOrEmpty(to.inside) ? to : land.Of(to.inside);
            var stop = System.Array.Find(land.stops, s => s.id == by.id);
            var near = stop != null ? new Vector2(stop.x, stop.z) : new Vector2(to.x, to.z);
            carriage.Wait(near);
            // On a bridge there is no bank to stand on: the wagon waits a little way along the road instead.
            var along = carriage.Root.forward;
            for (var i = 1; i <= 8 && !Bank(1f) && !Bank(-1f); i++) carriage.Wait(near - new Vector2(along.x, along.z) * (6f * i));
        }

        // ---- the finished paintings ----

        bool Inside => stage != null && stage.Shown;
        /// In the painting's own boat. A stick rows it, so it walks nobody out onto the land, and the wagon is out of reach.
        bool Afloat => stage != null && stage.Afloat;

        /// Moves the person behind a blink, and changes what is around them in that same moment.
        bool Behind(WonderContext at, Vector3 feet, float yaw, System.Action then)
        {
            if (swap != null) return false;
            rigWas = at.Rig.position;
            // Someone who is hardly moved, at a door or on a hill, is still moved a little: it is how the moment is known.
            if (Mathf.Abs(rigWas.y - feet.y) < 0.001f) feet.y += 0.002f;
            if (!at.RequestMove(feet, yaw)) return false;
            swap = then;
            swapAt = feet;
            since = 0f;
            return true;
        }

        void InTo(WonderContext at, Pose start)
        {
            if (Inside) { at.RequestMove(start.position, start.rotation.eulerAngles.y); return; }
            Behind(at, start.position, start.rotation.eulerAngles.y, () => { aboard = false; Reveal(); });
        }

        void Reveal()
        {
            plain.gameObject.SetActive(false);
            bare.Take();
            jumped = false;
            Show();
        }

        void Show(bool whole = false)
        {
            stage.Show(ArtWalk.Feet(now), whole);
            LandStage.Dim(carriage.Root, LandLight.Dim(stage.Spot.hour));
        }

        /// Through a door into the painting on the other side of it. The two share the doorway, so on foot nobody is moved.
        void Cross(WonderContext at, Vector3 feet, float yaw)
        {
            var to = beyond;
            Behind(at, feet, yaw, () =>
            {
                if (beyond != to || stage == null) return;
                beyond = null;
                stage.Leave();
                stage = to;
                Show(true);
            });
        }

        /// The painting that is behind a door of this one, or that this one is behind a door of.
        PainterLand.Place Neighbor(PainterLand.Place p)
        {
            foreach (var q in land.places)
                if ((q.id == p.inside || !string.IsNullOrEmpty(q.inside) && q.inside == p.id) && LandStage.Can(q)) return q;
            return null;
        }

        LandStage Stand(PainterLand.Place p, WonderContext at)
        {
            var stop = Stop(p);
            return new LandStage(land, p, new Vector3(stop.x, land.Ground(stop.x, stop.y) + Crown(stop.x, stop.y), stop.y), at.Head);
        }

        /// Back to the open land. The painting is let go, and built again if the person stays near it.
        void Conceal()
        {
            if (stage == null) return;
            var shown = stage.Shown;
            beyond?.Leave();
            beyond = null;
            stage.Leave();
            stage = null;
            wanted = null;
            if (!shown) return;
            bare.Put();
            LandLight.Quiet();
            plain.gameObject.SetActive(true);
            LandStage.Dim(carriage.Root, 1f);
            Physics.SyncTransforms();
        }

        /// Builds the painting someone is coming to, lets go of one they have left, and lets them in and out on foot.
        void Paintings(float dt, WonderContext at)
        {
            if (swap != null)
            {
                since += dt;
                var feet = ArtWalk.Feet(now);
                feet.y = swapAt.y;
                // The app moves them in the one frame their eyes are closed, and nothing else moves them until then. That is the moment, and
                // no other: a painting shown for the first time can hold its picture for a second. If it never comes, nothing changes.
                if ((feet - swapAt).magnitude < 0.4f && at.Rig.position != rigWas)
                {
                    var then = swap;
                    swap = null;
                    then();
                }
                else if (since > 1.5f) swap = null;
                return;
            }
            if (Inside)
            {
                var feet = ArtWalk.Feet(now);
                var next_ = Neighbor(stage.Spot);
                if (beyond == null && next_ != null) beyond = Stand(next_, at);
                beyond?.Rise(dt, at.Head);
                if (beyond != null && beyond.Ready && !aboard)
                {
                    // Whichever of the two is the room says on which side of the door one is.
                    var room = string.IsNullOrEmpty(next_.inside) ? stage.Spot : next_;
                    var in_ = LandStage.Within(room, feet);
                    // Well inside it, past the narrow of the door, or well out on the step.
                    if (room == next_ ? in_ > 0.9f : in_ < -0.2f) { Cross(at, beyond.On(feet), at.Head.eulerAngles.y); return; }
                }
                // Walking on against the edge is walking out: where the road comes in, or anywhere around a hill.
                var way = at.Head.forward;
                way.y = 0f;
                pushed = !aboard && !Afloat && now.walk.y > 0.5f && Leaving(feet, way.normalized, out var to) ? pushed + dt : 0f;
                if (pushed < 0.4f) return;
                pushed = 0f;
                Leaving(feet, way.normalized, out to);
                Behind(at, to, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Conceal);
                return;
            }
            var here = new Vector2(at.Head.position.x, at.Head.position.z);
            pointedAt = map.Over != null && LandStage.Can(map.Over) ? pointedAt + dt : 0f;
            if (pointedAt > 0.4f) wanted = map.Over;
            float Off(PainterLand.Place p) => PainterLand.Off(Outer(p), here.x, here.y);
            PainterLand.Place near = null;
            foreach (var p in land.places)
                if (string.IsNullOrEmpty(p.inside) && LandStage.Can(p) && Off(p) < (near != null ? Off(near) : Near_)) near = p;
            // The nearest, unless they have just asked for one that is as good as there.
            var next = wanted != null && (near == null || jumped && Off(wanted) < Near_) ? wanted : near;
            if (stage != null && next != null && stage.Spot != next && Outer(stage.Spot) != next && (Off(stage.Spot) > Gone || Off(next) + 30f < Off(stage.Spot))) Conceal();
            else if (stage != null && next == null && Off(stage.Spot) > Gone) Conceal();
            if (stage == null && next != null) stage = Stand(next, at);
            if (stage == null) return;
            stage.Rise(dt, at.Head);
            if (!stage.Ready || carriage.Moving || carriage.Speed > 0f) return;
            if (aboard)
            {
                var stop = Stop(stage.Spot);
                var wagon = carriage.Root.position;
                if (Vector2.Distance(stop, new Vector2(wagon.x, wagon.z)) < 3f)
                    Behind(at, carriage.Floor.position, at.Head.eulerAngles.y, Reveal);
            }
            else if (Off(stage.Spot) < (stage.Spot.radius > 0f ? 0f : 4f) + (jumped ? 4f : 0.01f))
            {
                // Up a hill one walks on from where one is. Everywhere else, and by the map, it is where the painter stood.
                var start = stage.Start();
                if (stage.Spot.radius > 0f && !jumped) start = new Pose(stage.On(ArtWalk.Feet(now)), Quaternion.Euler(0f, at.Head.eulerAngles.y, 0f));
                InTo(at, start);
            }
        }

        PainterLand.Place Outer(PainterLand.Place p) => string.IsNullOrEmpty(p.inside) ? p : land.Of(p.inside);

        /// Whether someone in a painting walks against an edge that leads out onto the land, and where on the land that is.
        bool Leaving(Vector3 feet, Vector3 way, out Vector3 to)
        {
            to = feet;
            var spot = Outer(stage.Spot);
            var from = new Vector2(feet.x, feet.z);
            var ahead = new Vector2(way.x, way.z);
            var stop = Stop(spot);
            Vector2 out_, on;
            if (spot.radius > 0f)
            {
                out_ = (from - new Vector2(spot.x, spot.z)).normalized;
                if (Mathf.Abs(LandStage.Within(spot, feet)) > 1.5f || Vector2.Dot(ahead, out_) < 0.4f) return false;
                on = new Vector2(spot.x, spot.z) + out_ * (spot.radius + 6f);
            }
            else if (spot.doors.Length > 0)
            {
                on = stop;
                var o = PainterLand.Own(spot, from.x, from.y);
                var by = false;
                for (var i = 0; i + 3 < spot.doors.Length && !by; i += 4)
                {
                    float turn = spot.doors[i + 2] * Mathf.Deg2Rad, dx = o.x - spot.doors[i], dz = o.y - spot.doors[i + 1];
                    var faces = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
                    out_ = PainterLand.Out(spot, faces.x, faces.y) - new Vector2(spot.x, spot.z);
                    if (dx * faces.x + dz * faces.y < -3f || Mathf.Abs(dx * faces.y - dz * faces.x) > spot.doors[i + 3] || Vector2.Dot(ahead, out_) < 0.4f) continue;
                    by = true;
                    var door = PainterLand.Out(spot, spot.doors[i], spot.doors[i + 1]);
                    var near = land.OnRoad(door, out var a, out var c);
                    on = near;
                    // On along the road until one is clear of the place, or one would be back in it at once.
                    for (var d = 0f; d < 40f && PainterLand.Off(spot, on.x, on.y) < 5.5f; d += 1f)
                    {
                        Vector2 one = Vector2.MoveTowards(near, a, d), two = Vector2.MoveTowards(near, c, d);
                        on = PainterLand.Off(spot, one.x, one.y) > PainterLand.Off(spot, two.x, two.y) ? one : two;
                    }
                }
                if (!by) return false;
            }
            else
            {
                // The side of it that the road comes in by.
                var b = spot.bounds;
                var s = PainterLand.Own(spot, stop.x, stop.y);
                var o = PainterLand.Own(spot, from.x, from.y);
                float west = Mathf.Abs(s.x - b[0]), east = Mathf.Abs(b[1] - s.x), south = Mathf.Abs(s.y - b[2]), north = Mathf.Abs(b[3] - s.y);
                var least = Mathf.Min(Mathf.Min(west, east), Mathf.Min(south, north));
                var side = least == west ? Vector2.left : least == east ? Vector2.right : least == south ? Vector2.down : Vector2.up;
                var left = side.x < 0f ? o.x - b[0] : side.x > 0f ? b[1] - o.x : side.y < 0f ? o.y - b[2] : b[3] - o.y;
                out_ = PainterLand.Out(spot, side.x, side.y) - new Vector2(spot.x, spot.z);
                if (left > 3f || Vector2.Dot(ahead, out_) < 0.4f || (from - stop).magnitude > 32f) return false;
                land.OnRoad(stop, out var a, out var c);
                on = stop + (Vector2.Dot(a - stop, out_) > Vector2.Dot(c - stop, out_) ? a - stop : c - stop).normalized * 9f;
            }
            to = new Vector3(on.x, land.Ground(on.x, on.y) + Crown(on.x, on.y), on.y);
            return !land.Wet(on.x, on.y) || land.FromRoad(on.x, on.y) < 2.5f;
        }

        static Vector2 Middle(PainterLand.Place p) => p.radius > 0f || p.bounds == null || p.bounds.Length < 4
            ? new Vector2(p.x, p.z) : PainterLand.Out(p, (p.bounds[0] + p.bounds[1]) * 0.5f, (p.bounds[2] + p.bounds[3]) * 0.5f);

        Vector3 Beside(float side) => carriage.Root.TransformPoint(new Vector3(side * 2.8f, 0f, 2.6f));

        bool Bank(float side) { var feet = Beside(side); return !land.Wet(feet.x, feet.z); }

        void Down(WonderContext at, float side, Vector2 aim)
        {
            var feet = Beside(Bank(side) ? side : -side);
            feet.y = land.Ground(feet.x, feet.z) + Crown(feet.x, feet.z);
            at.RequestMove(feet, Mathf.Atan2(aim.x - feet.x, aim.y - feet.z) * Mathf.Rad2Deg);
        }

        public void Tick(float dt, WonderContext at)
        {
            clock += dt;
            // It was drawn as the eyes were closed.
            if (blade != null) { ArtGrass.Met(blade); blade = null; }
            if (rising != null) Grow();
            Ride(dt, at);
            Read(at, dt);
            if (!aboard && !Inside) walk.Tick(now);
            sound.Tick(now, carriage, !aboard && !Inside);
            sound.Wheels(now, !Inside);
            if (swap == null) Choose(at);
            Paintings(dt, at);
            if (Inside) stage.Tick(now);
            else
            {
                Light(at);
                breeze.Tick(clock, at.Head.position);
                if (Whole && grass == null && plain != null) grass = new LandGrass(fields, plain);
                if (Whole && far == null && plain != null) far = new LandFar(plain);
                far?.Tick(at.Head.position);
                grass?.Tick(now, at.Head.position, carriage.Moving && aboard ? carriage.Root.forward : Vector3.zero);
            }
            // A painting has its own breeze and is heard by itself.
            sound.Wind(now, breeze, !Inside);
        }

        void Read(WonderContext at, float dt)
        {
            now.deltaTime = dt;
            var ahead = Mathf.Abs(at.Left.Stick.y) > Mathf.Abs(at.Right.Stick.y) ? at.Left.Stick.y : at.Right.Stick.y;
            now.walk = new Vector2(0f, ahead);
            if (aboard) now.walk = Vector2.zero;
            var hand = at.Right;
            now.pointing = hand.Tracked && !map.Touched;
            now.pointerOrigin = hand.Origin;
            now.pointerDirection = hand.Direction;
            now.select = now.pointing && hand.Select;
            now.left = Hand(at.Left);
            now.right = Hand(at.Right);
            now.gazing = at.EyesSeen;
            now.gazeOrigin = at.LookFrom;
            now.gazeDirection = at.LookWay;
            // A squeeze of the left hand takes the map out and puts it away, unless it closes on an oar.
            var grips = at.Left.Tracked && at.Left.Grip > 0.6f;
            if (grips && !gripped && !(stage != null && stage.AtOar(at.Left.Origin))) { map.Open = !map.Open; told = true; }
            gripped = at.Left.Tracked && at.Left.Grip > (gripped ? 0.35f : 0.6f);
        }

        static ArtHand Hand(WonderHand h) => new ArtHand
        {
            tracked = h.Tracked, position = h.Origin, rotation = h.Tracked ? h.Rotation : Quaternion.identity, velocity = h.Velocity, grip = h.Grip,
        };

        /// The person is carried by as much as the spot they are on in the wagon moves, so they may lean and step about in it. They
        /// are never turned: at a bend the wagon turns under them, as a stick turns them only when they ask.
        void Ride(float dt, WonderContext at)
        {
            if (!aboard) { carriage.Tick(dt); return; }
            var head = at.Head.position;
            var spot = carriage.Floor.InverseTransformPoint(new Vector3(head.x, carriage.Floor.position.y, head.z));
            carriage.Tick(dt);
            if (!carriage.Moving && carriage.Speed <= 0f) return;
            // Not past the sides, however far someone has stepped in their own room.
            var feet = carriage.Floor.TransformPoint(new Vector3(spot.x, 0f, spot.z));
            at.Fly(feet, 2.4f);
        }

        void Choose(WonderContext at)
        {
            var head = at.Head;
            var hand = at.Right;
            var pressed = hand.Tracked && hand.Select;
            if (map.Open)
            {
                map.Hold(head, at.Left.Tracked, at.Left.Origin);
                map.Tick(new Vector2(head.position.x, head.position.z), hand.Tracked, hand.Origin, hand.Direction, Ask, Idle(head.position));
                if (pressed && map.Over != null)
                {
                    told = true;
                    var to = map.Over;
                    if (aboard) Drive(at, to);
                    else if (Inside && beyond != null && beyond.Ready && beyond.Spot == to)
                    {
                        var start = beyond.Start();
                        Cross(at, start.position, start.rotation.eulerAngles.y);
                    }
                    else if (Inside && to != stage.Spot) Out(at, to);
                    else Arrive(at, to);
                    at.Feel(false, 0.4f, 0.03f);
                    return;
                }
            }
            if (!pressed) return;
            if (map.Touched) return;
            if (!aboard && !Afloat && OnWagon(hand.Origin, hand.Direction) && Near(head.position) < Boards)
            {
                // Aboard, facing the horse.
                if (!at.RequestMove(carriage.Floor.position, carriage.Root.eulerAngles.y)) return;
                aboard = true;
                map.Open = true;
            }
            else if (aboard && !carriage.Moving && Outside(hand.Origin, hand.Direction, out var side))
            {
                aboard = false;
                if (Inside) { InTo(at, stage.Start()); return; }
                var ahead = carriage.Root.TransformPoint(new Vector3(side * 12f, 0f, 6f));
                Down(at, side, new Vector2(ahead.x, ahead.z));
            }
        }

        /// The ground beside the wagon, and on which side of it.
        bool Outside(Vector3 from, Vector3 way, out float side)
        {
            from = carriage.Root.InverseTransformPoint(from);
            way = carriage.Root.InverseTransformDirection(way);
            var x = way.y < -0.05f ? from.x - way.x * from.y / way.y : 0f;
            side = x < 0f ? -1f : 1f;
            return Mathf.Abs(x) > 1.1f && Mathf.Abs(x) < 12f;
        }

        string Idle(Vector3 head)
        {
            if (aboard) return carriage.Moving ? "Point at a painting to ride there instead" : "Point at a painting to ride there, or at the ground beside you to get off";
            if (!told) return "Point at a painting and press. Squeeze the left hand to put this away";
            return Near(head) < Boards ? "Point at a painting to go there, or at the wagon to climb on" : "Point at a painting to go there";
        }

        /// From inside a painting to another place on the map. The land must be there before anyone can be put on it.
        void Out(WonderContext at, PainterLand.Place to)
        {
            Park(to);
            var feet = Beside(Bank(1f) ? 1f : -1f);
            feet.y = land.Ground(feet.x, feet.z) + Crown(feet.x, feet.z);
            var aim = Middle(to);
            Behind(at, feet, Mathf.Atan2(aim.x - feet.x, aim.y - feet.z) * Mathf.Rad2Deg, () =>
            {
                Conceal();
                jumped = LandStage.Can(to);
                if (jumped) wanted = to;
            });
        }

        string Ask(PainterLand.Place to)
        {
            if (!aboard) return "Press to go there now";
            var way = Way(to);
            if (way == null) return "You are here";
            var minutes = Mathf.Max(1, Mathf.RoundToInt(way.Length / land.speed / 60f));
            return "Press to ride there, " + minutes + (minutes == 1 ? " minute" : " minutes");
        }

        PainterLand.Place asked;
        Vector2 askedFrom;
        LandWay found;

        /// The way there from where the wagon is, worked out again only when either has changed by much.
        LandWay Way(PainterLand.Place to)
        {
            var from = new Vector2(carriage.Root.position.x, carriage.Root.position.z);
            if (to == asked && (from - askedFrom).sqrMagnitude < 400f) return found;
            asked = to;
            askedFrom = from;
            return found = LandWay.Between(land, from, Stop(to));
        }

        Vector2 Stop(PainterLand.Place to)
        {
            var by = string.IsNullOrEmpty(to.inside) ? to : land.Of(to.inside);
            var stop = System.Array.Find(land.stops, s => s.id == by.id);
            return stop != null ? new Vector2(stop.x, stop.z) : new Vector2(to.x, to.z);
        }

        void Drive(WonderContext at, PainterLand.Place to)
        {
            // The wagon may have to face the other way, and that happens behind a blink.
            if (!carriage.Go(Stop(to))) return;
            asked = null;
            if (Inside) Behind(at, carriage.Floor.position, carriage.Root.eulerAngles.y, Conceal);
            else at.RequestMove(carriage.Floor.position, carriage.Root.eulerAngles.y);
        }

        float Near(Vector3 head)
        {
            var at = carriage.Root.InverseTransformPoint(head);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(at.x) - 0.7f), Mathf.Max(0f, Mathf.Max(-0.5f - at.z, at.z - 5.2f))).magnitude;
        }

        bool OnWagon(Vector3 from, Vector3 way)
        {
            var box = new Bounds(new Vector3(0f, 0.9f, 0.85f), new Vector3(1.7f, 1.8f, 2.9f));
            return box.IntersectRay(new Ray(carriage.Root.InverseTransformPoint(from), carriage.Root.InverseTransformDirection(way)), out var far) && far < 8f;
        }

        void Light(WonderContext at)
        {
            var eye = at.Head.position;
            if (stage != null) LandLight.Quiet();
            LandLight.Set(land.Hour(eye.x, eye.z));
            Shader.SetGlobalFloat("_ArtTime", clock);
            Shader.SetGlobalVector("_ArtWalker", new Vector4(eye.x, at.Rig.position.y, eye.z, 0.5f));
        }

        static void Step(WonderContext at, Vector3 to)
        {
            var from = at.Rig.position.y;
            to.y = Mathf.Clamp(to.y, from - 0.4f, from + 0.4f);
            at.Walk(to);
        }

        /// These colors were mixed by someone else and are shown as they are, not graded like film.
        void Pigments()
        {
            look = ScriptableObject.CreateInstance<VolumeProfile>();
            look.Add<Tonemapping>(true);
            look.Add<Bloom>(true);
            look.Add<ColorAdjustments>(true);
            var over = new GameObject("Land eye").AddComponent<Volume>();
            over.transform.SetParent(root, false);
            over.isGlobal = true;
            over.priority = 100f;
            over.sharedProfile = look;
        }

        public void Leave()
        {
            var shown = Inside;
            beyond?.Leave();
            stage?.Leave();
            beyond = stage = null;
            if (shown) bare.Put();
            wanted = null;
            jumped = false;
            swap = null;
            plain = null;
            // Before the fields, which it reads.
            grass?.Leave();
            grass = null;
            far = null;
            breeze.Leave();
            ArtGrass.Met(blade);
            blade = null;
            fields?.Leave();
            fields = null;
            rising = null;
            if (root != null) ArtRig.RemoveWhole(root.gameObject);
            ArtRig.Remove(look);
            root = null;
            look = null;
            carriage = null;
            map = null;
            walk = null;
            sound = null;
            asked = null;
            found = null;
            now = default;
            aboard = false;
        }
    }
}
