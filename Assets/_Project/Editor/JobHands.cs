using System;
using Hidden.Core;
using Hidden.Game;
using UnityEngine;

namespace Hidden.Editor
{
    // Plays the jobs through their own touch methods, for the frame capture and the tests that have no thumb; every move is the right one.
    public static class JobHands
    {
        // Enough for any job of the shipped size, so a move that does nothing fails instead of hanging.
        const int MostMoves = 500;
        const int Strokes = 4;
        const float Tick = 1f / 60f;

        // The next right move: where the finger comes down, where it goes and where it leaves.
        public static Vector2[] Move(JobScreen screen)
        {
            switch (screen)
            {
                case LaundryScreen laundry:
                    var sort = (LaundrySort)laundry.Running;
                    return new[] { Middle(laundry.Layout.Piece(0)), Middle(laundry.Layout.Basket((int)sort.KindOf(sort.At(0)))) };
                case MailScreen mail:
                    return new[] { Middle(mail.Layout.Letter(0)), Middle(mail.Layout.Hole(((MailSort)mail.Running).At(0))) };
                case CookingScreen cooking:
                    var soup = (SoupCooking)cooking.Running;
                    return new[] { Middle(cooking.Layout.Ingredient((int)soup.At(soup.Added))), Middle(cooking.Layout.PotFrame) };
                case DishesScreen dishes:
                    return Rub(((DishWash)dishes.Running).Plate, Middle(dishes.Layout.Plate), dishes.Layout.Unit);
                case CleaningScreen cleaning:
                    return Rub(((FloorMop)cleaning.Running).Spots, new Vector2(cleaning.Layout.Floor.X, cleaning.Layout.Floor.Y), cleaning.Layout.Unit);
                case WorkshopScreen workshop:
                    return new[] { Middle(workshop.Layout.Plate(((PlateStamp)workshop.Running).Next)) };
                case LibraryScreen library:
                    var shelves = (BookShelves)library.Running;
                    int from = 0;
                    while (shelves.InPlace(from)) from++;
                    return new[] { Middle(library.Layout.Place(from)), Middle(library.Layout.Place(shelves.PlaceOf(from))) };
                case GardenScreen garden:
                    return new[] { Middle(garden.Layout.Cell(((PlantCare)garden.Running).Next)) };
                default:
                    throw new ArgumentOutOfRangeException(nameof(screen), screen.Job, "Nobody plays this job.");
            }
        }

        // Some strokes left and right over the first spot still there.
        static Vector2[] Rub(RubSpots spots, Vector2 origin, float unit)
        {
            int spot = 0;
            while (spots.Left(spot) <= 0f) spot++;
            Vector2 middle = origin + new Vector2(spots.At(spot).X, spots.At(spot).Y) * unit;
            var path = new Vector2[Strokes + 1];
            for (int i = 0; i < path.Length; i++) path[i] = middle + new Vector2((i % 2 == 0 ? -1f : 1f) * spots.Radius(spot) * unit, 0f);
            return path;
        }

        public static void Play(JobScreen screen)
        {
            Vector2[] path = Move(screen);
            screen.Grab(path[0]);
            for (int i = 1; i < path.Length; i++) screen.Drag(path[i]);
            int before = screen.Running.Count;
            for (int waited = 0; waited < MostMoves && HasToWait(screen, before); waited++) screen.Step(Tick);
            screen.Release(path[path.Length - 1]);
        }

        // A plant drinks only while the can is held on it.
        public static bool HasToWait(JobScreen screen, int before) => screen is GardenScreen && screen.IsHolding && screen.Running.Count == before;

        // Until that much is done.
        public static void PlayTo(JobScreen screen, int count)
        {
            for (int i = 0; screen.Running.Count < count; i++)
            {
                if (i == MostMoves || screen.Running.TimeUp) throw new InvalidOperationException("The hand is stuck at " + screen.Running.Count + " of " + count + " in " + screen.Job + ".");
                Play(screen);
            }
        }

        public static void PlayAll(JobScreen screen) => PlayTo(screen, screen.Running.Total);

        public static Vector2 Middle(Box box) => new Vector2(box.X + box.W / 2f, box.Y + box.H / 2f);
    }

    // The same moves at a human pace, one tick at a time, for the sequences.
    public sealed class JobThumb
    {
        const int LegTicks = 12;
        const int RestTicks = 5;

        readonly JobScreen screen;
        Vector2[] path;
        int tick;
        int before;

        public JobThumb(JobScreen screen) => this.screen = screen;

        public void Step(float dt)
        {
            if (!screen.Running.Over) Finger();
            screen.Step(dt);
        }

        void Finger()
        {
            if (path == null)
            {
                path = JobHands.Move(screen);
                tick = 0;
                before = screen.Running.Count;
                screen.Grab(path[0]);
                return;
            }
            if (path.Length == 1 && JobHands.HasToWait(screen, before)) return;
            tick++;
            int leg = (tick - 1) / LegTicks;
            if (leg < path.Length - 1) screen.Drag(Vector2.Lerp(path[leg], path[leg + 1], (float)(tick - leg * LegTicks) / LegTicks));
            else if (screen.IsHolding) screen.Release(path[path.Length - 1]);
            else if (tick >= (path.Length - 1) * LegTicks + RestTicks) path = null;
        }
    }
}
