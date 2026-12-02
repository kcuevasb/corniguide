using System;
using System.Collections.Generic;

namespace Guide.Core
{
    /// <summary>
    /// A hanging thread as a chain of points, in screen axes (y grows downwards). The first
    /// point follows the anchor; the rest fall, drag and keep their spacing.
    /// </summary>
    public sealed class SilkChain
    {
        private const double Gravity = 900;
        private const double Damping = 0.94;
        private const double LongestStep = 1.0 / 30;
        private const int Passes = 12;

        private readonly double segment;
        private readonly (double X, double Y)[] points;
        private readonly (double X, double Y)[] previous;
        private bool started;

        public SilkChain(int count, double segment)
        {
            this.segment = segment;
            points = new (double, double)[count];
            previous = new (double, double)[count];
        }

        public IReadOnlyList<(double X, double Y)> Points => points;

        public double Segment => segment;

        public void Step(double anchorX, double anchorY, double windX, double windY, double dt)
        {
            // A new screen or a jump longer than the thread: hang it straight again.
            if (!started || Math.Abs(anchorX - points[0].X) + Math.Abs(anchorY - points[0].Y) > segment * points.Length)
                Hang(anchorX, anchorY);

            dt = Math.Min(Math.Max(dt, 0), LongestStep);
            points[0] = (anchorX, anchorY);
            for (var i = 1; i < points.Length; i++)
            {
                var (x, y) = points[i];
                var vx = (x - previous[i].X) * Damping;
                var vy = (y - previous[i].Y) * Damping;
                previous[i] = (x, y);
                points[i] = (x + vx + windX * dt * dt, y + vy + (Gravity + windY) * dt * dt);
            }

            for (var pass = 0; pass < Passes; pass++)
                for (var i = 1; i < points.Length; i++) Hold(i);

            // One last pass from the anchor out, so no segment stays stretched.
            for (var i = 1; i < points.Length; i++) Follow(i);
        }

        private void Hang(double x, double y)
        {
            for (var i = 0; i < points.Length; i++) points[i] = previous[i] = (x, y + i * segment);
            started = true;
        }

        private void Hold(int i)
        {
            if (i == 1)
            {
                Follow(i);
                return;
            }

            var (ax, ay) = points[i - 1];
            var (bx, by) = points[i];
            var distance = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            if (distance <= 0) return;
            var half = (distance - segment) / distance / 2;
            points[i - 1] = (ax + (bx - ax) * half, ay + (by - ay) * half);
            points[i] = (bx - (bx - ax) * half, by - (by - ay) * half);
        }

        /// <summary>Pulls a point to one segment from the one before it.</summary>
        private void Follow(int i)
        {
            var (ax, ay) = points[i - 1];
            var (bx, by) = points[i];
            var distance = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            points[i] = distance <= 0
                ? (ax, ay + segment)
                : (ax + (bx - ax) * segment / distance, ay + (by - ay) * segment / distance);
        }
    }
}
