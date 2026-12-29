using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// A painting's place as the player reads it: `art/artkit.py build` writes these files from the
    /// scene, its cards and their sources. The field names are the file's, so they stay lower case.
    [Serializable]
    public sealed class ArtIndex
    {
        public string schema;
        public ArtIndexEntry[] scenes = new ArtIndexEntry[0];
    }

    [Serializable]
    public sealed class ArtIndexEntry
    {
        public string id, title, artist, place, when;
        /// The canvas itself, in meters.
        public float canvas_w, canvas_h;
    }

    [Serializable]
    public sealed class ArtScene
    {
        public string schema, id, title, artist, place, painted, painted_certainty;
        public string moment_date, moment_time, moment_basis, holder;
        public double lat, lon;
        public ArtLayout[] layout = new ArtLayout[0];
        public ArtViewpoint[] viewpoints = new ArtViewpoint[0];
        public ArtElement[] elements = new ArtElement[0];
        public ArtCard[] cards = new ArtCard[0];

        /// A length the builder needs. A missing one is a mistake in the scene file, so it stops the build
        /// instead of drawing a guess.
        public float Layout(string key)
        {
            foreach (var row in layout)
                if (row.key == key) return row.value;
            throw new KeyNotFoundException("the scene " + id + " has no layout value " + key);
        }

        /// Where a thing the builder draws stands. The scene file is the one place that says so, which keeps
        /// the lantern you see and the spot you point at from drifting apart.
        public Vector3 At(string element)
        {
            foreach (var e in elements)
                if (e.id == element) return e.Anchor;
            throw new KeyNotFoundException("the scene " + id + " has no element " + element);
        }

        public ArtViewpoint Start()
        {
            foreach (var v in viewpoints)
                if (v.start) return v;
            return viewpoints.Length > 0 ? viewpoints[0] : null;
        }

        public List<ArtCard> CardsFor(string element)
        {
            var found = new List<ArtCard>();
            foreach (var card in cards)
                if (card.element == element) found.Add(card);
            return found;
        }
    }

    [Serializable]
    public sealed class ArtLayout
    {
        public string key, basis;
        public float value;
    }

    [Serializable]
    public sealed class ArtViewpoint
    {
        public string id, title, basis;
        public bool start;
        public float[] position = new float[3];
        public float yaw;

        public Vector3 Position => new Vector3(position[0], position[1], position[2]);
    }

    [Serializable]
    public sealed class ArtElement
    {
        public string id, title, basis;
        public float[] anchor = new float[3];
        public float radius;

        public Vector3 Anchor => new Vector3(anchor[0], anchor[1], anchor[2]);
    }

    [Serializable]
    public sealed class ArtCard
    {
        public string id, element, title, body, kind;
        public bool reviewed;
        /// The recording of his own words that goes with it, or nothing.
        public string heard;
        public ArtSource[] sources = new ArtSource[0];
    }

    [Serializable]
    public sealed class ArtSource
    {
        public string title, publisher, url, license, retrieved, confidence, quote;
    }

    /// The scenes that ship inside the player. Nothing is fetched: a scene that is not in the build is not there.
    public static class ArtLibrary
    {
        const string Folder = "LucidArt/";

        public static ArtIndex Index()
        {
            var text = Resources.Load<TextAsset>(Folder + "index");
            return text == null ? new ArtIndex() : JsonUtility.FromJson<ArtIndex>(text.text);
        }

        public static ArtScene Scene(string id)
        {
            var text = Resources.Load<TextAsset>(Folder + id);
            return text == null ? null : JsonUtility.FromJson<ArtScene>(text.text);
        }
    }

    /// What the app hands a place each frame. The art mode never reads a controller or moves the person by
    /// itself when the app gives it these; the app's own fade and comfort rules stay in charge.
    public struct ArtContext
    {
        public Transform rig, head;
        public bool pointing, select;
        public Vector3 pointerOrigin, pointerDirection;
        /// The press of this frame is for a card or a marker, so it means nothing else. The place's frame sets it, not the app.
        public bool taken;
        public float deltaTime;
        /// Where to, and which way to face (degrees from north). Null means the place may move the rig itself.
        public Action<Vector3, float> move;
        /// Walking, from a stick: x is a step to the side, y a step ahead, each from -1 to 1.
        public Vector2 walk;
        /// For walking: the rig goes here at once, with no blink. Null means the place may move the rig itself.
        public Action<Vector3> step;
        public ArtHand left, right;
        /// Where the eyes rest, when the headset can tell. Without it a place uses the way the head faces,
        /// so nothing in a place may need this to be whole.
        public bool gazing;
        public Vector3 gazeOrigin, gazeDirection;
        /// A short buzz in a hand: which (0 left, 1 right), how strong (0 to 1), how long in seconds. May be null.
        public Action<int, float, float> feel;
        /// One sound at a point: the clip, where, how loud (0 to 1), how high (1 as recorded), and how near one is, in
        /// meters, when it is heard in full. May be null.
        public Action<AudioClip, Vector3, float, float, float> play;
        /// A sound that goes on, held by a thing. With no thing it is all around the person. The place sets how loud it is
        /// from then on, and ends it when it leaves. May be null.
        public Func<AudioClip, Transform, float, float, AudioSource> loop;
        /// Reads something aloud, once. Whoever gives it owns its loudness, and stops it for a warning; its time then stands still.
        public Func<AudioClip, AudioSource> speak;
        /// True while a letter is read aloud: a place lowers its own sounds under it. The place's frame sets it, not the app.
        public bool reading;
    }

    /// One hand, for picking things up: where the palm is and how it is turned, how fast it moves, and how
    /// tightly it is closed (0 to 1).
    public struct ArtHand
    {
        public bool tracked;
        public Vector3 position, velocity;
        public Quaternion rotation;
        public float grip;
    }

    /// How finely a painted world is made. The headset gets all of it; a phone or a tablet gets fewer blades, leaves
    /// and stones and a simpler light, from the same code. Set it before a world is built.
    public static class ArtLevel
    {
        public static bool Light;

        /// The person looks through a pane of glass and touches it, rather than wearing the view. A card is then held up in
        /// front of them, whole, since they cannot find it by turning their head.
        public static bool Flat;

        /// So many of a thing, or the share of them a phone can draw.
        public static int Of(int many, float share = 0.4f) => Light ? Mathf.Max(1, Mathf.RoundToInt(many * share)) : many;

        public static void Use()
        {
            if (Light) Shader.EnableKeyword("ART_LIGHT");
            else Shader.DisableKeyword("ART_LIGHT");
        }
    }

    /// What draws one painting's place and keeps it alive. A place with nothing that moves does nothing in `Tick`.
    public interface IArtWorld
    {
        void Build(ArtScene scene, Transform root);
        /// Where a point of the scene file really is. A world with hills gives heights above its ground.
        Vector3 Settle(Vector3 at);
        /// How far away a thing may be and still be pointed at, in meters.
        float Reach { get; }
        /// For a thing that moves, such as an animal: where it is now. False for a thing that stays put.
        bool Follow(string element, out Vector3 at);
        void Ambient(out Color sky, out Color equator, out Color ground);
        void Tick(ArtContext ctx);
        void Leave();
    }

    /// A place that takes the person somewhere itself, in a boat say. While `Afloat` is so nobody else moves them on foot or
    /// lets the place go; a jump to another spot ends the ride.
    public interface IArtCarries
    {
        bool Afloat { get; }
    }

    /// A world too large to build in one frame. It opens on what can be seen at once, takes one small step each time it is
    /// asked, and shows the rest when it is told to.
    public interface IArtRises
    {
        /// Each step says what it was. The place can be stood in from the first one on.
        IEnumerator<string> Rise(ArtScene scene, Transform root);
        /// All of it from here on, with the color spreading out from where the person stands.
        void Wake(Vector3 from);
    }

    public static class ArtWorlds
    {
        public static bool Has(string id) => id == MonaLisa.SceneId || id == StarryNight.SceneId || id == Scream.SceneId || id == CafeTerrace.SceneId || id == YellowHouse.SceneId || id == NightCafe.SceneId || id == Rhone.SceneId || id == NightRoad.SceneId || id == RisingSun.SceneId || id == PoetsGarden.SceneId || id == OliveTrees.SceneId || id == FirstLandscape.SceneId;

        public static IArtWorld Make(string id)
        {
            if (id == StarryNight.SceneId) return new StarryNight();
            if (id == Scream.SceneId) return new Scream();
            if (id == CafeTerrace.SceneId) return new CafeTerrace();
            if (id == YellowHouse.SceneId) return new YellowHouse();
            if (id == NightCafe.SceneId) return new NightCafe();
            if (id == Rhone.SceneId) return new Rhone();
            if (id == NightRoad.SceneId) return new NightRoad();
            if (id == RisingSun.SceneId) return new RisingSun();
            if (id == PoetsGarden.SceneId) return new PoetsGarden();
            if (id == OliveTrees.SceneId) return new OliveTrees();
            if (id == FirstLandscape.SceneId) return new FirstLandscape();
            if (id == MonaLisa.SceneId) return new MonaLisa();
            return null;
        }
    }
}
