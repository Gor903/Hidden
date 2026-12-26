using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The walk around the prison: cells are always safe, being seen in the corridor costs one request and nothing else.
    public sealed class PrisonSim
    {
        const int Nobody = -1;

        readonly PrisonConfig config;
        readonly StealthConfig stealth;
        readonly List<Cell> path;
        readonly GridPath.Scratch scratch;
        // Null when prisoners only have small jobs to give.
        readonly OfferMaker maker;
        // The prisoner whose job was just left; he waits until the player has stepped away from him.
        int leftRoom = Nobody;
        // The bed's screen was just closed; it opens again only after the player has stepped away.
        bool leftBed;

        public PrisonMap Map { get; }
        public Letters Letters { get; }
        public Officer Guard { get; private set; }
        public Vec2 PlayerPosition { get; private set; }
        public Stance Stance { get; private set; }
        public PrisonState State { get; private set; }
        // Whose request being seen cost, or -1 when nobody was asking.
        public int LostRoom { get; private set; } = Nobody;
        // Whom he stands at while the state is AtPrisoner or Bringing.
        public int JobRoom { get; private set; } = Nobody;
        // Told from outside, because the walk knows nothing of money or days.
        public bool GiftWaits { get; set; }
        // Who waits for the thing the player has with him, or -1.
        public int ThingRoom => maker == null ? Nobody : maker.ThingRoom;
        public bool PlayerSafe => Map.RoomAt(PlayerPosition) != PrisonMap.Corridor;

        public PrisonSim(PrisonConfig config, StealthConfig stealth, ulong seed, OfferMaker maker = null)
        {
            this.config = config;
            this.stealth = stealth;
            this.maker = maker;
            Map = new PrisonMap(config);
            Letters = new Letters(config, new Rng(seed), maker);
            path = new List<Cell>(Map.Floor.Width * Map.Floor.Height);
            scratch = new GridPath.Scratch(Map.Floor);
            ReturnHome();
        }

        // The player in his own cell and the guard calm and walking away; the open requests stay.
        public void ReturnHome()
        {
            PlayerPosition = Map.Home;
            Stance = Stance.Still;
            State = PrisonState.Walking;
            JobRoom = leftRoom = Nobody;
            leftBed = false;
            Guard = new Officer(Map.Sight, Patrol(), stealth.officer.View(), stealth);
        }

        PatrolSchedule Patrol()
        {
            float leg = Vec2.Distance(Map.PatrolTop, Map.PatrolBottom) / config.patrolSpeed;
            return new PatrolSchedule(new[] { Map.PatrolTop, Map.PatrolBottom }, config.patrolSpeed, config.patrolWaitSeconds,
                stealth.officer.turnSpeed, leg * config.patrolStart);
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (State != PrisonState.Walking) return;
            Move(stick, dt);
            int room = Map.RoomAt(PlayerPosition);
            Watch(room == PrisonMap.Corridor, dt);
            if (State != PrisonState.Walking) return;
            Letters.Tick(dt, room);
            Meet(room);
            ReachBed(room);
        }

        void Move(Vec2 stick, float dt)
        {
            float push = stick.Length;
            Stance = MoveModel.StanceOf(push, stealth.move);
            if (Stance == Stance.Still) return;
            float distance = MoveModel.SpeedOf(Stance, stealth.move) * dt;
            PlayerPosition = MoveModel.Slide(Map.Floor, PlayerPosition, stick * (distance / push), stealth.move.radius);
        }

        // A player in a cell does not exist for the guard, whatever the lines of sight say; even a touch needs the corridor.
        void Watch(bool exposed, float dt)
        {
            Vec2 at = exposed ? Map.ToSight(PlayerPosition) : new Vec2(float.MaxValue, float.MaxValue);
            Guard.Tick(at, exposed ? MoveModel.RangeMultiplier(Stance, false, stealth.visibility) : 0f, dt);
            if (!exposed || Guard.State != OfficerState.Alert) return;
            LostRoom = Nearest();
            if (LostRoom != Nobody) Letters.Remove(LostRoom);
            ReturnHome();
            State = PrisonState.Seen;
        }

        // The open request with the shortest walk from the player, or -1.
        int Nearest()
        {
            int best = Nobody;
            int shortest = int.MaxValue;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                if (!Letters.Open(room) || !GridPath.Find(Map.Floor, Cell.Of(PlayerPosition), Cell.Of(Map.Spot(room)), path, scratch)) continue;
                if (path.Count >= shortest) continue;
                shortest = path.Count;
                best = room;
            }
            return best;
        }

        void Meet(int room)
        {
            bool near = room > 0 && Vec2.Distance(PlayerPosition, Map.Prisoner(room)) <= config.reachDistance;
            if (!near) leftRoom = Nobody;
            else if (room != leftRoom && (room == ThingRoom || Letters.Open(room)))
            {
                Stance = Stance.Still;
                JobRoom = room;
                State = room == ThingRoom ? PrisonState.Bringing : PrisonState.AtPrisoner;
            }
        }

        void ReachBed(int room)
        {
            bool near = room == 0 && PlayerPosition.X - Map.BedX <= config.bedReach;
            if (!near) leftBed = false;
            else if (GiftWaits && !leftBed)
            {
                Stance = Stance.Still;
                State = PrisonState.AtBed;
            }
        }

        // The gift's screen was closed, whether the gift was taken or not.
        public void LeaveBed()
        {
            if (State != PrisonState.AtBed) return;
            leftBed = true;
            State = PrisonState.Walking;
        }

        // The popup was read.
        public void Continue()
        {
            if (State == PrisonState.Seen) State = PrisonState.Walking;
        }

        // His offer was taken, so nobody else needs to ask for the same.
        public void Accept()
        {
            if (State != PrisonState.AtPrisoner) return;
            Letters.RemoveAll(Letters.Offer(JobRoom).Kind);
            EndJob(true);
        }

        // A finished job or a refusal uses the request up; one left open waits for when the player comes back.
        public void EndJob(bool finished)
        {
            if (State != PrisonState.AtPrisoner && State != PrisonState.Bringing) return;
            if (finished) Letters.Remove(JobRoom);
            leftRoom = JobRoom;
            JobRoom = Nobody;
            State = PrisonState.Walking;
        }
    }
}
