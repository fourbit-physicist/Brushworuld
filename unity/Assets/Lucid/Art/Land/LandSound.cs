using UnityEngine;

namespace Lucid.Art
{
    /// What is heard on the way: each hoof where and when it comes down, the wagon's wheels under it, a breath from the horse now and then, and the
    /// person's own steps, on the road or in the grass. A clip that is not in the app is simply not heard.
    public sealed class LandSound
    {
        const string Folder = "LucidArtSound/";
        readonly PainterLand land;
        readonly ArtWalk walk;
        readonly LandCarriage carriage;
        readonly System.Random chance = new System.Random(1888);
        readonly AudioClip[] hooves, breaths, grass, path, wheels;
        readonly int[] last = { -1, -1, -1 };
        float trod, stride = 0.3f, breath = 14f;
        bool right;

        AudioSource air, field, passing, rolling;
        bool blown, rolled;
        /// How loud the wind is now: what never stops, and the gust going by. For a test to read.
        public float Still => (air != null ? air.volume : 0f) + (field != null ? field.volume : 0f);
        public float Gust => passing != null ? passing.volume : 0f;

        /// The breeze over the fields, with the same sounds and levels as in the painted places: close to quiet between gusts, and
        /// each gust heard coming, going by and going away.
        public void Wind(ArtContext ctx, ArtBreeze breeze, bool open)
        {
            if (ctx.loop == null || ctx.head == null) return;
            if (!blown)
            {
                blown = true;
                AudioClip a = Resources.Load<AudioClip>(Folder + "air"), w = Resources.Load<AudioClip>(Folder + "wheat");
                if (a != null) air = ctx.loop(a, null, 0f, 0f);
                if (w == null) return;
                field = ctx.loop(w, null, 0f, 0f);
                var spot = new GameObject("Sound of a gust").transform;
                spot.SetParent(carriage.Root.parent, false);
                passing = ctx.loop(w, spot, 0f, 4f);
                // Not the same rustle twice at once.
                if (passing != null) passing.timeSamples = w.samples / 2;
            }
            void Lean(AudioSource s, float to, float seconds) { if (s != null) s.volume = Mathf.MoveTowards(s.volume, open ? to : 0f, ctx.deltaTime / seconds); }
            var ear = ctx.head.position;
            float blows = breeze.At(ear) * ArtBreeze.Loud, heard = breeze.Heard(ear, out var from);
            Lean(air, 0.14f * ArtBreeze.Calm + 0.08f * blows, 2.4f);
            Lean(field, 0.07f * ArtBreeze.Calm + 0.16f * blows, 1.8f);
            if (passing == null) return;
            passing.transform.position = from;
            passing.pitch = Mathf.Lerp(0.94f, 1.06f, heard);
            Lean(passing, 0.62f * ArtBreeze.Loud * heard, 1.5f);
        }

        /// How loud the wheels are now, for a test to read.
        public float Rolling => rolling != null ? rolling.volume : 0f;

        /// The wheels: faster and louder as the wagon is, silent as it stands. A steady rattle is heard as an engine, so it comes and
        /// goes with the bumps, which lie along the road and not in time.
        public void Wheels(ArtContext ctx, bool open)
        {
            if (!rolled)
            {
                if (ctx.loop == null || wheels.Length == 0) return;
                rolled = true;
                rolling = ctx.loop(wheels[0], carriage.Root, 0f, 3f);
            }
            if (rolling == null) return;
            var part = Mathf.Clamp01(carriage.Speed / land.speed);
            if (!open || !carriage.Moving || part <= 0f) { rolling.volume = Mathf.MoveTowards(rolling.volume, 0f, ctx.deltaTime / 0.4f); return; }
            var gone = carriage.Way.Length - carriage.Left;
            var bump = Mathf.InverseLerp(0.25f, 0.75f, 0.65f * Mathf.PerlinNoise(gone * 0.9f, 3.3f) + 0.35f * Mathf.PerlinNoise(gone * 2.3f, 7.7f));
            rolling.pitch = Mathf.Lerp(0.82f, 1.05f, part);
            rolling.volume = 0.32f * Mathf.Pow(part, 0.7f) * Mathf.Lerp(0.15f, 1f, Mathf.Pow(bump, 1.5f));
        }

        /// How many hooves have come down and how many steps were taken, for a test to read.
        public int Hooves { get; private set; }
        public int Steps { get; private set; }

        public LandSound(PainterLand land, ArtWalk walk, LandCarriage carriage, System.Func<ArtContext> now)
        {
            this.land = land;
            this.walk = walk;
            this.carriage = carriage;
            hooves = Clips("hoof", 8);
            breaths = Clips("horse", 3);
            grass = Clips("grass", 8);
            path = Clips("path", 8);
            wheels = Clips("wheels", 1);
            carriage.Landed = (at, trot) =>
            {
                Hooves++;
                Play(now(), hooves, 0, at, Mathf.Lerp(0.34f, 0.48f, trot) * Any(0.8f, 1f), Any(0.96f, 1.04f), 3f);
            };
        }

        static AudioClip[] Clips(string name, int many)
        {
            var found = new System.Collections.Generic.List<AudioClip>();
            for (var i = 0; i < many; i++)
            {
                var clip = Resources.Load<AudioClip>(Folder + name + "-" + i);
                if (clip != null) found.Add(clip);
            }
            return found.ToArray();
        }

        float Any(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());

        /// Never the same recording twice running.
        void Play(ArtContext ctx, AudioClip[] clips, int kind, Vector3 at, float loud, float pitch, float near)
        {
            if (clips.Length == 0 || ctx.play == null) return;
            var one = chance.Next(clips.Length);
            if (one == last[kind] && clips.Length > 1) one = (one + 1) % clips.Length;
            last[kind] = one;
            ctx.play(clips[one], at, loud, pitch, near);
        }

        public void Tick(ArtContext ctx, LandCarriage carriage, bool onFoot)
        {
            if ((breath -= ctx.deltaTime) < 0f)
            {
                breath = Any(22f, 60f);
                Play(ctx, breaths, 1, carriage.Horse.TransformPoint(new Vector3(0f, 1.6f, 1.5f)), 0.34f, Any(0.95f, 1.03f), 2f);
            }
            stride += walk.Walked - trod;
            trod = walk.Walked;
            if (!onFoot || walk.Speed < 0.15f) { stride = 0.3f; return; }
            var length = Mathf.Lerp(0.55f, 0.84f, walk.Speed / walk.Pace);
            if (stride < length) return;
            stride = Mathf.Min(stride - length, length * 0.5f);
            Steps++;
            right = !right;
            var side = ctx.head.right;
            side.y = 0f;
            var feet = ArtWalk.Feet(ctx) + side.normalized * (right ? 0.11f : -0.11f);
            var road = land.FromRoad(feet.x, feet.z) < 2.5f;
            Play(ctx, road ? path : grass, 2, feet, (road ? 0.36f : 0.30f) * Mathf.Lerp(0.6f, 1f, walk.Speed / walk.Pace) * Any(0.82f, 1f), Any(0.95f, 1.05f), 1.4f);
        }
    }
}
