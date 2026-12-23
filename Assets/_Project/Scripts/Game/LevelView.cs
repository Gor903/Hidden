using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Draws the static map: floor, shadows, exit, and walls and crates with a darker front face.
    public sealed class LevelView : MonoBehaviour
    {
        [SerializeField] HiddenConfig config;
        [SerializeField] Sprite square;
        [SerializeField] Material spriteMaterial;

        GridMap builtFor;

        // Every seed reuses one map, so a restart keeps the sprites it has.
        public void Build(GridMap map)
        {
            if (ReferenceEquals(builtFor, map)) return;
            builtFor = map;
            ViewUtil.DiscardChildren(transform);
            ViewConfig view = config.view;

            ViewUtil.Quad(transform, "Floor", square, spriteMaterial, view.floor,
                new Vector2(map.Width / 2f, map.Height / 2f), new Vector2(map.Width, map.Height), SortOrder.Floor);

            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new Cell(x, y);
                    Vector2 center = new Vector2(x + 0.5f, y + 0.5f);
                    switch (map.At(cell))
                    {
                        case TileKind.Wall:
                            Block(center, view.wall, view.wallFront, view, ShowsFront(map, cell, TileKind.Wall));
                            break;
                        case TileKind.Crate:
                            Block(center, view.crate, view.crateFront, view, true);
                            break;
                        case TileKind.Shadow:
                            ViewUtil.Quad(transform, "Shadow", square, spriteMaterial, view.shadow, center, Vector2.one, SortOrder.Shadow);
                            break;
                        case TileKind.Exit:
                            ViewUtil.Quad(transform, "Exit", square, spriteMaterial, view.exit, center, Vector2.one, SortOrder.Exit);
                            break;
                    }
                }
            }
        }

        // Another wall directly below covers the front face, so only a wall with open floor beneath shows one.
        static bool ShowsFront(GridMap map, Cell cell, TileKind kind) => map.At(new Cell(cell.X, cell.Y - 1)) != kind;

        void Block(Vector2 center, Color top, Color front, ViewConfig view, bool showFront)
        {
            ViewUtil.Quad(transform, "Top", square, spriteMaterial, top, center, Vector2.one, SortOrder.WallTop);
            if (!showFront) return;
            float height = view.frontFaceFraction;
            ViewUtil.Quad(transform, "Front", square, spriteMaterial, front,
                new Vector2(center.x, center.y - 0.5f + height / 2f), new Vector2(1f, height), SortOrder.WallFront);
        }
    }
}
