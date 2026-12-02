namespace Guide.Core
{
    /// <summary>Where the parts of a panel go, so its height and its drawing cannot disagree.</summary>
    public static class PanelLayout
    {
        /// <summary>
        /// Stacks parts downwards, keeping <paramref name="edge"/> free at both ends and
        /// <paramref name="gap"/> between parts. A part with no height takes no gap.
        /// </summary>
        public static (double[] Tops, double Height) Stack(double edge, double gap, params double[] heights)
        {
            var tops = new double[heights.Length];
            var y = edge;
            var placed = false;
            for (var i = 0; i < heights.Length; i++)
            {
                if (heights[i] > 0 && placed) y += gap;
                tops[i] = y;
                y += heights[i];
                placed |= heights[i] > 0;
            }

            return (tops, y + edge);
        }
    }
}
