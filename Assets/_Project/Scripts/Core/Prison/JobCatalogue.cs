using System.Collections.Generic;
using System.Linq;

namespace Hidden.Core
{
    // Every job, in the order the list shows them.
    public static class JobCatalogue
    {
        public const string Laundry = "laundry";
        public const string Dishes = "dishes";
        public const string Workshop = "workshop";
        public const string Cooking = "cooking";
        public const string MailRoom = "mail_room";
        public const string Library = "library";
        public const string Garden = "garden";
        public const string Cleaning = "cleaning";

        static readonly JobDef[] Defs =
        {
            new JobDef(Laundry, Strings.Key.JobLaundry, Strings.Key.JobLaundryInfo, ready: true),
            new JobDef(Dishes, Strings.Key.JobDishes, Strings.Key.JobDishesInfo, ready: true),
            new JobDef(Workshop, Strings.Key.JobWorkshop, Strings.Key.JobWorkshopInfo, ready: true),
            new JobDef(Cooking, Strings.Key.JobCooking, Strings.Key.JobCookingInfo, ready: true),
            new JobDef(MailRoom, Strings.Key.JobMailRoom, Strings.Key.JobMailRoomInfo, ready: true),
            new JobDef(Library, Strings.Key.JobLibrary, Strings.Key.JobLibraryInfo, ready: true),
            new JobDef(Garden, Strings.Key.JobGarden, Strings.Key.JobGardenInfo, ready: true),
            new JobDef(Cleaning, Strings.Key.JobCleaning, Strings.Key.JobCleaningInfo, ready: true),
        };

        // The jobs a prisoner's letter can lead to.
        static readonly string[] ReadyIds = Defs.Where(def => def.Ready).Select(def => def.Id).ToArray();

        public static IReadOnlyList<JobDef> All => Defs;
        public static IReadOnlyList<string> Ready => ReadyIds;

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
