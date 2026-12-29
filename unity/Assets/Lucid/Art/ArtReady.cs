using System.Collections.Generic;
using System.Reflection;

namespace Lucid.Art
{
    /// Gets a place's code ready before it runs. On a PC the app's own code is made ready the first time each part of it runs, and a
    /// first visit runs a great deal of it: every person and animal held the picture still while its own was made. So all that a place
    /// can run is made ready beside the picture, as soon as it is stepped into. Nothing is run but what sets a
    /// type's fixed values, so those may not load or make anything of Unity's: only its main thread can.
    public static class ArtReady
    {
        /// While a place is built, a great deal of memory is used for a moment and let go. Sweeping it up falls dozens of times into the
        /// middle of some step and makes that one long, so on a PC it waits until the eyes are closed. Not for more than `Most` or `Longest`, and
        /// never on a phone, which has none to spare.
        const long Most = 400L << 20;
        const float Longest = 30f;
        static bool holding;
        static long held;
        static float since;

        public static void Hold()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE
            if (holding) return;
            holding = true;
            held = System.GC.GetTotalMemory(false);
            since = UnityEngine.Time.realtimeSinceStartup;
            // With every picture, since a place that is paused is not asked for anything.
            UnityEngine.Application.onBeforeRender += Mind;
            UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Disabled;
#endif
        }

        static void Mind()
        {
            if (System.GC.GetTotalMemory(false) - held > Most || UnityEngine.Time.realtimeSinceStartup - since > Longest) Free(false);
        }

        /// `unseen`: the eyes are closed now, so all of it is swept up at once.
        public static void Free(bool unseen)
        {
#if !UNITY_EDITOR && UNITY_STANDALONE
            if (!holding) return;
            holding = false;
            UnityEngine.Application.onBeforeRender -= Mind;
            UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Enabled;
            if (unseen) System.GC.Collect();
#endif
        }

        static readonly HashSet<System.Type> known = new HashSet<System.Type>();

        public static void Learn(System.Type place)
        {
#if !ENABLE_IL2CPP && !UNITY_EDITOR
            var thread = new System.Threading.Thread(() =>
            {
                var all = new List<System.Type>();
                foreach (var type in place.Assembly.GetTypes())
                {
                    if (type.Namespace != typeof(ArtReady).Namespace || type.ContainsGenericParameters) continue;
                    var whole = type;
                    while (whole.DeclaringType != null) whole = whole.DeclaringType;
                    // The place's own first, because its people come soonest. Another place's is left until someone goes there.
                    if (whole.IsAssignableFrom(place)) all.Insert(0, type);
                    else if (!typeof(IArtWorld).IsAssignableFrom(whole)) all.Add(type);
                }
                foreach (var type in all)
                {
                    lock (known) if (!known.Add(type)) continue;
                    foreach (var one in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        if (one.IsAbstract || one.ContainsGenericParameters) continue;
                        // Asked where it is, it has to be made. `RuntimeHelpers.PrepareMethod` is the usual way, and does nothing here.
                        try { one.MethodHandle.GetFunctionPointer(); }
                        // Then it is made ready when it is first run, as before.
                        catch (System.Exception) { }
                    }
                }
            }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "art code" };
            thread.Start();
#endif
        }
    }
}
