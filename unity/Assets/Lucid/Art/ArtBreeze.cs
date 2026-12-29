using UnityEngine;

namespace Lucid.Art
{
    /// A breeze that comes and goes. It crosses the land in waves with calm between them: each reaches one field after the next,
    /// so whoever stands there sees it come through the grass, hears it grow, and it passes over them and is gone.
    ///
    /// What the plants do (`ArtBreeze` in ArtPaint.hlsl) and what is heard come from the same few numbers, so they always agree.
    /// It touches the shader's numbers and nothing else, so one breeze can go over several places at once.
    public sealed class ArtBreeze
    {
        /// How fast a wave travels, in meters a second, and how long it is from one wave to the next, in seconds.
        public const float Speed = 6.5f, Between = 11f;
        const int Waves = 4;
        static readonly int WavesId = Shader.PropertyToID("_ArtBreeze"), WindId = Shader.PropertyToID("_ArtWind");
        readonly Vector4[] waves = new Vector4[Waves];
        Vector2 way = Vector2.right;

        /// The wind of a place: which way it goes, in the place's own directions, and how hard. It turns with the place.
        public static void Blow(Transform root, float x, float z, float hard)
        {
            var to = root.TransformDirection(new Vector3(x, 0f, z));
            Shader.SetGlobalVector(WindId, new Vector4(to.x, to.z, hard, 0f));
        }

        static float Hash(int a, int seed)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        /// How strong a wave is. One in five never comes, and that is the long calm.
        static float Strength(int k) => k < 0 || Hash(k, 3) < 0.2f ? 0f : Mathf.Lerp(0.45f, 1f, Hash(k, 4));

        /// Every frame, before anything asks. `head` is in the world, and so is the wind the place has set.
        public void Tick(float clock, Vector3 head)
        {
            Vector2 wind = Shader.GetGlobalVector(WindId);
            if (wind.sqrMagnitude > 0.01f) way = wind.normalized;
            // The waves that are near the person now: the one that has passed, the one that is there, and the two that will come.
            var here = clock - Vector2.Dot(new Vector2(head.x, head.z), way) / Speed;
            var first = Mathf.FloorToInt(here / Between) - 1;
            for (var i = 0; i < Waves; i++)
            {
                var k = first + i;
                waves[i] = new Vector4(clock - (k * Between + 5f * Hash(k, 1)), Strength(k), Hash(k, 2) * 6.28f, 1f);
            }
            Shader.SetGlobalVectorArray(WavesId, waves);
        }

        public void Leave()
        {
            for (var i = 0; i < Waves; i++) waves[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(WavesId, waves);
        }

        /// Seconds since a wave's crest went over a spot; less than none while it is still to come.
        float Since(Vector4 wave, Vector3 at)
        {
            var side = at.z * way.x - at.x * way.y;
            return wave.x - (at.x * way.x + at.z * way.y) / Speed + 0.55f * Mathf.Sin(side * 0.11f + wave.z) + 0.25f * Mathf.Sin(side * 0.31f + wave.z * 2f);
        }

        /// How hard it blows at a spot, 0 to 1.
        public float At(Vector3 at)
        {
            var most = 0f;
            foreach (var w in waves)
            {
                float d = Since(w, at), of = d < 0f ? d / 1.1f : d / 2.6f;
                most = Mathf.Max(most, w.y * Mathf.Exp(-of * of));
            }
            return most;
        }

        /// How loud it is wherever it blows: soft, and the same in every place, so that nothing jumps on the way from one to the next.
        /// Every sound that rises with the breeze is multiplied by this.
        public const float Loud = 0.5f;

        /// How much is left of the steady wind and the steady rustle while nothing blows. They are even noise without a rise or a
        /// fall, and an even noise is heard as a fan left running: so between two waves a place is close to quiet.
        public const float Calm = 0.12f;

        /// What an ear there hears of it: how loud, 0 to 1, and where from. It is heard a little before it arrives and after it has gone.
        public float Heard(Vector3 ear, out Vector3 from)
        {
            float most = 0f, off = 0f;
            foreach (var w in waves)
            {
                float d = Since(w, ear), of = d < 0f ? d / 2.6f : d / 3.8f, loud = w.y * Mathf.Exp(-of * of);
                if (loud <= most) continue;
                most = loud;
                off = d * Speed;
            }
            // Softly past the head and not through it, so that it does not jump from one ear to the other.
            off = Mathf.Clamp(off, -14f, 14f);
            from = ear + new Vector3(way.x, 0f, way.y) * off + new Vector3(-way.y, 0f, way.x) * 2.5f + Vector3.down * 1.1f;
            return most;
        }
    }
}
