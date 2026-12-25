using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // The last gift's day and which of the seven comes next; its part of the save text reads "day:12,next:3".
    public sealed class GiftRecord
    {
        // The screen has seven cards, and the seventh gift is the big one.
        public const int Round = 7;

        const string DayWord = "day";
        const string NextWord = "next";
        const char EntrySeparator = ',';
        const char ValueSeparator = ':';
        const int MaxLength = 256;
        const int NoDay = -1;

        int day = NoDay;
        int next;

        public GiftState StateOn(int? today) => !today.HasValue ? GiftState.NoDay : today.Value > day ? GiftState.Ready : GiftState.Taken;

        // The gift to talk about, from 0: the one just taken for the rest of its day, otherwise the coming one.
        public int IndexOn(int? today) => StateOn(today) == GiftState.Taken ? (next + Round - 1) % Round : next;

        // False when that day has had its gift.
        public bool Take(int today)
        {
            if (StateOn(today) != GiftState.Ready) return false;
            day = today;
            next = (next + 1) % Round;
            return true;
        }

        public string Save()
        {
            var entries = new List<string>();
            if (day != NoDay) entries.Add(DayWord + ValueSeparator + day.ToString(CultureInfo.InvariantCulture));
            if (next > 0) entries.Add(NextWord + ValueSeparator + next.ToString(CultureInfo.InvariantCulture));
            return string.Join(EntrySeparator.ToString(), entries);
        }

        // Never throws; a day listed twice keeps the later one, so damage never earns a second gift.
        public static GiftRecord Load(string text)
        {
            var record = new GiftRecord();
            if (text == null) return record;
            if (text.Length > MaxLength) text = text.Substring(0, MaxLength);
            foreach (string entry in text.Split(EntrySeparator))
            {
                string[] words = entry.Split(ValueSeparator);
                if (words.Length != 2 || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number)) continue;
                if (words[0] == DayWord) record.day = Math.Max(record.day, number);
                else if (words[0] == NextWord) record.next = number % Round;
            }
            return record;
        }
    }
}
