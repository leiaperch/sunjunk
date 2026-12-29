const STICK = 52;
const DEAD = 0.16;
const TAP_MAX = 12;
const HOLD_AFTER = 0.22;
const SUPER_REACH = 6;
const KEYS = { KeyW: [0, -1], ArrowUp: [0, -1], KeyS: [0, 1], ArrowDown: [0, 1], KeyA: [-1, 0], ArrowLeft: [-1, 0], KeyD: [1, 0], ArrowRight: [1, 0] };

/** Manche flottant : `dx`, `dy` entre -1 et 1. */
class Stick {
  constructor(zone, view, anchor = null) {
    this.zone = zone;
    this.view = view;
    this.knob = view.firstElementChild;
    this.anchor = anchor;
    this.id = null;
    this.reset();
    zone.addEventListener('pointerdown', (e) => this.start(e));
    zone.addEventListener('pointermove', (e) => this.drag(e));
    zone.addEventListener('pointerup', (e) => this.end(e, true));
    zone.addEventListener('pointercancel', (e) => this.end(e, false));
  }

  reset() {
    Object.assign(this, { dx: 0, dy: 0, moved: false, held: 0, down: false });
    this.id = null;
    this.knob.style.transform = '';
    this.view.classList.remove('live');
    this.view.style.left = '';
    this.view.style.top = '';
  }

  start(e) {
    if (this.id !== null || e.pointerType === 'mouse') return;
    this.id = e.pointerId;
    this.down = true;
    this.zone.setPointerCapture?.(e.pointerId);
    const box = this.view.getBoundingClientRect();
    this.ox = this.anchor ? box.left + box.width / 2 : e.clientX;
    this.oy = this.anchor ? box.top + box.height / 2 : e.clientY;
    this.sx = e.clientX;
    this.sy = e.clientY;
    if (!this.anchor) {
      this.view.style.left = `${this.ox}px`;
      this.view.style.top = `${this.oy}px`;
    }
    this.view.classList.add('live');
    e.preventDefault();
  }

  drag(e) {
    if (e.pointerId !== this.id) return;
    const x = e.clientX - (this.anchor ? this.sx : this.ox);
    const y = e.clientY - (this.anchor ? this.sy : this.oy);
    const d = Math.hypot(x, y);
    if (d > TAP_MAX) this.moved = true;
    const k = d > STICK ? STICK / d : 1;
    this.dx = (x * k) / STICK;
    this.dy = (y * k) / STICK;
    this.knob.style.transform = `translate(${x * k}px, ${y * k}px)`;
  }

  end(e, done) {
    if (e.pointerId !== this.id) return;
    const shot = { moved: this.moved, angle: Math.atan2(this.dy, this.dx), reach: Math.hypot(this.dx, this.dy), held: this.held };
    this.reset();
    if (done) this.onRelease?.(shot);
  }

  get aiming() { return this.down && this.moved && Math.hypot(this.dx, this.dy) > DEAD; }
}

/** Rassemble tactile, clavier et souris en ordres pour la simulation. */
export class Controls {
  constructor({ moveZone, moveStick, fireZone, fireStick, superButton, toGround, turn }) {
    this.turn = turn;
    this.keys = new Set();
    this.mouse = null;
    this.toGround = toGround;
    this.fire = null;
    this.special = null;
    this.active = false;
    this.superButton = superButton;
    this.move = new Stick(moveZone, moveStick);
    this.shot = new Stick(fireZone, fireStick);
    this.burst = new Stick(superButton, superButton, true);
    this.shot.onRelease = (s) => {
      if (s.moved && s.reach < DEAD) return;
      if (s.moved || s.held < HOLD_AFTER) this.fire = { angle: s.moved ? s.angle + this.turn() : null };
    };
    this.burst.onRelease = (s) => {
      if (s.moved && s.reach < DEAD) return;
      this.special = s.moved ? { angle: s.angle + this.turn(), reach: s.reach * SUPER_REACH } : { angle: null };
    };
    this.listen(fireZone, moveZone);
  }

  listen(...zones) {
    window.addEventListener('keydown', (e) => {
      if (!this.active) return;
      if (e.code in KEYS) {
        this.keys.add(e.code);
        e.preventDefault();
      }
      if (e.code === 'Space' && !e.repeat) {
        this.special = this.mouseAim() ?? { angle: null };
        e.preventDefault();
      }
      if (e.code === 'KeyJ' || e.code === 'Enter') this.keyFire = true;
    });
    window.addEventListener('keyup', (e) => {
      this.keys.delete(e.code);
      if (e.code === 'KeyJ' || e.code === 'Enter') this.keyFire = false;
    });
    window.addEventListener('blur', () => this.release());
    this.superButton.addEventListener('click', (e) => {
      if (e.detail === 0 || e.pointerType === 'mouse') this.special = { angle: null };
    });
    window.addEventListener('pointerup', () => { this.mouseDown = false; });
    for (const zone of zones) {
      zone.addEventListener('pointermove', (e) => { if (e.pointerType === 'mouse') this.mouse = { x: e.clientX, y: e.clientY }; });
      zone.addEventListener('pointerdown', (e) => {
        if (e.pointerType !== 'mouse') return;
        this.mouse = { x: e.clientX, y: e.clientY };
        if (e.button === 0) this.mouseDown = true;
        if (e.button === 2) this.special = this.mouseAim() ?? { angle: null };
      });
      zone.addEventListener('contextmenu', (e) => e.preventDefault());
    }
  }

  release() {
    this.keys.clear();
    this.mouseDown = false;
    this.keyFire = false;
    this.fire = null;
    this.special = null;
    for (const s of [this.move, this.shot, this.burst]) s.reset();
  }

  mouseAim() {
    const at = this.mouse && this.hero ? this.toGround(this.mouse.x, this.mouse.y) : null;
    if (!at) return null;
    const dx = at.x - this.hero.x;
    const dz = at.z - this.hero.z;
    return { angle: Math.atan2(dz, dx), reach: Math.hypot(dx, dz) };
  }

  /** Ordres de l'image, à consommer une fois. */
  read(hero, dt) {
    this.hero = hero;
    let mx = this.move.dx;
    let mz = this.move.dy;
    if (Math.hypot(mx, mz) < DEAD) { mx = 0; mz = 0; }
    for (const code of this.keys) {
      mx += KEYS[code][0];
      mz += KEYS[code][1];
    }
    if (this.shot.down) {
      this.shot.held += dt;
      if (!this.shot.moved && this.shot.held > HOLD_AFTER && hero.cooldown <= 0) this.fire = { angle: null };
    }
    if (this.mouseDown && hero.cooldown <= 0) this.fire = this.mouseAim() ?? { angle: null };
    if (this.keyFire && hero.cooldown <= 0) this.fire = { angle: null };
    const c = Math.cos(this.turn());
    const s = Math.sin(this.turn());
    const orders = { mx: mx * c - mz * s, mz: mx * s + mz * c };
    if (this.fire) orders.fire = this.fire;
    if (this.special) orders.special = this.special;
    this.fire = null;
    this.special = null;
    return orders;
  }

  /** Visée à dessiner, ou null. */
  aim() {
    if (this.burst.aiming) return { special: true, angle: Math.atan2(this.burst.dy, this.burst.dx) + this.turn(), reach: Math.hypot(this.burst.dx, this.burst.dy) * SUPER_REACH };
    if (this.shot.aiming) return { special: false, angle: Math.atan2(this.shot.dy, this.shot.dx) + this.turn() };
    if (this.mouse && this.hero && !this.move.down) return { special: false, ...this.mouseAim() };
    return null;
  }
}
