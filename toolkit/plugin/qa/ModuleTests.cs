// What a part brings along: each matching part alone in the hangar, without pictures. Quick enough for all cockpits at once.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class ModuleTests
    {
        // part = pattern; one = module that must be there exactly once (several allowed); off = module, field that must be false
        // Parts with seats must also have as many seats in their interior as kerbals in the .cfg.
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            List<AvailablePart> parts = Tests.Matching(node);
            string[] wanted = node.GetValues("one");
            yield return Scenes.Editor();
            result.Notes.Add(parts.Count + " parts");
            int good = 0;
            foreach (AvailablePart info in parts)
            {
                alive();
                int errors = report.ErrorCount;
                // its own result, so that one bad part does not hide the others
                var own = new Report.Result { Name = info.name };
                yield return Tests.LoadAlone(info, report, own);
                if (own.Problems.Count == 0)
                {
                    Part part = EditorLogic.fetch.ship.parts[0];
                    foreach (string name in wanted)
                    {
                        int count = part.Modules.Cast<PartModule>().Count(m => m.moduleName == name);
                        if (count != 1) own.Fail(name + " is there " + count + " times");
                    }
                    foreach (string line in node.GetValues("off"))
                    {
                        string[] words = line.Split(',').Select(w => w.Trim()).ToArray();
                        foreach (PartModule m in part.Modules.Cast<PartModule>().Where(m => m.moduleName == words[0]))
                            if (Reach.Get(m, words[1]) == null) own.Fail(words[0] + " has no " + words[1]);
                            else if ((bool)Reach.Get(m, words[1])) own.Fail(words[0] + "." + words[1] + " is on");
                    }
                    if (part.CrewCapacity > 0)
                    {
                        string room = info.internalConfig == null ? null : info.internalConfig.GetValue("name");
                        InternalModel model = PartLoader.Instance.internalParts.FirstOrDefault(i => i != null && i.internalName == room);
                        int seats = model == null ? -1 : model.GetComponentsInChildren<InternalSeat>(true).Length;
                        if (seats != part.CrewCapacity) own.Fail("the .cfg has " + part.CrewCapacity + " kerbals, the interior " + (seats < 0 ? "is missing" : seats + " seats"));
                    }
                }
                Tests.LogProblems(report, errors, own);
                foreach (string p in own.Problems) result.Fail(info.name + ": " + p);
                if (own.Problems.Count == 0) good++;
            }
            result.Notes.Add(good + " of " + parts.Count + " as they should be");
        }
    }

    // Fields, properties and methods of the mods' own classes, by name.
    public static class Reach
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        public static PartModule Module(Part part, string name) { return part.Modules.Cast<PartModule>().FirstOrDefault(m => m.moduleName == name); }

        public static object Get(object from, string name)
        {
            for (Type t = from.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any);
                if (f != null) return f.GetValue(from);
                PropertyInfo p = t.GetProperty(name, Any);
                if (p != null) return p.GetValue(from, null);
            }
            return null;
        }

        // A field or property of a class, or what a method of it without parameters gives.
        public static object Static(Type of, string name)
        {
            if (of == null) throw new Exception("no class that has " + name);
            FieldInfo f = of.GetField(name, Any);
            if (f != null) return f.GetValue(null);
            PropertyInfo p = of.GetProperty(name, Any);
            if (p != null) return p.GetValue(null, null);
            throw new Exception(of.Name + " has no " + name);
        }

        public static object CallStatic(Type of, string name, params object[] with)
        {
            MethodInfo m = of == null ? null : of.GetMethods(Any).FirstOrDefault(x => x.Name == name && x.GetParameters().Length == with.Length);
            if (m == null) throw new Exception((of == null ? "no class" : of.Name) + " has no method " + name);
            return m.Invoke(null, with);
        }

        public static void Set(object on, string name, object value)
        {
            for (Type t = on.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any);
                if (f != null) { f.SetValue(on, value); return; }
            }
            throw new Exception(on.GetType().Name + " has no field " + name);
        }

        public static object Call(object on, string name, params object[] with)
        {
            for (Type t = on.GetType(); t != null; t = t.BaseType)
                foreach (MethodInfo m in t.GetMethods(Any))
                {
                    ParameterInfo[] p = m.GetParameters();
                    if (m.Name != name || p.Length < with.Length || p.Skip(with.Length).Any(x => !x.IsOptional)) continue;
                    if (with.Where((w, i) => w != null && !p[i].ParameterType.IsInstanceOfType(w)).Any()) continue;
                    return m.Invoke(on, with.Concat(p.Skip(with.Length).Select(x => x.DefaultValue)).ToArray());
                }
            throw new Exception(on.GetType().Name + " has no method " + name + " that takes this");
        }
    }
}
