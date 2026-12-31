// When a check that BDArmory makes in every physics step may give its last answer again. Without KSP, so that tests/TempoTests.cs can run it.
using System.Collections.Generic;

namespace KerbachEngineering
{
    public class Tempo<T> where T : class
    {
        public class Kept<TAnswer>
        {
            public long Step = long.MinValue;
            public TAnswer Answer;
        }

        // every = 1: always anew. An answer never gets older than every - 1 steps.
        public static bool MayKeep(long asked, long now, int every)
        {
            return every > 1 && asked != long.MinValue && now >= asked && now - asked < every;
        }

        // The step to note for an answer found now. The first one is made to look older, differently for each owner, so that they don't all fall due in the same step.
        public static long Noted(long before, long now, int every, int owner)
        {
            if (every <= 1 || before != long.MinValue && now - before <= 2 * every) return now;
            return now - (owner & 0x7fffffff) % every;
        }
    }

    // The last answers of one check, by craft or gun.
    public class Answers<T, TAnswer> where T : class
    {
        readonly Dictionary<T, Tempo<T>.Kept<TAnswer>> kept = new Dictionary<T, Tempo<T>.Kept<TAnswer>>();
        public long Again, Anew;

        public bool Find(T owner, long now, int every, out TAnswer answer)
        {
            Tempo<T>.Kept<TAnswer> last;
            bool found = kept.TryGetValue(owner, out last) && Tempo<T>.MayKeep(last.Step, now, every);
            answer = found ? last.Answer : default(TAnswer);
            return found;
        }

        public void Keep(T owner, long now, int every, TAnswer answer)
        {
            Tempo<T>.Kept<TAnswer> last;
            if (!kept.TryGetValue(owner, out last)) kept[owner] = last = new Tempo<T>.Kept<TAnswer>();
            last.Step = Tempo<T>.Noted(last.Step, now, every, owner.GetHashCode());
            last.Answer = answer;
        }

        public void Drop(T owner) { kept.Remove(owner); }
        public void Clear() { kept.Clear(); Again = Anew = 0; }
    }
}
