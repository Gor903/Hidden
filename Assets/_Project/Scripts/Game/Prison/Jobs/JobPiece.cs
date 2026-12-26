using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A thing of a job that a finger moves, in the layout's pixels; it glides to its target while nothing holds it.
    public sealed class JobPiece
    {
        public readonly Image Image;
        public Vector2 Position;
        public Vector2 Target;
        public bool Gliding;

        public JobPiece(Image image) => Image = image;

        // At rest, right there.
        public void Put(Vector2 at)
        {
            Position = Target = at;
            Gliding = false;
        }

        // True while it moves, which is when it has to be drawn again.
        public bool Glide(float travel)
        {
            if (!Gliding) return false;
            Position = Vector2.MoveTowards(Position, Target, travel);
            Gliding = Position != Target;
            return true;
        }
    }
}
