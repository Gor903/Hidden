using System.Collections.Generic;

namespace Hidden.Core
{
    // A finished roll of a level: replaying the same seed gives the same one.
    public sealed class GeneratedLevel
    {
        public ulong Seed { get; }
        public GridMap Map { get; }
        public IReadOnlyList<EnemySpec> Enemies { get; }
        public SolveResult Solution { get; }
        public int Attempts { get; }
        // Null when the map has no place for one.
        public Cell? Envelope { get; }
        // Where a prisoner's thing lies in a run that hides one; null when the map has no second place.
        public Cell? Thing { get; }

        // The way out with items, of a level that has no other; null for the rest.
        public ItemPlan Plan { get; }

        public GeneratedLevel(ulong seed, GridMap map, IReadOnlyList<EnemySpec> enemies, SolveResult solution, int attempts, Cell? envelope = null, Cell? thing = null, ItemPlan plan = null)
        {
            Seed = seed;
            Map = map;
            Enemies = enemies;
            Solution = solution;
            Attempts = attempts;
            Envelope = envelope;
            Thing = thing;
            Plan = plan;
        }
    }
}
