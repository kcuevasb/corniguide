using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Guide.Core
{
    public sealed class DoneCondition
    {
        public string Field;

        [JsonProperty("equals")]
        public object Value;

        /// <summary>For counts and flags: done from this number up.</summary>
        public double? AtLeast;
    }

    public sealed class Translation
    {
        public string What;
        public string Where;
    }

    public sealed class Step
    {
        public string Id;
        public string What;
        public string Where;

        /// <summary>What and Where above are Spanish; these are the other languages.</summary>
        public Translation En, Zh;

        public string WhatIn(Texts texts) => In(texts)?.What ?? What;

        public string WhereIn(Texts texts) => In(texts)?.Where ?? Where;

        private Translation In(Texts texts) => texts.Code == "en" ? En : texts.Code == "zh" ? Zh : null;

        public string Node;
        public DoneCondition Done;
        public List<string> Grants;

        /// <summary>What the task is: boss, bell or ability. Picks the emblem.</summary>
        public string Kind;

        /// <summary>Save field that says the story went on without this step.</summary>
        public string PassedBy;

        /// <summary>Nothing left to ask: done, or the story already went past it.</summary>
        public bool IsDone(Func<string, object> read) =>
            IsMet(read) || PassedBy != null && true.Equals(read(PassedBy));

        /// <summary>The player did this step.</summary>
        public bool IsMet(Func<string, object> read)
        {
            var value = read(Done.Field);
            if (value == null) return false;
            if (Done.AtLeast.HasValue) return Convert.ToDouble(value) >= Done.AtLeast.Value;
            // JSON numbers arrive as long and the game stores int.
            return value is bool || value is string
                ? value.Equals(Done.Value)
                : Convert.ToDouble(value) == Convert.ToDouble(Done.Value);
        }
    }

    public sealed class ObjectiveList
    {
        /// <summary>Save fields that give each ability, or open each act, the graph asks for.</summary>
        private static readonly Dictionary<string, string> AbilityFields = new Dictionary<string, string>
        {
            ["dash"] = "hasDash",
            ["cloak"] = "hasBrolly",
            ["clingGrip"] = "hasWalljump",
            ["doubleJump"] = "hasDoubleJump",
            ["harpoon"] = "hasHarpoonDash",
            ["silkSoar"] = "hasSuperJump",
            ["needolin"] = "hasNeedolin",
            ["silkSpear"] = "hasNeedleThrow",
            ["act2"] = "act2Started",
            ["melodyArchitect"] = "HasMelodyArchitect",
            ["melodyConductor"] = "HasMelodyConductor",
            ["melodyVaultkeeper"] = "HasMelodyLibrarian"
        };

        private sealed class Data
        {
#pragma warning disable CS0649 // filled by the JSON deserializer
            public List<Step> Steps;
#pragma warning restore CS0649
        }

        public IReadOnlyList<Step> Steps { get; }

        private ObjectiveList(List<Step> steps) => Steps = steps;

        public static ObjectiveList Load(string json)
        {
            Data data;
            try { data = JsonConvert.DeserializeObject<Data>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            if (data?.Steps == null || data.Steps.Count == 0) throw new FormatException("No steps.");
            var broken = data.Steps.FirstOrDefault(step =>
                step == null || step.What == null || step.Node == null || step.Done?.Field == null || step.Done.Value == null && step.Done.AtLeast == null);
            if (broken != null || data.Steps.Contains(null))
                throw new FormatException("Incomplete step: " + broken?.Id);
            return new ObjectiveList(data.Steps);
        }

        /// <summary>First unfinished step moved by the offset; null past the end.</summary>
        public Step Current(Func<string, object> read, int offset)
        {
            var index = 0;
            while (index < Steps.Count && Steps[index].IsDone(read)) index++;
            index = Math.Max(0, index + offset);
            return index < Steps.Count ? Steps[index] : null;
        }

        public ISet<string> Abilities(Func<string, object> read)
        {
            var have = new HashSet<string>(AbilityFields.Where(pair => true.Equals(read(pair.Value))).Select(pair => pair.Key));
            foreach (var step in Steps.Where(step => step.Grants != null && step.IsMet(read)))
                have.UnionWith(step.Grants);
            return have;
        }
    }
}
