using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Guide.Plugin
{
    internal static class ExitLocator
    {
        public static List<TransitionPoint> All() =>
            Object.FindObjectsByType<TransitionPoint>(FindObjectsSortMode.None)
                .Where(point => !string.IsNullOrEmpty(point.targetScene))
                .OrderBy(point => point.name)
                .ToList();

        /// <summary>Exit leading to a scene; the one nearest to the hint when several do.</summary>
        public static bool TryFind(string targetScene, Vector2? hint, out Vector2 position)
        {
            var matches = All().Where(point => point.targetScene == targetScene)
                .Select(point => (Vector2)point.transform.position);
            if (hint.HasValue)
                matches = matches.OrderBy(candidate => (candidate - hint.Value).sqrMagnitude);
            var found = matches.Take(1).ToList();
            position = found.Count > 0 ? found[0] : default;
            return found.Count > 0;
        }
    }
}
