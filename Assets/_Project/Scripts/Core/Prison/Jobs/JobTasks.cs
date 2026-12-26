using System;

namespace Hidden.Core
{
    // Makes a fresh run of a job from its id and a seed.
    public static class JobTasks
    {
        public static JobTask New(string job, PrisonConfig config, ulong seed)
        {
            switch (job)
            {
                case JobCatalogue.Laundry: return new LaundrySort(config.laundryEach, seed);
                case JobCatalogue.MailRoom: return new MailSort(config.jobs.mail, seed);
                case JobCatalogue.Cooking: return new SoupCooking(config.jobs.cooking, seed);
                case JobCatalogue.Dishes: return new DishWash(config.jobs.dishes, seed);
                case JobCatalogue.Cleaning: return new FloorMop(config.jobs.cleaning, seed);
                default: throw new ArgumentOutOfRangeException(nameof(job), job, "No game for this job.");
            }
        }
    }
}
