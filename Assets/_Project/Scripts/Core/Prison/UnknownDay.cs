namespace Hidden.Core
{
    // For a build with nobody to ask, so no job count ever starts over.
    public sealed class UnknownDay : IDaySource
    {
        public int? Today => null;
    }
}
