using System;
using Hidden.Core;

namespace Hidden.Game
{
    // Puts an item in the near hand: gripped where a person would, pointing where the arm points, and never upside down.
    public static class HandRig
    {
        public const float ItemScale = 0.55f;
        const float HandUnits = 22f;
        const float ArmHangs = -90f;
        const float DegreesToRadians = (float)(Math.PI / 180.0);

        // Points of the kit's drawings, y up: where the hand holds it, its working end, and which way it points.
        readonly struct Grip
        {
            public readonly float X;
            public readonly float Y;
            public readonly float TipX;
            public readonly float TipY;
            public readonly float Points;

            public Grip(float x, float y, float tipX, float tipY, float points)
            {
                X = x;
                Y = y;
                TipX = tipX;
                TipY = tipY;
                Points = points;
            }
        }

        static Grip Of(KitItem item)
        {
            switch (item)
            {
                case KitItem.Gun: return new Grip(-12f, -9f, 18f, 6f, 0f);
                case KitItem.Shock: return new Grip(-11f, -9f, 15f, 5f, 0f);
                case KitItem.Knife: return new Grip(-8f, -10f, 16f, 15f, 50f);
                case KitItem.Jammer: return new Grip(0f, -13f, 0f, 20f, 90f);
                default: return new Grip(0f, -10f, 0f, 20f, 90f);
            }
        }

        public static PartPlacement Place(KitItem item, in PartPlacement arm)
        {
            Grip grip = Of(item);
            float reach = HandUnits * arm.ScaleY;
            float turned = arm.Rotation * DegreesToRadians;
            float points = arm.Rotation + ArmHangs + (arm.ScaleY < 0f ? 180f : 0f);
            // Pointing left the drawing is flipped, or a gun would hang upside down.
            float up = Math.Cos(points * DegreesToRadians) < -1e-3 ? -1f : 1f;
            float rotation = points - up * grip.Points;
            Turn(grip.X * ItemScale, grip.Y * ItemScale * up, rotation, out float x, out float y);
            return new PartPlacement
            {
                X = arm.X + reach * (float)Math.Sin(turned) - x, Y = arm.Y - reach * (float)Math.Cos(turned) - y,
                Rotation = rotation, ScaleX = ItemScale, ScaleY = ItemScale * up,
            };
        }

        // Where a shot leaves the item, in the same units as its placement.
        public static void Tip(KitItem item, in PartPlacement held, out float x, out float y)
        {
            Grip grip = Of(item);
            Turn(grip.TipX * held.ScaleX, grip.TipY * held.ScaleY, held.Rotation, out x, out y);
            x += held.X;
            y += held.Y;
        }

        static void Turn(float x, float y, float degrees, out float turnedX, out float turnedY)
        {
            float cos = (float)Math.Cos(degrees * DegreesToRadians);
            float sin = (float)Math.Sin(degrees * DegreesToRadians);
            turnedX = x * cos - y * sin;
            turnedY = x * sin + y * cos;
        }
    }
}
