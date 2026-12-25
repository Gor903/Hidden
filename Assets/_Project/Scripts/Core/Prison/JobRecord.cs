using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // How often each job was finished on the last known day; its part of the save text reads "day:12,laundry:2".
    public sealed class JobRecord
    {
        const string DayWord = "day";
        const char EntrySeparator = ',';
        const char CountSeparator = ':';
        // A damaged or hostile save stays small; real jobs need about 12 characters each.
        const int MaxLength = 2048;
        const int MaxCount = 9999;
        const int NoDay = -1;

        // Jobs this build does not know stay, so a newer save is not lost.
        readonly List<string> jobs = new List<string>();
        readonly List<int> counts = new List<int>();
        int day = NoDay;

        // How often the job was finished today; an unknown day, or one before the saved day, forgets nothing.
        public int Done(string job, int? today)
        {
            int at = jobs.IndexOf(job);
            return at < 0 || IsNewDay(today) ? 0 : counts[at];
        }

        public void Finish(string job, int? today)
        {
            if (IsNewDay(today))
            {
                jobs.Clear();
                counts.Clear();
                day = today.Value;
            }
            Set(job, Done(job, today) + 1);
        }

        bool IsNewDay(int? today) => today.HasValue && today.Value > day;

        void Set(string job, int count)
        {
            count = Math.Min(count, MaxCount);
            int at = jobs.IndexOf(job);
            if (at >= 0) counts[at] = count;
            else if (LevelRecord.CanHold(job))
            {
                jobs.Add(job);
                counts.Add(count);
            }
        }

        public string Save()
        {
            var entries = new List<string>();
            if (day != NoDay) entries.Add(DayWord + CountSeparator + Text(day));
            for (int i = 0; i < jobs.Count; i++) entries.Add(jobs[i] + CountSeparator + Text(counts[i]));
            return string.Join(EntrySeparator.ToString(), entries);
        }

        static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

        // Never throws; a job listed twice keeps the higher count, so damage never earns more full pays.
        public static JobRecord Load(string text)
        {
            var record = new JobRecord();
            if (text == null) return record;
            if (text.Length > MaxLength) text = text.Substring(0, MaxLength);
            foreach (string entry in text.Split(EntrySeparator))
            {
                string[] words = entry.Split(CountSeparator);
                if (words.Length != 2 || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number)) continue;
                if (words[0] == DayWord) record.day = Math.Max(record.day, number);
                else record.Set(words[0], Math.Max(number, record.CountOf(words[0])));
            }
            return record;
        }

        int CountOf(string job)
        {
            int at = jobs.IndexOf(job);
            return at < 0 ? 0 : counts[at];
        }
    }
}
