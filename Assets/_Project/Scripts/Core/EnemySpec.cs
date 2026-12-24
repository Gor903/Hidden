namespace Hidden.Core
{
    // One generated enemy: its undisturbed motion and what it can see.
    public sealed class EnemySpec
    {
        public EnemyKind Kind { get; }
        public ICalmMotion Motion { get; }
        public ViewField View { get; }

        public EnemySpec(EnemyKind kind, ICalmMotion motion, ViewField view)
        {
            Kind = kind;
            Motion = motion;
            View = view;
        }
    }
}
