using System;
using UnityEngine;
namespace Northlight.Fitting
{
    public sealed class Wardrobe : MonoBehaviour
    {
        public static readonly string[] Names = { "Федора", "Кепка", "Цилиндр", "Панама", "Шарф", "Жилет" };
        public readonly Outfit Current = new Outfit();
        public event Action Changed;
        GameObject[] pieces;
        Transform mannequin;

        public void Attach(Transform body)
        {
            if (body == mannequin) return;
            pieces = Atelier.Dress(body);
            mannequin = body;
            Refresh();
        }

        public void Select(Garment item)
        {
            Current.Toggle(item);
            Refresh();
        }

        public void Wear(Garment item)
        {
            if (!Current.IsWorn(item)) Select(item);
        }

        public void Clear()
        {
            Current.Clear();
            Refresh();
        }

        void Refresh()
        {
            if (pieces != null)
                for (int i = 0; i < pieces.Length; i++)
                    if (pieces[i]) pieces[i].SetActive(Current.IsWorn((Garment)i));
            Changed?.Invoke();
        }
    }
}
