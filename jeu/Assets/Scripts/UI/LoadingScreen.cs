using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Écran de chargement : image plein écran, titre, barre de progression et un conseil.</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        private const float FadeTime = 0.25f, Margin = 24, BarHeight = 14, TipHeight = 54, TitleHeight = 70;
        private static readonly Vector2[] Full = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        private static readonly string[] Tips =
        {
            "Au soleil, les géants se rechargent. À l’ombre, ils sont fragiles.",
            "Rabats une fleur solaire pour faire de l’ombre.",
            "Dans la Traversée, douze étoiles ouvrent l’arène suivante.",
            "Reste à côté d’un allié à terre pour le relever.",
            "La portière plantée de Roz assomme le géant qui fonce dedans.",
            "Pousse le tacot en restant à côté de lui.",
            "En Plein soleil, l’équipe la plus nombreuse charge la machine.",
            "Les bidons sautent. Ne reste pas à côté.",
        };

        private RectTransform bar, zone;
        private CanvasGroup group;
        private float fading = -1;
        private Vector2 lastScreen;
        private Rect lastSafe;

        /// <param name="picture">Image recadrée pour remplir l'écran, ou null pour un fond uni.</param>
        public static LoadingScreen Create(Transform canvas, Texture picture)
        {
            RectTransform root = Ui.Stretch(Ui.Node("Chargement", canvas));
            var screen = root.gameObject.AddComponent<LoadingScreen>();
            screen.Build(root, picture);
            return screen;
        }

        /// <param name="progress">Avancement de 0 à 1.</param>
        public void Set(float progress)
        {
            // Unity rend null un objet détruit : Set après Hide reste sans effet.
            if (bar != null) bar.anchorMax = new Vector2(Mathf.Clamp01(progress), 1);
        }

        public void Hide()
        {
            if (fading >= 0) return;
            if (Ui.ReduceMotion) Destroy(gameObject);
            else fading = FadeTime;
        }

        private void Build(RectTransform root, Texture picture)
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            ShapeGraphic back = Ui.Panel(root, "Fond", Ui.Night);
            back.raycastTarget = true;
            Ui.Stretch(back.rectTransform);
            var image = Ui.Node("Image", root).gameObject.AddComponent<PictureGraphic>();
            image.raycastTarget = false;
            Ui.Stretch(image.rectTransform);
            image.Set(picture, Full);

            zone = Ui.Node("Zone sûre", root);
            ShapeGraphic head = Ui.Panel(zone, "Bandeau du titre", Ui.Fade(Ui.Night, 0.86f), Ui.PauseCut);
            Band(head.rectTransform, 1, -Margin, TitleHeight);
            Text title = Ui.Label(head.transform, Ui.Title, 44, Ui.Sun, TextAnchor.MiddleCenter, "SUNJUNK");
            Ui.Stretch(title.rectTransform);

            ShapeGraphic foot = Ui.Panel(zone, "Bandeau du conseil", Ui.Fade(Ui.Night, 0.86f), Ui.PauseCut);
            Band(foot.rectTransform, 0, Margin, TipHeight + BarHeight + 28);
            Text tip = Ui.Label(foot.transform, Ui.Strong, 15, Ui.Light, TextAnchor.MiddleCenter, Tips[Random.Range(0, Tips.Length)]);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            Band(tip.rectTransform, 1, -6, TipHeight);
            ShapeGraphic track = Ui.Panel(foot.transform, "Barre", Ui.Night2);
            Band(track.rectTransform, 0, 14, BarHeight);
            bar = Ui.Stretch(Ui.Panel(track.transform, "Avancement", Ui.Mint).rectTransform);
            Set(0);
            Fit();
            root.SetAsLastSibling();
        }

        /// <summary>Bande sur toute la largeur moins les marges, ancrée en haut (1) ou en bas (0).</summary>
        private static void Band(RectTransform rect, float side, float y, float height)
        {
            rect.anchorMin = new Vector2(0, side);
            rect.anchorMax = new Vector2(1, side);
            rect.pivot = new Vector2(0.5f, side);
            rect.anchoredPosition = new Vector2(0, y);
            rect.sizeDelta = new Vector2(-Margin * 2, height);
        }

        private void Fit()
        {
            lastScreen = Ui.Display;
            lastSafe = Ui.Safe;
            zone.anchorMin = new Vector2(lastSafe.xMin / lastScreen.x, lastSafe.yMin / lastScreen.y);
            zone.anchorMax = new Vector2(lastSafe.xMax / lastScreen.x, lastSafe.yMax / lastScreen.y);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            if (lastScreen != Ui.Display || lastSafe != Ui.Safe) Fit();
            if (fading < 0) return;
            fading -= Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(fading / FadeTime);
            if (fading <= 0) Destroy(gameObject);
        }
    }
}
