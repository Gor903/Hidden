namespace Hidden.Core
{
    // What one enemy can see: a focused cone, and around it a wider, shorter and duller one that a camera lacks.
    public readonly struct ViewField
    {
        public readonly ViewCone Focus;
        public readonly ViewCone Peripheral;
        public readonly float PeripheralFill;

        public bool HasPeripheral => Peripheral.Range > 0f;

        public ViewField(ViewCone focus) : this(focus, default, 0f) { }

        public ViewField(ViewCone focus, ViewCone peripheral, float peripheralFill)
        {
            Focus = focus;
            Peripheral = peripheral;
            PeripheralFill = peripheralFill;
        }
    }
}
