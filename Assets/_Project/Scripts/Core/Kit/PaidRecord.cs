using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hidden.Core
{
    // Which purchases have already paid their money, so one the store tells of again pays nothing; its part of the save text reads "money_small:0123456789abcdef".
    public sealed class PaidRecord
    {
        const char EntrySeparator = ',';
        const char ProductEnd = ':';
        const int MaxIdLength = 64;
        const int MarkLength = 16;
        // Enough, because a store sells a product again only after its last purchase was finished, so an older mark can never come back.
        const int MostPerProduct = 4;
        const int MostInAll = 48;
        const ulong FnvStart = 14695981039346656037UL;
        const ulong FnvPrime = 1099511628211UL;

        // Oldest first, each as it stands in the save.
        readonly List<string> products = new List<string>();
        readonly List<string> marks = new List<string>();

        // False when that purchase is known; what it could not remember it refuses, since paying it would mean paying it again.
        public bool Add(string product, string token)
        {
            if (!CanHold(product)) throw new ArgumentException("Not a product that can be remembered: '" + product + "'.", nameof(product));
            if (string.IsNullOrEmpty(token)) throw new ArgumentException("A purchase needs a token.", nameof(token));
            return Remember(product, Mark(token));
        }

        public string Save()
        {
            var entries = new string[marks.Count];
            for (int i = 0; i < entries.Length; i++) entries[i] = products[i] + ProductEnd + marks[i];
            return string.Join(EntrySeparator.ToString(), entries);
        }

        // Never throws; an entry it cannot read is dropped.
        public static PaidRecord Load(string text)
        {
            var record = new PaidRecord();
            foreach (string entry in (text ?? "").Split(EntrySeparator))
            {
                string[] words = entry.Split(ProductEnd);
                if (words.Length == 2 && CanHold(words[0]) && IsMark(words[1])) record.Remember(words[0], words[1]);
            }
            return record;
        }

        public static bool CanHold(string product) => LevelRecord.CanHold(product) && product.Length <= MaxIdLength;

        bool Remember(string product, string mark)
        {
            if (marks.Contains(mark)) return false;
            products.Add(product);
            marks.Add(mark);
            if (products.FindAll(p => p == product).Count > MostPerProduct) Forget(products.IndexOf(product));
            if (marks.Count > MostInAll) Forget(0);
            return true;
        }

        void Forget(int at)
        {
            products.RemoveAt(at);
            marks.RemoveAt(at);
        }

        // A hash (64-bit FNV-1a), because a real token is long and may hold the save's separators.
        static string Mark(string token)
        {
            ulong hash = FnvStart;
            foreach (byte b in Encoding.UTF8.GetBytes(token)) hash = unchecked((hash ^ b) * FnvPrime);
            return hash.ToString("x16", CultureInfo.InvariantCulture);
        }

        static bool IsMark(string text)
        {
            if (text.Length != MarkLength) return false;
            foreach (char c in text)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return false;
            return true;
        }
    }
}
