namespace Hidden.Core
{
    // A joystick that appears wherever the thumb lands; positions are pixels from the bottom-left of the screen.
    public sealed class FloatingStick
    {
        readonly StickConfig config;
        float radius;

        public bool Active { get; private set; }
        public Vec2 Origin { get; private set; }
        // Push as a fraction of the radius, never longer than 1.
        public Vec2 Value { get; private set; }

        public FloatingStick(StickConfig config)
        {
            this.config = config;
        }

        // False when the touch is outside the thumb zone or another touch already holds the stick.
        public bool Press(Vec2 px, Vec2 screen)
        {
            if (Active || px.Y > screen.Y * config.thumbZoneFraction) return false;
            Active = true;
            Origin = px;
            Value = Vec2.Zero;
            radius = screen.X * config.radiusScreenWidth;
            return true;
        }

        public void Drag(Vec2 px)
        {
            if (!Active) return;
            Vec2 push = (px - Origin) * (1f / radius);
            float length = push.Length;
            Value = length > 1f ? push * (1f / length) : push;
        }

        public void Release()
        {
            Active = false;
            Value = Vec2.Zero;
        }
    }
}
