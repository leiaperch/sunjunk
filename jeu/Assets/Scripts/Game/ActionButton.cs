using System;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Gros bouton dont le libellé et l'état ouvert ou fermé changent.</summary>
    internal sealed class ActionButton
    {
        private static readonly Color Shut = Ui.Hex(0x1a0d36);

        public readonly Button Button;
        private readonly Text label;
        private readonly ShapeGraphic face, edge;

        public ActionButton(Transform parent, string name, int size, Action onClick)
        {
            Button = Ui.Block(parent, name, size, Ui.Sun, Ui.SunCell, Ui.Night, onClick);
            label = Button.GetComponentInChildren<Text>();
            face = Button.transform.Find("Face").GetComponent<ShapeGraphic>();
            edge = Button.transform.Find("Tranche").GetComponent<ShapeGraphic>();
        }

        public RectTransform Box => (RectTransform)Button.transform;

        public void Set(string text, bool open)
        {
            label.text = text;
            Button.interactable = open;
            face.color = open ? Ui.Sun : Ui.Night2;
            edge.color = open ? Ui.SunCell : Shut;
            label.color = open ? Ui.Night : Ui.Light;
        }
    }
}
