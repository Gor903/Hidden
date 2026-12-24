using System;
using UnityEngine;

namespace Hidden.Game
{
    // Every sprite the figure views draw, all cut from one atlas so a whole scene of figures is one draw call.
    [CreateAssetMenu(menuName = "Hidden/Figure Art Set")]
    public sealed class FigureArtSet : ScriptableObject
    {
        public CharacterArt prisoner = new CharacterArt();
        public CharacterArt officer = new CharacterArt();
        public Sprite lens;
        public Sprite badgeQuestion;
        public Sprite badgeAlert;
        public Sprite hideOutline;
        public Sprite cameraBody;
    }

    // The jointed parts of one person; the side parts face left and the front and back shoes are the wider views.
    [Serializable]
    public class CharacterArt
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
        public Sprite headSide;
        public Sprite headFront;
        public Sprite headBack;
    }
}
