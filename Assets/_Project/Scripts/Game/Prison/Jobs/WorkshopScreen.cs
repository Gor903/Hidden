using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The workshop: a tap on the lowest number left stamps that plate; any other only shakes.
    public sealed class WorkshopScreen : JobScreen<PlateStamp, WorkshopLayout>
    {
        const int Nobody = -1;

        readonly Image[] plates = new Image[WorkshopLayout.MostPlates];
        readonly Image[] ticks = new Image[WorkshopLayout.MostPlates];
        readonly Text[] numbers = new Text[WorkshopLayout.MostPlates];
        Image bed, sample;
        Text sampleNumber;
        JobPiece head;
        int shaken = Nobody;
        float shakeLeft;

        public override string Job => JobCatalogue.Workshop;
        protected override string CountKey => Strings.Key.WorkshopStamped;
        protected override string HintKey => Strings.Key.WorkshopHint;
        protected override string DoneKey => Strings.Key.WorkshopDone;

        // The plate that shakes now, or -1.
        public int Shaken => shaken;
        public string SampleText => sampleNumber.text;

        public bool Ticked(int plate) => ticks[plate].enabled;

        protected override WorkshopLayout MakeLayout(float width, float height) => new WorkshopLayout(width, height);

        protected override void BuildGame()
        {
            bed = ShopUi.Picture(content, "Bed", square, view.wall);
            sample = ShopUi.Picture(content, "Sample", jobArt.work_plate, Color.white);
            sampleNumber = Written(sample, PlateWords);
            head = new JobPiece(ShopUi.Picture(content, "Press", jobArt.work_press, Color.white));
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i] = ShopUi.Picture(content, "Plate" + i, jobArt.work_plate, Color.white);
                numbers[i] = Written(plates[i], PlateWords);
                ticks[i] = ShopUi.Picture(plates[i].transform, "Tick", jobArt.sign_tick, Color.white);
            }
        }

        // The number's place on a plate, as shares of its picture from the lower left corner.
        static readonly Rect PlateWords = new Rect(0.08f, 0.1f, 0.84f, 0.8f);

        protected override void PlaceGame()
        {
            ShopUi.Place(bed.rectTransform, Layout.Bed);
            AtPoint(sample, WorkshopLayout.SampleUnit * Unit, Middle(Layout.Sample));
            Sized(sampleNumber, WorkshopLayout.SampleFont);
            for (int i = 0; i < plates.Length; i++)
            {
                Sized(numbers[i], WorkshopLayout.NumberFont);
                // On the plate's lower right corner, clear of the number.
                Box plate = Layout.Plate(i);
                ShopUi.Fit(ticks[i], WorkshopLayout.PlateUnit * Unit, plate.W * WorkshopLayout.TickAcross, -plate.H * WorkshopLayout.TickUp);
            }
        }

        protected override void ShowGame()
        {
            shaken = Nobody;
            for (int i = 0; i < plates.Length; i++)
            {
                bool used = i < Task.Total;
                plates[i].gameObject.SetActive(used);
                if (!used) continue;
                numbers[i].text = Strings.Get(Strings.Key.JobNumber, Task.Number(i));
                ShowPlate(i);
                PutPlate(i, 0f);
            }
            ShowSample();
            head.Put(Middle(Layout.HeadUp));
            ApplyHead();
        }

        void ShowPlate(int i)
        {
            bool stamped = Task.Stamped(i);
            ticks[i].enabled = stamped;
            plates[i].color = new Color(1f, 1f, 1f, stamped ? view.prison.stampedAlpha : 1f);
        }

        void PutPlate(int i, float aside) => AtPoint(plates[i], WorkshopLayout.PlateUnit * Unit, Middle(Layout.Plate(i)) + new Vector2(aside * Unit, 0f));

        void ShowSample() => sampleNumber.text = Task.Count == 0 ? string.Empty : Strings.Get(Strings.Key.JobNumber, Task.Last);

        void ApplyHead() => AtPoint(head.Image, WorkshopLayout.PressUnit * Unit, head.Position);

        protected override void Animate(float dt)
        {
            if (head.Glide(Travel(dt))) ApplyHead();
            if (shaken == Nobody) return;
            shakeLeft = Mathf.Max(0f, shakeLeft - dt);
            float share = shakeLeft / WorkshopLayout.ShakeSeconds;
            PutPlate(shaken, Mathf.Sin(share * WorkshopLayout.ShakeTurns * 2f * Mathf.PI) * share * WorkshopLayout.ShakeWidth);
            if (shakeLeft <= 0f) shaken = Nobody;
        }

        // A tap is the whole move, so nothing is ever held.
        protected override bool Take(Vector2 at)
        {
            for (int i = 0; i < Task.Total; i++)
            {
                if (!Holds(Layout.Plate(i), at) || Task.Stamped(i)) continue;
                if (Task.Stamp(i)) Stamp(i);
                else Shake(i);
                break;
            }
            return false;
        }

        void Stamp(int i)
        {
            StopShaking();
            ShowPlate(i);
            ShowSample();
            head.Position = Middle(Layout.HeadDown);
            head.Target = Middle(Layout.HeadUp);
            head.Gliding = true;
            ApplyHead();
        }

        void Shake(int i)
        {
            StopShaking();
            shaken = i;
            shakeLeft = WorkshopLayout.ShakeSeconds;
        }

        void StopShaking()
        {
            if (shaken != Nobody) PutPlate(shaken, 0f);
            shaken = Nobody;
        }
    }
}
