using System.Collections.Generic;
using System.IO;
using Gallery;
using Lucid.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GalleryEditor
{
    /// Plays a visit with nobody there: pretended keys and a pretended mouse walk the room and choose paintings, and every
    /// step is checked and photographed. Batchmode without `-nographics` and without `-quit`; it ends itself. Look in the
    /// log for lines that begin with CHECK, and in `unity/Build/Trial` for the pictures.
    public static class Trial
    {
        const string On = "GalleryTrial", Errors = "GalleryTrialErrors", Failed = "GalleryTrialFailed";
        const float Longest = 1500f;

        static Visit visit;
        static Camera eye;
        static RenderTexture film;
        static Keyboard keys;
        static Mouse mouse;
        static IEnumerator<float> script;
        static float wait;
        static int frame;
        static double begun;

        public static void Go()
        {
            SessionState.SetBool(On, true);
            SessionState.SetInt(Errors, 0);
            SessionState.SetInt(Failed, 0);
            EditorSceneManager.OpenScene("Assets/Gallery/Gallery.unity");
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (!SessionState.GetBool(On, false)) return;
            Application.logMessageReceived += (words, where, kind) =>
            {
                if (kind != LogType.Exception && kind != LogType.Error) return;
                SessionState.SetInt(Errors, SessionState.GetInt(Errors, 0) + 1);
                Debug.Log("CHECK error: " + words + " @ " + where.Split('\n')[0]);
            };
            EditorApplication.update += Step;
        }

        static void Step()
        {
            if (!EditorApplication.isPlaying) return;
            if (visit == null)
            {
                if (begun == 0) begun = EditorApplication.timeSinceStartup;
                visit = Object.FindFirstObjectByType<Visit>();
                if (visit == null)
                {
                    if (EditorApplication.timeSinceStartup - begun < 60) return;
                    Is("the gallery opened", false);
                    End();
                    return;
                }
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                Time.captureDeltaTime = 1f / 30f;
                eye = Camera.main;
                eye.enabled = false;
                film = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                eye.targetTexture = film;
                keys = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                keys.MakeCurrent();
                mouse.MakeCurrent();
                script = Script();
                frame = Time.frameCount;
            }
            if (Time.frameCount == frame) return;
            frame = Time.frameCount;
            if (EditorApplication.timeSinceStartup - begun > Longest)
            {
                Is("finished in time", false);
                End();
                return;
            }
            if ((wait -= Time.deltaTime) > 0f) return;
            if (script.MoveNext()) wait = script.Current;
            else End();
        }

        static void End()
        {
            int errors = SessionState.GetInt(Errors, 0), failed = SessionState.GetInt(Failed, 0);
            Debug.Log($"CHECK end: {failed} failed, {errors} errors, {EditorApplication.timeSinceStartup - begun:0} s");
            SessionState.SetBool(On, false);
            EditorApplication.Exit(errors + failed == 0 ? 0 : 1);
        }

        static void Is(string what, bool good)
        {
            if (!good) SessionState.SetInt(Failed, SessionState.GetInt(Failed, 0) + 1);
            Debug.Log("CHECK " + (good ? "ok   " : "FAIL ") + what);
        }

        /// The picture, and how much of it is not one flat color: a place that failed to draw is black.
        static void Shot(string name)
        {
            Directory.CreateDirectory("Build/Trial");
            eye.Render();
            eye.Render();
            RenderTexture.active = film;
            var made = new Texture2D(film.width, film.height, TextureFormat.RGB24, false);
            made.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"Build/Trial/{name}.png", made.EncodeToPNG());
            float low = 1f, high = 0f;
            for (var y = 20; y < film.height; y += 40)
                for (var x = 20; x < film.width; x += 40)
                {
                    var bright = made.GetPixel(x, y).grayscale;
                    low = Mathf.Min(low, bright);
                    high = Mathf.Max(high, bright);
                }
            Object.Destroy(made);
            Is($"{name} is a picture, {low:0.00} to {high:0.00}", high - low > 0.08f);
        }

        static void Press(params Key[] down) => InputSystem.QueueStateEvent(keys, new KeyboardState(down));

        static IEnumerable<float> Click()
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return 0.1f;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return 0.1f;
        }

        static IEnumerable<float> Until(System.Func<bool> done, float seconds)
        {
            for (var t = 0f; t < seconds && !done(); t += 1f / 30f) yield return 0f;
        }

        static void Face(Vector3 at)
        {
            var to = at - eye.transform.position;
            eye.transform.root.rotation = Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f);
        }

        static IEnumerator<float> Script()
        {
            foreach (var x in Until(() => visit.Settled, 10f)) yield return x;
            Is("the room opened with " + visit.Hall.Count + " paintings", visit.Hall.Count > 0);
            for (var turn = 0; turn < 4; turn++)
            {
                eye.transform.root.rotation = Quaternion.Euler(0f, turn * 90f, 0f);
                yield return 0.1f;
                Shot("room-" + turn);
            }

            eye.transform.root.rotation = Quaternion.identity;
            foreach (var x in Click()) yield return x;
            var from = eye.transform.position;
            Press(Key.W);
            yield return 0.6f;
            Press();
            yield return 0.1f;
            var went = eye.transform.position - from;
            Is($"W walks ahead, {went.z:0.00} m", went.z > 0.5f && Mathf.Abs(went.x) < 0.1f);
            Press(Key.S);
            yield return 6f;
            Press();
            yield return 0.1f;
            Is("the wall stops a walk", (visit.Hall.Inside(eye.transform.position) - eye.transform.position).magnitude < 0.01f);
            var yaw = eye.transform.eulerAngles.y;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(200f, 0f) });
            yield return 0.1f;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return 0.1f;
            Is("the mouse turns the head", Mathf.DeltaAngle(yaw, eye.transform.eulerAngles.y) > 5f);

            for (var i = 0; i < visit.Hall.Count; i++)
            {
                var id = visit.Hall.Id(i);
                Face(visit.Hall.Where(i, out _));
                yield return 0.1f;
                foreach (var x in Click()) yield return x;
                foreach (var x in Until(() => visit.Place != null, 3f)) yield return x;
                Is("a click on " + id + " goes there", visit.Place != null && visit.Place.Id == id);
                if (visit.Place == null) continue;
                foreach (var x in Inside(id)) yield return x;
                Press(Key.Escape);
                yield return 0.1f;
                Press();
                foreach (var x in Until(() => visit.Place == null && visit.Settled, 5f)) yield return x;
                Is("Esc comes back from " + id, visit.Place == null);
                if (i == 0) Shot("room-again");
            }

            foreach (var x in Joined()) yield return x;

            // The ones not on the wall open too.
            foreach (var entry in ArtLibrary.Index().scenes)
            {
                if (visit.Hall.Find(entry.id) >= 0) continue;
                visit.Go(entry.id);
                foreach (var x in Until(() => visit.Place != null, 3f)) yield return x;
                Is(entry.id + " opens", visit.Place != null && visit.Place.Id == entry.id);
                if (visit.Place == null) continue;
                foreach (var x in Inside(entry.id)) yield return x;
                visit.Go(null);
                foreach (var x in Until(() => visit.Place == null && visit.Settled, 5f)) yield return x;
            }
        }

        /// Down at the ring on the floor, a click, and out for a walk on the land that joins his places.
        static IEnumerable<float> Joined()
        {
            var rig = eye.transform.root;
            rig.position += Vector3.back - new Vector3(eye.transform.position.x, 0f, eye.transform.position.z);
            Face(Room.Land);
            var to = Room.Land - eye.transform.position;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0f, -(Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg + Mathf.DeltaAngle(0f, -eye.transform.eulerAngles.x)) / 0.08f) });
            yield return 0.1f;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return 0.1f;
            foreach (var x in Click()) yield return x;
            foreach (var x in Until(() => visit.Journey != null, 3f)) yield return x;
            Is("a click on the ring goes to the joined land", visit.Journey != null);
            if (visit.Journey == null) yield break;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0f, 90f / 0.08f) });
            yield return 0.1f;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0f, -85f / 0.08f) });
            yield return 0.1f;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            var land = visit.Journey.Land;
            var asked = EditorApplication.timeSinceStartup;
            while (!(land.Whole && land.Stage != null && land.Stage.Shown && visit.Settled) && EditorApplication.timeSinceStartup - asked < 180) yield return 0f;
            Is($"the land is whole, {EditorApplication.timeSinceStartup - asked:0.0} s, and one stands in " + (land.Stage != null ? land.Stage.Spot.id : "nothing"), land.Whole && land.Stage != null && land.Stage.Shown);
            yield return 2f;
            Shot("land");
            var open = land.Map.Open;
            Press(Key.Q);
            yield return 0.2f;
            Press();
            yield return 0.3f;
            Is("Q puts the map away or takes it out", land.Map.Open != open);
            Shot("land-map");
            var from = eye.transform.position;
            Press(Key.W);
            yield return 2f;
            Press();
            yield return 0.3f;
            Is($"a walk on the land, {(eye.transform.position - from).magnitude:0.0} m", (eye.transform.position - from).magnitude > 0.3f);
            Press(Key.Escape);
            yield return 0.1f;
            Press();
            foreach (var x in Until(() => visit.Journey == null && visit.Settled, 5f)) yield return x;
            Is("Esc comes back from the land", visit.Journey == null);
        }

        /// Into the boat, and out on the river until the stars are on the water.
        static IEnumerable<float> Sailed()
        {
            var river = (Rhone)visit.Place.World;
            var ctx = new ArtContext { rig = eye.transform.root, head = eye.transform };
            foreach (var v in visit.Place.Scene.viewpoints) if (v.id == "afloat") visit.Place.Go(v, ctx);
            yield return 0.2f;
            Is("one stands in the boat", river.Afloat);
            var from = river.Spot;
            yield return 60f;
            Is($"the boat goes by itself, {(river.Spot - from).magnitude:0.0} m, and the stars are on the water, {river.Reflects:0.00}", river.Afloat && (river.Spot - from).magnitude > 8f && river.Reflects > 0.9f);
            Shot("rhone-boat");
        }

        static IEnumerable<float> Inside(string id)
        {
            // By the wall clock: some places are painted on another thread, which the hurried clock of a trial does not wait for.
            var asked = EditorApplication.timeSinceStartup;
            while (!(visit.Place.Whole && visit.Settled) && EditorApplication.timeSinceStartup - asked < 120) yield return 0f;
            Is($"{id} is built, {EditorApplication.timeSinceStartup - asked:0.0} s", visit.Place.Whole);
            yield return 4f;
            Shot(id);
            if (visit.Place.World is RisingSun)
            {
                // One arrives behind an upstairs window here, with nowhere to walk ahead; the walk is down in the wheat.
                var ctx = new ArtContext { rig = eye.transform.root, head = eye.transform };
                foreach (var v in visit.Place.Scene.viewpoints) if (v.id == "wheat") visit.Place.Go(v, ctx);
                yield return 0.5f;
            }
            var from = eye.transform.position;
            Press(Key.W);
            yield return 2f;
            Press();
            yield return 0.3f;
            var went = eye.transform.position - from;
            went.y = 0f;
            Is($"a walk in {id}, {went.magnitude:0.0} m", went.magnitude > 0.3f);
            Shot(id + "-walked");
            if (visit.Place.World is Rhone) foreach (var x in Sailed()) yield return x;
            var way = GameObject.Find("Way back");
            Is("the way back is marked in " + id, way != null && way.transform.childCount > 0);
        }
    }
}
