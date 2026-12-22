using System;
using Northlight.Fitting;
class OutfitCheck
{
    static void Main()
    {
        int count = 0;
        for (int hat = -1; hat < 4; hat++)
        for (int flags = 0; flags < 4; flags++)
        for (int i = 0; i < 6; i++)
        {
            var outfit = new Outfit();
            if (hat >= 0) outfit.Toggle((Garment)hat);
            if ((flags & 1) != 0) outfit.Toggle(Garment.Scarf);
            if ((flags & 2) != 0) outfit.Toggle(Garment.Vest);
            outfit.Toggle((Garment)i);
            for (int j = 0; j < 6; j++)
            {
                bool expected = j < 4 ? (i < 4 ? i == j && i != hat : j == hat)
                    : (((flags & (1 << (j - 4))) != 0) ^ (i == j));
                if (outfit.IsWorn((Garment)j) != expected) throw new Exception("Selection failed");
            }
            outfit.Clear();
            for (int j = 0; j < 6; j++)
                if (outfit.IsWorn((Garment)j)) throw new Exception("Clear failed");
            count++;
        }
        Console.WriteLine($"Passed {count} selections and resets.");
    }
}
