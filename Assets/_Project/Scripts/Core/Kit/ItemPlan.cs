using System.Collections.Generic;

namespace Hidden.Core
{
    // One use of an item on a planned way out: at which walking step, and for a thrown one the cell it must land in.
    public readonly struct PlanAction
    {
        public readonly KitItem Item;
        public readonly int Step;
        public readonly Cell Target;

        public PlanAction(KitItem item, int step, Cell target = default)
        {
            Item = item;
            Step = step;
            Target = target;
        }
    }

    // A way out that uses items: the walk, one cell per step from the start, and what is used on it, in order.
    public sealed class ItemPlan
    {
        public SolveResult Walk { get; }
        public IReadOnlyList<PlanAction> Actions { get; }

        public ItemPlan(SolveResult walk, IReadOnlyList<PlanAction> actions)
        {
            Walk = walk;
            Actions = actions;
        }
    }
}
