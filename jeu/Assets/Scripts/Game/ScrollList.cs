using Coop.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Zone défilante verticale, qui suit le focus au clavier et à la manette.</summary>
    internal sealed class ScrollList
    {
        /// <summary>Marge interne qui laisse la place au cadre de focus.</summary>
        public const float Pad = 6;
        private const float Speed = 30;

        public readonly RectTransform View, Content;
        private GameObject followed;

        public ScrollList(Transform parent)
        {
            View = Ui.Node("Liste", parent);
            Image drag = View.gameObject.AddComponent<Image>();
            drag.color = Color.clear;
            View.gameObject.AddComponent<RectMask2D>();
            Content = Ui.Node("Contenu", View);
            var scroll = View.gameObject.AddComponent<ScrollRect>();
            scroll.content = Content;
            scroll.viewport = View;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = Speed;
        }

        /// <summary>Largeur utile, hors marges internes.</summary>
        public float Width => View.sizeDelta.x - Pad * 2;

        public void Place(float x, float top, float width, float height) => Ui.Place(View, 0, 1, x - Pad, -top, width + Pad * 2, height);

        public void Fit(float height) => Ui.Place(Content, 0, 1, 0, Content.anchoredPosition.y, View.sizeDelta.x, height + Pad * 2);

        public void Rewind()
        {
            Content.anchoredPosition = Vector2.zero;
            followed = null;
        }

        /// <summary>Place un élément depuis le coin haut gauche du contenu.</summary>
        public static void Put(RectTransform item, float x, float y, float width, float height) => Ui.Place(item, 0, 1, Pad + x, -Pad - y, width, height);

        /// <summary>Ramène dans la vue l'élément qui prend le focus, sans écran tactile.</summary>
        public void Follow()
        {
            if (Touchscreen.current != null || EventSystem.current == null) return;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == followed) return;
            followed = selected;
            if (selected == null || !selected.transform.IsChildOf(Content)) return;
            var item = (RectTransform)selected.transform;
            // Pivot du contenu en haut : la distance au sommet est l’ordonnée locale inversée.
            float middle = -Content.InverseTransformPoint(item.TransformPoint(item.rect.center)).y;
            float half = item.rect.height / 2 + Pad, at = Content.anchoredPosition.y;
            float shown = View.rect.height;
            float goal = Mathf.Clamp(at, middle + half - shown, middle - half);
            Content.anchoredPosition = new Vector2(0, Mathf.Clamp(goal, 0, Mathf.Max(0, Content.rect.height - shown)));
        }

        /// <summary>Rend une carte atteignable au focus même quand son bouton est fermé.</summary>
        public static void Reachable(ShapeGraphic face, Vector2[] cut)
        {
            face.raycastTarget = true;
            var stop = face.gameObject.AddComponent<Selectable>();
            stop.targetGraphic = face;
            stop.transition = Selectable.Transition.None;
            ShapeGraphic ring = Ui.Shape(face.transform, "Focus", Ui.Light);
            ring.SetPolygon(cut, 3);
            Ui.Stretch(ring.rectTransform, -5);
            ring.gameObject.SetActive(false);
            face.gameObject.AddComponent<ButtonFeedback>().Ring = ring.gameObject;
        }
    }
}
