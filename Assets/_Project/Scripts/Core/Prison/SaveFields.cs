using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // Reads a part of the save that only makes sense whole, such as "who:nico,pay:40"; a missing, broken or contradicting field makes all of it unreadable.
    sealed class SaveFields
    {
        // A damaged or hostile save stays small; a real part needs about 60 characters.
        const int MaxLength = 256;
        const char FieldSeparator = ',';
        const char NameEnd = ':';

        readonly Dictionary<string, string> fields = new Dictionary<string, string>();
        bool broken;

        public static bool CanKeep(string text) => !string.IsNullOrEmpty(text) && text.Length <= MaxLength;

        public SaveFields(string text)
        {
            if (!CanKeep(text))
            {
                broken = true;
                return;
            }
            foreach (string field in text.Split(FieldSeparator))
            {
                string[] words = field.Split(NameEnd);
                if (words.Length != 2 || fields.TryGetValue(words[0], out string before) && before != words[1]) broken = true;
                else fields[words[0]] = words[1];
            }
        }

        public bool Word(string name, out string value)
        {
            value = null;
            return !broken && fields.TryGetValue(name, out value) && LevelRecord.CanHold(value);
        }

        public bool Number(string name, out int value)
        {
            value = 0;
            return Word(name, out string text) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        public bool Flag(string name, out bool value)
        {
            bool read = Number(name, out int number) && number <= 1;
            value = number == 1;
            return read;
        }

        public static string Join(params string[] namesAndValues)
        {
            var parts = new string[namesAndValues.Length / 2];
            for (int i = 0; i < parts.Length; i++) parts[i] = namesAndValues[2 * i] + NameEnd + namesAndValues[2 * i + 1];
            return string.Join(FieldSeparator.ToString(), parts);
        }

        public static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

        public static string Text(bool flag) => flag ? "1" : "0";
    }
}
