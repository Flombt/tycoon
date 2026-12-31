using System;

namespace MobileTycoon.Park
{
    // The production chain: a visit may use one good and make another.
    // The stock follows the same rule as the places: it is taken when the visit is
    // booked, so a line never waits for a delivery and two guests never share a unit.
    public sealed partial class ParkSession
    {
        int[] takes, gives;             // index of the good, -1 for none

        void Wire()
        {
            int Good(string id) => string.IsNullOrEmpty(id) ? -1 : Array.FindIndex(Site.goods, g => g.id == id);
            takes = Array.ConvertAll(Site.facilities, f => Good(f.takes));
            gives = Array.ConvertAll(Site.facilities, f => Good(f.gives));
        }

        public int Takes(int facility) => takes[facility];
        public int Gives(int facility) => gives[facility];
        public int Stock(int good) => state.stocks[good];
        public long Made(int good) => state.made[good];

        public int Room(int good)
        {
            int room = Site.goods[good].room;
            for (int i = 0; i < gives.Length; i++)
                if (gives[i] == good && state.facilities[i].level > 0) room += Spec(i, state.facilities[i].level).store;
            return room;
        }

        // False: the building is open but short of what it uses. Nobody is sent there.
        public bool Supplied(int facility) => takes[facility] < 0 || state.stocks[takes[facility]] >= Site.facilities[facility].takesCount;

        // A good exists for the player once somebody in the park can make it.
        public bool Known(int good)
        {
            for (int i = 0; i < gives.Length; i++) if (gives[i] == good && state.facilities[i].level > 0) return true;
            return false;
        }

        void Draw(int facility)
        {
            if (takes[facility] >= 0) state.stocks[takes[facility]] -= Site.facilities[facility].takesCount;
        }

        // What does not fit is lost, never owed: a full store simply stops growing.
        void Deliver(int facility)
        {
            int good = gives[facility];
            if (good < 0) return;
            int count = Site.facilities[facility].givesCount;
            state.made[good] += count;
            state.stocks[good] = Math.Max(state.stocks[good], Math.Min(Room(good), state.stocks[good] + count));
        }
    }
}
