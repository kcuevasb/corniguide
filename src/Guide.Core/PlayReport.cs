using System.IO;

namespace Guide.Core
{
    /// <summary>
    /// The account of one session a player can send in: only what the guide itself saw and
    /// said, one line each.
    /// </summary>
    public sealed class PlayReport
    {
        private readonly TextWriter writer;
        private int left;
        private string last;

        public PlayReport(TextWriter writer, int maxLines)
        {
            this.writer = writer;
            left = maxLines;
        }

        public void Add(string line)
        {
            line = line.Replace("\r", "").Replace('\n', ' ');
            if (left < 0 || line == last) return;
            last = line;
            writer.WriteLine(left-- > 0 ? line : "(report full)");
        }
    }
}
