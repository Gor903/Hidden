using System.Collections.Generic;

namespace Hidden.Core
{
    // Every job, in the order the list shows them.
    public static class JobCatalogue
    {
        public const string Laundry = "laundry";

        static readonly JobDef[] Defs =
        {
            new JobDef(Laundry, Strings.Key.JobLaundry, Strings.Key.JobLaundryInfo, ready: true),
            new JobDef("dishes", Strings.Key.JobDishes, Strings.Key.JobDishesInfo),
            new JobDef("workshop", Strings.Key.JobWorkshop, Strings.Key.JobWorkshopInfo),
            new JobDef("cooking", Strings.Key.JobCooking, Strings.Key.JobCookingInfo),
            new JobDef("mail_room", Strings.Key.JobMailRoom, Strings.Key.JobMailRoomInfo),
            new JobDef("library", Strings.Key.JobLibrary, Strings.Key.JobLibraryInfo),
            new JobDef("garden", Strings.Key.JobGarden, Strings.Key.JobGardenInfo),
            new JobDef("cleaning", Strings.Key.JobCleaning, Strings.Key.JobCleaningInfo),
        };

        public static IReadOnlyList<JobDef> All => Defs;

        public static bool TryGet(string id, out JobDef def)
        {
            foreach (JobDef d in Defs)
            {
                if (d.Id != id) continue;
                def = d;
                return true;
            }
            def = null;
            return false;
        }
    }
}
