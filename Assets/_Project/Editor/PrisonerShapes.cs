using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Editor
{
    // Everything the prisoner can look like: skin per tone, clothes per outfit, caps and extras, each drawn in the frame of the body part it rides on.
    public static class PrisonerShapes
    {
        const float NoClip = float.PositiveInfinity;
        const float CapShade = 0.55f;
        const float Shine = 0.55f;
        const int ChainBeads = 17;

        // Dark skin hides a bare pupil, so those tones draw the whites of the eyes too.
        sealed class Tone
        {
            public string Id;
            public Rgba Skin, Shade, Ear, Hair, Mouth, Eye;
            public bool Whites;
        }

        sealed class Cloth
        {
            public string Id;
            public Rgba Body, Shade, NearLeg, FarLeg, FarArm, NearShoe, FarShoe, FarShoeFront;
        }

        static Rgba H(string hex) => Rgba.Hex(hex);

        static readonly Rgba Gold = H("#E3B341");
        static readonly Rgba GoldDark = H("#A87A1C");
        static readonly Rgba GoldLight = H("#FFE08A");
        static readonly Rgba Ink = H("#333333");
        static readonly Rgba Paper = H("#f2f2f2");
        static readonly Rgba Red = H("#C23A3A");
        static readonly Rgba RedDark = H("#992b2d");
        static readonly Rgba Bead = H("#a4552a");
        static readonly Rgba BeadLight = H("#e0a070");
        static readonly Rgba BeadString = H("#5b2f17");
        static readonly Rgba Glass = H("#0c0e13");
        static readonly Rgba GlassLight = H("#7f8ba0");
        static readonly Rgba EyeWhite = H("#efe6da");
        static readonly Rgba Stripe = H("#3a3f4a");
        static readonly Rgba BeltBlack = H("#15181f");

        static readonly Tone[] Tones =
        {
            // The first tone keeps the original prisoner's colours exactly.
            NewTone("skin_tone_1", "#d9a27c", "#c08a66", "#c99573", "#2a1a10", "#9c6b4e", "#222222", false),
            NewTone("skin_tone_2", "#c58d62", "#a9744d", "#b57f56", "#24160e", "#85573a", "#1c1512", false),
            NewTone("skin_tone_3", "#a56b43", "#8a5633", "#965f3a", "#1e130c", "#6b3f25", "#1c1512", false),
            NewTone("skin_tone_4", "#7d4c2e", "#643a22", "#704328", "#17100b", "#4c2a18", "#1c1512", true),
            NewTone("skin_tone_5", "#54321f", "#402515", "#4a2b1a", "#0d0907", "#2f1a0f", "#1c1512", true),
        };

        static readonly Cloth Classic = NewCloth("outfit_classic", "#E8701F", "#cf611a", "#d8661c", "#b8541a", "#b8541a", "#e6e6e6", "#bdbdbd", "#cfcfcf");
        static readonly Cloth Stripes = NewCloth("outfit_stripes", "#e9e7e0", "#d2d0c8", "#e0ded6", "#c9c7be", "#c9c7be", "#3a3f4a", "#2c3039", "#333842");
        static readonly Cloth Guard = NewCloth("outfit_guard", "#7f9dbd", "#6886a6", "#39465c", "#2c374a", "#5d7a99", "#15181f", "#0f1116", "#15181f");
        static readonly Cloth Ninja = NewCloth("outfit_ninja", "#59627a", "#485067", "#505870", "#3d4459", "#3d4459", "#15181f", "#0f1116", "#15181f");
        static readonly Cloth Golden = NewCloth("outfit_gold", "#E3B341", "#C8952B", "#D6A535", "#B08024", "#B08024", "#FFE08A", "#D9BC6C", "#EBCD7A");

        static Tone NewTone(string id, string skin, string shade, string ear, string hair, string mouth, string eye, bool whites) => new Tone
        {
            Id = id, Skin = H(skin), Shade = H(shade), Ear = H(ear), Hair = H(hair), Mouth = H(mouth), Eye = H(eye), Whites = whites,
        };

        static Cloth NewCloth(string id, string body, string shade, string nearLeg, string farLeg, string farArm, string nearShoe, string farShoe,
            string farShoeFront) => new Cloth
        {
            Id = id, Body = H(body), Shade = H(shade), NearLeg = H(nearLeg), FarLeg = H(farLeg), FarArm = H(farArm), NearShoe = H(nearShoe),
            FarShoe = H(farShoe), FarShoeFront = H(farShoeFront),
        };

        // Such clothes draw their own neck and hands, and the head wears the hood.
        public static bool CoversSkin(string outfitId) => outfitId == Ninja.Id;

        public static IReadOnlyList<PartArt> All()
        {
            var parts = new List<PartArt>();
            foreach (Tone t in Tones) parts.AddRange(Skin(t));
            foreach (Cloth c in new[] { Classic, Stripes, Guard, Ninja, Golden }) parts.AddRange(Outfit(c));
            parts.AddRange(Cap("cap_red", H("#D13B3B"), H("#8f2225"), H("#f4efe6")));
            parts.AddRange(Cap("cap_black", H("#454b5a"), H("#23262f"), H("#97C459")));
            parts.AddRange(Beanie());
            parts.AddRange(Bucket());
            parts.AddRange(Cap("cap_gold", Gold, GoldDark, GoldLight));
            parts.AddRange(Extras());
            return parts;
        }

        static Shape R(float x0, float y0, float x1, float y1, float radius, Rgba color) =>
            new Shape(false, x0, y0, x1, y1, radius, NoClip, color);

        static Shape E(float cx, float cy, float rx, float ry, Rgba color, float maxY = NoClip) =>
            new Shape(true, cx - rx, cy - ry, cx + rx, cy + ry, 0f, maxY, color);

        static IEnumerable<PartArt> Skin(Tone t)
        {
            string id = t.Id + "_";
            yield return new PartArt(id + "nearHand", new[] { E(0, 22, 3.5f, 3.5f, t.Skin) });
            yield return new PartArt(id + "farHand", new[] { E(0, 22, 3.5f, 3.5f, t.Shade) });
            yield return new PartArt(id + "neckSide", new[] { R(-5, -31, 2, -25, 0, t.Shade) });
            yield return new PartArt(id + "neckFront", new[] { R(-3.5f, -31, 3.5f, -24, 0, t.Shade) });

            Shape[] ears = { E(-10, -7, 2.2f, 2.2f, t.Ear), E(10, -7, 2.2f, 2.2f, t.Ear) };
            yield return new PartArt(id + "headSide", new[]
            {
                E(0, -9, 10, 10, t.Hair), E(-2, -7, 8.5f, 8.5f, t.Skin), E(6, -7, 2.3f, 2.3f, t.Shade), E(-10, -7, 2, 2, t.Skin),
            }.Concat(EyeAt(t, -6, -10)));
            yield return new PartArt(id + "headFront", ears.Concat(new[] { E(0, -9, 10, 10, t.Skin), E(0, -9, 10.3f, 10.3f, t.Hair, -12) })
                .Concat(EyeAt(t, -3.6f, -7)).Concat(EyeAt(t, 3.6f, -7)).Concat(new[] { R(-2, -3.5f, 2, -2.5f, 0, t.Mouth) }));
            yield return new PartArt(id + "headBack", ears.Concat(new[] { E(0, -9, 10, 10, t.Skin), E(0, -9, 10.3f, 10.3f, t.Hair, -5) }));

            Shape hood = E(0, -9, 10.8f, 11, Ninja.Body);
            Shape hoodDark = R(0, -20, 10.8f, 2, 0, Ninja.Shade).Inside(hood);
            yield return new PartArt(id + "hoodSide", new[]
            {
                new ShapePath(9, -15).To(15.5f, -11).To(14, -8.5f).To(9, -13).Fill(RedDark), hood, hoodDark,
                R(-14, -13, -1.5f, -6.4f, 3, t.Skin).Inside(hood),
            }.Concat(EyeAt(t, -6, -10)).Concat(new[] { R(-11, -16, 11, -13, 0, Red).Inside(hood) }));
            yield return new PartArt(id + "hoodFront", new[] { hood, hoodDark, R(-8.6f, -10.4f, 8.6f, -3.8f, 3, t.Skin) }
                .Concat(EyeAt(t, -3.6f, -7)).Concat(EyeAt(t, 3.6f, -7)).Concat(new[] { R(-10.6f, -14.4f, 10.6f, -11.4f, 0, Red) }));
            yield return new PartArt(id + "hoodBack", new[]
            {
                hood, R(-10.8f, -20, 0, 2, 0, Ninja.Shade).Inside(hood), R(-10.6f, -14.4f, 10.6f, -11.4f, 0, Red),
                new ShapePath(-1, -12).To(-4.5f, -3).To(-1.8f, -2.5f).To(1, -12).Fill(Red),
                new ShapePath(-0.5f, -12).To(2, -1.5f).To(4.6f, -2.6f).To(1.5f, -12).Fill(RedDark), E(0, -12.9f, 2.2f, 2, RedDark),
            });
        }

        static Shape[] EyeAt(Tone t, float x, float y)
        {
            Shape pupil = E(x, y, 1.3f, 1.3f, t.Eye);
            return t.Whites ? new[] { E(x, y, 1.9f, 1.7f, EyeWhite), pupil } : new[] { pupil };
        }

        static IEnumerable<PartArt> Outfit(Cloth c)
        {
            string id = c.Id + "_";
            yield return new PartArt(id + "nearLeg", Limb(c, 4, 30, c.NearLeg, 6, 13, 20));
            yield return new PartArt(id + "farLeg", Limb(c, 4, 30, c.FarLeg, 6, 13, 20));
            yield return new PartArt(id + "nearArm", Limb(c, 3.5f, 22, c.Body, 5, 12).Concat(Glove(c, c.NearLeg)));
            yield return new PartArt(id + "farArm", Limb(c, 3.5f, 22, c.FarArm, 5, 12).Concat(Glove(c, c.FarLeg)));
            yield return new PartArt(id + "nearShoe", new[] { R(-7, -2, 4, 3, 2, c.NearShoe) });
            yield return new PartArt(id + "farShoe", new[] { R(-7, -2, 4, 3, 2, c.FarShoe) });
            yield return new PartArt(id + "nearShoeFront", new[] { R(-4.5f, -2, 4.5f, 3, 2, c.NearShoe) });
            yield return new PartArt(id + "farShoeFront", new[] { R(-4.5f, -2, 4.5f, 3, 2, c.FarShoeFront) });

            Shape side = R(-8, -26, 8, 3, 6, c.Body);
            Shape wide = R(-11, -26, 11, 3, 5, c.Body);
            Shape[] sideBody = { side, R(0, -26, 8, 3, 3, c.Shade) };
            Shape[] frontBody = { wide, R(0, -26, 11, 3, 0, c.Shade).Inside(wide) };
            Shape[] backBody = { wide, R(-11, -26, 0, 3, 0, c.Shade).Inside(wide) };
            yield return new PartArt(id + "torsoSide", Neck(c, -5, 2, -25).Concat(sideBody).Concat(SideTrim(c, side)));
            yield return new PartArt(id + "torsoFront", Neck(c, -3.5f, 3.5f, -24).Concat(frontBody).Concat(FrontTrim(c, wide)));
            yield return new PartArt(id + "torsoBack", Neck(c, -3.5f, 3.5f, -24).Concat(backBody).Concat(BackTrim(c, wide)));
        }

        static IEnumerable<Shape> Limb(Cloth c, float half, float length, Rgba color, params float[] stripes)
        {
            yield return R(-half, 0, half, length, half, color);
            if (c != Stripes) yield break;
            foreach (float y in stripes) yield return R(-half, y, half, y + 3, 0, Stripe);
        }

        // The ninja's cloth covers neck and hands, so those are part of the clothes and the skin layers stay empty.
        static Shape[] Glove(Cloth c, Rgba color) => c == Ninja ? new[] { E(0, 22, 3.5f, 3.5f, color) } : new Shape[0];

        static Shape[] Neck(Cloth c, float x0, float x1, float y1) => c == Ninja ? new[] { R(x0, -31, x1, y1, 0, c.Shade) } : new Shape[0];

        static IEnumerable<Shape> Bands(Shape body, float half)
        {
            foreach (float y in new[] { -23f, -16f, -9f, -2f }) yield return R(-half, y, half, y + 3, 0, Stripe).Inside(body);
        }

        static IEnumerable<Shape> FrontTrim(Cloth c, Shape body)
        {
            if (c == Stripes) foreach (Shape s in Bands(body, 11)) yield return s;
            if (c == Classic || c == Stripes || c == Golden)
            {
                yield return R(-9, -18, -2, -13, 0, Paper);
                yield return R(-7.5f, -16, -3.5f, -15, 0, Ink);
            }
            if (c == Golden) foreach (Shape s in Streak(c.Body, c.Shade)) yield return s;
            if (c == Guard)
            {
                yield return R(-11, -4, 11, -0.5f, 0, BeltBlack).Inside(body);
                yield return R(-2, -4, 2, -0.5f, 0, H("#cfd6df"));
                yield return new ShapePath(-1.4f, -26).To(1.4f, -26).To(2, -13).To(0, -10).To(-2, -13).Fill(H("#26303f"));
                yield return new ShapePath(-6.5f, -21).To(-5.4f, -18.7f).To(-2.9f, -18.4f).To(-4.7f, -16.7f).To(-4.3f, -14.2f).To(-6.5f, -15.4f)
                    .To(-8.7f, -14.2f).To(-8.3f, -16.7f).To(-10.1f, -18.4f).To(-7.6f, -18.7f).Fill(Gold);
                yield return R(4, -19, 9, -17, 0, H("#f1efe8"));
            }
            if (c == Ninja)
            {
                yield return ShapePath.Line(-6, -26, 1, -14, 1.6f, H("#8b95ae")).Inside(body);
                yield return ShapePath.Line(1, -14, 8, -26, 1.6f, H("#8b95ae")).Inside(body);
                yield return R(-11, -5.5f, 11, -1.5f, 0, Red).Inside(body);
                yield return R(3, -3, 6, 6, 0.6f, Red);
                yield return R(6.5f, -3, 9, 4, 0.6f, RedDark);
            }
        }

        // The near arm hides the middle of a side torso, so its details sit at the chest edge.
        static IEnumerable<Shape> SideTrim(Cloth c, Shape body)
        {
            if (c == Stripes) foreach (Shape s in Bands(body, 8)) yield return s;
            if (c == Classic || c == Stripes || c == Golden) yield return R(-7, -20, -1, -16, 0, Paper);
            if (c == Golden) yield return new ShapePath(-1, -26).To(-6, 3).To(-8, 3).To(-4, -26).Fill(Rgba.Mix(c.Body, GoldLight, Shine)).Inside(body);
            if (c == Guard)
            {
                yield return R(-8, -4, 8, -0.5f, 0, BeltBlack).Inside(body);
                yield return R(-8, -25, -6.6f, -12, 0, H("#26303f")).Inside(body);
                yield return E(-5, -18, 1.4f, 2, Gold);
            }
            if (c == Ninja)
            {
                yield return ShapePath.Line(-2, -26, -8, -15, 1.6f, H("#8b95ae")).Inside(body);
                yield return R(-8, -5.5f, 8, -1.5f, 0, Red).Inside(body);
            }
        }

        static IEnumerable<Shape> BackTrim(Cloth c, Shape body)
        {
            if (c == Stripes) foreach (Shape s in Bands(body, 11)) yield return s;
            if (c == Golden) foreach (Shape s in Streak(c.Shade, c.Body)) yield return s;
            if (c == Classic || c == Stripes || c == Golden)
            {
                yield return R(-6, -20, 6, -13, 0, Paper);
                yield return R(-4, -17, 4, -16, 0, Ink);
            }
            if (c == Guard)
            {
                yield return R(-4, -26, 4, -24, 0, H("#5d7a99"));
                yield return R(-11, -4, 11, -0.5f, 0, BeltBlack).Inside(body);
            }
            if (c == Ninja) yield return R(-11, -5.5f, 11, -1.5f, 0, Red).Inside(body);
        }

        // The shine crosses the middle, so it is cut there and mixed with the colour of each half.
        static Shape[] Streak(Rgba left, Rgba right) => new[]
        {
            new ShapePath(4, -26).To(0, -9.43f).To(0, -21.86f).To(1, -26).Fill(Rgba.Mix(right, GoldLight, Shine)),
            new ShapePath(0, -21.86f).To(0, -9.43f).To(-3, 3).To(-6, 3).Fill(Rgba.Mix(left, GoldLight, Shine)),
        };

        static IEnumerable<PartArt> Cap(string id, Rgba color, Rgba dark, Rgba mark)
        {
            Rgba shaded = Rgba.Mix(color, dark, CapShade);
            Shape dome = new ShapePath(-10.9f, -10).Cubic(-11.5f, -25, 11.5f, -25, 10.9f, -10).Fill(color);
            Shape button = E(0, -21.3f, 1.5f, 0.9f, dark);
            yield return new PartArt(id + "_front", new[]
            {
                dome, R(0, -22, 12, -10, 0, shaded).Inside(dome), button, E(0, -15.6f, 3, 2.8f, mark),
                new ShapePath(-12.6f, -9.6f).Quad(0, -16, 12.6f, -9.6f).Quad(0, -6.6f, -12.6f, -9.6f).Fill(dark),
            });
            yield return new PartArt(id + "_back", new[]
            {
                dome, R(-12, -22, 0, -10, 0, shaded).Inside(dome), button, E(0, -10, 3.8f, 3.6f, dark, -10), R(-4, -11.2f, 4, -10, 0, color),
            });
            // Seen from the side the eyes sit higher, so the cap does too.
            Shape sideDome = new ShapePath(-10.6f, -12.5f).Cubic(-11, -25.5f, 11, -25.5f, 10.6f, -12.5f).Fill(color);
            yield return new PartArt(id + "_side", new[]
            {
                sideDome, R(0, -23, 12, -12.5f, 0, shaded).Inside(sideDome), E(0, -22.3f, 1.5f, 0.9f, dark), E(-9.2f, -16.4f, 1.6f, 2.6f, mark).Inside(sideDome),
                new ShapePath(-8, -14.2f).Quad(-16, -14.6f, -19, -11.2f).Quad(-13, -12, -7, -11.8f).Fill(dark),
            });
        }

        static IEnumerable<PartArt> Beanie()
        {
            yield return new PartArt("cap_beanie_front", BeanieShapes(0, false));
            yield return new PartArt("cap_beanie_back", BeanieShapes(0, true));
            yield return new PartArt("cap_beanie_side", BeanieShapes(-2, false));
        }

        static IEnumerable<Shape> BeanieShapes(float rise, bool shadeLeft)
        {
            Rgba dark = H("#2f7470");
            Shape dome = new ShapePath(-10.8f, -11 + rise).Cubic(-11, -27 + rise, 11, -27 + rise, 10.8f, -11 + rise).Fill(H("#3E8E8A"));
            yield return dome;
            yield return R(shadeLeft ? -12 : 0, -24 + rise, shadeLeft ? 0 : 12, -11 + rise, 0, dark).Inside(dome);
            yield return E(0, -24 + rise, 3.2f, 3.2f, H("#e9e7e0"));
            yield return R(-11.5f, -14 + rise, 11.5f, -9.4f + rise, 1.6f, H("#57aca7"));
            for (int x = -8; x <= 8; x += 4) yield return R(x - 0.35f, -13.6f + rise, x + 0.35f, -9.8f + rise, 0, dark);
        }

        static IEnumerable<PartArt> Bucket()
        {
            yield return new PartArt("cap_bucket_front", BucketShapes(0, false));
            yield return new PartArt("cap_bucket_back", BucketShapes(0, true));
            yield return new PartArt("cap_bucket_side", BucketShapes(-2.2f, false));
        }

        static IEnumerable<Shape> BucketShapes(float rise, bool shadeLeft)
        {
            Shape crown = new ShapePath(-9, -13 + rise).To(-7.6f, -21.5f + rise).Quad(0, -23.5f + rise, 7.6f, -21.5f + rise).To(9, -13 + rise).Fill(H("#8C9A5B"));
            yield return crown;
            yield return R(shadeLeft ? -9 : 0, -23 + rise, shadeLeft ? 0 : 9, -13 + rise, 0, H("#73804a")).Inside(crown);
            yield return new ShapePath(-9.2f, -14.5f + rise).To(9.2f, -14.5f + rise).To(13.6f, -8.6f + rise).Quad(0, -11.5f + rise, -13.6f, -8.6f + rise)
                .Fill(H("#a3b16f"));
            yield return R(-9.2f, -15.2f + rise, 9.2f, -13.8f + rise, 0, H("#59643a"));
        }

        static IEnumerable<PartArt> Extras()
        {
            yield return new PartArt("extra_gold_chain_front", ChainFront());
            yield return new PartArt("extra_gold_chain_side", ChainSide());
            yield return new PartArt("extra_gold_chain_back", new[] { ShapePath.Arc(0, -26.4f, 5.6f, 2.6f, 0, 180, 2.4f, GoldDark) }
                .Concat(ArcBeads(0, -26.4f, 5.6f, 2.6f, 9, 1.05f)));

            yield return new PartArt("extra_gold_bracelet_any", new[]
            {
                R(-4.1f, 15, 4.1f, 18.8f, 1.4f, GoldDark), R(-4.1f, 15, 4.1f, 18, 1.4f, Gold), R(-2.9f, 15.6f, 0, 16.6f, 0.5f, GoldLight),
            });
            // The pivot is the hand, because the beads hang from it whatever the arm does.
            yield return new PartArt("extra_prayer_beads_any", BeadLoop(0, 5, 3.1f, 5.2f, 1, 13));

            yield return new PartArt("extra_gold_earring_front", new[] { ShapePath.Arc(11, -3.4f, 1.9f, 1.9f, 0, 360, 1, Gold) });
            yield return new PartArt("extra_gold_earring_side", new[] { ShapePath.Arc(6.4f, -3.2f, 1.9f, 1.9f, 0, 360, 1, Gold) });
            yield return new PartArt("extra_gold_earring_back", new[] { ShapePath.Arc(-11, -3.4f, 1.9f, 1.9f, 0, 360, 1, Gold) });

            yield return new PartArt("extra_sunglasses_front", new[]
            {
                R(-10, -9.6f, 10, -8.6f, 0, Glass), R(-8, -9.6f, -0.9f, -4.4f, 1.8f, Glass), R(0.9f, -9.6f, 8, -4.4f, 1.8f, Glass),
                R(-6.8f, -8.6f, -4.4f, -7.6f, 0.5f, GlassLight), R(2.1f, -8.6f, 4.5f, -7.6f, 0.5f, GlassLight),
            });
            yield return new PartArt("extra_sunglasses_side", new[]
            {
                R(-10.4f, -12.2f, 6.5f, -11.1f, 0, Glass), R(-10.4f, -12.2f, -3.4f, -7.2f, 1.8f, Glass), R(-8.8f, -11, -6.6f, -10, 0.5f, GlassLight),
            });
        }

        static IEnumerable<Shape> ChainFront() => new[] { ShapePath.Arc(0, -24, 7, 9, 0, 180, 3, GoldDark) }
            .Concat(ArcBeads(0, -24, 7, 9, ChainBeads, 1.25f))
            .Concat(new[] { E(0, -12.5f, 3.4f, 3.4f, GoldDark), E(0, -12.8f, 2.8f, 2.8f, Gold), E(-0.8f, -13.6f, 1, 1, GoldLight) });

        static IEnumerable<Shape> ArcBeads(float cx, float cy, float rx, float ry, int count, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                double a = Math.PI * i / (count - 1);
                yield return E(cx + rx * (float)Math.Cos(a), cy + ry * (float)Math.Sin(a), radius, radius, i % 2 == 1 ? Gold : GoldLight);
            }
        }

        // From the nape down the chest edge, where the near arm does not cover it.
        static IEnumerable<Shape> ChainSide()
        {
            const int count = 9;
            const float x0 = 2.4f, y0 = -26.2f, cx = -5.5f, cy = -24.5f, x1 = -7.4f, y1 = -15.5f;
            yield return new ShapePath(x0, y0 - 1.4f).Quad(cx - 1.2f, cy - 1.4f, x1 - 1.4f, y1).To(x1 + 1.4f, y1).Quad(cx + 1.4f, cy + 1.2f, x0, y0 + 1.4f)
                .Fill(GoldDark);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float u = 1f - t;
                yield return E(u * u * x0 + 2 * u * t * cx + t * t * x1, u * u * y0 + 2 * u * t * cy + t * t * y1, 1.2f, 1.2f, i % 2 == 1 ? Gold : GoldLight);
            }
            yield return E(-7.6f, -13, 2, 3.4f, GoldDark);
            yield return E(-7.7f, -13.2f, 1.5f, 2.8f, Gold);
        }

        public static IEnumerable<Shape> BeadLoop(float cx, float cy, float rx, float ry, float r, int count)
        {
            yield return ShapePath.Arc(cx, cy, rx, ry, 0, 360, r * 0.5f, BeadString);
            for (int i = 0; i < count; i++)
            {
                double a = 2 * Math.PI * i / count - Math.PI / 2;
                float x = cx + rx * (float)Math.Cos(a);
                float y = cy + ry * (float)Math.Sin(a);
                yield return E(x, y, r, r, Bead);
                yield return E(x - r * 0.3f, y - r * 0.3f, r * 0.35f, r * 0.35f, BeadLight);
            }
            yield return E(cx, cy + ry + r * 1.6f, r * 1.1f, r * 1.1f, Gold);
            yield return R(cx - r * 0.7f, cy + ry + r * 2.5f, cx + r * 0.7f, cy + ry + r * 6, r * 0.3f, Bead);
        }
    }
}
