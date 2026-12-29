using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What is heard in The Starry Night, and from where. The wind is in the cypress and the wheat, an owl sits in one
    /// tree, crows call where they fly, the church strikes the half hour, and a piano plays behind one lit window. Each step
    /// is heard on what it lands on. The app makes the sounds: a place only says what, where and how loud, and is whole
    /// without any of it.
    /// The files and how they were made are in art/sound.
    public sealed partial class StarryNight
    {
        const string SoundFolder = "LucidArtSound/";
        readonly List<AudioSource> going = new List<AudioSource>();
        AudioSource treeWind, air, wheatWind, crickets, strings, piano, catPurr, tower, passing;
        AudioLowPassFilter pane;
        AudioClip[] owls, caws, bells;
        /// Steps on grass, on the trodden path and on stone, in the order Underfoot names them.
        AudioClip[][] steps;
        readonly int[] lastStep = { -1, -1, -1 };
        float trod, stride, stayed;
        bool rightFoot;
        int struck;
        System.Random chance;
        Vector3 owlAt, windowAt;
        float owlNext, cawNext, stirred;
        int owlLeft;
        bool listening;

        static AudioClip Clip(string name) => Resources.Load<AudioClip>(SoundFolder + name);

        static AudioClip[] Clips(string name, int many)
        {
            var found = new List<AudioClip>();
            for (var i = 0; i < many; i++)
            {
                var clip = Clip(name + "-" + i);
                if (clip != null) found.Add(clip);
            }
            return found.ToArray();
        }

        float Chance(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());

        AudioSource Begin(ArtContext ctx, string clip, Vector3? at, float near)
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

        /// Under the bare sky, before there is any land: only the strings, and they are at their fullest.
        void HearSky(ArtContext ctx)
        {
            if (ctx.loop == null) return;
            if (strings == null) strings = Begin(ctx, "strings", null, 0f);
            if (strings != null && !here) strings.volume = Mathf.MoveTowards(strings.volume, 0.34f, ctx.deltaTime / 6f);
        }

        void Listen(ArtContext ctx)
        {
            listening = true;
            HearSky(ctx);
            chance = new System.Random(1889);
            AudioSource On(string clip, Vector3? at, float near) => Begin(ctx, clip, at, near);

            treeWind = On("trees", new Vector3(clump.x, Ground(clump.x, clump.z) + 6f, clump.z), 7f);
            air = On("air", null, 0f);
            wheatWind = On("wheat", null, 0f);
            passing = On("wheat", Vector3.zero, 4f);
            // Not in step with the one that is everywhere, or the two would sound like one loud one.
            if (passing != null && passing.clip != null) passing.timeSamples = passing.clip.samples / 2;
            crickets = On("crickets", null, 0f);
            // The window nearest the middle of the main lane. A pianist there is an invention, and no card says otherwise.
            var lane = InLane(1, -31f);
            var best = float.MaxValue;
            foreach (var lamp in lamps)
            {
                var far = new Vector2(lamp.at.x - lane.x, lamp.at.z - lane.y).sqrMagnitude;
                if (far >= best) continue;
                best = far;
                windowAt = lamp.at;
            }
            if (best < float.MaxValue) piano = On("piano", windowAt, 3f);
            if (piano != null)
            {
                pane = piano.gameObject.AddComponent<AudioLowPassFilter>();
                pane.lowpassResonanceQ = 0.7f;
            }
            if (life != null) catPurr = On("purr", life.Cat, 0.4f);
            owls = Clips("owl", 4);
            caws = Clips("crow", 4);
            bells = Clips("bell", 2);
            steps = new[] { Clips("grass", 8), Clips("path", 8), Clips("stone", 8) };
            trod = walk != null ? walk.Walked : 0f;
            // The bell has a speaker of its own, so that nothing nearer takes its place while it rings out.
            if (bells.Length > 0) tower = Begin(ctx, "bell-0", scene.At("steeple"), 26f);
            if (tower != null)
            {
                tower.Stop();
                tower.loop = false;
            }
            owlAt = treeTops.Count > 0 ? treeTops[0] : Vector3.zero;
            owlNext = 5f;
            owlLeft = 7;
            cawNext = 16f;
            if (life != null) life.Rose = Startled;
        }

        ArtContext heardBy;

        /// A crow goes up, and mostly has a word to say about it. Its wings are not heard: none made in code sounded like
        /// wings, and a sound that is not right is left out.
        void Startled(Vector3 at)
        {
            if (heardBy.play == null) return;
            if (caws.Length == 0 || chance.NextDouble() < 0.3) return;
            heardBy.play(caws[chance.Next(caws.Length)], root.TransformPoint(at) + Vector3.up, 0.55f, Chance(0.95f, 1.05f), 5f);
            cawNext = Mathf.Max(cawNext, clock + 9f);
        }

        void Hear(ArtContext ctx, Vector3 head)
        {
            heardBy = ctx;
            if (ctx.loop == null || ctx.play == null) return;
            if (!listening) Listen(ctx);
            var dt = ctx.deltaTime;
            // Nothing begins or ends at once: a level leans toward where it belongs.
            void Lean(AudioSource s, float to, float seconds)
            {
                if (s != null) s.volume = Mathf.MoveTowards(s.volume, to, dt / seconds);
            }
            var village = InVillage(head.x, head.z);
            // Under his own words the night is half as loud.
            var under = ctx.reading ? 0.5f : 1f;
            var field = Bare(head.x, head.z) ? 0.55f : 1f;
            // The breeze is heard coming over the field, goes by, and is heard going away. Crickets fall quiet while it passes.
            var ear = root.TransformPoint(head);
            var heard = breeze.Heard(ear, out var from);
            var blows = breeze.At(ear);
            var tree = breeze.At(root.TransformPoint(new Vector3(clump.x, 0f, clump.z)));
            Lean(treeWind, (0.50f * ArtBreeze.Calm + 0.45f * ArtBreeze.Loud * tree) * under, 1.8f);
            Lean(air, (Mathf.Lerp(0.16f, 0.09f, village) * ArtBreeze.Calm + 0.08f * ArtBreeze.Loud * blows) * under, 2.4f);
            Lean(wheatWind, (0.07f * ArtBreeze.Calm + 0.16f * ArtBreeze.Loud * blows) * field * (1f - 0.92f * village) * under, 1.8f);
            if (passing != null)
            {
                passing.transform.position = from;
                passing.pitch = Mathf.Lerp(0.94f, 1.06f, heard);
                Lean(passing, 0.62f * ArtBreeze.Loud * heard * Mathf.Lerp(0.8f, 1f, field) * (1f - 0.85f * village) * under, 1.5f);
            }
            Lean(crickets, Mathf.Lerp(0.26f, 0.14f, village) * (1f - 0.25f * blows) * under, 1.5f);
            // The strings belong to the sky. They swell while the eyes stay on it, and step back near the piano.
            var up = Mathf.InverseLerp(0.10f, 0.38f, gaze.y) * Mathf.InverseLerp(0.4f, 0.9f, settled);
            stirred = Mathf.MoveTowards(stirred, up, dt / (up > stirred ? 5f : 9f));
            var toWindow = piano != null ? (head - windowAt).magnitude : float.MaxValue;
            Lean(strings, Mathf.Lerp(0.07f, 0.34f, stirred) * Mathf.InverseLerp(9f, 34f, toWindow) * under, 4f);
            Lean(piano, 0.95f * under, 2f);
            // Glass and distance take the top off a sound.
            if (pane != null) pane.cutoffFrequency = Mathf.Lerp(5200f, 1100f, Mathf.Sqrt(Mathf.InverseLerp(1.5f, 45f, toWindow)));

            if (life != null && catPurr != null)
            {
                catPurr.transform.position = root.TransformPoint(life.Cat + Vector3.up * 0.2f);
                var beside = life.CatSits > 0.9f && (life.Cat - feet).sqrMagnitude < 1.4f ? 0.35f : 0f;
                Lean(catPurr, Mathf.Max(beside, life.Greets * 0.9f), 1.2f);
            }

            Step(ctx);
            Strike(dt);

            // The owl: one note every few seconds for a while, then a rest and another tree. It stops when someone is under it.
            if (owls.Length > 0 && treeTops.Count > 0 && clock > owlNext)
            {
                if ((owlAt - head).sqrMagnitude < 81f) owlLeft = 0;
                if (owlLeft-- > 0)
                {
                    ctx.play(owls[chance.Next(owls.Length)], root.TransformPoint(owlAt), 0.34f, Chance(0.995f, 1.005f), 6f);
                    owlNext = clock + Chance(2.6f, 3.1f);
                }
                else
                {
                    owlLeft = 6 + chance.Next(8);
                    owlNext = clock + Chance(14f, 34f);
                    owlAt = treeTops[chance.Next(treeTops.Count)];
                }
            }
            // Now and then one of the crows that never land says something to the others.
            if (caws.Length > 0 && life != null && clock > cawNext)
            {
                cawNext = clock + Chance(18f, 42f);
                if (life.Aloft(chance.Next(97), out var crow)) ctx.play(caws[chance.Next(caws.Length)], root.TransformPoint(crow), 0.5f, Chance(0.94f, 1.06f), 6f);
            }
        }

        /// What a shoe meets there: 0 grass, 1 trodden earth, 2 the stones of the village.
        internal int Underfoot(float x, float z)
        {
            if (InVillage(x, z) > 0.55f)
            {
                float dx = (x - church.x) / 11f, dz = (z - church.z + 6f) / 19f, lane = float.MaxValue;
                for (var i = 0; i < Lanes; i++) lane = Mathf.Min(lane, Mathf.Abs(x - Lane(i, z)));
                if (dx * dx + dz * dz < 1f || lane < Paved && z > church.z - 92f && z < church.z + 50f) return 2;
                if (lane < 2.9f) return 1;
            }
            return FromPath(x, z) < 1f ? 1 : 0;
        }

        /// One step for every step's length walked with the stick. Someone who walks across their own room hears their own feet.
        void Step(ArtContext ctx)
        {
            if (walk == null) return;
            stride += walk.Walked - trod;
            trod = walk.Walked;
            // Standing still, the next foot is already half way there.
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
            var at = feet + side.normalized * (rightFoot ? 0.11f : -0.11f);
            var loud = (on == 2 ? 0.40f : on == 1 ? 0.36f : 0.30f) * Mathf.Lerp(0.6f, 1f, walk.Speed / walk.Pace) * Chance(0.82f, 1f);
            ctx.play(which[one], root.TransformPoint(at), loud, Chance(0.95f, 1.05f), 1.4f);
        }

        /// It is half past four here. The church says so once, a while after someone comes, and strikes five for whoever is
        /// still there half an hour later. After that it leaves the night alone.
        void Strike(float dt)
        {
            stayed += dt;
            if (tower == null || struck >= bells.Length || stayed < 40f + 1800f * struck) return;
            tower.clip = bells[struck++];
            tower.volume = 0.8f;
            tower.Play();
        }

        /// Ends every sound here. The place goes on without them until it is given ears again.
        public void Quiet() => Hush();

        void Hush()
        {
            foreach (var s in going)
            {
                if (s == null) continue;
                s.Stop();
                if (Application.isPlaying) Object.Destroy(s.gameObject);
                else Object.DestroyImmediate(s.gameObject);
            }
            going.Clear();
            if (life != null) life.Rose = null;
            treeWind = air = wheatWind = crickets = strings = piano = catPurr = tower = null;
            pane = null;
            heardBy = default;
            listening = false;
        }
    }
}
