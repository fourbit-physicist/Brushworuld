using System;
using System.Collections.Generic;
using System.IO;
using Lucid.Art;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LucidArtEditor
{
    /// The plain land, looked at without a headset: whether its sums agree with `art/land.py`, how much there
    /// is of it, pictures from the roads and from the air, and a ride. Batchmode, without `-nographics`. It says nothing of frame rate.
    public static class LandPreview
    {
        [Serializable] class Params { public string land = "van-gogh", @out = "../shots-land"; public int ride; public bool quick, paintings, all; public string only = ""; }

        /// The pictures wanted, by the start of their names; all when empty.
        static string[] only;
        static bool Wanted(string name) => !quick && (only.Length == 0 || Array.Exists(only, o => name.StartsWith("land-" + o)));

        /// Every check, and no pictures.
        static bool quick;

        public static void Stills()
        {
            var raw = Environment.GetEnvironmentVariable("EQ_UNITY_PARAMS");
            var given = string.IsNullOrEmpty(raw) ? new Params() : JsonUtility.FromJson<Params>(raw);
            quick = given.quick;
            if (given.paintings) { only = new string[0]; Directory.CreateDirectory(given.@out); LandRehearsal.Run(given.@out, Shot, true); Debug.Log("LUCID land stills done"); return; }
            only = given.only.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Directory.CreateDirectory(given.@out);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var land = PainterLand.Load(given.land);

            float height = 0f, hour = 0f;
            for (var i = 0; i < land.probes.Length; i += 4)
            {
                height = Mathf.Max(height, Mathf.Abs(land.Ground(land.probes[i], land.probes[i + 1]) - land.probes[i + 2]));
                hour = Mathf.Max(hour, Mathf.Abs(land.Hour(land.probes[i], land.probes[i + 1]) - land.probes[i + 3]));
            }
            Debug.Log("LUCID land: " + (height < 0.01f && hour < 0.01f ? "ok " : "FAIL ") + "the same land as land.py: off by " + height + " m and " + hour + " hours at " + land.probes.Length / 4 + " spots");

            var began = DateTime.Now;
            var root = new GameObject("land").transform;
            var plain = new PlainLand(land);
            plain.Build(root);
            var grass = new LandGrass(plain, root);
            long faces = 0, meshes = 0;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>()) { faces += f.sharedMesh.GetIndexCount(0) / 3; meshes++; }
            Debug.Log("LUCID land: built in " + (DateTime.Now - began).TotalSeconds.ToString("0.0") + " s, " + meshes + " meshes, " + faces / 1000 + " thousand faces");
            LandLight.Quiet();

            var camera = new GameObject("Head").AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 4000f;
            camera.clearFlags = CameraClearFlags.SolidColor;

            void Look(string name, float x, float z, float up, float tx, float tz, float tup, float across = 90f)
            {
                var from = new Vector3(x, land.Ground(x, z) + up, z);
                camera.transform.position = from;
                camera.transform.LookAt(new Vector3(tx, land.Ground(tx, tz) + tup, tz));
                LandLight.Set(up > 100f ? 17f : land.Hour(x, z));
                if (up > 100f) Shader.SetGlobalVector("_ArtMist", new Vector4(0.3f, 0.36f, 0.36f, 0.00012f));
                Shader.SetGlobalVector("_ArtWalker", new Vector4(x, from.y - up, z, 0.5f));
                if (!Wanted("land-" + name)) return;
                // The grass is laid on other threads; a picture waits for it.
                var until = DateTime.Now.AddSeconds(30);
                var now = new ArtContext { head = camera.transform, deltaTime = 1f / 72f };
                do { grass.Tick(now, from, Vector3.zero); System.Threading.Thread.Sleep(5); }
                while (up < 20f && (new Vector2(x, z) - grass.Middle).magnitude > 25f && DateTime.Now < until);
                if (up < 20f) Debug.Log("LUCID land: grass at " + name + ": " + grass.Blades + " blades, longest part " + grass.Longest.ToString("0.0") + " ms, " + grass.LongestPart);
                Shot(camera, given.@out, "land-" + name, 1600, 1000, across, true);
            }
            Look("01-square", 2f, -14f, 1.7f, -14f, 30f, 3f);
            Look("02-garden", -72f, -46f, 1.7f, -120f, -62f, 3f);
            Look("03-street", -334f, -372f, 1.7f, -334f, -430f, 3f);
            Look("17-street-day", -160f, -78f, 1.7f, -220f, -170f, 3f);
            Look("18-street-bend", -262f, -226f, 1.7f, -320f, -300f, 3f);
            Look("19-street-back", -336f, -395f, 1.7f, -322f, -310f, 3f);
            Look("20-roofs", -330f, -470f, 34f, -250f, -200f, 0f);
            Look("04-quay", -238f, 110f, 1.7f, -400f, 60f, 0f);
            Look("05-bridge", -72f, -540f, 1.7f, -58f, -600f, 3f);
            Look("06-sower", 372f, -262f, 1.7f, 250f, -300f, 3f);
            Look("07-vineyard", 412f, 235f, 1.7f, 480f, 420f, 6f);
            Look("08-from-montmajour", 740f, 622f, 6f, 200f, 0f, 0f);
            Look("09-night-road", 745f, 47f, 1.7f, 802f, 72f, 6f);
            Look("10-to-the-hill", 1690f, 268f, 1.7f, 1900f, 420f, 8f);
            Look("11-hilltop", 1900f, 420f, 1.7f, 2040f, 395f, 2f);
            Look("12-hilltop-back", 1900f, 420f, 1.7f, 1000f, 100f, 0f);
            Look("13-field", 1684f, -60f, 5.5f, 1780f, -60f, 2f);
            Look("14-olives", 1980f, -386f, 1.7f, 1980f, -480f, 3f);
            Look("15-cypresses", 1370f, -262f, 1.7f, 1430f, -300f, 7f);
            Look("16-air", 700f, -1100f, 700f, 850f, 100f, 0f, 100f);

            // All around from the highest ground a person can stand on: the land must not be seen to end.
            Look("42-montmajour-north", 740f, 622f, 1.7f, 740f, 1600f, 0f);
            Look("43-montmajour-east", 760f, 622f, 1.7f, 1700f, 622f, 0f);
            Look("44-montmajour-south", 740f, 600f, 1.7f, 740f, -400f, 0f);
            Look("45-montmajour-west", 715f, 622f, 1.7f, -300f, 622f, 0f);
            Look("46-hilltop-north", 1900f, 420f, 1.7f, 1900f, 1400f, 0f);
            Look("47-hilltop-south", 1900f, 420f, 1.7f, 1900f, -600f, 0f);

            // The places from a way off, as one comes to them.
            Look("50-rhone-afar", -80f, 40f, 1.7f, -260f, 110f, 3f, 70f);
            Look("51-cafe-street", -331f, -500f, 1.7f, -330f, -425f, 4f, 75f);
            Look("52-night-road-afar", 640f, 20f, 1.7f, 790f, 66f, 6f, 60f);
            Look("53-village-from-hill", 1893f, 425f, 1.7f, 2019f, 394f, 2f, 75f);

            // Each find from about where he stood, for laying beside the picture.
            Look("30-orchard", 124f, -371f, 1.6f, 133f, -350f, 2.2f, 70f);
            Look("31-harvest", 578f, -497f, 3.2f, 580f, -535f, 2.5f, 75f);
            Look("32-langlois", -76f, -604f, 1.4f, -58f, -599f, 3f, 80f);
            Look("33-alyscamps", -90f, -332f, 5f, -90f, -300f, 1.5f, 70f);
            Look("34-planes", 1574f, -291f, 1.7f, 1600f, -289f, 3f, 80f);
            Look("35-cypresses", 1412f, -276f, 1.7f, 1424f, -300f, 7f, 75f);
            Look("36-vines", 425f, 296f, 2.4f, 445f, 325f, 1f, 80f);
            Look("37-sower", 346f, -272f, 1.6f, 310f, -282f, 2f, 75f);
            Look("38-poppies", 1778f, -466f, 2.4f, 1792f, -436f, 0.5f, 75f);
            Look("39-siesta", 1096f, -455f, 1.7f, 1089f, -478f, 2f, 75f);
            Look("40-plain", 640f, 520f, 14f, 300f, 60f, 0f, 75f);
            Look("41-white-house", 1444f, 306f, 1.7f, 1440f, 332f, 3f, 80f);

            var carriage = new LandCarriage(land, root);
            Checks(land, carriage);
            void Beside(string name, float d, Vector3 eye, Vector3 to)
            {
                carriage.At(d);
                camera.transform.position = carriage.Root.TransformPoint(eye);
                camera.transform.LookAt(carriage.Root.TransformPoint(to));
                var at = camera.transform.position;
                LandLight.Set(land.Hour(at.x, at.z));
                Shot(camera, given.@out, "land-" + name, 1600, 1000, 75f, true);
            }
            Beside("17-carriage", 0f, new Vector3(4.9f, 1.6f, 4.9f), new Vector3(0f, 0.95f, 2.9f));
            Beside("18-trot", 131.3f, new Vector3(-4.4f, 1.3f, 5.2f), new Vector3(0f, 0.9f, 2.6f));
            Beside("19-seat", 60f, new Vector3(0f, 2.02f, 0.13f), new Vector3(0f, 1.9f, 6f));
            Beside("20-night", 900f, new Vector3(5.5f, 1.5f, 7.5f), new Vector3(0f, 1.2f, 1.5f));

            if (given.ride > 0) Ride(land, camera, carriage, given);
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            grass.Leave();
            if (only.Length == 0 || given.all) { LandRehearsal.Run(given.@out, Shot); LandRehearsal.Run(given.@out, Shot, true); }
            Debug.Log("LUCID land stills done");
        }

        /// How the carriage does: whether it can go from every stop to every other as `land.py` says, and whether a hoof that is down stays put.
        static void Checks(PainterLand land, LandCarriage carriage)
        {
            var wrong = 0;
            foreach (var a in land.stops)
                foreach (var b in land.stops)
                {
                    if (a.id == b.id) continue;
                    var way = LandWay.Between(land, a.id, b.id);
                    if (way == null) { wrong++; Debug.LogError("LUCID land: no way from " + a.id + " to " + b.id); continue; }
                    for (var d = 0f; d <= way.Length; d += 2f)
                    {
                        var at = way.At(d);
                        var inside = Array.Exists(land.places, p => PainterLand.Off(p, at.x, at.y) < 3f);
                        if (!inside && land.FromRoad(at.x, at.y) > 2.4f) { wrong++; Debug.LogError("LUCID land: off the road from " + a.id + " to " + b.id + " at " + at); break; }
                    }
                }
            carriage.Go("yellow-house", "starry-night");
            var slip = 0f;
            for (var d = 40f; d < 60f; d += 0.02f)
            {
                carriage.At(d);
                var was = new List<Vector3>();
                foreach (Transform t in carriage.Horse) if (t.name == "Hoof") was.Add(t.position);
                carriage.At(d + 0.02f);
                var k = 0;
                foreach (Transform t in carriage.Horse)
                    if (t.name == "Hoof")
                    {
                        var before = was[k++];
                        if (t.localPosition.y < 0.004f && carriage.Horse.InverseTransformPoint(before).y < 0.004f) slip = Mathf.Max(slip, (t.position - before).magnitude);
                    }
            }
            Debug.Log("LUCID land: " + (wrong == 0 && slip < 0.006f ? "ok " : "FAIL ") + "the carriage, " + wrong + " ways wrong, a hoof slips " + (slip / 0.02f * 100f).ToString("0") + " cm a meter, " + carriage.Way.Straight.ToString("0") + " m to The Starry Night");
        }

        /// From the square to the hill in the carriage: the whole way made short, then the start, the night road and the hill as fast as they are.
        static void Ride(PainterLand land, Camera camera, LandCarriage carriage, Params given)
        {
            carriage.Go("yellow-house", "starry-night");
            float all = carriage.Way.Length;
            var frame = 0;
            void Take(float beside)
            {
                var seat = carriage.Floor;
                camera.transform.position = beside == 0f ? seat.TransformPoint(new Vector3(0f, 1.22f, -0.62f)) : carriage.Root.TransformPoint(new Vector3(beside, 1.9f, 4.6f));
                var ahead = beside == 0f ? seat.forward : (carriage.Root.TransformPoint(new Vector3(0f, 1.1f, 2.4f)) - camera.transform.position).normalized;
                camera.transform.rotation = Quaternion.LookRotation(beside == 0f ? new Vector3(ahead.x, ahead.y * 0.5f - 0.02f, ahead.z) : ahead, Vector3.up);
                var at = camera.transform.position;
                LandLight.Set(land.Hour(at.x, at.z));
                Shader.SetGlobalFloat("_ArtTime", frame / 24f);
                Shot(camera, given.@out, "ride-" + frame++.ToString("0000"), 1280, 720, 90f, false);
            }
            void Real(float from, float seconds, float beside)
            {
                for (var i = 0; i < seconds * 24f; i++) { carriage.At(from + land.speed * i / 24f); Take(beside); }
            }
            for (var i = 0; i < 24f * 7f; i++) { carriage.Tick(1f / 24f); Take(0f); }
            Real(120f, 5f, 4.2f);
            for (var i = 0; i < given.ride; i++) { carriage.At(Mathf.Lerp(150f, all - 40f, (float)i / given.ride)); Take(0f); }
            Real(790f, 5f, -4.2f);
            carriage.At(all - 24f);
            for (var i = 0; i < 24f * 10f && carriage.Moving; i++) { carriage.Tick(1f / 24f); Take(0f); }
            Debug.Log("LUCID land: the ride is " + all.ToString("0") + " m, " + frame + " frames");
        }

        static void Shot(Camera camera, string folder, string name, int width, int height, float across, bool still)
        {
            if (!Wanted(name)) return;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.aspect = (float)width / height;
            camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(across, camera.aspect);
            for (var pass = 0; pass < (still ? 2 : 1); pass++) camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), picture.EncodeToJPG(93));
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(picture);
        }
    }
}
