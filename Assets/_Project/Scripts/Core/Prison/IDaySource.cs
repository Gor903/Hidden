namespace Hidden.Core
{
    // A day number that only grows and that the phone's clock can never set.
    public interface IDaySource
    {
        // Null while no trusted day is known.
        int? Today { get; }
    }
}
