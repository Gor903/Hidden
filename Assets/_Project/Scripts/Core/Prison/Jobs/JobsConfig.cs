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
        public WorkshopConfig workshop = new WorkshopConfig();
        public LibraryConfig library = new LibraryConfig();
        public GardenConfig garden = new GardenConfig();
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

    [Serializable]
    public class WorkshopConfig
    {
        public int plates = 12;
    }

    [Serializable]
    public class LibraryConfig
    {
        public int shelves = 2;
        public int booksPerShelf = 6;
    }

    // The first plant dries after so many seconds, each other one a step later.
    [Serializable]
    public class GardenConfig
    {
        public int plants = 9;
        public float firstSeconds = 6f;
        public float stepSeconds = 3f;
        public float waterSeconds = 1.6f;
    }
}
