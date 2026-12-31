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

    /// <summary>Settled once the save has this many of these, whichever they are.</summary>
    public sealed class Tally
    {
        public List<string> Of;
        public int AtLeast;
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

        /// <summary>Save field that must be set before this step, or any after it, is asked.</summary>
        public string OnlyWhen;

        public Tally Enough;

        public bool IsOpen(Func<string, object> read) => OnlyWhen == null || true.Equals(read(OnlyWhen));

        /// <summary>Nothing left to ask: done, enough others done, or the story went past it.</summary>
        public bool IsDone(Func<string, object> read) =>
            IsMet(read) || PassedBy != null && true.Equals(read(PassedBy))
            || Enough?.Of != null && Enough.Of.Count(field => true.Equals(read(field))) >= Enough.AtLeast;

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

    /// <summary>
    /// Something worth doing right before a fight, though nothing demands it: a place that
    /// leaves the respawn point close by, for one. Its steps end once the last one is done.
    /// </summary>
    public sealed class Detour
    {
        /// <summary>The event of the map it goes before.</summary>
        public string Before;

        /// <summary>Area that has to be open already: this is no reason to open a way.</summary>
        public string Door;

        public List<Step> Steps;

        /// <summary>
        /// The first step not done; null when over, or when the save does not say. Nothing
        /// depends on a detour, so in doubt there is none.
        /// </summary>
        public Step Current(Func<string, object> read) =>
            false.Equals(read(Steps[Steps.Count - 1].Done.Field)) ? Steps.First(step => !step.IsMet(read)) : null;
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
            ["act3"] = "blackThreadWorld",
            ["melodyArchitect"] = "HasMelodyArchitect",
            ["melodyConductor"] = "HasMelodyConductor",
            ["melodyVaultkeeper"] = "HasMelodyLibrarian",
            ["elegy"] = "hasNeedolinMemoryPowerup",
            ["heartFlower"] = "CollectedHeartFlower",
            ["heartHunter"] = "CollectedHeartHunter",
            ["heartCoral"] = "CollectedHeartCoral",
            ["heartClover"] = "CollectedHeartClover",
            // Inferred from the game's files, not yet seen in play: the Everbloom
            // comes with the Red Memory.
            ["everbloom"] = "CompletedRedMemory",
            ["event:mapper/reviewed:everbloom-ritual"] = "CompletedRedMemory",
            // Ballow's key to the Diving Bell, as the map's own event for it.
            ["event:mapper/e8d8f7a6-b18b-4e25-9b2a-db6f51820926"] = "BallowGivenKey"
        };

        private sealed class Data
        {
#pragma warning disable CS0649 // filled by the JSON deserializer
            public List<Step> Steps;
            public List<Detour> Detours;
#pragma warning restore CS0649
        }

        public IReadOnlyList<Step> Steps { get; }

        public IReadOnlyList<Detour> Detours { get; }

        private ObjectiveList(List<Step> steps, List<Detour> detours)
        {
            Steps = steps;
            Detours = detours;
        }

        public static ObjectiveList Load(string json)
        {
            Data data;
            try { data = JsonConvert.DeserializeObject<Data>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            if (data?.Steps == null || data.Steps.Count == 0) throw new FormatException("No steps.");
            var detours = data.Detours ?? new List<Detour>();
            if (detours.Any(detour => detour?.Before == null || detour.Door == null || detour.Steps == null || detour.Steps.Count == 0))
                throw new FormatException("Incomplete detour.");
            var all = data.Steps.Concat(detours.SelectMany(detour => detour.Steps)).ToList();
            var broken = all.FirstOrDefault(step =>
                step == null || step.What == null || step.Node == null || step.Done?.Field == null || step.Done.Value == null && step.Done.AtLeast == null);
            if (broken != null || all.Contains(null))
                throw new FormatException("Incomplete step: " + broken?.Id);
            return new ObjectiveList(data.Steps, detours);
        }

        /// <summary>First unfinished step moved by the offset; null past the end.</summary>
        public Step Current(Func<string, object> read, int offset)
        {
            var index = 0;
            while (index < Steps.Count && Steps[index].IsDone(read)) index++;
            index = Math.Max(0, index + offset);
            return index < Steps.Count && Steps[index].IsOpen(read) ? Steps[index] : null;
        }

        public ISet<string> Abilities(Func<string, object> read)
        {
            var have = new HashSet<string>(AbilityFields.Where(pair => true.Equals(read(pair.Value))).Select(pair => pair.Key));
            foreach (var step in Steps.Where(step => step.Grants != null && step.IsMet(read)))
                have.UnionWith(step.Grants);
            var silkHearts = read("silkRegenMax") is object count ? Convert.ToDouble(count) : 0;
            for (var heart = 1; heart <= silkHearts; heart++)
                have.Add("count:progressive-silkheart:" + heart);
            return have;
        }
    }
}
