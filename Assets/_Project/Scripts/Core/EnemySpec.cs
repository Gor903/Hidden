namespace Hidden.Core
{
    // One generated enemy: its undisturbed motion and what it can see.
    public sealed class EnemySpec
    {
        public EnemyKind Kind { get; }
        public ICalmMotion Motion { get; }
        public ViewCone Cone { get; }

        public EnemySpec(EnemyKind kind, ICalmMotion motion, ViewCone cone)
        {
            Kind = kind;
            Motion = motion;
            Cone = cone;
        }
    }
}
