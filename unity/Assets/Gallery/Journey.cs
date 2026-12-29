using System;
using System.Collections.Generic;
using Lucid.Art;
using Lucid.Wonder;
using UnityEngine;

namespace Gallery
{
    /// Van Gogh's places as one land, opened from the gallery. The land asks whoever opens it to move the person, to make its
    /// sounds and to say where the hands are; this answers for the gallery, and does nothing else.
    public sealed class Journey : IWonderHost
    {
        /// How far one may go up or down in a single step.
        const float Rise = 0.5f;

        readonly Person person;
        readonly Sounds sounds;
        readonly Action<Vector3, float> move;
        readonly Func<bool> blinking;
        readonly List<AudioSource> on = new List<AudioSource>();
        readonly WonderContext at;
        readonly LandWorld land = new LandWorld();

        public LandWorld Land => land;

        public Journey(Person person, Sounds sounds, Action<Vector3, float> move, Func<bool> blinking)
        {
            this.person = person;
            this.sounds = sounds;
            this.move = move;
            this.blinking = blinking;
            at = new WonderContext(person.Rig, person.Head, this);
        }

        public void Enter()
        {
            Read(person.Now());
            land.Enter(at);
        }

        public void Tick(ArtContext ctx)
        {
            Read(ctx);
            land.Tick(ctx.deltaTime, at);
        }

        public void Leave()
        {
            land.Leave();
            foreach (var s in on) if (s != null) UnityEngine.Object.Destroy(s.gameObject);
            on.Clear();
        }

        void Read(ArtContext ctx)
        {
            at.Right = Hand(ctx.right);
            at.Left = Hand(ctx.left);
            at.Right.Tracked = ctx.pointing;
            at.Right.Select = ctx.select;
            at.Right.Stick = new Vector2(0f, ctx.walk.y);
            if (person.Worn)
            {
                at.Right.Origin = ctx.pointerOrigin;
                at.Right.Direction = ctx.pointerDirection;
            }
            else
            {
                // At a desk the hand is low and to the right, so it points at what is in the middle of the view.
                at.Right.Origin = person.HandAt;
                at.Right.Direction = (ctx.pointerOrigin + ctx.pointerDirection * 3f - person.HandAt).normalized;
                at.Right.Rotation = person.Head.rotation;
                // Q does what a squeeze of the left hand does: the map comes out, or is put away.
                at.Left = new WonderHand { Tracked = person.Asks, Origin = person.Head.position, Direction = person.Head.forward, Rotation = person.Head.rotation, Grip = person.Asks ? 1f : 0f };
            }
            at.EyesSeen = ctx.gazing;
            at.LookFrom = ctx.gazing ? ctx.gazeOrigin : person.Head.position;
            at.LookWay = ctx.gazing ? ctx.gazeDirection : person.Head.forward;
        }

        static WonderHand Hand(ArtHand h) => new WonderHand { Tracked = h.tracked, Origin = h.position, Direction = h.rotation * Vector3.forward, Rotation = h.rotation, Velocity = h.velocity, Grip = h.grip };

        Vector3 Feet => new Vector3(person.Head.position.x, person.Rig.position.y, person.Head.position.z);

        /// The land changes what is around the person in the frame they are moved, so only one move is ever on its way.
        public bool Move(Vector3 feet, float yaw)
        {
            if (blinking()) return false;
            move(feet, yaw);
            return true;
        }

        public bool Walk(Vector3 feet)
        {
            var by = feet - Feet;
            if (blinking() || Mathf.Abs(by.y) > Rise || new Vector2(by.x, by.z).magnitude > WonderContext.WalkSpeed * 1.05f * Mathf.Max(Time.deltaTime, 0.001f)) return false;
            person.Rig.position += by;
            return true;
        }

        public bool Fly(Vector3 feet, float height)
        {
            if (blinking()) return false;
            person.Rig.position += feet - Feet;
            return true;
        }

        public bool Rushing(Vector3 velocity, float height) => true;
        public void Feel(bool leftHand, float strength, float seconds, float hz) => person.Feel(leftHand ? 0 : 1, strength, seconds);
        public void Resist(bool leftHand, TriggerFeel feel, float from, float strength) { }
        public void Music(float[][] chords, float bright, bool melody) { }
        public void Air(float sea, float wind) { }
        public void See(float far) { }
        public void Note(Vector3 where, int note, float volume) { }
        public void Play(AudioClip clip, Vector3 where, float volume, float pitch, float near) => sounds.Play(clip, where, volume, pitch, near);
        public AudioSource Loop(AudioClip clip, Transform holds, float volume, float near) => Kept(sounds.Loop(clip, holds, volume, near));

        public AudioSource Speak(AudioClip clip, Transform holds, float volume, float near)
        {
            var s = Loop(clip, holds, volume, near);
            s.loop = false;
            return s;
        }

        AudioSource Kept(AudioSource s)
        {
            on.Add(s);
            return s;
        }
    }
}
