using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The prisoner standing still, drawn on the canvas with the same rig as in the level; the root is the floor between his feet.
    public sealed class FigurePicture
    {
        // Upright, with the arms straight down.
        public static readonly FigurePose Pose = new FigurePose(armSpread: 0f);

        const int PictureCount = FigureRig.PartCount + WearRig.LayerCount;

        readonly AnimConfig anim;
        // The body parts, then the worn layers; the lens slot stays empty, since only an officer has a torch.
        readonly Image[] images = new Image[PictureCount];
        readonly int[] orders = new int[PictureCount];
        readonly PartPlacement[] body = new PartPlacement[FigureRig.PartCount];
        // One fewer than the slots, for the lens.
        readonly Transform[] places = new Transform[PictureCount - 1];
        DressedArt dressed;
        Facing4 facing;
        FigurePose shown = Pose;
        ArmTurns? turns;
        float unit = 1f;

        // How far each arm swings out sideways, in degrees; positive is toward the screen's right, so a hand held out to the left is negative.
        public readonly struct ArmTurns
        {
            public readonly float Near;
            public readonly float Far;

            public ArmTurns(float near, float far)
            {
                Near = near;
                Far = far;
            }
        }

        public RectTransform Root { get; }

        public FigurePicture(Transform parent, string name, AnimConfig anim)
        {
            this.anim = anim;
            Root = ShopUi.Node(parent, name);
            Root.sizeDelta = Vector2.zero;
            for (int i = 0; i < PictureCount; i++)
            {
                if (i == (int)FigurePart.Lens) continue;
                string part = i < FigureRig.PartCount ? ((FigurePart)i).ToString() : ((WearLayer)(i - FigureRig.PartCount)).ToString();
                images[i] = ShopUi.Picture(Root, part, null, Color.white);
            }
        }

        public void Show(DressedArt dressed, Facing4 facing, FigurePose? pose = null, ArmTurns? armTurns = null)
        {
            this.dressed = dressed;
            this.facing = facing;
            turns = armTurns;
            shown = pose ?? Pose;
            Draw();
        }

        // Canvas units per art unit.
        public void Resize(float unit)
        {
            this.unit = unit;
            if (dressed != null) Draw();
        }

        void Draw()
        {
            FigureRig.Solve(shown, facing, anim, body);
            if (turns.HasValue)
            {
                body[(int)FigurePart.NearArm].Rotation = turns.Value.Near;
                body[(int)FigurePart.FarArm].Rotation = turns.Value.Far;
            }
            FigurePart[] ranks = FigureRig.DrawOrder(facing);
            HeadKind head = FigureRig.HeadSprite(facing, shown.HeadTurn, out _);
            for (int rank = 0; rank < ranks.Length; rank++)
            {
                int part = (int)ranks[rank];
                orders[part] = rank * WearRig.OrdersPerPart;
                if (images[part] != null) Put(part, dressed.body.Part(ranks[rank], facing, head), body[part]);
            }
            for (int i = 0; i < WearRig.LayerCount; i++)
            {
                var layer = (WearLayer)i;
                int index = FigureRig.PartCount + i;
                bool seen = WearRig.TryView(layer, facing, shown.HeadTurn, out HeadKind view);
                orders[index] = orders[(int)WearRig.PartOf(layer, facing)] + WearRig.OrderOffset(layer);
                Put(index, seen ? dressed.layers[i].In(view) : null, WearRig.Place(layer, facing, view, body));
            }
            Sort();
        }

        void Put(int index, Sprite sprite, PartPlacement p)
        {
            Image image = images[index];
            image.sprite = sprite;
            image.enabled = sprite != null;
            ShopUi.Fit(image, unit, p.X * unit, p.Y * unit);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
            image.rectTransform.localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
        }

        // A canvas draws its children in order, so the rig's sorting numbers become places in the list.
        void Sort()
        {
            for (int i = 0; i < PictureCount; i++)
            {
                if (images[i] == null) continue;
                int place = 0;
                for (int j = 0; j < PictureCount; j++)
                    if (images[j] != null && (orders[j] < orders[i] || orders[j] == orders[i] && j < i)) place++;
                places[place] = images[i].transform;
            }
            for (int i = 0; i < places.Length; i++) places[i].SetSiblingIndex(i);
        }
    }
}
