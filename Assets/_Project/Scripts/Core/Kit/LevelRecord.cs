using System.Collections.Generic;

namespace Hidden.Core
{
    // Which levels were won, and which of their once-only rewards were paid; its part of the save text reads "level01.unseen.hearts,level02".
    public sealed class LevelRecord
    {
        const char LevelSeparator = ',';
        const char RewardSeparator = '.';
        // A damaged or hostile save stays small; real levels need about 30 characters each.
        const int MaxLength = 4096;

        // In the order they were won; names this build does not know stay, so a newer save is not lost.
        readonly List<string> levels = new List<string>();
        readonly List<List<string>> paid = new List<List<string>>();
        int length;

        public bool Won(string level) => levels.Contains(level);

        public bool Paid(string level, string reward)
        {
            int at = levels.IndexOf(level);
            return at >= 0 && paid[at].Contains(reward);
        }

        public void Win(string level)
        {
            if (Won(level) || !Fits(level)) return;
            levels.Add(level);
            paid.Add(new List<string>());
        }

        // Only a level already won can have been paid for.
        public void Pay(string level, string reward)
        {
            int at = levels.IndexOf(level);
            if (at >= 0 && !paid[at].Contains(reward) && Fits(reward)) paid[at].Add(reward);
        }

        public string Save()
        {
            var entries = new List<string>();
            for (int i = 0; i < levels.Count; i++)
                entries.Add(paid[i].Count == 0 ? levels[i] : levels[i] + RewardSeparator + string.Join(RewardSeparator.ToString(), paid[i]));
            return string.Join(LevelSeparator.ToString(), entries);
        }

        // Never throws; a level listed twice keeps everything paid in either place.
        public static LevelRecord Load(string text)
        {
            var record = new LevelRecord();
            foreach (string entry in (text ?? "").Split(LevelSeparator))
            {
                string[] words = entry.Split(RewardSeparator);
                record.Win(words[0]);
                for (int i = 1; i < words.Length; i++) record.Pay(words[0], words[i]);
            }
            return record;
        }

        // Anything else could be mistaken for a separator of the save text.
        public static bool CanHold(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            foreach (char c in word)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_')) return false;
            return true;
        }

        bool Fits(string word)
        {
            if (!CanHold(word) || length + word.Length + 1 > MaxLength) return false;
            length += word.Length + 1;
            return true;
        }
    }
}
