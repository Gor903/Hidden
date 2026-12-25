namespace Hidden.Core
{
    // The two item buttons under the thumb: which finger holds which, where it aims and when it lets go; positions are screen pixels.
    public sealed class KitPad
    {
        public const int Places = 2;
        const int NoFinger = 0;
        const int None = -1;

        struct Place
        {
            public int Slot;
            public bool Thrown;
            public Vec2 Centre;
            public float Radius;
        }

        readonly Place[] places = new Place[Places];
        float fullDrag;
        int finger = NoFinger;
        int held = None;
        // Until the finger has left the button once, coming back to it is not a change of mind.
        bool leftButton;
        bool outside;
        int thrownSlot = None;
        Vec2 thrownAim;
        int tappedSlot = None;

        // The slot whose button is held for a throw, or -1.
        public int HeldSlot => held == None ? None : places[held].Slot;
        public bool Aiming => held != None && outside;
        // The finger came back onto the button, so letting go throws nothing.
        public bool Cancelling => held != None && !outside && leftButton;
        // Share of the full throw, never longer than 1.
        public Vec2 Aim { get; private set; }

        public KitPad() => Bind(null);

        // The left place is for a thrown item and the right one for a tapped item; two of a sort fill both in order.
        public void Bind(Kit kit)
        {
            Cancel();
            for (int i = 0; i < Places; i++) places[i].Slot = None;
            int count = kit == null ? 0 : kit.Count;
            for (int slot = 0; slot < count && slot < Places; slot++)
            {
                bool thrown = KitCatalogue.Of(kit.ItemIn(slot)).Thrown;
                int place = count > 1 ? slot : thrown ? 0 : 1;
                places[place].Slot = slot;
                places[place].Thrown = thrown;
            }
        }

        // The drag is measured from the button's edge to this distance from its centre.
        public void Lay(int place, Vec2 centre, float radius, float fullDrag)
        {
            places[place].Centre = centre;
            places[place].Radius = radius;
            this.fullDrag = fullDrag;
        }

        // The slot shown at a place, or -1 when it is empty.
        public int SlotAt(int place) => places[place].Slot;

        // True on a button, even one with nothing left, so a touch there never becomes the joystick.
        public bool Covers(Vec2 px) => PlaceUnder(px) != None;

        public void Press(int id, Vec2 px)
        {
            int place = PlaceUnder(px);
            if (place == None) return;
            if (!places[place].Thrown)
            {
                tappedSlot = places[place].Slot;
                return;
            }
            if (held != None) return;
            finger = id;
            held = place;
            leftButton = false;
            outside = false;
            Aim = Vec2.Zero;
        }

        public void Drag(int id, Vec2 px)
        {
            if (held == None || id != finger) return;
            Vec2 drag = px - places[held].Centre;
            float length = drag.Length;
            float radius = places[held].Radius;
            outside = length > radius;
            if (!outside)
            {
                Aim = Vec2.Zero;
                return;
            }
            leftButton = true;
            float share = (length - radius) / (fullDrag - radius);
            Aim = drag * ((share < 1f ? share : 1f) / length);
        }

        public void Release(int id)
        {
            if (held == None || id != finger) return;
            if (outside)
            {
                thrownSlot = places[held].Slot;
                thrownAim = Aim;
            }
            LetGo();
        }

        // A touch the system took away throws nothing.
        public void Cancel(int id)
        {
            if (id == finger) LetGo();
        }

        public void Cancel()
        {
            LetGo();
            thrownSlot = None;
            tappedSlot = None;
        }

        public bool TryTakeThrow(out int slot, out Vec2 aim)
        {
            slot = thrownSlot;
            aim = thrownAim;
            thrownSlot = None;
            return slot != None;
        }

        public bool TryTakeTap(out int slot)
        {
            slot = tappedSlot;
            tappedSlot = None;
            return slot != None;
        }

        void LetGo()
        {
            finger = NoFinger;
            held = None;
            outside = false;
            leftButton = false;
            Aim = Vec2.Zero;
        }

        int PlaceUnder(Vec2 px)
        {
            for (int i = 0; i < Places; i++)
                if (places[i].Slot != None && Vec2.Distance(px, places[i].Centre) <= places[i].Radius) return i;
            return None;
        }
    }
}
