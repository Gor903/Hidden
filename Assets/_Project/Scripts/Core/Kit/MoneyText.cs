using System.Globalization;

namespace Hidden.Core
{
    // Game money as it is shown: a whole number with commas, the bill beside it is a picture.
    public static class MoneyText
    {
        public static string Of(int amount) => amount.ToString("#,0", CultureInfo.InvariantCulture);
    }
}
