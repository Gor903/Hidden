using System;
using UnityEngine;

namespace Hidden.Game
{
    // Every sprite the figure views draw, all cut from one atlas so a whole scene of figures is one draw call.
    [CreateAssetMenu(menuName = "Hidden/Figure Art Set")]
    public sealed class FigureArtSet : ScriptableObject
    {
        public PrisonerArt prisoner = new PrisonerArt();
        public CharacterArt officer = new CharacterArt();
        public Sprite lens;
        public Sprite badgeQuestion;
        public Sprite badgeAlert;
        public Sprite hideOutline;
        public Sprite cameraBody;
    }

    // The jointed parts below the head; the side parts face left and the front and back shoes are the wider views.
    [Serializable]
    public class BodyArt
    {
        public Sprite nearLeg;
        public Sprite farLeg;
        public Sprite nearArm;
        public Sprite farArm;
        public Sprite nearShoe;
        public Sprite farShoe;
        public Sprite nearShoeFront;
        public Sprite farShoeFront;
        public Sprite torsoSide;
        public Sprite torsoFront;
        public Sprite torsoBack;
    }

    // The jointed parts of one whole person.
    [Serializable]
    public class CharacterArt : BodyArt
    {
        public Sprite headSide;
        public Sprite headFront;
        public Sprite headBack;

        // The same person with another head in every view; a man lying down is drawn front on.
        public CharacterArt WithHead(Sprite head)
        {
            var copy = (CharacterArt)MemberwiseClone();
            copy.headSide = copy.headFront = copy.headBack = head;
            return copy;
        }

        // The drawing of a body part for a view; the lens is no part of the art of a person.
        public Sprite Part(FigurePart part, Facing4 facing, HeadKind head)
        {
            bool side = facing == Facing4.Left || facing == Facing4.Right;
            switch (part)
            {
                case FigurePart.FarLeg: return farLeg;
                case FigurePart.NearLeg: return nearLeg;
                case FigurePart.FarArm: return farArm;
                case FigurePart.NearArm: return nearArm;
                case FigurePart.FarShoe: return side ? farShoe : farShoeFront;
                case FigurePart.NearShoe: return side ? nearShoe : nearShoeFront;
                case FigurePart.Torso: return facing == Facing4.Front ? torsoFront : facing == Facing4.Back ? torsoBack : torsoSide;
                case FigurePart.Head: return head == HeadKind.Front ? headFront : head == HeadKind.Back ? headBack : headSide;
                default: return null;
            }
        }
    }
}
