using System;
using System.Collections.Generic;

namespace Guide.Core
{
    /// <summary>
    /// Which objective the player chose to look at. A skip belongs to its step, so finishing
    /// steps later never moves the choice onto another one.
    /// </summary>
    public sealed class StepCursor
    {
        private readonly List<string> skipped = new List<string>();
        private int back;

        /// <summary>Distance from the first unfinished step, as ObjectiveList.Current takes it.</summary>
        public int Offset(ObjectiveList list, Func<string, object> read) =>
            Math.Max(0, Target(list, read) - back) - First(list, read);

        public void Forward(ObjectiveList list, Func<string, object> read)
        {
            if (back > 0)
            {
                back--;
                return;
            }

            var target = Target(list, read);
            for (var i = target + 1; i < list.Steps.Count; i++)
            {
                if (list.Steps[i].IsDone(read) || skipped.Contains(list.Steps[i].Id)) continue;
                skipped.Add(list.Steps[target].Id);
                return;
            }
        }

        public void Back(ObjectiveList list, Func<string, object> read)
        {
            skipped.RemoveAll(id => IsDone(list, id, read));
            if (back == 0 && skipped.Count > 0) skipped.RemoveAt(skipped.Count - 1);
            else if (Target(list, read) - back > 0) back++;
        }

        public void Reset()
        {
            skipped.Clear();
            back = 0;
        }

        private static bool IsDone(ObjectiveList list, string id, Func<string, object> read)
        {
            foreach (var step in list.Steps)
                if (step.Id == id) return step.IsDone(read);
            return true;
        }

        private static int First(ObjectiveList list, Func<string, object> read)
        {
            var index = 0;
            while (index < list.Steps.Count && list.Steps[index].IsDone(read)) index++;
            return index;
        }

        /// <summary>First unfinished step not skipped; skipped ones return when nothing else is left.</summary>
        private int Target(ObjectiveList list, Func<string, object> read)
        {
            var first = First(list, read);
            for (var i = first; i < list.Steps.Count; i++)
                if (!list.Steps[i].IsDone(read) && !skipped.Contains(list.Steps[i].Id)) return i;
            return first;
        }
    }
}
