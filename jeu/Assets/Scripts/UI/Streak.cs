using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Série de coups du joueur : compteur qui grossit et change de couleur, avec le temps qu'il reste pour la tenir.</summary>
    public sealed class Streak
    {
        private const float Keep = 2.4f, PopTime = 0.22f, Width = 118, Tilt = 5, Least = 3, Gap = 0.24f;
        private static readonly int[] Steps = { 10, 25, 50, 100, 200 };
        private static readonly string[] Praises = { "Joli !", "Ça chauffe !", "Carton plein !", "Inarrêtable !", "Légendaire !" };
        private static readonly Color[] Tones = { Ui.Light, Ui.Sun, Ui.SunCell, Ui.Pink, Ui.Acid, Ui.Mint };

        private readonly RectTransform root, fill;
        private readonly ShapeGraphic bar;
        private readonly Text count, label;
        private float left, age, gap;
        private int shown;

        /// <summary>Coups d'affilée en cours.</summary>
        public int Count { get; private set; }

        public Streak(Transform parent)
        {
            root = Ui.Node("Serie", parent);
            Ui.Place(root, 0, 0.62f, 14, 0, Width, 66);
            root.localRotation = Quaternion.Euler(0, 0, Tilt);
            count = Ui.Label(root, Ui.Title, 38, Ui.Light, TextAnchor.LowerLeft);
            Ui.Contour(count, Ui.Night, 2);
            Ui.Place(count.rectTransform, 0, 1, 0, 0, Width, 44);
            count.rectTransform.pivot = new Vector2(0, 0.5f);
            count.rectTransform.anchoredPosition = new Vector2(0, -22);
            label = Ui.Label(root, Ui.Strong, 14, Ui.Light, TextAnchor.UpperLeft, "coups d’affilée");
            Ui.Contour(label, Ui.Night, 1);
            Ui.Place(label.rectTransform, 0, 1, 2, -44, Width, 18);
            ShapeGraphic back = Ui.Panel(root, "Temps", Ui.Night);
            Ui.Place(back.rectTransform, 0, 0, 0, 0, Width - 20, 6);
            bar = Ui.Panel(Ui.Stretch(Ui.Node("Interieur", back.transform), 1), "Reste", Ui.Light);
            fill = Ui.Stretch(bar.rectTransform);
            Clear();
        }

        /// <summary>Série à gauche, ou à droite quand la gauche est prise.</summary>
        public void Place(bool right) => Ui.Place(root, right ? 1 : 0, 0.62f, right ? -14 : 14, 0, Width, 66);

        public void Clear()
        {
            Count = shown = 0;
            left = 0;
            root.gameObject.SetActive(false);
        }

        /// <summary>Compte un coup, au plus un par <see cref="Gap"/> : un rayon continu ne file pas plus vite qu'une arme. Rend l'encouragement du palier franchi, ou nul.</summary>
        public string Add()
        {
            left = Keep;
            if (gap > 0) return null;
            gap = Gap;
            Count++;
            age = 0;
            int step = System.Array.IndexOf(Steps, Count);
            return step < 0 ? null : Praises[step];
        }

        /// <summary>Un coup encaissé casse la série.</summary>
        public void Break() => left = Mathf.Min(left, 0.01f);

        public void Tick(float dt)
        {
            gap -= dt;
            if (Count == 0) return;
            left -= dt;
            age += dt;
            if (left <= 0) { Clear(); return; }
            if (Count < Least) return;
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (shown != Count)
            {
                shown = Count;
                count.text = "×" + Count;
                int tier = 0;
                while (tier < Steps.Length && Count >= Steps[tier]) tier++;
                count.color = bar.color = Tones[tier];
            }
            fill.anchorMax = new Vector2(Mathf.Clamp01(left / Keep), 1);
            float pop = Ui.ReduceMotion ? 0 : Mathf.Clamp01(1 - age / PopTime), scale = 1 + 0.38f * pop * pop;
            count.rectTransform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
