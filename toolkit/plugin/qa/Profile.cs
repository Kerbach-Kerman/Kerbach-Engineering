// Which methods of a plugin cost the time: every method longer than a few lines is wrapped with Harmony, which KSP's mods bring along, by name.
// Own time = without the wrapped methods it calls; short methods and Unity's own (ray checks, sounds) count for the method that calls them.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;

namespace KerbachQA
{
    public class Profile
    {
        const string Id = "KerbachQA.Profile";
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        static readonly double ms = 1000.0 / Stopwatch.Frequency;

        // written by the wrapped methods; one thread only
        static long[] own = new long[0], whole = new long[0], calls = new long[0];
        static int[] open = new int[0];                          // how often a method is inside itself
        static readonly int[] stack = new int[512];
        static readonly long[] since = new long[512], inner = new long[512];
        static int depth, thread;

        static readonly List<MethodBase> methods = new List<MethodBase>();
        static readonly List<DynamicMethod> kept = new List<DynamicMethod>();       // or they are cleared away while still in use

        object harmony;
        public string Counted;

        public static void Begin(int id)
        {
            if (Thread.CurrentThread.ManagedThreadId != thread || depth >= 512) return;
            stack[depth] = id;
            inner[depth] = 0;
            open[id]++;
            since[depth++] = Stopwatch.GetTimestamp();
        }

        public static void End(int id)
        {
            if (Thread.CurrentThread.ManagedThreadId != thread) return;
            long now = Stopwatch.GetTimestamp();
            // anything above it was left without its end
            while (depth > 0 && stack[depth - 1] != id) { if (open[id] == 0) return; open[stack[--depth]]--; }
            if (depth == 0) return;
            long took = now - since[--depth];
            calls[id]++;
            own[id] += took - inner[depth];
            if (--open[id] == 0) whole[id] += took;
            if (depth > 0) inner[depth - 1] += took;
        }

        // Harmony calls these once for each method and puts what they give around it.
        static DynamicMethod First(MethodBase original) { return Hook(original, "Begin"); }
        static DynamicMethod Last(MethodBase original) { return Hook(original, "End"); }

        static DynamicMethod Hook(MethodBase original, string name)
        {
            int id = methods.IndexOf(original);
            var hook = new DynamicMethod("KerbachQA_" + name + id, typeof(void), Type.EmptyTypes, typeof(Profile).Module, true);
            ILGenerator il = hook.GetILGenerator();
            il.Emit(OpCodes.Ldc_I4, id);
            il.Emit(OpCodes.Call, typeof(Profile).GetMethod(name));
            il.Emit(OpCodes.Ret);
            kept.Add(hook);
            return hook;
        }

        // shortest = bytes of a method's code; what is shorter would cost more to time than it takes
        public static Profile Start(string plugin, int shortest, Action alive)
        {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            Type of = loaded.Select(a => a.GetType("HarmonyLib.Harmony")).FirstOrDefault(t => t != null), method = loaded.Select(a => a.GetType("HarmonyLib.HarmonyMethod")).FirstOrDefault(t => t != null);
            Assembly its = loaded.FirstOrDefault(a => a.GetName().Name == plugin);
            if (of == null || method == null || its == null) throw new Exception(its == null ? plugin + " is not loaded" : "Harmony is not loaded");
            Type[] types;
            try { types = its.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
            methods.Clear();
            kept.Clear();
            foreach (Type t in types.Where(t => t.IsClass && !t.ContainsGenericParameters))
                foreach (MethodInfo m in t.GetMethods(All))
                {
                    if (m.IsAbstract || m.ContainsGenericParameters || m.IsGenericMethod) continue;
                    MethodBody body = null;
                    try { body = m.GetMethodBody(); } catch (Exception) { }
                    // the steps of coroutines are all taken: they are KSP's to call
                    if (body != null && (body.GetILAsByteArray().Length >= shortest || m.Name == "MoveNext")) methods.Add(m);
                }
            own = new long[methods.Count]; whole = new long[methods.Count]; calls = new long[methods.Count]; open = new int[methods.Count];
            depth = 0;
            thread = Thread.CurrentThread.ManagedThreadId;

            var profile = new Profile { harmony = Activator.CreateInstance(of, Id) };
            MethodInfo patch = of.GetMethods().First(m => m.Name == "Patch" && m.GetParameters().Any(p => p.Name == "finalizer"));
            object first = Activator.CreateInstance(method, typeof(Profile).GetMethod("First", All)), last = Activator.CreateInstance(method, typeof(Profile).GetMethod("Last", All));
            int done = 0;
            var failed = new List<string>();
            foreach (MethodBase m in methods.ToList())
            {
                alive();
                try { patch.Invoke(profile.harmony, patch.GetParameters().Select(p => p.Name == "original" ? m : p.Name == "prefix" ? first : p.Name == "finalizer" ? last : null).ToArray()); done++; }
                catch (Exception e) { failed.Add(Name(m) + " (" + (e.InnerException ?? e).Message.Split('\n')[0].Trim() + ")"); }
            }
            Clear();
            profile.Counted = done + " methods of " + plugin + " timed" + (failed.Count == 0 ? "" : "; not timed: " + failed.Count + ", such as " + string.Join(", ", failed.Take(6).ToArray()));
            return profile;
        }

        public void Stop()
        {
            if (harmony != null) harmony.GetType().GetMethod("UnpatchAll", new[] { typeof(string) }).Invoke(harmony, new object[] { Id });
            harmony = null;
        }

        public static void Clear()
        {
            Array.Clear(own, 0, own.Length); Array.Clear(whole, 0, whole.Length); Array.Clear(calls, 0, calls.Length); Array.Clear(open, 0, open.Length);
            depth = 0;
        }

        // The costliest, in ms for each physics step (what is done for each picture is shared out over the steps too).
        public List<string> Told(int steps, int most)
        {
            var told = new List<string>();
            double all = own.Sum() * ms / steps;
            told.Add(string.Format("all timed methods {0:0.00} ms a step, {1:0} calls a step", all, calls.Sum() / (double)steps));
            told.Add("by class, own time: " + string.Join("; ", Enumerable.Range(0, methods.Count).GroupBy(i => Outer(methods[i]).Name).Select(g => new { g.Key, Sum = g.Sum(i => own[i]) * ms / steps })
                .OrderByDescending(g => g.Sum).Take(12).Select(g => string.Format("{0} {1:0.00} ms ({2:0}%)", g.Key, g.Sum, 100 * g.Sum / all)).ToArray()));
            foreach (int i in Enumerable.Range(0, methods.Count).OrderByDescending(i => own[i]).Take(most).Where(i => calls[i] > 0))
                told.Add(string.Format("own {0:0.00} ms ({1:0}%), with what it calls {2:0.00} ms, {3:0.0} calls a step, {4:0.0} us each: {5}", own[i] * ms / steps, 100 * own[i] * ms / steps / all, whole[i] * ms / steps, calls[i] / (double)steps, whole[i] * ms * 1000 / calls[i], Name(methods[i])));
            told.Add("most with what they call: " + string.Join("; ", Enumerable.Range(0, methods.Count).OrderByDescending(i => whole[i]).Take(most).Select(i => string.Format("{0} {1:0.00} ms", Name(methods[i]), whole[i] * ms / steps)).ToArray()));
            return told;
        }

        static Type Outer(MethodBase m) { Type t = m.DeclaringType; while (t.DeclaringType != null) t = t.DeclaringType; return t; }
        // a coroutine's steps lie in a hidden class named after it
        static string Name(MethodBase m) { return Outer(m).Name + "." + (m.DeclaringType == Outer(m) ? "" : m.DeclaringType.Name + ".") + m.Name; }
    }
}
