using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The one request the player has taken on; its part of the save text reads "who:nico,what:radio,where:level01,pay:40,found:0".
    public sealed class HelpRecord
    {
        const string WhoField = "who";
        const string ThingField = "what";
        const string LevelField = "where";
        const string PayField = "pay";
        const string FoundField = "found";

        // A text this build cannot read, written back until a new request takes its place.
        string unread;

        public bool Active { get; private set; }
        public int Room { get; private set; }
        public string Thing { get; private set; }
        public string Level { get; private set; }
        public int Pay { get; private set; }
        // He escaped with the thing and has it with him.
        public bool Found { get; private set; }

        // The thing lies in that level, waiting to be found.
        public bool HiddenIn(string level) => Active && !Found && Level == level;

        internal void Start(int room, Offer offer)
        {
            Active = true;
            Room = room;
            Thing = offer.Thing;
            Level = offer.Level;
            Pay = offer.Pay;
            Found = false;
            unread = null;
        }

        internal void Find() => Found = Active;

        internal void End() => Active = Found = false;

        // A level this build does not have would keep the thing for ever, so it lies in the newest level there is.
        internal void KeepIn(IReadOnlyList<string> levels)
        {
            if (!Active || levels.Count == 0) return;
            foreach (string level in levels)
                if (level == Level) return;
            Level = levels[levels.Count - 1];
        }

        public string Save() => !Active ? unread : SaveFields.Join(WhoField, Roster.Ids[Room], ThingField, Thing, LevelField, Level,
            PayField, SaveFields.Text(Pay), FoundField, SaveFields.Text(Found));

        // Never throws; damage can only make the pay smaller than the highest one.
        public static HelpRecord Load(string text, HelpDef economy)
        {
            var record = new HelpRecord();
            var fields = new SaveFields(text);
            if (fields.Word(WhoField, out string who) && Roster.TryRoom(who, out int room) && fields.Word(ThingField, out string thing) && ThingCatalogue.TryGet(thing, out _)
                && fields.Word(LevelField, out string level) && fields.Number(PayField, out int pay) && pay > 0 && fields.Flag(FoundField, out bool found))
            {
                record.Active = true;
                record.Room = room;
                record.Thing = thing;
                record.Level = level;
                record.Pay = Math.Min(pay, economy.max);
                record.Found = found;
            }
            else if (SaveFields.CanKeep(text)) record.unread = text;
            return record;
        }
    }
}
