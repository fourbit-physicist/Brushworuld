using System;
using System.Collections.Generic;
using Lucid.Art;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gallery
{
    /// The whole visit: the room, the way through a frame into its painting, and back out again. Every change of place
    /// happens behind closed eyes, because a cut would be a jolt in a headset. Nothing about a visit is kept.
    public sealed class Visit : MonoBehaviour
    {
        /// `-painting starry-night` starts inside that painting, and `-painting van-gogh` in the land that joins his places. `-all` hangs the unfinished ones as well.
        const string Straight = "-painting", All = "-all";
        /// The name of the land that joins Van Gogh's places, which one walks into as one does into a painting.
        public const string Joined = "van-gogh";
        /// Paintings that are early versions. They can be opened, and are not on the wall. There are none just now.
        static readonly string[] Unfinished = { };
        const float Darken = 0.25f, Lighten = 0.5f, Pace = 1.8f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        Person person;
        Sounds sounds;
        Room room;
        Screen screen;
        LineRenderer ray;
        Renderer shade;
        MaterialPropertyBlock tint;
        ArtPlace place;
        Journey journey;
        GameObject back;
        ArtMarkers wayBack;
        /// What happens once it is dark, or nothing.
        Action change;
        float dark = 1f;
        string last;

        /// The painting the person is in, or null while they are in the room.
        public ArtPlace Place => place;
        /// The joined land the person is in, or null.
        public Journey Journey => journey;
        public Room Hall => room;
        /// Nothing is dark and nothing is about to change.
        public bool Settled => change == null && dark <= 0f;

        /// Go into a painting, or back to the room with null, from wherever the person is.
        public void Go(string id) => change = () =>
        {
            if (place != null || journey != null) Return();
            if (id != null) Enter(id);
        };

        /// Whether a painting is on the wall: this build can draw it, and it is finished or was asked for.
        public static bool Hangs(string id, bool all) => ArtPlace.CanBuild(id) && (all || Array.IndexOf(Unfinished, id) < 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Open()
        {
            if (SceneManager.GetActiveScene().name == "Gallery") new GameObject("Visit").AddComponent<Visit>();
        }

        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            ArtLevel.Light = Application.isMobilePlatform;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.21f, 0.20f, 0.19f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.14f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.07f, 0.06f);

            person = new Person();
            sounds = new Sounds(transform, person.Head);
            screen = new Screen(transform);
            tint = new MaterialPropertyBlock();
            Eye();
            Ray();
            Shade();

            var hung = new List<ArtIndexEntry>();
            foreach (var entry in ArtLibrary.Index().scenes)
                if (Hangs(entry.id, Array.IndexOf(args, All) >= 0)) hung.Add(entry);
            room = new Room(hung);
            Physics.SyncTransforms();
            Stand(Vector3.back, 0f);

            var at = Array.IndexOf(args, Straight);
            if (at < 0 || at + 1 >= args.Length) return;
            if (args[at + 1] == Joined) change = () => Enter(Joined);
            else if (ArtPlace.CanBuild(args[at + 1]) && ArtLibrary.Scene(args[at + 1]) != null) change = () => Enter(args[at + 1]);
            else Debug.LogWarning("There is no painting called " + args[at + 1]);
        }

        void Eye()
        {
            var camera = person.Head.gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 4000f;
            camera.fieldOfView = 65f;
            person.Head.gameObject.AddComponent<AudioListener>();
            var more = camera.GetUniversalAdditionalCameraData();
            more.renderPostProcessing = true;
            more.dithering = true;
            // These colors were mixed by a painter, so they are shown as they are, with no film look over them.
            var look = ScriptableObject.CreateInstance<VolumeProfile>();
            look.Add<Tonemapping>(true);
            look.Add<Bloom>(true);
            look.Add<ColorAdjustments>(true);
            var over = new GameObject("Eye").AddComponent<Volume>();
            over.transform.SetParent(transform, false);
            over.isGlobal = true;
            over.priority = 100f;
            over.sharedProfile = look;
        }

        void Ray()
        {
            ray = gameObject.AddComponent<LineRenderer>();
            ray.sharedMaterial = ArtMaterials.Get("marker");
            ray.positionCount = 2;
            ray.startWidth = 0.004f;
            ray.endWidth = 0.001f;
            ray.useWorldSpace = true;
            ray.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// The dark behind closed eyes: a small black shell around the head, clear when it is not in use.
        void Shade()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Shade";
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.5f;
            Destroy(go.GetComponent<Collider>());
            shade = go.GetComponent<Renderer>();
            shade.sharedMaterial = ArtMaterials.Get("marker");
            shade.shadowCastingMode = ShadowCastingMode.Off;
            shade.receiveShadows = false;
        }

        void Stand(Vector3 feet, float yaw)
        {
            var ctx = new ArtContext { rig = person.Rig, head = person.Head };
            ArtRig.Stand(ctx, feet, yaw);
        }

        /// A place asks to put the person somewhere: at once if it is dark already, and behind a blink if not.
        void Move(Vector3 feet, float yaw)
        {
            if (dark >= 1f) Stand(feet, yaw);
            else change = () => Stand(feet, yaw);
        }

        ArtContext Now()
        {
            var ctx = person.Now();
            ctx.move = Move;
            ctx.play = sounds.Play;
            ctx.loop = sounds.Loop;
            ctx.speak = sounds.Say;
            return ctx;
        }

        void Update()
        {
            person.Read();
            screen.Show(!person.Worn);
            ray.enabled = person.Worn && person.Pointing;
            if (ray.enabled)
            {
                ray.SetPosition(0, person.From);
                ray.SetPosition(1, person.From + person.Along * 6f);
            }

            if (change != null)
            {
                dark = Mathf.MoveTowards(dark, 1f, Time.deltaTime / Darken);
                if (dark >= 1f)
                {
                    var now = change;
                    change = null;
                    now();
                }
            }
            else dark = Mathf.MoveTowards(dark, 0f, Time.deltaTime / Lighten);

            var ctx = Now();
            // One press, one journey: nothing can be picked while the eyes are closing.
            if (change != null) ctx.select = false;
            if (journey != null) InLand(ctx);
            else if (place != null) InPainting(ctx);
            else InRoom(ctx);
        }

        void LateUpdate()
        {
            shade.enabled = dark > 0.002f;
            shade.transform.position = person.Head.position;
            tint.SetColor(BaseColor, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, dark)));
            shade.SetPropertyBlock(tint);
        }

        void InRoom(ArtContext ctx)
        {
            var ahead = Quaternion.Euler(0f, person.Head.eulerAngles.y, 0f);
            var to = person.Head.position + ahead * Vector3.ClampMagnitude(new Vector3(ctx.walk.x, 0f, ctx.walk.y), 1f) * (Pace * ctx.deltaTime);
            person.Rig.position += room.Inside(to) - person.Head.position;

            var hit = ctx.pointing ? room.Doors.Under(ctx.pointerOrigin, ctx.pointerDirection, person.Head.position) : null;
            room.Doors.Show(hit, person.Head.position, null);
            if (ctx.select && hit != null) change = () => Enter(hit.element != null ? hit.element.id : hit.viewpoint.id);
            if (!person.Back || person.Worn) return;
            if (person.Held) person.LetGo();
            else Application.Quit();
        }

        void InLand(ArtContext ctx)
        {
            if (person.Back && change == null) change = Return;
            journey.Tick(ctx);
        }

        void InPainting(ArtContext ctx)
        {
            if (person.Back && change == null) change = Return;
            if (place.Whole && wayBack == null) Sign();
            if (wayBack != null)
            {
                var home = ctx.pointing ? wayBack.Under(ctx.pointerOrigin, ctx.pointerDirection, person.Head.position) : null;
                wayBack.Show(home, person.Head.position, null);
                if (home != null)
                {
                    if (ctx.select) change = Return;
                    // The way back is in hand, so the place is told nothing is being pointed at.
                    ctx.pointing = ctx.select = false;
                }
            }
            place.Tick(ctx);
        }

        void Enter(string id)
        {
            room.Root.SetActive(false);
            last = id;
            // On a screen a card is held up before the person, since they cannot lean in to it.
            ArtLevel.Flat = !person.Worn;
            if (id == Joined)
            {
                journey = new Journey(person, sounds, Move, () => change != null);
                journey.Enter();
                return;
            }
            place = new ArtPlace(ArtLibrary.Scene(id));
            place.Begin(Now());
        }

        void Return()
        {
            journey?.Leave();
            journey = null;
            place?.Leave();
            place = null;
            ArtRig.RemoveWhole(back);
            back = null;
            wayBack = null;
            room.Root.SetActive(true);
            Physics.SyncTransforms();
            var i = room.Find(last);
            if (i < 0)
            {
                Stand(Vector3.back, 0f);
                return;
            }
            // A step in front of the painting just left, as if stepping out of its frame.
            var frame = room.Where(i, out var facing);
            var feet = frame - facing * Vector3.forward * 1.9f;
            Stand(new Vector3(feet.x, 0f, feet.z), facing.eulerAngles.y);
        }

        /// The ring that leads back: at the foot of the painting on its stand, on the side the person arrived from.
        void Sign()
        {
            var start = place.Scene.Start().Position;
            var stand = place.Scene.At("painting");
            var toward = new Vector3(start.x - stand.x, 0f, start.z - stand.z);
            var at = place.World.Settle(new Vector3(stand.x, 0f, stand.z) + (toward.sqrMagnitude > 0.01f ? toward.normalized : Vector3.back) * 0.75f);
            back = new GameObject("Way back");
            wayBack = new ArtMarkers(new ArtScene
            {
                id = "way-back",
                viewpoints = new[] { new ArtViewpoint { id = "gallery", title = "Back to the gallery", position = new[] { at.x, at.y, at.z } } },
            }, back.transform, "");
        }

        void OnDestroy()
        {
            journey?.Leave();
            place?.Leave();
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
