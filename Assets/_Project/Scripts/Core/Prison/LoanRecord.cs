using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The one loan that is out, "who:slick,lent:50,back:75,left:2,pays:0" in the save, and whose last loan was a lie, "slick,nico".
    public sealed class LoanRecord
    {
        const string WhoField = "who";
        const string LentField = "lent";
        const string BackField = "back";
        const string LeftField = "left";
        const string PaysField = "pays";
        const char LiarSeparator = ',';
        const int MaxLiarsLength = 256;

        // Names this build does not know stay, so a newer save is not lost.
        readonly List<string> liars = new List<string>();
        // A text this build cannot read, written back until a new loan takes its place.
        string unread;
        bool willPay;

        public bool Active { get; private set; }
        public int Room { get; private set; }
        public int Lent { get; private set; }
        public int Back { get; private set; }
        // Finished levels and jobs still to come before it is due.
        public int Left { get; private set; }
        public bool Due => Active && Left == 0;

        public bool LiedLast(int room) => liars.Contains(Roster.Ids[room]);

        internal void Start(int room, int lent, int back, int finishes, bool pays)
        {
            Active = true;
            Room = room;
            Lent = lent;
            Back = back;
            Left = finishes;
            willPay = pays;
            unread = null;
        }

        internal void CountDown()
        {
            if (Active && Left > 0) Left--;
        }

        internal LoanEnd End()
        {
            Active = false;
            string id = Roster.Ids[Room];
            liars.Remove(id);
            if (!willPay) liars.Add(id);
            return new LoanEnd(Room, willPay, willPay ? Back : Lent);
        }

        public string Save() => !Active ? unread : SaveFields.Join(WhoField, Roster.Ids[Room], LentField, SaveFields.Text(Lent), BackField, SaveFields.Text(Back),
            LeftField, SaveFields.Text(Left), PaysField, SaveFields.Text(willPay));

        public string SaveLiars() => string.Join(LiarSeparator.ToString(), liars);

        // Never throws; a damaged amount never pays more than the largest honest loan would.
        public static LoanRecord Load(string text, string liars, LoanDef economy)
        {
            var record = new LoanRecord();
            var fields = new SaveFields(text);
            if (fields.Word(WhoField, out string who) && Roster.TryRoom(who, out int room) && fields.Number(LentField, out int lent) && lent > 0
                && fields.Number(BackField, out int back) && back > 0 && fields.Number(LeftField, out int left) && fields.Flag(PaysField, out bool pays))
            {
                record.Active = true;
                record.Room = room;
                record.Lent = Math.Min(lent, economy.Largest);
                record.Back = Math.Min(back, LoanDef.Back(record.Lent, economy.HighestPercent));
                record.Left = Math.Min(left, economy.finishes);
                record.willPay = pays;
            }
            else if (SaveFields.CanKeep(text)) record.unread = text;

            if (liars == null || liars.Length > MaxLiarsLength) return record;
            foreach (string id in liars.Split(LiarSeparator))
                if (LevelRecord.CanHold(id) && !record.liars.Contains(id)) record.liars.Add(id);
            return record;
        }
    }
}
