using System;

namespace Hidden.Core
{
    // How much there is to do in each job but the laundry.
    [Serializable]
    public class JobsConfig
    {
        public MailConfig mail = new MailConfig();
        public CookingConfig cooking = new CookingConfig();
        public DishesConfig dishes = new DishesConfig();
        public CleaningConfig cleaning = new CleaningConfig();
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

    // Radii are the concept's pixels; the passes are strokes straight across a spot.
    [Serializable]
    public class DishesConfig
    {
        public int plates = 6;
        public int spots = 4;
        public float spotMin = 45f;
        public float spotMax = 60f;
        public float reach = 80f;
        public float passes = 4f;
        public float seconds = 35f;
    }

    [Serializable]
    public class CleaningConfig
    {
        public int spots = 12;
        public float spotMin = 50f;
        public float spotMax = 80f;
        public float reach = 80f;
        public float passes = 8f;
    }
}
