using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Guide.Core
{
    /// <summary>Keeps the reports of earlier sessions, which a fresh one would otherwise replace.</summary>
    public static class ReportHistory
    {
        /// <summary>
        /// Moves the report left by the last session into a "reports" folder beside it, named by
        /// when it ended, and deletes the oldest ones beyond the limit. Only files named like the
        /// report are ever deleted.
        /// </summary>
        public static void Keep(string path, int most)
        {
            if (!File.Exists(path)) return;
            var folder = Path.Combine(Path.GetDirectoryName(path), "reports");
            Directory.CreateDirectory(folder);
            var name = Path.GetFileNameWithoutExtension(path);
            var ended = File.GetLastWriteTime(path).ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
            var kept = Path.Combine(folder, name + "-" + ended + ".log");
            for (var again = 2; File.Exists(kept); again++)
                kept = Path.Combine(folder, name + "-" + ended + "-" + again + ".log");
            File.Move(path, kept);

            // The date in the name sorts them by age.
            foreach (var old in Directory.GetFiles(folder, name + "-*.log")
                .OrderByDescending(Path.GetFileNameWithoutExtension, StringComparer.Ordinal).Skip(most))
                File.Delete(old);
        }
    }
}
