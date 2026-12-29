using UnityEngine;

namespace Gallery
{
    /// The speakers a painted place asks for: one sound at a point, one that goes on, and a voice reading.
    public sealed class Sounds
    {
        readonly AudioSource[] voices = new AudioSource[14];
        readonly Transform home, head;
        int next;

        public Sounds(Transform home, Transform head)
        {
            this.home = home;
            this.head = head;
        }

        static AudioSource Speaker(string name, Transform on, float near)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(on, false);
            s.playOnAwake = false;
            s.dopplerLevel = 0f;
            s.spatialBlend = near > 0f ? 1f : 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = Mathf.Max(near, 0.1f);
            s.maxDistance = 400f;
            return s;
        }

        public void Play(AudioClip clip, Vector3 at, float volume, float pitch, float near)
        {
            next = (next + 1) % voices.Length;
            var s = voices[next] != null ? voices[next] : voices[next] = Speaker("Voice " + next, home, 1f);
            s.transform.position = at;
            s.minDistance = Mathf.Max(near, 0.1f);
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            s.Play();
        }

        /// With no thing to hold it, a sound is all around the person, in both ears as it was recorded.
        public AudioSource Loop(AudioClip clip, Transform on, float volume, float near)
        {
            var s = Speaker("Loop " + clip.name, on != null ? on : head, on != null ? near : 0f);
            s.clip = clip;
            s.loop = true;
            s.volume = volume;
            s.Play();
            return s;
        }

        public AudioSource Say(AudioClip clip)
        {
            var s = Loop(clip, null, 0.85f, 0f);
            s.loop = false;
            return s;
        }
    }
}
