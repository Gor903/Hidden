using System.Collections.Generic;

namespace Hidden.Core
{
    // In the order the end screen lists them.
    public enum RewardKind { Unseen, Hearts, Fast, Envelope, Stolen }

    // One thing a won level paid for; the count is the hearts, the seconds or the guards its words need.
    public readonly struct RewardLine
    {
        public readonly RewardKind Kind;
        public readonly int Amount;
        public readonly float Count;

        public RewardLine(RewardKind kind, int amount, float count = 0f)
        {
            Kind = kind;
            Amount = amount;
            Count = count;
        }

        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case RewardKind.Unseen: return Strings.Get(Strings.Key.RewardUnseen);
                    case RewardKind.Hearts: return Strings.Get(Strings.Key.RewardHearts, MoneyText.Number(Count));
                    case RewardKind.Fast: return Strings.Get(Strings.Key.RewardFast, MoneyText.Number(Count));
                    case RewardKind.Envelope: return Strings.Get(Strings.Key.RewardEnvelope);
                    default: return Count > 1f ? Strings.Get(Strings.Key.RewardStolenMany, MoneyText.Number(Count)) : Strings.Get(Strings.Key.RewardStolen);
                }
            }
        }
    }

    // Everything one won run paid; only what was really earned is listed.
    public sealed class LevelReward
    {
        public IReadOnlyList<RewardLine> Lines { get; }
        public int Total { get; }

        public LevelReward(IReadOnlyList<RewardLine> lines)
        {
            Lines = lines;
            foreach (RewardLine line in lines) Total += line.Amount;
        }
    }
}
