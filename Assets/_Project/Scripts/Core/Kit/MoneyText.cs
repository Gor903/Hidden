using System.Globalization;

namespace Hidden.Core
{
    // Game money as it is shown: a whole number with commas, the bill beside it is a picture.
    public static class MoneyText
    {
        public static string Gain(int amount) => "+" + Of(amount);

        public static string Loss(int amount) => "−" + Of(amount);

        // A count or seconds, with a fraction only when there is one.
        public static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        public static string Of(int amount) => amount.ToString("#,0", CultureInfo.InvariantCulture);
    }
}
