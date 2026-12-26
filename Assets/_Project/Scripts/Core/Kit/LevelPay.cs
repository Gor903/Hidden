using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // What one level pays in one run; whether it was won before is fixed at the start, since only this run's own win can change it.
    public sealed class LevelPay
    {
        // Names in the save, so they never change.
        public const string UnseenId = "unseen";
        public const string HeartsId = "hearts";
        public const string FastId = "fast";

        readonly PlayerSave save;
        readonly LevelDef level;
        readonly int fullHearts;
        readonly bool wonBefore;

        // What a prisoner misses and this level hides, or null.
        internal string Thing { get; }
        internal StealDef Steal => save.Economy.steal;
        internal int Envelope => Share(save.Economy.rewards.envelope);

        public LevelPay(PlayerSave save, LevelDef level, int fullHearts)
        {
            this.save = save;
            this.level = level;
            this.fullHearts = fullHearts;
            wonBefore = save.HasWon(level.id);
            if (save.Help.HiddenIn(level.id)) Thing = save.Help.Thing;
        }

        // The envelope and stealing pay less in a level already won; halves round up.
        internal int Share(int amount) =>
            wonBefore ? (int)Math.Round((double)amount * save.Economy.rewards.wonLevelShare, MidpointRounding.AwayFromZero) : amount;

        // Pays and saves at once; the run calls it a single time, at the moment it is won.
        internal LevelReward Collect(Run run)
        {
            RewardsDef pay = save.Economy.rewards;
            Loot loot = run.Loot;
            var lines = new List<RewardLine>();
            var once = new List<string>();
            Once(!run.Noticed, UnseenId, new RewardLine(RewardKind.Unseen, pay.unseen), lines, once);
            Once(run.Lives >= fullHearts, HeartsId, new RewardLine(RewardKind.Hearts, pay.hearts, fullHearts), lines, once);
            Once(level.fastSeconds > 0f && run.PlayedSeconds <= level.fastSeconds, FastId, new RewardLine(RewardKind.Fast, pay.fast, level.fastSeconds), lines, once);
            if (loot.EnvelopeTaken) lines.Add(new RewardLine(RewardKind.Envelope, loot.EnvelopeWorth));
            if (loot.Thefts > 0) lines.Add(new RewardLine(RewardKind.Stolen, loot.Stolen, loot.Thefts));
            var reward = new LevelReward(lines);
            save.Win(level.id, reward.Total, once, loot.ThingTaken);
            return reward;
        }

        // The rewards of a level that are still to be had, with what each pays and asks for.
        public static List<RewardLine> StillOpen(PlayerSave save, LevelDef level, int fullHearts)
        {
            RewardsDef pay = save.Economy.rewards;
            var open = new List<RewardLine>();
            if (!save.WasPaid(level.id, UnseenId)) open.Add(new RewardLine(RewardKind.Unseen, pay.unseen));
            if (!save.WasPaid(level.id, HeartsId)) open.Add(new RewardLine(RewardKind.Hearts, pay.hearts, fullHearts));
            if (level.fastSeconds > 0f && !save.WasPaid(level.id, FastId)) open.Add(new RewardLine(RewardKind.Fast, pay.fast, level.fastSeconds));
            return open;
        }

        void Once(bool earned, string id, RewardLine line, List<RewardLine> lines, List<string> once)
        {
            if (!earned || save.WasPaid(level.id, id)) return;
            lines.Add(line);
            once.Add(id);
        }
    }
}
