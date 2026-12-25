using Hidden.Core;

namespace Hidden.Tests.Core
{
    // A two-lane yard with a guard to rob beside the way out, and a dead-end nook where a second guard shoots whoever walks in.
    static class LootYard
    {
        public const float Dt = 0.02f;
        public const string LevelId = "level01";

        public static readonly StealthConfig Config = new StealthConfig();
        public static readonly Vec2 NookEnd = new Vec2(7.5f, 4.5f);
        public static readonly Vec2 ExitSpot = new Vec2(12.5f, 1.5f);

        static readonly string[] Map =
        {
            "##############",
            "#######......#",
            "#######.######",
            "#............#",
            "#P..........E#",
            "##############",
        };

        // A reach beyond a catch, so a guard in the far lane is robbed in passing.
        public static EconomyDef Economy()
        {
            EconomyDef economy = TestEconomy.Def();
            economy.steal.rangeCells = 1.2f;
            return economy;
        }

        public static EnemySpec Guard(float x, float y, float facing) => new EnemySpec(EnemyKind.Patrol, new FixedPose(x, y, facing), Config.officer.View());

        public static EnemySpec Robbable() => Guard(3.5f, 2.5f, 90f);

        public static EnemySpec Shooter() => Guard(10.5f, 4.5f, 180f);

        public static GeneratedLevel Level(ulong seed, Cell? envelope, params EnemySpec[] enemies) =>
            new GeneratedLevel(seed, GridMap.Parse(Map), enemies, null, 1, envelope);

        public static LevelDef Def(float fastSeconds = 30f)
        {
            LevelDef def = LevelOne.Def();
            def.fastSeconds = fastSeconds;
            return def;
        }

        public static Run Start(GeneratedLevel level, PlayerSave save, int lives = 3, LevelDef def = null) =>
            new Run(level, Config, lives, null, new LevelPay(save, def ?? Def(), Config.lives.count));

        // Walks straight at the spot; stops when it is reached, or the life or the run ends.
        public static void WalkTo(Run run, Vec2 to, int maxTicks = 2000)
        {
            StealthSim sim = run.Sim;
            for (int i = 0; i < maxTicks && !run.Over && run.Sim == sim && sim.Outcome == Outcome.Playing; i++)
            {
                Vec2 d = to - sim.PlayerPosition;
                float length = d.Length;
                if (length < 0.05f) return;
                run.Tick(d * (0.5f / length), Dt);
            }
        }

        public static void WalkUntilRobbed(Run run, Vec2 to, int maxTicks = 2000)
        {
            for (int i = 0; i < maxTicks && run.Loot.Thefts == 0; i++) WalkTo(run, to, 1);
        }

        public static void WaitForANewLife(Run run, int maxTicks = 2000)
        {
            StealthSim sim = run.Sim;
            for (int i = 0; i < maxTicks && !run.Over && run.Sim == sim; i++) run.Tick(Vec2.Zero, Dt);
        }

        // Into the nook and the shooter's sight, then stands there until the shot ends the life.
        public static void LoseALife(Run run)
        {
            WalkTo(run, new Vec2(NookEnd.X, 1.5f));
            WalkTo(run, NookEnd);
            WaitForANewLife(run);
        }

        public static void WalkOut(Run run) => WalkTo(run, ExitSpot);
    }
}
