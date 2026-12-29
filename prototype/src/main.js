import './style.css';
import { STEP } from './sim/config.js';
import { Hunt } from './sim/hunt.js';
import { Controls } from './ui/controls.js';
import { Hud } from './ui/hud.js';
import { endCard, Menu, pauseCard } from './ui/menu.js';
import { Sound } from './ui/sound.js';
import { Showcase } from './view/showcase.js';
import { Stage } from './view/stage.js';

const ALLIES = { roz: ['magpie', 'drip'], magpie: ['roz', 'drip'], carom: ['roz', 'drip'], drip: ['roz', 'carom'] };
const MAX_FRAME = 0.1;
const END_DELAY = 2.6;
const FREEZE = { break: 0.12, doorHit: 0.1, bet: 0.08 };

class Game {
  #left = 0;
  #freeze = 0;
  #last = 0;

  constructor({ mute, auto }) {
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    this.auto = auto;
    this.sound = new Sound(!mute);
    this.stage = new Stage(document.getElementById('vue'), { calm });
    this.showcase = new Showcase();
    this.hud = new Hud({ onPause: () => this.pause() });
    this.menu = new Menu({ onPick: (id) => this.showcase.pick(id), onStart: (id) => this.start(id) });
    this.panel = null;
    this.mode = 'menu';
    document.getElementById('jeu').append(this.menu.root, this.hud.root);
    this.controls = new Controls({
      moveZone: this.hud.moveZone, moveStick: this.hud.moveStick, fireZone: this.hud.fireZone, fireStick: this.hud.fireStick,
      superButton: this.hud.superButton, toGround: (x, y) => this.stage.ground(x, y), turn: () => this.stage.turn,
    });
    this.menu.pick('magpie');
    window.addEventListener('resize', () => this.resize());
    window.addEventListener('keydown', (e) => {
      if (e.code !== 'Escape' && e.code !== 'KeyP') return;
      if (this.mode === 'play') this.pause();
      else if (this.mode === 'pause') this.resume();
    });
    document.addEventListener('visibilitychange', () => {
      if (document.hidden && this.mode === 'play') this.pause();
    });
    this.resize();
  }

  resize() {
    this.stage.resize();
    this.showcase.frame(window.innerWidth, window.innerHeight);
  }

  show(panel) {
    this.panel?.root.remove();
    this.panel = panel;
    if (!panel) return;
    document.getElementById('jeu').append(panel.root);
    panel.focus.focus({ preventScroll: true });
  }

  start(id, seed = Math.floor(Math.random() * 1e6)) {
    this.sound.unlock();
    this.id = id;
    this.hunt = new Hunt({ team: [id, ...ALLIES[id]], player: this.auto ? -1 : 0, seed });
    this.stage.load(this.hunt);
    this.hud.load(this.hunt);
    this.controls.release();
    this.show(null);
    this.menu.root.hidden = true;
    this.hud.root.hidden = false;
    document.activeElement?.blur();
    this.ended = 0;
    this.kept = null;
    this.setMode('play');
  }

  setMode(mode) {
    this.mode = mode;
    this.controls.active = mode === 'play';
  }

  pause() {
    if (this.mode !== 'play') return;
    this.controls.release();
    this.setMode('pause');
    this.show(pauseCard({
      sound: this.sound.enabled, onResume: () => this.resume(), onQuit: () => this.quit(),
      onSound: () => {
        this.sound.enabled = !this.sound.enabled;
        this.sound.unlock();
        return this.sound.enabled;
      },
    }));
  }

  resume() {
    this.show(null);
    this.setMode('play');
  }

  quit() {
    this.show(null);
    this.hud.root.hidden = true;
    this.menu.root.hidden = false;
    this.setMode('menu');
  }

  /** Avance d'une image. */
  tick(dt) {
    if (this.mode === 'menu') {
      this.showcase.update(dt);
      this.stage.renderer.render(this.showcase.scene, this.showcase.camera);
      return;
    }
    if (this.mode === 'play' || this.mode === 'end') this.play(dt);
    this.stage.render();
  }

  play(dt) {
    const { hunt, controls, stage, hud } = this;
    this.#freeze -= dt;
    if (this.#freeze <= 0) this.#left += dt;
    const orders = hunt.player ? { ...this.kept, ...controls.read(hunt.player, dt) } : null;
    if (orders && (orders.mx || orders.mz)) hud.used('move');
    if (orders?.fire) hud.used('fire');
    while (this.#left >= STEP) {
      this.#left -= STEP;
      hunt.step(STEP, orders);
      delete orders?.fire;
      delete orders?.special;
    }
    this.kept = orders && { ...(orders.fire && { fire: orders.fire }), ...(orders.special && { special: orders.special }) };
    for (const e of hunt.events.splice(0)) this.react(e);
    stage.update(dt, hunt.over ? null : controls.aim());
    hud.update(dt, stage);
    if (!hunt.over || this.mode === 'end') return;
    this.ended += dt;
    if (this.ended < END_DELAY) return;
    this.setMode('end');
    this.show(endCard(hunt, { onAgain: () => this.start(this.id), onQuit: () => this.quit() }));
  }

  react(e) {
    this.stage.react(e);
    this.hud.react(e);
    this.sound.react(e);
    if (e.type in FREEZE && !this.stage.calm) this.#freeze = FREEZE[e.type];
  }

  loop(now) {
    const dt = Math.min(MAX_FRAME, (now - this.#last) / 1000 || 0);
    this.#last = now;
    if (this.mode === 'play') this.stage.adapt(dt);
    this.tick(dt);
    requestAnimationFrame((t) => this.loop(t));
  }
}

const params = new URLSearchParams(location.search);
export const game = new Game({ mute: params.has('muet'), auto: params.has('auto') });
requestAnimationFrame((t) => game.loop(t));
