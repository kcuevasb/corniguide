using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Guide.Plugin
{
    /// <summary>
    /// A read-only look at parts of the save the guide does not understand yet, written
    /// to the play report so the next version can be built on what the game really holds.
    /// </summary>
    internal static class SaveDump
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MaxDepth = 4, MaxItems = 200;

        /// <summary>Every PlayerData field whose name matches, with its value.</summary>
        public static string Fields(object data, string pattern, int maxLength = 6000)
        {
            var match = new Regex(pattern, RegexOptions.IgnoreCase);
            var text = new StringBuilder();
            foreach (var field in data.GetType().GetFields(Members).OrderBy(f => f.Name))
            {
                if (!match.IsMatch(field.Name)) continue;
                text.Append(field.Name).Append(" = ");
                Write(text, Read(field, data), 0);
                text.Append("; ");
                if (text.Length > maxLength) break;
            }

            return text.Length > maxLength ? text.ToString(0, maxLength) + "..." : text.ToString();
        }

        /// <summary>
        /// Every place, in any structure of the save, whose text matches: finds where the game
        /// keeps something without knowing the field. Written as "Field: ...text around it...".
        /// </summary>
        public static string Entries(object data, string pattern, int maxLength = 9000)
        {
            var match = new Regex(".{0,90}(" + pattern + ").{0,160}", RegexOptions.IgnoreCase);
            var text = new StringBuilder();
            foreach (var field in data.GetType().GetFields(Members).OrderBy(f => f.Name))
            {
                var value = Read(field, data);
                if (value == null || value is string || value.GetType().IsPrimitive || value.GetType().IsEnum) continue;
                var dump = new StringBuilder();
                Write(dump, value, 0);
                var seen = 0;
                foreach (Match hit in match.Matches(dump.ToString()))
                {
                    if (seen++ >= 40 || text.Length > maxLength) break;
                    text.Append(field.Name).Append(": ").Append(hit.Value).Append(" | ");
                }
            }

            return text.Length > maxLength ? text.ToString(0, maxLength) + "..." : text.ToString();
        }

        private static object Read(FieldInfo field, object owner)
        {
            try { return field.GetValue(owner); }
            catch (Exception failure) { return "<" + failure.GetType().Name + ">"; }
        }

        private static void Write(StringBuilder text, object value, int depth)
        {
            if (text.Length > 20000) return;
            if (value == null) { text.Append("null"); return; }
            var type = value.GetType();
            if (value is string || type.IsPrimitive || type.IsEnum) { text.Append(value); return; }
            if (depth >= MaxDepth) { text.Append('<').Append(type.Name).Append('>'); return; }
            if (value is IEnumerable items)
            {
                text.Append('[');
                var count = 0;
                foreach (var item in items)
                {
                    if (count++ >= MaxItems) { text.Append(", ..."); break; }
                    if (count > 1) text.Append(", ");
                    Write(text, item, depth + 1);
                }

                text.Append(']');
                return;
            }

            text.Append(type.Name).Append('{');
            var first = true;
            foreach (var field in type.GetFields(Members))
            {
                if (field.IsStatic || field.Name.Contains("k__BackingField")) continue;
                if (!first) text.Append(", ");
                first = false;
                text.Append(field.Name).Append('=');
                Write(text, Read(field, value), depth + 1);
            }

            text.Append('}');
        }
    }
}
