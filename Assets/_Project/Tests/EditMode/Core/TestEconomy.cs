using Hidden.Core;

namespace Hidden.Tests.Core
{
    // Numbers that differ from the shipped file on purpose, so a value copied into code fails a test.
    static class TestEconomy
    {
        public const int BottlePrice = 7;
        public const int ShockPrice = 11;

        public static EconomyDef Def() => new EconomyDef
        {
            maxMoney = 1000,
            maxOwned = 5,
            kindsPerLevel = 2,
            eachPerLevel = 2,
            gift = new[] { new GiftDef { id = "bottle", count = 1 } },
            dailyGift = new[] { 2, 3, 4, 5, 6, 7, 30 },
            items = new[]
            {
                new PriceDef { id = "bottle", price = BottlePrice }, new PriceDef { id = "smoke", price = 3 }, new PriceDef { id = "jammer", price = 5 },
                new PriceDef { id = "shock", price = ShockPrice }, new PriceDef { id = "knife", price = 13 }, new PriceDef { id = "gun", price = 17 },
            },
            bottle = new BottleDef { throwCells = 10f, hearCells = 5f, cellsPerSecond = 10f, minSeconds = 0.3f },
            smoke = new SmokeDef { throwCells = 2f, widthCells = 1.6f, seconds = 3f, cellsPerSecond = 5f, minSeconds = 0.3f },
            jammer = new JammerDef { seconds = 7f },
            shock = new ShockDef { rangeCells = 2.5f, seconds = 4f },
            knife = new KnifeDef { rangeCells = 0.8f, seconds = 9f },
            gun = new GunDef { rangeCells = 12f, hearCells = 30f },
            jobs = new[]
            {
                new PayDef { id = "laundry", pay = 3 }, new PayDef { id = "dishes", pay = 4 }, new PayDef { id = "workshop", pay = 6 }, new PayDef { id = "cooking", pay = 7 },
                new PayDef { id = "mail_room", pay = 8 }, new PayDef { id = "library", pay = 9 }, new PayDef { id = "garden", pay = 10 }, new PayDef { id = "cleaning", pay = 11 },
            },
            jobsAtFullPayPerDay = 2,
            laterJobShare = 0.25f,
            steal = new StealDef { rangeCells = 0.9f, min = 3, max = 9 },
            rewards = new RewardsDef { unseen = 4, hearts = 5, fast = 6, envelope = 10, wonLevelShare = 0.25f },
            help = new HelpDef { min = 12, max = 14 },
            loan = new LoanDef
            {
                amounts = new[] { 10, 30, 60 }, finishes = 3, oneBadShare = 0.5f, allBadShare = 0.5f,
                borrowers = new[]
                {
                    new BorrowerDef { id = "tom", percent = 20, paysShare = 0.9f }, new BorrowerDef { id = "nico", percent = 5, paysShare = 0.5f },
                    new BorrowerDef { id = "slick", percent = 40, paysShare = 0.2f },
                },
            },
            letters = new LettersDef { job = 1, help = 1, loan = 1 },
            packs = new[]
            {
                new PackDef { id = "money_small", money = 50, editorPrice = "$0.99" }, new PackDef { id = "money_medium", money = 80, editorPrice = "$2.99" },
                new PackDef { id = "money_large", money = 300, editorPrice = "$9.99" }, new PackDef { id = "money_huge", money = 600, editorPrice = "$19.99" },
            },
        };
    }
}
