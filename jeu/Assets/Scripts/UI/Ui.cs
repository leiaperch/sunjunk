using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Fabrique uGUI et palette du prototype.</summary>
    public static class Ui
    {
        public static readonly Color Night = Hex(0x2a1650);
        public static readonly Color Night2 = Hex(0x42247a);
        public static readonly Color Light = Hex(0xfff6e0);
        public static readonly Color Acid = Hex(0xc9f53a);
        public static readonly Color Sun = Hex(0xffd21f);
        public static readonly Color SunCell = Hex(0xff8a1f);
        public static readonly Color Pink = Hex(0xff4f9a);
        public static readonly Color Mint = Hex(0x3ae0a4);
        public static readonly Color Danger = Hex(0xff5470);
        public static readonly Color Soft = Hex(0xff9fb0);
        public static readonly Color Armored = Hex(0xd8caff);
        public static readonly Color AllyArrow = Hex(0xff8fa8);

        /// <summary>Polices à affecter avant tout usage : Bungee, Barlow 600, Barlow 800.</summary>
        public static Font Title;
        public static Font Body;
        public static Font Strong;

        /// <summary>Coupe les animations de l'interface ; suit par défaut le réglage Android des animations.</summary>
        public static bool ReduceMotion = SystemReducesMotion();

        internal static readonly Vector2[] PlaqueCut = { new Vector2(0, 0.1f), new Vector2(0.97f, 0), new Vector2(1, 0.88f), new Vector2(0.03f, 1) };
        internal static readonly Vector2[] PauseCut = { new Vector2(0, 0.06f), new Vector2(0.96f, 0), new Vector2(1, 0.94f), new Vector2(0.05f, 1) };
        /// <summary>Partie haute de PauseCut, jusqu'à la fraction donnée.</summary>
        internal static Vector2[] PauseHead(float to) => new[] { PauseCut[0], PauseCut[1], new Vector2(PauseRight(to), to), new Vector2(PauseLeft(to), to) };
        /// <summary>Partie basse de PauseCut, depuis la fraction donnée.</summary>
        internal static Vector2[] PauseFoot(float from) => new[] { new Vector2(PauseLeft(from), from), new Vector2(PauseRight(from), from), PauseCut[2], PauseCut[3] };
        private static float PauseLeft(float y) => Mathf.Lerp(PauseCut[0].x, PauseCut[3].x, Mathf.InverseLerp(PauseCut[0].y, PauseCut[3].y, y));
        private static float PauseRight(float y) => Mathf.Lerp(PauseCut[1].x, PauseCut[2].x, Mathf.InverseLerp(PauseCut[1].y, PauseCut[2].y, y));
        internal static readonly Vector2[] LifeCut = { new Vector2(0, 0), new Vector2(1, 0.12f), new Vector2(0.99f, 1), new Vector2(0.01f, 0.88f) };

        public const float PlaqueHeight = 56;

        internal static Color Hex(int rgb, float alpha = 1) =>
            new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

        internal static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        private static bool SystemReducesMotion()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (var settings = new AndroidJavaClass("android.provider.Settings$Global"))
                return settings.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) == 0f;
#else
            return false;
#endif
        }

        /// <summary>Ajoute le raycaster du canvas et l'EventSystem s'ils manquent.</summary>
        internal static void EnsureInput(Transform canvas)
        {
            Canvas root = canvas.GetComponentInParent<Canvas>();
            if (root != null && root.GetComponent<GraphicRaycaster>() == null) root.gameObject.AddComponent<GraphicRaycaster>();
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var system = new GameObject("EventSystem", typeof(EventSystem));
            system.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        internal static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        internal static RectTransform Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        /// <summary>Taille et zone sûre imposées par les captures ; vides en jeu.</summary>
        internal static Vector2 FakeDisplay;
        internal static Rect FakeSafe;
        internal static Vector2 Display => FakeDisplay.x > 0 ? FakeDisplay : new Vector2(Screen.width, Screen.height);
        internal static Rect Safe => FakeDisplay.x > 0 ? FakeSafe : Screen.safeArea;

        /// <summary>Ancre et pivot au même point du parent.</summary>
        internal static RectTransform Place(RectTransform rect, float ax, float ay, float x, float y, float width, float height)
        {
            var anchor = new Vector2(ax, ay);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        internal static ShapeGraphic Shape(Transform parent, string name, Color color)
        {
            var shape = Node(name, parent).gameObject.AddComponent<ShapeGraphic>();
            shape.color = color;
            shape.raycastTarget = false;
            return shape;
        }

        internal static ShapeGraphic Panel(Transform parent, string name, Color color, Vector2[] corners = null)
        {
            ShapeGraphic shape = Shape(parent, name, color);
            if (corners != null) shape.SetPolygon(corners);
            return shape;
        }

        internal static ShapeGraphic Disc(Transform parent, string name, Color color, float size, float border = 0)
        {
            ShapeGraphic shape = Shape(parent, name, color);
            shape.SetDisc(border);
            Place(shape.rectTransform, 0.5f, 0.5f, 0, 0, size, size);
            return shape;
        }

        internal static Text Label(Transform parent, Font font, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, string value = "")
        {
            var text = Node("Texte", parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.text = value;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        internal static void Contour(Graphic graphic, Color color, float distance)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }

        /// <summary>Bouton « plaque » : fond découpé, libellé et cadre de focus.</summary>
        internal static Button Plaque(Transform parent, string label, Color back, Color front, Action onClick)
        {
            ShapeGraphic face = Panel(parent, label, back, PlaqueCut);
            Button button = Clickable(face, onClick);
            Stretch(Label(face.transform, Title, 20, front, TextAnchor.MiddleCenter, label).rectTransform);
            ShapeGraphic ring = Shape(face.transform, "Focus", Pink);
            ring.SetPolygon(PlaqueCut, 4);
            Stretch(ring.rectTransform);
            ring.gameObject.SetActive(false);
            button.GetComponent<ButtonFeedback>().Ring = ring.gameObject;
            return button;
        }

        /// <summary>Gros bouton : contour nuit, tranche plus foncée en bas, face avec libellé et icône.</summary>
        internal static Button Block(Transform parent, string label, int size, Color face, Color edge, Color front, Action onClick, string icon = null)
        {
            const float line = 3, depth = 6, picture = 26;
            ShapeGraphic back = Panel(parent, label.Length > 0 ? label : icon, Night, PlaqueCut);
            Button button = Clickable(back, onClick);
            Stretch(Panel(back.transform, "Tranche", edge, PlaqueCut).rectTransform, line);
            RectTransform top = Stretch(Panel(back.transform, "Face", face, PlaqueCut).rectTransform, line);
            top.offsetMin = new Vector2(line, line + depth);
            bool both = icon != null && label.Length > 0;
            if (icon != null) Place(IconGraphic.Create(top, icon, both ? picture + 6 : picture, front).rectTransform, 0.5f, 0.5f, 0, both ? 11 : 0, both ? picture + 6 : picture, both ? picture + 6 : picture);
            if (label.Length > 0)
            {
                RectTransform text = Stretch(Label(top, Title, size, front, both ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter, label).rectTransform);
                if (both) text.offsetMin = new Vector2(0, 7);
            }
            Ring(button, PlaqueCut);
            return button;
        }

        /// <summary>Cadre montré quand le bouton a le focus sans écran tactile.</summary>
        internal static void Ring(Button button, Vector2[] cut)
        {
            ShapeGraphic ring = Shape(button.transform, "Focus", Light);
            ring.SetPolygon(cut, 3);
            Stretch(ring.rectTransform, -5);
            ring.gameObject.SetActive(false);
            button.GetComponent<ButtonFeedback>().Ring = ring.gameObject;
        }

        internal static Button Clickable(Graphic face, Action onClick)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick?.Invoke());
            face.gameObject.AddComponent<ButtonFeedback>();
            return button;
        }

        internal static string Minutes(int seconds) => (seconds / 60) + ":" + (seconds % 60).ToString("00");
    }
}
