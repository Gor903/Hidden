using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // Level data as authored in JSON; field names are the JSON keys.
    [Serializable]
    public class LevelDef
    {
        public string id;
        public string[] map;
        public EnemySlotDef[] slots;
        public ulong fallbackSeed;
        // Escaping within this pays the fast reward; zero means the level has none.
        public float fastSeconds;
        // Escape items without which the level cannot be won; none means it needs no money.
        public NeedDef[] needs;
        // Where the level check lets a bottle land.
        public CellDef[] lures;

        public bool NeedsItems => needs != null && needs.Length > 0;

        // Returns every authoring problem found, or an empty list when the level is usable.
        public List<string> Validate()
        {
            var problems = new List<string>();
            GridMap grid = ValidateMap(problems);
            if (!LevelRecord.CanHold(id)) problems.Add("id must be lower case letters, digits and underscores, or a win cannot be saved");
            if (!(fastSeconds >= 0f)) problems.Add("fastSeconds must not be negative");
            ValidateNeeds(grid, problems);
            if (slots == null) return problems;
            for (int i = 0; i < slots.Length; i++)
            {
                EnemySlotDef slot = slots[i];
                if (slot == null) problems.Add("slot " + i + " is empty");
                else slot.Validate(i, grid, problems);
            }
            return problems;
        }

        // The check plays one bottle, alone or with one jammer, so nothing else can be asked for.
        void ValidateNeeds(GridMap grid, List<string> problems)
        {
            if (!NeedsItems) return;
            var kinds = new List<KitItem>();
            foreach (NeedDef need in needs)
            {
                if (need == null || !KitCatalogue.TryGet(need.id, out KitItemDef def)) problems.Add("needs has an unknown item '" + need?.id + "'");
                else if (def.Item != KitItem.Bottle && def.Item != KitItem.Jammer) problems.Add("needs has '" + need.id + "', which the level check cannot use");
                else if (kinds.Contains(def.Item)) problems.Add("needs lists '" + need.id + "' twice");
                else if (need.count != 1) problems.Add("needs must ask for exactly one '" + need.id + "', which is all the level check uses");
                else kinds.Add(def.Item);
            }
            if (!kinds.Contains(KitItem.Bottle)) problems.Add("needs has no bottle, and the level check cannot do without one");
            if (lures == null || lures.Length == 0) problems.Add("needs a bottle but has no lure to throw it at");
            else if (grid != null)
                foreach (CellDef lure in lures)
                    if (grid.IsBlocked(new Cell(lure.x, lure.y))) problems.Add("lure " + new Cell(lure.x, lure.y) + " is blocked");
        }

        // Null when the map cannot be parsed; the problems say why.
        GridMap ValidateMap(List<string> problems)
        {
            if (map == null || map.Length == 0)
            {
                problems.Add("map has no rows");
                return null;
            }
            int before = problems.Count;
            int starts = 0;
            int exits = 0;
            for (int row = 0; row < map.Length; row++)
            {
                string line = map[row] ?? "";
                if (line.Length != map[0].Length) problems.Add("map row " + row + " is not " + map[0].Length + " wide");
                for (int col = 0; col < line.Length; col++)
                {
                    char c = line[col];
                    if (c == 'P') starts++;
                    else if (c == 'E') exits++;
                    else if ("#.Cs".IndexOf(c) < 0) problems.Add("map row " + row + ", column " + col + " has unknown tile '" + c + "'");
                }
            }
            if (starts != 1) problems.Add("map needs exactly one start tile, found " + starts);
            if (exits < 1) problems.Add("map needs at least one exit tile");
            return problems.Count == before ? GridMap.Parse(map) : null;
        }
    }

    [Serializable]
    public class NeedDef
    {
        public string id;
        public int count;

        public KitItem Item => KitCatalogue.TryGet(id, out KitItemDef def) ? def.Item : throw new InvalidOperationException("No escape item is called '" + id + "'.");
    }

    [Serializable]
    public class EnemySlotDef
    {
        public string name;
        public string[] allowed;
        public RouteDef[] routes;
        public MountDef[] mounts;
        // Placed on purpose, so it may stand closer to the others than chance would be allowed to.
        public bool crowded;

        internal void Validate(int index, GridMap grid, List<string> problems)
        {
            string label = "slot '" + (string.IsNullOrEmpty(name) ? "#" + index : name) + "'";
            if (allowed == null || allowed.Length == 0)
            {
                problems.Add(label + " allows no enemy kind");
                return;
            }
            bool patrol = false;
            bool camera = false;
            foreach (string kindName in allowed)
            {
                EnemyKind kind;
                if (!Enum.TryParse(kindName, out kind) || !Enum.IsDefined(typeof(EnemyKind), kind))
                {
                    problems.Add(label + " has unknown kind '" + kindName + "'");
                    continue;
                }
                if (kind == EnemyKind.Patrol) patrol = true;
                else camera = true;
            }
            if (patrol) ValidateRoutes(label, grid, problems);
            if (camera) ValidateMounts(label, grid, problems);
        }

        void ValidateRoutes(string label, GridMap grid, List<string> problems)
        {
            if (routes == null || routes.Length == 0)
            {
                problems.Add(label + " allows Patrol but has no route");
                return;
            }
            for (int r = 0; r < routes.Length; r++)
            {
                if (routes[r] == null) problems.Add(label + " route " + r + " is empty");
                else routes[r].Validate(label + " route " + r, grid, problems);
            }
        }

        void ValidateMounts(string label, GridMap grid, List<string> problems)
        {
            if (mounts == null || mounts.Length == 0)
            {
                problems.Add(label + " allows Camera but has no mount");
                return;
            }
            if (grid == null) return;
            for (int m = 0; m < mounts.Length; m++)
            {
                MountDef mount = mounts[m];
                var cell = Cell.Of(new Vec2(mount.x, mount.y));
                string where = label + " mount " + m + " at (" + mount.x.ToString(CultureInfo.InvariantCulture) + ", " + mount.y.ToString(CultureInfo.InvariantCulture) + ")";
                if (!grid.Contains(cell)) problems.Add(where + " is outside the map");
                else if (grid.IsBlocked(cell)) problems.Add(where + " is blocked");
                if (!(mount.sweep >= 0f)) problems.Add(where + " has a negative sweep");
            }
        }
    }

    [Serializable]
    public class RouteDef
    {
        public CellDef[] corners;

        internal void Validate(string label, GridMap grid, List<string> problems)
        {
            if (corners == null || corners.Length < 2)
            {
                problems.Add(label + " needs at least 2 corners");
                return;
            }
            if (grid == null) return;
            bool allInside = true;
            foreach (CellDef c in corners)
            {
                var cell = new Cell(c.x, c.y);
                if (!grid.Contains(cell))
                {
                    problems.Add(label + " corner " + cell + " is outside the map");
                    allInside = false;
                }
                else if (grid.IsBlocked(cell)) problems.Add(label + " corner " + cell + " is blocked");
            }
            if (!allInside) return;
            for (int i = 0; i < corners.Length; i++)
                ValidateLeg(label, grid, corners[i], corners[(i + 1) % corners.Length], problems);
        }

        static void ValidateLeg(string label, GridMap grid, CellDef a, CellDef b, List<string> problems)
        {
            string leg = label + " leg " + new Cell(a.x, a.y) + " to " + new Cell(b.x, b.y);
            if (a.x == b.x && a.y == b.y)
            {
                problems.Add(leg + " repeats the same cell");
                return;
            }
            if (a.x != b.x && a.y != b.y)
            {
                problems.Add(leg + " is not axis-aligned");
                return;
            }
            int dx = Math.Sign(b.x - a.x);
            int dy = Math.Sign(b.y - a.y);
            for (int x = a.x, y = a.y; ; x += dx, y += dy)
            {
                if (grid.IsBlocked(new Cell(x, y)))
                {
                    problems.Add(leg + " crosses a blocked cell");
                    return;
                }
                if (x == b.x && y == b.y) return;
            }
        }
    }

    [Serializable]
    public class CellDef
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class MountDef
    {
        public float x;
        public float y;
        public float facing;
        // Its own half-swing in degrees; zero takes the camera config's.
        public float sweep;
    }
}
