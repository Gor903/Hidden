using System;

namespace Hidden.Core
{
    // How much there is to do in each job but the laundry.
    [Serializable]
    public class JobsConfig
    {
        public MailConfig mail = new MailConfig();
        public CookingConfig cooking = new CookingConfig();
    }

    [Serializable]
    public class MailConfig
    {
        public int letters = 12;
    }

    [Serializable]
    public class CookingConfig
    {
        public int recipes = 3;
        public int steps = 4;
    }
}
