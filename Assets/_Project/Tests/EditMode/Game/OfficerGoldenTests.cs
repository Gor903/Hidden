using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // The officer's art is not part of the shop, so any change to his pixels must be on purpose.
    public class OfficerGoldenTests
    {
        const int OfficerPartCount = 19;
        const uint OfficerHash = 0xCE356094;
        const uint FnvOffset = 2166136261;
        const uint FnvPrime = 16777619;

        static bool IsShopArt(string name) => name.StartsWith("prisoner_") || name.StartsWith("skin_") || name.StartsWith("outfit_")
            || name.StartsWith("cap_") || name.StartsWith("extra_");

        [Test]
        public void OfficerAndSharedParts_RenderTheSameBytesAsBefore()
        {
            uint hash = FnvOffset;
            int parts = 0;
            foreach (PartArt part in FigureShapes.All())
            {
                if (IsShopArt(part.Name)) continue;
                parts++;
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                foreach (char c in part.Name) hash = Fnv(hash, (byte)c);
                foreach (int v in new[] { x0, y0, x1, y1 }) hash = Fnv(hash, (byte)v);
                foreach (Rgba pixel in FigureRaster.Render(part.Shapes, x0, y0, x1, y1))
                {
                    hash = Fnv(hash, pixel.R);
                    hash = Fnv(hash, pixel.G);
                    hash = Fnv(hash, pixel.B);
                    hash = Fnv(hash, pixel.A);
                }
            }

            Assert.AreEqual(OfficerPartCount, parts);
            Assert.AreEqual(OfficerHash, hash, "got 0x" + hash.ToString("X8"));
        }

        static uint Fnv(uint hash, byte b) => (hash ^ b) * FnvPrime;
    }
}
