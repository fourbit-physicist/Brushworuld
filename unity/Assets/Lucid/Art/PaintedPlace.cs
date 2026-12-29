using System.Collections.Generic;
using UnityEngine;
using Tasks = System.Threading.Tasks;

namespace Lucid.Art
{
    /// What every painted world shares, whoever painted it: rising out of sight while someone already stands under its
    /// sky, the color spreading over the land, walking, lamplight, things to pick up, footsteps, and leaving nothing behind.
    /// What a world looks like, and what happens in it, is its own.
    public abstract class PaintedPlace : IArtWorld, IArtRises, IArtTouched
    {
        protected const int Lamps = 8;

        protected struct Lamp
        {
            public Vector3 at;
            public Color color;
            public float reach;
        }

        static readonly int TimeId = Shader.PropertyToID("_ArtTime"), WalkerId = Shader.PropertyToID("_ArtWalker"), GazeId = Shader.PropertyToID("_ArtGaze");
        static readonly int LampPosId = Shader.PropertyToID("_ArtLampPos"), LampColorId = Shader.PropertyToID("_ArtLampColor"), BlobId = Shader.PropertyToID("_ArtBlob");
        static readonly int WakeId = Shader.PropertyToID("_ArtWake"), GroundId = Shader.PropertyToID("_ArtGround"), DuskId = Shader.PropertyToID("_ArtDusk");

        protected readonly List<Lamp> lamps = new List<Lamp>();
        protected readonly List<Vector3> perches = new List<Vector3>();
        protected readonly Vector4[] blobs = new Vector4[3];
        readonly Vector4[] lampAt = new Vector4[Lamps], lampColor = new Vector4[Lamps];
        protected ArtScene scene;
        protected Transform root, land, living;
        protected float clock, eye, settled;
        protected Vector3 feet, gaze = Vector3.right;
        protected ArtWalk walk;
        protected ArtLoose loose;
        protected bool here;
        ArtShade shade;
        GameObject floor;
        float sorted = -1f, waking = -1f;
        Vector3 sortedFrom;
        Tasks.Task painting, firming;
        /// The word to other threads that the person has left.
        protected volatile bool gone;
        ArtMesh[] made;

        public ArtWalk Walk => walk;
        public ArtLoose Loose => loose;
        public float Reach => scene != null ? scene.Layout("reach") : 1600f;

        // ---- what each world says for itself ----

        /// Read the scene's own lengths, before anything is drawn.
        protected abstract void Lay(ArtScene s);
        /// The sky's look, and everything the shaders need to know of the light.
        protected abstract string SkyLook { get; }
        protected abstract string FloorLook { get; }
        protected abstract string ShadeLook { get; }
        protected abstract void Sky();
        /// Parts of the land that know nothing of one another, and one more that needs the others to stand already.
        protected abstract System.Action<ArtMesh>[] Parts(ArtScene s);
        protected virtual void Last(ArtMesh m, ArtScene s) { }
        /// Toward the light that casts shadows, and the three stretches of land the shadows are drawn for.
        protected abstract Vector3 Light { get; }
        protected abstract ArtShade.Piece[] Shaded { get; }
        /// Solid shapes simpler than what is seen, such as a trunk's.
        protected virtual IEnumerable<string> Solid() { yield break; }
        /// Every sound the place has, by its file's name, so that each is fetched in a frame of its own before it is wanted.
        protected virtual IEnumerable<string> Voices() { yield break; }
        /// Everything that moves or lies loose, one at each step.
        protected abstract IEnumerable<string> Live(ArtScene s);
        protected abstract void Moment(ArtContext ctx, bool there, Vector3 head);

        /// The parts of `Moment` that take longest the first time, in its order. Each is run once in a step of its own before the first moment.
        protected virtual IEnumerable<System.Action> First(ArtContext none, Vector3 head) { yield break; }
        /// Where the feet are, before they move: a place with an upstairs learns here which floor they stand on.
        protected virtual void Before(Vector3 feet) { }
        /// True while the place itself takes the person somewhere, in a boat say. They do not walk then.
        protected virtual bool Carries(ArtContext ctx) => false;
        /// Heard before there is any land.
        protected virtual void HearSky(ArtContext ctx) { }
        protected virtual void Gone() { }
        public abstract float Ground(float x, float z);
        protected abstract bool Walkable(float x, float z);
        public abstract void Ambient(out Color sky, out Color equator, out Color ground);
        public abstract bool Follow(string element, out Vector3 at);
        public virtual Vector3 Settle(Vector3 at) => at.y > 60f ? at : new Vector3(at.x, at.y + Ground(at.x, at.z), at.z);

        /// A sky that hangs in the air before the dome, for a place that has one: its look, its strokes (laid on another thread),
        /// and how much of a walk it goes along with. At nothing it would be left behind; at one nothing would shift.
        protected virtual string HeavenLook => null;
        protected virtual void Heaven(ArtHung m) { }
        protected virtual float HeavenAlong => 0.6f;
        ArtHung hung;
        /// Whether the heads its people wear are held for it.
        bool peopled;

        /// Grass that grows blade by blade, for a place that has some, and what it says of each spot. Null where there is none.
        protected virtual Rect? Field => null;
        protected virtual ArtGrass.Spot Grown(float x, float z) => default;
        protected virtual ArtGrass.Colors FieldColors => default;
        ArtGrass field;
        /// A breeze that comes and goes, wherever there is grass for it to go through.
        readonly ArtBreeze breeze = new ArtBreeze();
        public ArtBreeze Breeze => breeze;
        public ArtGrass Grass => field;

        // ---- rising ----

        static void Drop(ArtMesh[] all)
        {
            if (all == null) return;
            foreach (var m in all) m?.Drop();
        }

        /// All at once, for a picture or a test.
        public void Build(ArtScene s, Transform parent)
        {
            var steps = Raise(s, parent, false);
            while (steps.MoveNext()) { }
        }

        /// While someone is already standing under the sky.
        public IEnumerator<string> Rise(ArtScene s, Transform parent) => Raise(s, parent, true);

        public void Wake(Vector3 from)
        {
            if (floor != null) ArtRig.Remove(floor);
            floor = null;
            foreach (var part in land.GetComponentsInChildren<MeshRenderer>()) part.enabled = true;
            living.gameObject.SetActive(true);
            waking = 0f;
            Shader.SetGlobalVector(WakeId, new Vector4(from.x, from.y, from.z, 1000f));
            Woken();
        }

        protected virtual void Woken() { }

        void Waking(float dt)
        {
            if (waking < 0f) return;
            waking += dt;
            // Slowly over the near ground, where each stroke can be seen to take its color, then fast to the hills.
            var k = Mathf.Clamp01(waking / 7f);
            var at = Shader.GetGlobalVector(WakeId);
            at.w = k < 1f ? 1f / (0.5f + 1500f * Mathf.Pow(k, 3.4f)) : 0f;
            Shader.SetGlobalVector(WakeId, at);
            if (k >= 1f) waking = -1f;
        }

        /// What the people here need from disk before the first of them is made, so that nobody waits for it: "" while it is read.
        protected virtual IEnumerable<string> Fetch(bool behind) { yield break; }

        IEnumerator<string> Raise(ArtScene s, Transform parent, bool behind)
        {
            scene = s;
            root = parent;
            if (!peopled) ArtFaces.Come();
            peopled = true;
            eye = s.Layout("eye_height");
            Lay(s);
            ArtLevel.Use();
            Shader.SetGlobalVector(WakeId, Vector4.zero);
            land = new GameObject("land").transform;
            land.SetParent(root, false);
            living = new GameObject("living").transform;
            living.SetParent(root, false);
            living.gameObject.SetActive(!behind);
            var over = new ArtMesh();
            over.Zone("sky");
            over.Ball(SkyLook, Vector3.zero, Vector3.one, 0, 0f, true, 24, 48);
            over.Build(root);
            Shader.SetGlobalVector("_ArtWest", root.TransformDirection(new Vector3(-0.72f, 0.52f, 0.46f)));
            Sky();
            if (behind)
            {
                for (var i = 0; i < Lamps; i++)
                {
                    lampAt[i] = new Vector4(0f, -9999f, 0f, 0.01f);
                    lampColor[i] = Vector4.zero;
                }
                Shader.SetGlobalVectorArray(LampPosId, lampAt);
                Shader.SetGlobalVectorArray(LampColorId, lampColor);
                // Something underfoot until the land is there: nobody should have to stand on nothing.
                var under = s.Start().Position;
                floor = Made("floor", new Vector3(under.x, Ground(under.x, under.z) - 0.06f, under.z), m => m.Ball(FloorLook, Vector3.zero, new Vector3(2.6f, 0.06f, 2.6f), 3, 0f, false, 6, 40), root);
                floor.transform.localRotation = Quaternion.Euler(0f, s.Start().yaw + 90f, 0f);
                ArtShade.Meet(ArtMaterials.Get(ShadeLook));
                yield return "sky";
            }
            if (HeavenLook != null)
            {
                hung = new ArtHung();
                hung.Begin(Heaven);
            }
            var parts = Parts(s);
            var over_ = Field;
            var grows = field = over_.HasValue ? new ArtGrass(over_.Value, 0.2f) : null;
            made = new ArtMesh[parts.Length + 1];
            var all = made;
            void Make(int i, System.Action<ArtMesh> what)
            {
                if (gone) return;
                var m = all[i] = new ArtMesh();
                what(m);
                m.Prepare();
            }
            // While someone is there, half the machine is left to what they see: painting on every core makes the view stutter.
            var some = new Tasks.ParallelOptions { MaxDegreeOfParallelism = behind ? Mathf.Max(2, SystemInfo.processorCount / 2) : -1 };
            void Paint()
            {
                Tasks.Parallel.For(0, parts.Length, some, i => Make(i, parts[i]));
                Make(parts.Length, m => Last(m, s));
                grows?.Map(Grown, some);
            }
            if (behind)
            {
                painting = Tasks.Task.Run(Paint);
                while (!painting.IsCompleted) yield return "";
                painting.GetAwaiter().GetResult();
            }
            else Paint();
            if (behind)
            {
                var looks = new List<string>();
                foreach (var m in all) looks.AddRange(m.Looks());
                foreach (var one in ArtMaterials.Come(looks)) yield return one;
            }
            var solid = new List<MeshFilter>();
            foreach (var m in all)
            {
                perches.AddRange(m.Perches);
                foreach (var part in m.Raise(land))
                {
                    // Unseen until all of it is there. It is not switched off whole, because then every solid shape would come
                    // to the physics in the one frame it is switched on.
                    if (behind) part.GetComponent<MeshRenderer>().enabled = false;
                    if (ArtMesh.Solid(part)) solid.Add(part);
                    yield return part.name;
                }
            }
            // Working out what is solid takes longest of all, and needs nobody to wait for it.
            var ids = solid.ConvertAll(part => part.sharedMesh.GetInstanceID());
            firming = Tasks.Task.Run(() => Tasks.Parallel.ForEach(ids, some, (id, loop) =>
            {
                if (gone) loop.Stop();
                else Physics.BakeMesh(id, false);
            }));
            if (behind) while (!firming.IsCompleted) yield return "";
            firming.GetAwaiter().GetResult();
            foreach (var part in solid)
            {
                part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                yield return "solid " + part.name;
            }
            foreach (var one in Solid()) yield return one;
            foreach (var one in Voices())
            {
                Clip(one);
                yield return "sound " + one;
            }
            shade = new ArtShade();
            var spots = Shaded;
            for (var i = 0; i < spots.Length; i++) spots[i].middle = root.TransformPoint(spots[i].middle);
            foreach (var _ in shade.Bake(land, root.TransformDirection(Light), spots[0], spots[1], spots[2],
                ArtMaterials.Get(ShadeLook), ArtLevel.Light ? 2048 : 4096, name => name.StartsWith("sky") || name.StartsWith("far")))
                yield return "";
            if (hung != null) foreach (var one in hung.Raise(living, HeavenLook)) yield return one;
            if (field != null)
            {
                foreach (var one in field.Raise(living, "sn-meadow", FieldColors)) yield return one;
                Clip("wheat");
                yield return "sound wheat";
            }
            walk = new ArtWalk(root, Ground, Walkable);
            foreach (var one in Fetch(behind)) yield return one;
            foreach (var one in Live(s)) yield return one;
            foreach (var one in ArtFaces.Ready()) yield return one;
            if (behind) ArtFaces.Meet(living);
            foreach (var one in Shapes()) yield return one;
            // What the first moment needs for the first time, a little at a time: no time goes by in it and nobody is there.
            var none = new ArtContext();
            var from = s.Start().Position + Vector3.up * eye;
            feet = new Vector3(from.x, Ground(from.x, from.z), from.z);
            loose?.Tick(none);
            yield return "first moment";
            if (field != null)
            {
                breeze.Tick(clock, root.TransformPoint(from));
                yield return "first moment";
                field.Tick(none, from);
                yield return "first moment";
            }
            foreach (var part in First(none, from))
            {
                part();
                yield return "first moment";
            }
            here = true;
            Tick(new ArtContext());
            yield return "first moment";
        }

        public void Leave()
        {
            Hush();
            Shader.SetGlobalVector(WakeId, Vector4.zero);
            Shader.SetGlobalVector(GroundId, Vector4.zero);
            Shader.SetGlobalVector(DuskId, Vector4.zero);
            waking = -1f;
            here = false;
            if (peopled) ArtFaces.Leave();
            peopled = false;
            hung?.Leave();
            hung = null;
            if (field != null) breeze.Leave();
            field?.Leave();
            field = null;
            shade?.Leave();
            shade = null;
            // The shapes are about to go, so nothing may still be reading one. That is one shape's time at most.
            gone = true;
            try { firming?.Wait(); }
            catch (System.AggregateException) { }
            // Left before it was whole: the threads stop by themselves, and what they read stays as it is until they do.
            var left = made;
            made = null;
            Gone();
            if (painting != null && !painting.IsCompleted)
            {
                painting.ContinueWith(_ => Drop(left));
                return;
            }
            Drop(left);
            loose?.Leave();
            loose = null;
            walk = null;
            clips.Clear();
            perches.Clear();
            touch.Clear();
            touch.Brushed = null;
            lamps.Clear();
            sorted = -1f;
            scene = null;
            root = null;
        }

        // ---- every frame ----

        public void Tick(ArtContext ctx)
        {
            clock += ctx.deltaTime;
            Shader.SetGlobalFloat(TimeId, clock);
            Waking(ctx.deltaTime);
            var there = ctx.rig != null && ctx.head != null;
            if (!here)
            {
                // The land is still being painted, on other threads: until it is whole there is the sky, and nothing else is touched.
                Gaze(ctx, there);
                if (there) HearSky(ctx);
                return;
            }
            if (there) Before(root.InverseTransformPoint(ArtWalk.Feet(ctx)));
            if (there && walk != null && !Carries(ctx)) walk.Tick(ctx);
            var head = there ? root.InverseTransformPoint(ctx.head.position) : scene.Start().Position + Vector3.up * eye;
            var origin = Vector3.up * eye;
            hung?.Move(root.TransformPoint(origin + (head - origin) * HeavenAlong), living.gameObject.activeSelf, ctx.deltaTime);
            feet = new Vector3(head.x, Ground(head.x, head.z), head.z);
            var soles = root.TransformPoint(feet);
            Shader.SetGlobalVector(WalkerId, new Vector4(soles.x, soles.y, soles.z, 0.75f));
            if (sorted < 0f || clock - sorted > 0.3f || (head - sortedFrom).sqrMagnitude > 4f)
            {
                sorted = clock;
                sortedFrom = head;
                lamps.Sort((a, b) => (a.at - sortedFrom).sqrMagnitude.CompareTo((b.at - sortedFrom).sqrMagnitude));
            }
            loose?.Tick(ctx);
            if (there) touch.Move(ctx);
            Gaze(ctx, there);
            if (field != null)
            {
                breeze.Tick(clock, root.TransformPoint(head));
                field.Tick(ctx, head);
            }
            Moment(ctx, there, head);
            for (var i = 0; i < Lamps; i++)
            {
                var on = i < lamps.Count;
                var at = on ? root.TransformPoint(lamps[i].at) : new Vector3(0f, -9999f, 0f);
                lampAt[i] = new Vector4(at.x, at.y, at.z, on ? lamps[i].reach : 0.01f);
                lampColor[i] = on ? (Vector4)lamps[i].color.linear : Vector4.zero;
            }
            Blob(2, feet + Vector3.up * 0.3f, there ? 0.24f : 0f);
            Shader.SetGlobalVectorArray(BlobId, blobs);
            Shader.SetGlobalVectorArray(LampPosId, lampAt);
            Shader.SetGlobalVectorArray(LampColorId, lampColor);
        }

        /// A thing that moves and darkens the ground under it. The last of the three is the person.
        protected void Blob(int i, Vector3 at, float big)
        {
            var w = root.TransformPoint(at);
            blobs[i] = new Vector4(w.x, w.y, w.z, big);
        }

        /// Follow where the eyes rest: the headset's own word when it gives one, else straight ahead of the face.
        /// It lives in this frame only. Nothing about where someone looks is kept or written anywhere.
        void Gaze(ArtContext ctx, bool there)
        {
            if (!there) return;
            var way = root.InverseTransformDirection(ctx.gazing ? ctx.gazeDirection : ctx.head.forward).normalized;
            if (way.sqrMagnitude < 0.5f) return;
            var dt = ctx.deltaTime;
            settled = Vector3.Dot(way, gaze) > 0.985f ? Mathf.MoveTowards(settled, 1f, dt * 0.9f) : Mathf.MoveTowards(settled, 0.25f, dt * 1.6f);
            gaze = dt > 0f ? Vector3.Slerp(gaze, way, 1f - Mathf.Exp(-dt * 7f)).normalized : way;
            var out_ = root.TransformDirection(gaze);
            Shader.SetGlobalVector(GazeId, new Vector4(out_.x, out_.y, out_.z, settled));
        }

        // ---- sound ----

        const string SoundFolder = "LucidArtSound/";
        readonly List<AudioSource> going = new List<AudioSource>();
        AudioClip[][] steps;
        int[] lastStep;
        float trod, stride;
        bool rightFoot;
        protected readonly System.Random chance = new System.Random(1893);

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        protected AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>(SoundFolder + name);
            return clip;
        }

        protected AudioClip[] Clips(string name, int many)
        {
            var found = new List<AudioClip>();
            for (var i = 0; i < many; i++)
            {
                var clip = Clip(name + "-" + i);
                if (clip != null) found.Add(clip);
            }
            return found.ToArray();
        }

        protected float Chance(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());

        /// A sound that goes on: held by a spot of the place, or with none all around.
        protected AudioSource Begin(ArtContext ctx, string clip, Vector3? at, float near)
        {
            Transform holder = null;
            if (at.HasValue)
            {
                holder = new GameObject("Sound " + clip).transform;
                holder.SetParent(root, false);
                holder.localPosition = at.Value;
            }
            var c = Clip(clip);
            var s = c != null ? ctx.loop(c, holder, 0f, near) : null;
            if (s != null) going.Add(s);
            return s;
        }

        /// Nothing begins or ends at once: a level leans toward where it belongs.
        protected static void Lean(AudioSource s, float to, float seconds, float dt)
        {
            if (s != null) s.volume = Mathf.MoveTowards(s.volume, to, dt / seconds);
        }

        AudioSource passing;

        /// The breeze is heard coming over the grass, goes by, and is heard going away. `loud` is how much of it this spot gets.
        /// What it does to everything else, 0 to 1, comes back.
        protected float Blowing(ArtContext ctx, float loud)
        {
            if (field == null || ctx.head == null) return 0f;
            var ear = ctx.head.position;
            if (passing == null)
            {
                passing = Begin(ctx, "wheat", Vector3.zero, 4f);
                if (passing != null && passing.clip != null) passing.timeSamples = passing.clip.samples / 2;
            }
            if (passing != null)
            {
                var heard = breeze.Heard(ear, out var from);
                passing.transform.position = from;
                passing.pitch = Mathf.Lerp(0.94f, 1.06f, heard);
                Lean(passing, 0.62f * ArtBreeze.Loud * heard * loud, 1.5f, ctx.deltaTime);
            }
            return breeze.At(ear) * ArtBreeze.Loud;
        }

        /// Steps for each kind of ground, in the order `Underfoot` names them.
        protected void Shod(params AudioClip[][] kinds)
        {
            steps = kinds;
            lastStep = new int[kinds.Length];
            for (var i = 0; i < kinds.Length; i++) lastStep[i] = -1;
            trod = walk != null ? walk.Walked : 0f;
        }

        protected virtual int Underfoot(float x, float z) => 0;

        /// One step for every step's length walked with the stick. Someone who walks across their own room hears their own feet.
        protected void Step(ArtContext ctx)
        {
            if (walk == null || steps == null || ctx.play == null) return;
            stride += walk.Walked - trod;
            trod = walk.Walked;
            if (walk.Speed < 0.15f)
            {
                stride = 0.3f;
                return;
            }
            var length = Mathf.Lerp(0.55f, 0.84f, walk.Speed / walk.Pace);
            if (stride < length) return;
            stride = Mathf.Min(stride - length, length * 0.5f);
            var on = Underfoot(feet.x, feet.z);
            var which = steps[on];
            if (which.Length < 2) return;
            // Never the same recording twice running: that is what makes steps sound like a machine.
            var one = chance.Next(which.Length - 1);
            if (one >= lastStep[on]) one++;
            lastStep[on] = one = Mathf.Min(one, which.Length - 1);
            rightFoot = !rightFoot;
            var side = root.InverseTransformDirection(ctx.head.right);
            side.y = 0f;
            ctx.play(which[one], root.TransformPoint(feet + side.normalized * (rightFoot ? 0.11f : -0.11f)),
                0.36f * Mathf.Lerp(0.6f, 1f, walk.Speed / walk.Pace) * Chance(0.82f, 1f), Chance(0.95f, 1.05f), 1.4f);
        }

        /// Ends every sound here. The place goes on without them until it is given ears again.
        public void Quiet() => Hush();

        void Hush()
        {
            foreach (var s in going)
            {
                if (s == null) continue;
                s.Stop();
                ArtRig.Remove(s.gameObject);
            }
            going.Clear();
            steps = null;
            passing = null;
            Hushed();
        }

        protected virtual void Hushed() { }

        /// What answers a hand here.
        protected readonly ArtTouch touch = new ArtTouch();
        /// For a test: the soft things of this place.
        public ArtTouch Touch => touch;
        public ArtTouch Softs => touch;

        // ---- tools ----

        /// The light that everything alive here has of its own (`ArtMesh.Own`): nothing under a sky, some in a room.
        protected virtual float Lit => 0f;

        /// Something of its own, apart from the land, so that it can move.
        protected GameObject Made(string name, Vector3 at, System.Action<ArtMesh> shape, Transform under = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under != null ? under : living, false);
            go.transform.localPosition = at;
            var m = new ArtMesh();
            // Soft: nothing alive is a wall, and a loose thing's solid shape is the box it is given.
            m.Zone("soft things");
            m.Own = Lit;
            shape(m);
            m.Build(go.transform);
            return go;
        }

        readonly List<(Tasks.Task<ArtMesh> shape, Transform to)> later = new List<(Tasks.Task<ArtMesh>, Transform)>();

        /// The same for something with a great many strokes. It is painted beside the picture, because that many at once
        /// would hold the view still, and it is there before anyone sees the place. `shape` may touch nothing of Unity's.
        protected void Later(string name, Vector3 at, System.Action<ArtMesh> shape, Transform under)
        {
            later.Add((Tasks.Task.Run(() =>
            {
                var m = new ArtMesh();
                m.Zone("soft things");
                m.Own = Lit;
                if (!gone) shape(m);
                m.Prepare();
                return m;
            }), Pivot(under, name, at)));
        }

        IEnumerable<string> Shapes()
        {
            foreach (var (shape, to) in later)
            {
                while (!shape.IsCompleted) yield return "";
                foreach (var part in shape.GetAwaiter().GetResult().Raise(to)) yield return part.name;
            }
            later.Clear();
        }

        protected static Transform Pivot(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// One stroke that stands up: a blade of grass, a stem. It bends more toward its tip.
        protected static void Blade(ArtMesh m, string look, Vector3 foot, float height, float width, float yaw, float lean, float tone)
        {
            Vector3 side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)), ahead = new Vector3(-side.z, 0f, side.x);
            m.Grid(look, 1, 2,
                (u, v) => foot + Vector3.up * (v * height * (1f - 0.35f * lean * v)) + ahead * (lean * v * v * height)
                    + side * ((u - 0.5f) * width * (v > 0.4f && v < 0.9f ? 1.5f : v >= 0.9f ? 0.35f : 1f)),
                (u, v) => new Vector2(v * height + foot.x, u * width * 4f + foot.z),
                p => ahead + Vector3.up * 0.2f,
                (u, v) => new Vector4(tone + v * 0.3f, v, 0f, 0f));
        }

        /// The picture this place was made from, on an easel. The way back to the gallery is at its foot.
        protected void Easel(ArtMesh m, ArtScene s, string wood, string picture, float w, float h)
        {
            var at = s.At("painting");
            var foot = new Vector3(at.x, Ground(at.x, at.z), at.z);
            var start = s.Start().Position;
            var toward = new Vector3(start.x - foot.x, 0f, start.z - foot.z).normalized;
            var across = new Vector3(-toward.z, 0f, toward.x);
            m.Zone("land");
            m.Tone = Vector4.zero;
            var middle = foot + Vector3.up * at.y;
            float high = h * 0.5f + 0.33f, leg = w * 0.33f;
            m.Bar(wood, foot - across * leg * 1.5f - toward * 0.1f, middle - across * leg + Vector3.up * high, 0.045f);
            m.Bar(wood, foot + across * leg * 1.5f - toward * 0.1f, middle + across * leg + Vector3.up * high, 0.045f);
            m.Bar(wood, foot - toward * 0.75f, middle + Vector3.up * high - toward * 0.05f, 0.045f);
            m.Bar(wood, middle - across * (w * 0.6f) - Vector3.up * (h * 0.5f + 0.03f), middle + across * (w * 0.6f) - Vector3.up * (h * 0.5f + 0.03f), 0.05f);
            Vector3 a = middle - across * (w * 0.5f) - Vector3.up * (h * 0.5f), b = a + Vector3.up * h;
            Vector3 c = b + across * w, d = a + across * w;
            m.Picture(picture, a + toward * 0.03f, b + toward * 0.03f, c + toward * 0.03f, d + toward * 0.03f, middle + toward);
            m.Quad(wood, a, b, c, d, middle - toward);
        }

        protected static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        protected static float Hash(int a, int b, int seed)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        protected static float Noise(float x, float z, int seed)
        {
            int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
            float fx = x - xi, fz = z - zi;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, zi, seed), Hash(xi + 1, zi, seed), fx),
                Mathf.Lerp(Hash(xi, zi + 1, seed), Hash(xi + 1, zi + 1, seed), fx), fz);
        }

        protected static Vector4[] Pigments(params string[] hex)
        {
            var made = new Vector4[hex.Length];
            for (var i = 0; i < hex.Length; i++) made[i] = ArtMaterials.Hex(hex[i]).linear;
            return made;
        }
    }
}
