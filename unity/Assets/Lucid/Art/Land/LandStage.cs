using System;
using UnityEngine;

namespace Lucid.Art
{
    /// A finished painting on the land. It is built out of sight while someone is still on their way, and shown in one frame
    /// behind a blink, with its own light, in place of the plain land. What a painted place sets for the whole app while it is
    /// being built is kept here for later, so that the land's own light is not touched until then.
    /// The place is a painting's own `ArtPlace`, at the spot and the heading the land has for it. Nothing in it is changed.
    public sealed class LandStage
    {
        public readonly PainterLand.Place Spot;
        readonly ArtPlace place;
        /// What it says to the whole app, and what was being said while a step of it was taken out of sight.
        readonly LandKept own = new LandKept(), theirs = new LandKept();
        bool kept;
        /// The floor of a room that is entered from another painting lies this much higher than the street outside.
        const float Step = 0.1f;

        /// True from the moment the person may be shown it, and while they are in it.
        public bool Ready => kept;
        public bool Shown { get; private set; }
        public ArtPlace Place => place;

        /// The paintings that can stand on the land so far. Each has been tried moved and turned before it is named here.
        public static bool Can(PainterLand.Place p) => (Only == null || Only == p.id) && Array.IndexOf(Tried, p.id) >= 0 && ArtPlace.CanBuild(p.id);
        /// For a test of the land itself, which a painting would otherwise come in front of: no painting but this one.
        public static string Only;
        static readonly string[] Tried = { YellowHouse.SceneId, CafeTerrace.SceneId, NightCafe.SceneId, Rhone.SceneId, NightRoad.SceneId, StarryNight.SceneId, RisingSun.SceneId, PoetsGarden.SceneId, OliveTrees.SceneId };

        public LandStage(PainterLand land, PainterLand.Place spot, Vector3 road, Transform head)
        {
            Spot = spot;
            var up = road.y + (string.IsNullOrEmpty(spot.inside) ? 0f : Step);
            place = new ArtPlace(ArtLibrary.Scene(spot.id)) { Origin = new Vector3(spot.x, up, spot.z), Turn = spot.yaw };
            theirs.Take();
            // With nobody given it moves nobody.
            place.Begin(new ArtContext { head = head });
            // A hill has its own rise and fall out to its foot, so there it is that foot which has to meet the road; and so with a field on a slope.
            if (spot.radius > 0f || spot.doors.Length > 0) place.Root.position -= Vector3.up * place.World.Settle(place.Root.InverseTransformPoint(new Vector3(road.x, up, road.z))).y;
            own.Take();
            theirs.Put();
            place.Root.gameObject.SetActive(false);
        }

        /// Whether it carries the person itself just now, in its boat say: then nobody else moves them.
        public bool Afloat => Shown && place.World is IArtCarries one && one.Afloat;

        /// Whether a hand is at the end of one of its oars, to row with: closing it there means the oar and nothing else.
        public bool AtOar(Vector3 hand)
        {
            if (!Shown || !(place.World is Rhone river) || !river.Afloat || river.OarsOut < 1f) return false;
            return (hand - river.Grip(0)).magnitude < 0.2f || (hand - river.Grip(1)).magnitude < 0.2f;
        }

        /// One frame of building it. What is seen meanwhile keeps its own light.
        public void Rise(float dt, Transform head)
        {
            if (kept) return;
            theirs.Take();
            own.Put();
            place.Tick(new ArtContext { head = head, deltaTime = dt });
            own.Take();
            theirs.Put();
            kept = place.Whole;
        }

        bool atOnce;
        static readonly int Wake = Shader.PropertyToID("_ArtWake");

        /// In place of the land, with the color spreading from where the person stands; or in all its color at once, for someone
        /// who only came through a door.
        public void Show(Vector3 feet, bool whole = false)
        {
            atOnce = whole;
            place.Root.gameObject.SetActive(true);
            own.Put();
            (place.World as IArtRises)?.Wake(feet);
            Physics.SyncTransforms();
            Shown = true;
        }

        public void Tick(ArtContext ctx)
        {
            place.Tick(ctx);
            if (atOnce) Shader.SetGlobalVector(Wake, Vector4.zero);
        }

        /// Gone, with its sounds and its shapes. Coming near builds it again.
        public void Leave()
        {
            theirs.Take();
            place.Leave();
            if (!Shown) theirs.Put();
            kept = Shown = false;
        }

        /// The same spot on its own ground, for someone who walks into it where nothing stands between.
        public Vector3 On(Vector3 at)
        {
            var to = place.Root.InverseTransformPoint(at);
            to.y = 0f;
            return place.Root.TransformPoint(place.World.Settle(to));
        }

        /// Whether a spot is within its bounds, and by how much at least; less than nothing outside.
        public float Within(Vector3 at) => Within(Spot, at);
        public static float Within(PainterLand.Place p, Vector3 at)
        {
            var o = PainterLand.Own(p, at.x, at.z);
            if (p.radius > 0f) return p.radius - o.magnitude;
            return Mathf.Min(Mathf.Min(o.x - p.bounds[0], p.bounds[1] - o.x), Mathf.Min(o.y - p.bounds[2], p.bounds[3] - o.y));
        }

        public Pose Start()
        {
            var to = place.Scene.Start();
            return new Pose(place.Root.TransformPoint(place.World.Settle(to.Position)), Quaternion.Euler(0f, to.yaw + place.Turn, 0f));
        }

        /// How much darker the land's daytime colors must be under this place's light.
        public static void Dim(Transform thing, float by)
        {
            MaterialPropertyBlock b = null;
            if (by < 1f)
            {
                b = new MaterialPropertyBlock();
                b.SetVector("_ArtMoonColor", Shader.GetGlobalVector("_ArtMoonColor") * by);
                b.SetVector("_ArtAir", Shader.GetGlobalVector("_ArtAir") * by);
                b.SetVector("_ArtDusk", new Vector4(0f, 0f, 0f, 0f));
            }
            foreach (var r in thing.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(b);
        }
    }
}
