using System;
using Coop.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Coop.UI
{
    /// <summary>Rassemble tactile, clavier et souris en ordres pour la simulation.</summary>
    public sealed class Controls
    {
        private const float HoldAfter = 0.22f;
        private const double SuperReach = 6;

        private readonly IStage stage;
        private readonly Stick move = new Stick();
        private readonly Stick shot = new Stick();
        private readonly Stick burst = new Stick { Anchored = true };
        private RectTransform superRect, pauseRect;
        private Canvas canvas;
        private Hero hero;
        private bool active, hasMouse, mouseDown, fire, special;
        private double? fireAngle, specialAngle, specialReach;
        private Vector2 mouse;

        internal bool UsedMove, UsedFire;
        /// <summary>Panneau dont les appuis ne pilotent pas le champion.</summary>
        internal RectTransform Cover;
        /// <summary>Bouton Passer de la partie guidée.</summary>
        internal RectTransform Leave;

        public Controls(IStage stage)
        {
            this.stage = stage;
            EnhancedTouchSupport.Enable();
        }

        public bool Active
        {
            get => active;
            set
            {
                if (active == value) return;
                active = value;
                Release();
            }
        }

        private float Scale => canvas != null ? canvas.scaleFactor : 1;

        internal void Bind(Canvas root, RectTransform moveView, RectTransform moveKnob, RectTransform fireView, RectTransform fireKnob,
            RectTransform superView, RectTransform superKnob, RectTransform pause)
        {
            canvas = root;
            Attach(move, moveView, moveKnob);
            Attach(shot, fireView, fireKnob);
            Attach(burst, superView, superKnob);
            superRect = superView;
            pauseRect = pause;
        }

        private static void Attach(Stick stick, RectTransform view, RectTransform knob)
        {
            stick.View = view;
            stick.Knob = knob;
            stick.Group = view.GetComponent<CanvasGroup>();
        }

        /// <summary>Positions de repos des deux manches flottants.</summary>
        internal void SetHomes(Vector2 moveHome, Vector2 fireHome)
        {
            move.Home = moveHome;
            shot.Home = fireHome;
            if (!move.Down) move.Reset();
            if (!shot.Down) shot.Reset();
        }

        public void Release()
        {
            mouseDown = false;
            fire = special = false;
            move.Reset();
            shot.Reset();
            burst.Reset();
        }

        /// <summary>Ordres de l'image, à consommer une fois.</summary>
        public Orders Read(Hero hero, float dt)
        {
            this.hero = hero;
            if (!active || hero == null) return default;
            ReadTouches();
            ReadMouse();

            double mx = move.X, mz = move.Y;
            if (Math.Sqrt(mx * mx + mz * mz) < Stick.Dead) mx = mz = 0;
            bool keyFire = false;
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.wKey.isPressed) mz -= 1;
                if (keys.upArrowKey.isPressed) mz -= 1;
                if (keys.sKey.isPressed) mz += 1;
                if (keys.downArrowKey.isPressed) mz += 1;
                if (keys.aKey.isPressed) mx -= 1;
                if (keys.leftArrowKey.isPressed) mx -= 1;
                if (keys.dKey.isPressed) mx += 1;
                if (keys.rightArrowKey.isPressed) mx += 1;
                if (keys.spaceKey.wasPressedThisFrame) SpecialAtMouse();
                keyFire = keys.jKey.isPressed || keys.enterKey.isPressed || keys.numpadEnterKey.isPressed;
            }

            if (shot.Down)
            {
                shot.Held += dt;
                if (!shot.Moved && shot.Held > HoldAfter && hero.Cooldown <= 0) Fire(null);
            }
            if (mouseDown && hero.Cooldown <= 0) Fire(MouseAim(out double a, out _) ? a : (double?)null);
            if (keyFire && hero.Cooldown <= 0) Fire(null);

            double c = Math.Cos(stage.Turn), s = Math.Sin(stage.Turn);
            var orders = new Orders { Mx = mx * c - mz * s, Mz = mx * s + mz * c, Fire = fire, Special = special };
            if (fire) orders.FireAngle = fireAngle;
            if (special)
            {
                orders.SpecialAngle = specialAngle;
                orders.SpecialReach = specialReach;
            }
            if (mx != 0 || mz != 0) UsedMove = true;
            if (fire) UsedFire = true;
            fire = special = false;
            return orders;
        }

        /// <summary>Visée à dessiner.</summary>
        public bool TryAim(out Aim aim)
        {
            aim = default;
            if (!active) return false;
            if (burst.Aiming)
            {
                aim = new Aim { Special = true, Angle = Math.Atan2(burst.Y, burst.X) + stage.Turn, Reach = Math.Sqrt(burst.X * burst.X + burst.Y * burst.Y) * SuperReach };
                return true;
            }
            if (shot.Aiming)
            {
                aim = new Aim { Angle = Math.Atan2(shot.Y, shot.X) + stage.Turn };
                return true;
            }
            if (!hasMouse || move.Down || !MouseAim(out double angle, out double reach)) return false;
            aim = new Aim { Angle = angle, Reach = reach };
            return true;
        }

        private void Fire(double? angle)
        {
            fire = true;
            fireAngle = angle;
        }

        private void Special(double? angle, double? reach)
        {
            special = true;
            specialAngle = angle;
            specialReach = reach;
        }

        private void SpecialAtMouse()
        {
            if (MouseAim(out double angle, out double reach)) Special(angle, reach);
            else Special(null, null);
        }

        private bool MouseAim(out double angle, out double reach)
        {
            angle = reach = 0;
            if (!hasMouse || hero == null || !stage.Ground(mouse, out Vec at)) return false;
            double dx = at.X - hero.X, dz = at.Z - hero.Z;
            angle = Math.Atan2(dz, dx);
            reach = Math.Sqrt(dx * dx + dz * dz);
            return true;
        }

        private bool OnPause(Vector2 screen) => On(pauseRect, screen) || On(Cover, screen) || On(Leave, screen);

        private static bool On(RectTransform rect, Vector2 screen) =>
            rect != null && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);

        private bool OnSuper(Vector2 screen)
        {
            if (superRect == null || !superRect.gameObject.activeInHierarchy) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(superRect, screen, null, out Vector2 local)) return false;
            return (local - superRect.rect.center).magnitude <= superRect.rect.width / 2;
        }

        private void ReadTouches()
        {
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                TouchPhase phase = touch.phase;
                int id = touch.touchId;
                if (phase == TouchPhase.Began) Begin(id, touch.startScreenPosition);
                Stick stick = move.Id == id ? move : shot.Id == id ? shot : burst.Id == id ? burst : null;
                if (stick == null) continue;
                stick.Drag(touch.screenPosition, Scale);
                if (phase == TouchPhase.Ended) End(stick);
                else if (phase == TouchPhase.Canceled) stick.Reset();
            }
        }

        private void Begin(int id, Vector2 screen)
        {
            if (OnPause(screen)) return;
            Stick stick = OnSuper(screen) ? burst : screen.x < Ui.Display.x / 2f ? move : shot;
            if (stick.Id < 0) stick.Start(id, screen, Scale);
        }

        private void End(Stick stick)
        {
            Shot s = stick.Release();
            if (stick == move || (s.Moved && s.Reach < Stick.Dead)) return;
            double? angle = s.Moved ? s.Angle + stage.Turn : (double?)null;
            if (stick == burst) Special(angle, s.Moved ? s.Reach * SuperReach : (double?)null);
            else if (s.Moved || s.Held < HoldAfter) Fire(angle);
        }

        private void ReadMouse()
        {
            Mouse device = Mouse.current;
            if (device == null) return;
            Vector2 at = device.position.ReadValue();
            bool left = device.leftButton.wasPressedThisFrame, right = device.rightButton.wasPressedThisFrame;
            if (device.leftButton.wasReleasedThisFrame || !device.leftButton.isPressed) mouseDown = false;
            if (OnPause(at)) return;
            if (OnSuper(at))
            {
                if (left) Special(null, null);
                return;
            }
            if (left || right || device.delta.ReadValue() != Vector2.zero)
            {
                hasMouse = true;
                mouse = at;
            }
            if (left) mouseDown = true;
            if (right) SpecialAtMouse();
        }
    }
}
