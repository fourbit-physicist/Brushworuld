using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Wonder
{
    /// Somewhere Wonder can take the person. A place registers itself and the director does the rest: the word on the
    /// wheel, the closing of the eyes, putting the home world away, and coming back. This assembly holds only the
    /// contract, so a place in an assembly of its own sees this and nothing of the session.
    public interface IWonderPlace
    {
        string Id { get; }          // the token the session log keeps
        string Title { get; }       // the word on the wheel: letters, digits and spaces
        void Enter(WonderContext at);                    // eyes are closed; a move asked for here happens at once
        void Tick(float deltaTime, WonderContext at);
        void Leave();                                    // also called after an error, so it must cope with half an Enter
    }

    /// A place the person can fly in as at home: both grips held, or FLY on a screen, and they go where they look. The place reads
    /// the grips and does the moving; this only says when flying is to be offered.
    public interface IWonderFlight { bool CanFly { get; } }

    /// One hand, as it is this frame.
    public struct WonderHand
    {
        public bool Tracked;
        public Vector3 Origin, Direction;                // the pointer: from the fingertips, the way the fingers point
        public bool Select, Selecting, SelectEnd;        // the trigger: pressed this frame, held, let go this frame
        public Quaternion Rotation;                      // of the palm; only of use while Tracked
        public Vector3 Velocity;                         // of the pinch, for a throw
        public float Grip;
        public Vector2 Stick;                            // sideways turns the person already; forward is the place's
    }

    /// How a trigger pushes back, on a headset whose driver can do it. Elsewhere it is simply not felt.
    public enum TriggerFeel { Free, Firm, Click, Hum, Slope }

    /// What the core does for a place. A place uses `WonderContext`; this is only how the two are joined.
    public interface IWonderHost
    {
        bool Move(Vector3 feet, float yaw);
        bool Go(string place) => false;                  // a host with one place only has nowhere else to go
        bool Walk(Vector3 feet);
        bool Fly(Vector3 feet, float height);
        bool Rushing(Vector3 velocity, float height);
        void Feel(bool leftHand, float strength, float seconds, float hz);
        void Resist(bool leftHand, TriggerFeel feel, float from, float strength);
        void Music(float[][] chords, float bright, bool melody);
        void Air(float sea, float wind);
        void See(float far);
        void Play(AudioClip clip, Vector3 at, float volume, float pitch, float near);
        void Note(Vector3 at, int note, float volume);
        AudioSource Loop(AudioClip clip, Transform on, float volume, float near);
        AudioSource Speak(AudioClip clip, Transform on, float volume, float near);
    }

    /// The edge of the person's real room is watched and shown by the core in every place, so a place does nothing for it.
    /// It also holds the place still, without a Tick, while the person looks at their room.
    public sealed class WonderContext
    {
        public readonly Transform Rig, Head;             // to read. Move the person with RequestMove
        public WonderHand Left, Right;
        public bool PointsLeft;                          // the hand that last selected
        public WonderHand Pointer => PointsLeft ? Left : Right;
        readonly IWonderHost host;

        /// Where the person looks. With `EyesSeen` it is their eyes, else it is the way the head faces, so a place can use it
        /// either way. It is for this frame: never write it down.
        public bool EyesSeen;
        public Vector3 LookFrom, LookWay;

        /// The id of the place the person came here from by `RequestPlace`, and empty when they came by the wheel. A place that can be
        /// backed out of goes there; with nothing here, backing out ends at the place's own edge, as it always did.
        public string CameFrom = "";
        /// The id of the place that brought them here by `RequestPlace` just now, on a way back too, where `CameFrom` tells what is behind
        /// this place and may be empty. Empty from the wheel. For a place that is entered on another side from there.
        public string StraightFrom = "";

        public WonderContext(Transform rig, Transform head, IWonderHost host) { Rig = rig; Head = head; this.host = host; }

        /// Puts the person's feet at a point, facing `yaw` degrees, behind a blink. False when the session does not
        /// allow moving, or a blink is already under way.
        public bool RequestMove(Vector3 feet, float yaw) => host.Move(feet, yaw);

        /// Takes the person to another place, by its id, behind the same closed eyes as a choice on the wheel: this place is left and that
        /// one entered. False, and nothing happens, for an id nobody has, for this place itself, from inside Enter, once this place is
        /// no longer the open one, while a blink is under way or the wheel is open, and where the session does not allow moving.
        /// Going to a place already on the way here is going back to it, so a round trip never grows and backing out always ends.
        public bool RequestPlace(string id) => host.Go(id);

        /// The fastest a walk may go, in meters a second.
        public const float WalkSpeed = 3;

        /// One frame of walking: the person's feet at a point, at once, facing as they were. The view narrows with the speed by
        /// itself. False, and nothing moves, when the session does not allow moving, a blink is under way, or the step is
        /// faster than `WalkSpeed` (a jump without a blink is what makes people ill). Ground and walls are the place's.
        public bool Walk(Vector3 feet) => host.Walk(feet);

        /// One frame of flight, at any speed: the person's feet at a point. `height` is how far the nearest thing is that they
        /// see go by, usually the ground, in the same units. What makes people ill is how fast that sweeps past, not how fast
        /// they go, so the view narrows with speed over height: hardly at all high up, tightly when low and fast. False, and
        /// nothing moves, when moving is not allowed or the step is a jump. Speed up and slow down over a second or more.
        public bool Fly(Vector3 feet, float height) => host.Fly(feet, height);

        /// The same for a place that keeps the person still and moves its world past them. Call it every frame of flight.
        /// False means moving is not allowed: stop the world.
        public bool Rushing(Vector3 velocity, float height) => host.Rushing(velocity, height);

        /// A touch in one hand: strength 0 to 1. `hz` is its grain, low for heavy and high for fine, where the controllers can.
        public void Feel(bool leftHand, float strength, float seconds, float hz = 170) => host.Feel(leftHand, strength, seconds, hz);

        /// How a trigger pushes back from here on: where in the pull it starts and how hard, both 0 to 1. Free lets go.
        public void Resist(bool leftHand, TriggerFeel feel, float from = 0.3f, float strength = 0.4f) => host.Resist(leftHand, feel, from, strength);

        /// The place's own music: chords as frequencies in hertz, a few of them, which follow one another slowly and fade into
        /// each other. `melody` lets single bells wander over them; they use A, B, E and F sharp, so pick chords that agree.
        public void Music(float[][] chords, float bright = 0.2f, bool melody = true) => host.Music(chords, bright, melody);

        /// How much of the home world's sea and wind is heard here, 0 to 1.
        public void Air(float sea, float wind) => host.Air(sea, wind);

        /// How far the eyes reach here, in metres. Home's own reach comes back when the place is left, however it is left.
        public void See(float far) => host.See(far);

        /// A sound with a direction. `near` is how close it is at full loudness, in meters. Clips are made, or carried, by the place.
        public void Play(AudioClip clip, Vector3 at, float volume = 0.5f, float pitch = 1, float near = 1.2f) => host.Play(clip, at, volume, pitch, near);

        /// The same, over and over, on something that may move. The core takes it away when the person leaves.
        public AudioSource Loop(AudioClip clip, Transform on, float volume = 0.4f, float near = 1.5f) => host.Loop(clip, on, volume, near);

        /// Someone speaking, once: a letter, a story. Use this for words, never a speaker of the place's own. It gives way to the
        /// guide and to every warning by itself, waits while the person is past the edge or looks at their room, and goes on from
        /// the same word. The core owns its volume and its pauses. While it waits `isPlaying` is false and `time` stands still, so
        /// time captions by `time`. To end it early, destroy its object. With no `on` it is heard in both ears just as it was recorded.
        public AudioSource Speak(AudioClip clip, Transform on, float volume = 0.6f, float near = 1.5f) => host.Speak(clip, on, volume, near);

        /// A bell from the home world, 0 to 8, in tune with everything.
        public void Note(Vector3 at, int note, float volume = 0.4f) => host.Note(at, note, volume);
    }

    public static class WonderPlaces
    {
        static readonly List<IWonderPlace> places = new List<IWonderPlace>();
        public static IReadOnlyList<IWonderPlace> All => places;
        public static void Register(IWonderPlace place) { if (place != null && Find(place.Id) == null) places.Add(place); }
        public static IWonderPlace Find(string id) => places.Find(p => p.Id == id);
    }
}
