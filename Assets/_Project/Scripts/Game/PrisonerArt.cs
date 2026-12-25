using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Everything the prisoner can look like, cut into skin, clothes and worn things so each is drawn once and stacked at runtime.
    [Serializable]
    public class PrisonerArt
    {
        public ToneArt[] tones = new ToneArt[0];
        public OutfitArt[] outfits = new OutfitArt[0];
        public WearArt[] wear = new WearArt[0];

        // An id without art gives the first tone or outfit, so an old picture set still draws a whole person.
        public DressedArt Dress(Look look)
        {
            ToneArt tone = tones[0];
            foreach (ToneArt t in tones)
                if (t.id == look.Skin.Id) tone = t;
            OutfitArt outfit = outfits[0];
            foreach (OutfitArt o in outfits)
                if (o.id == look.Outfit.Id) outfit = o;

            bool hood = outfit.coversSkin;
            var body = new CharacterArt
            {
                nearLeg = outfit.nearLeg, farLeg = outfit.farLeg, nearArm = outfit.nearArm, farArm = outfit.farArm,
                nearShoe = outfit.nearShoe, farShoe = outfit.farShoe, nearShoeFront = outfit.nearShoeFront, farShoeFront = outfit.farShoeFront,
                torsoSide = outfit.torsoSide, torsoFront = outfit.torsoFront, torsoBack = outfit.torsoBack,
                headSide = hood ? tone.hoodSide : tone.headSide,
                headFront = hood ? tone.hoodFront : tone.headFront,
                headBack = hood ? tone.hoodBack : tone.headBack,
            };

            var layers = new WearSprites[WearRig.LayerCount];
            if (!hood)
            {
                layers[(int)WearLayer.Neck] = new WearSprites(tone.neckSide, tone.neckFront, tone.neckFront);
                layers[(int)WearLayer.NearHand] = new WearSprites(tone.nearHand, tone.nearHand, tone.nearHand);
                layers[(int)WearLayer.FarHand] = new WearSprites(tone.farHand, tone.farHand, tone.farHand);
            }
            foreach (WearArt w in wear)
                if (look.Wears(w.id)) layers[(int)w.layer] = new WearSprites(w.side, w.front, w.back);
            return new DressedArt(body, layers);
        }
    }

    // The bare parts of one skin tone; the hoods show the same face through the ninja's mask.
    [Serializable]
    public class ToneArt
    {
        public string id;
        public Sprite nearHand;
        public Sprite farHand;
        public Sprite neckSide;
        public Sprite neckFront;
        public Sprite headSide;
        public Sprite headFront;
        public Sprite headBack;
        public Sprite hoodSide;
        public Sprite hoodFront;
        public Sprite hoodBack;
    }

    // Clothes that cover the skin bring their own neck and gloves, and swap the head for the hood.
    [Serializable]
    public class OutfitArt : BodyArt
    {
        public string id;
        public bool coversSkin;
    }

    // A cap or an extra; a missing view means it is out of sight from there.
    [Serializable]
    public class WearArt
    {
        public string id;
        public WearLayer layer;
        public Sprite side;
        public Sprite front;
        public Sprite back;
    }

    // One worn layer's drawings; no sprite means nothing is there.
    public readonly struct WearSprites
    {
        public readonly Sprite Side;
        public readonly Sprite Front;
        public readonly Sprite Back;

        public WearSprites(Sprite side, Sprite front, Sprite back)
        {
            Side = side;
            Front = front;
            Back = back;
        }

        public Sprite In(HeadKind view) => view == HeadKind.Front ? Front : view == HeadKind.Back ? Back : Side;
    }

    // A person ready to draw: the jointed body and what is worn over it, one entry per WearLayer.
    public sealed class DressedArt
    {
        public readonly CharacterArt body;
        public readonly WearSprites[] layers;

        public DressedArt(CharacterArt body, WearSprites[] layers)
        {
            this.body = body;
            this.layers = layers;
        }

        public static DressedArt Plain(CharacterArt body) => new DressedArt(body, new WearSprites[WearRig.LayerCount]);
    }
}
