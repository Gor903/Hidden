using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // What the big button does for the selected item.
    public enum KitButton { Buy, TooDear, HaveMost, ComingSoon }

    // What the button above it does: which kinds go into the level.
    public enum KitChoice { Hidden, Take, Leave, NoRoom }

    // All rules of the kit screen; the screen only draws this.
    public sealed class KitModel
    {
        readonly PlayerSave save;

        public KitItemDef Selected { get; private set; } = KitCatalogue.All[0];
        public int Money => save.Money;
        public int KindsPerLevel => save.Economy.kindsPerLevel;

        public event Action Changed;

        public KitModel(PlayerSave save)
        {
            this.save = save;
            save.Changed += RaiseChanged;
        }

        public KitButton Button
        {
            get
            {
                if (!Selected.Ready) return KitButton.ComingSoon;
                if (save.CanBuy(Selected.Item)) return KitButton.Buy;
                return Owned(Selected.Item) >= save.Economy.maxOwned ? KitButton.HaveMost : KitButton.TooDear;
            }
        }

        public KitChoice Choice
        {
            get
            {
                if (!Selected.Ready || Owned(Selected.Item) == 0) return KitChoice.Hidden;
                if (save.Takes(Selected.Item)) return KitChoice.Leave;
                return save.HasRoom ? KitChoice.Take : KitChoice.NoRoom;
            }
        }

        public int Price(KitItem item) => save.Economy.Price(item);

        public int Owned(KitItem item) => save.Owned(item);

        // How many of them the next level starts with.
        public int Taking(KitItem item) => save.Takes(item) ? Math.Min(Owned(item), save.Economy.eachPerLevel) : 0;

        public string Info => Strings.Get(Selected.InfoKey, Number(SecondsOf(Selected.Item)));

        public IReadOnlyList<string> Chips
        {
            get
            {
                var chips = new List<string> { Strings.Get(ReachOf(Selected.Item)) };
                chips.Add(Strings.Get(Selected.Item == KitItem.Bottle || Selected.Item == KitItem.Gun ? Strings.Key.ChipLoud : Strings.Key.ChipQuiet));
                float seconds = SecondsOf(Selected.Item);
                if (seconds > 0f) chips.Add(Strings.Get(Strings.Key.ChipSeconds, Number(seconds)));
                return chips;
            }
        }

        public void Tap(KitItem item)
        {
            Selected = KitCatalogue.Of(item);
            RaiseChanged();
        }

        public void Press()
        {
            if (Button == KitButton.Buy) save.Buy(Selected.Item);
        }

        public void PressChoice()
        {
            if (Choice == KitChoice.Take) save.Take(Selected.Item);
            else if (Choice == KitChoice.Leave) save.Leave(Selected.Item);
        }

        // Zero for an item that lasts no time.
        float SecondsOf(KitItem item)
        {
            switch (item)
            {
                case KitItem.Smoke: return save.Economy.smoke.seconds;
                case KitItem.Jammer: return save.Economy.jammer.seconds;
                case KitItem.Shock: return save.Economy.shock.seconds;
                case KitItem.Knife: return save.Economy.knife.seconds;
                default: return 0f;
            }
        }

        static string ReachOf(KitItem item)
        {
            switch (item)
            {
                case KitItem.Bottle: return Strings.Key.ChipFar;
                case KitItem.Smoke: return Strings.Key.ChipShort;
                case KitItem.Jammer: return Strings.Key.ChipLevel;
                case KitItem.Shock: return Strings.Key.ChipClose;
                case KitItem.Knife: return Strings.Key.ChipBehind;
                default: return Strings.Key.ChipLine;
            }
        }

        static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        void RaiseChanged() => Changed?.Invoke();
    }
}
