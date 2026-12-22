using System;
namespace Northlight.Fitting
{
    public enum Garment { Fedora, Cap, TopHat, Bucket, Scarf, Vest }
    public sealed class Outfit
    {
        public Garment? Headwear { get; private set; }
        public bool Scarf { get; private set; }
        public bool Vest { get; private set; }
        public bool IsWorn(Garment item) => item == Garment.Scarf ? Scarf :
            item == Garment.Vest ? Vest : Headwear == item;

        public void Toggle(Garment item)
        {
            if (item == Garment.Scarf) Scarf = !Scarf;
            else if (item == Garment.Vest) Vest = !Vest;
            else if (item >= Garment.Fedora && item <= Garment.Bucket)
                Headwear = Headwear == item ? (Garment?)null : item;
            else throw new ArgumentOutOfRangeException(nameof(item));
        }

        public void Clear()
        {
            Headwear = null;
            Vest = Scarf = false;
        }
    }
}
