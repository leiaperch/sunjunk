import { HUNT } from '../sim/config.js';
import { distance } from '../sim/geometry.js';
import { h, minutes } from './dom.js';
import { icon } from './icons.js';

const SEGMENTS = 6;
const EDGE = 44;
const NUMBER_LIFE = 0.8;
const HINT_AFTER = 28;
const TEXTS = {
  chase: 'Il file sous le sable !',
  ruins: 'Le revoilà !',
  final: 'La machine est à nu !',
  won: 'Lézard à terre !',
};

/** Affichage de la partie : vies, soleil, super, flèches et chiffres. */
export class Hud {
  #numbers = [];
  #announceLeft = 0;

  constructor({ onPause }) {
    this.moveZone = h('div', { class: 'zone depl' });
    this.fireZone = h('div', { class: 'zone vise' });
    this.moveStick = h('div', { class: 'manche depl' }, h('i'), h('span', {}, 'Bouger'));
    this.fireStick = h('div', { class: 'manche vise' }, h('i'), h('span', {}, 'Viser'));
    this.superIcon = h('i');
    this.superName = h('b');
    this.superButton = h('button', { class: 'super', type: 'button' }, this.superIcon, this.superName);
    this.life = h('i');
    this.cells = Array.from({ length: SEGMENTS }, () => h('u'));
    this.horns = [0, 1].map(() => h('span', { class: 'corne' }, icon('horn')));
    this.lifeBar = h('div', { class: 'vie', role: 'progressbar', 'aria-label': 'Vie du lézard', 'aria-valuemin': 0, 'aria-valuemax': 100 },
      this.life, ...[HUNT.startLeaveAt, HUNT.finalAt].map((p) => h('s', { style: { left: `${p * 100}%` } })));
    this.clock = h('div', { class: 'temps' });
    this.layer = h('div', { class: 'calque' });
    this.red = h('div', { class: 'rouge' });
    this.banner = h('div', { class: 'annonce', role: 'status', hidden: true });
    this.hint = h('p', { class: 'aide', role: 'status', hidden: true });
    this.root = h('div', { hidden: true },
      this.moveZone, this.fireZone, this.red, this.layer, this.moveStick, this.fireStick,
      h('div', { class: 'bete' }, this.lifeBar, h('div', { class: 'soleil' }, icon('sun'), ...this.cells, ...this.horns)),
      this.clock, this.banner, this.hint, this.superButton,
      h('button', { class: 'pause', type: 'button', 'aria-label': 'Pause', onclick: onPause }, icon('pause')));
  }

  load(hunt) {
    this.hunt = hunt;
    this.layer.replaceChildren();
    this.#numbers = [];
    const { player } = hunt;
    this.bars = hunt.heroes.map((hero) => {
      const fill = h('i');
      const label = h('span', {}, hero === player ? 'Toi' : hero.spec.name);
      const el = h('div', { class: 'barre' }, label, h('div', {}, fill));
      this.layer.append(el);
      return { el, fill, label };
    });
    const arrow = (name, tone) => {
      const el = h('div', { class: 'fleche', hidden: true, style: { '--ton': tone } }, icon(name));
      this.layer.append(el);
      return el;
    };
    this.arrows = { lizard: arrow('lizard', '#c9f53a'), flower: arrow('flower', '#ffd21f'), ally: arrow('heart', '#ff8fa8') };
    this.banner.hidden = true;
    this.hint.hidden = true;
    this.hintDone = false;
    if (player) {
      this.superIcon.replaceChildren(icon(player.id));
      this.superName.textContent = player.spec.super.name;
      this.superButton.setAttribute('aria-label', `Super : ${player.spec.super.name}`);
    }
    this.superButton.hidden = !player;
  }

  announce(text, life = 1.6) {
    this.banner.hidden = true;
    this.banner.textContent = text;
    void this.banner.offsetWidth;
    this.banner.hidden = false;
    this.#announceLeft = life;
  }

  number(text, at, kind = '') {
    if (this.#numbers.length > 26) this.#numbers.shift().el.remove();
    const el = h('div', { class: `chiffre ${kind}` }, String(text));
    this.layer.append(el);
    this.#numbers.push({ el, x: at.x + (Math.random() - 0.5) * 0.9, z: at.z, y: 2.4, t: 0 });
  }

  react(e) {
    const mine = e.by === this.hunt.player?.id;
    if (e.type === 'hit' && mine) this.number(Math.round(e.amount), e, e.weak ? 'fort' : '');
    if (e.type === 'clang' && mine) this.number('Blindé', e, 'rate');
    if (e.type === 'hurt' && e.index === this.hunt.player?.index) {
      this.number(`-${Math.round(e.amount)}`, e, 'mal');
      this.red.style.opacity = '0.55';
    }
    if (e.type === 'break') this.announce(e.part === 'horn' ? 'Corne cassée !' : 'Queue coupée !', 1.4);
    if (e.type === 'doorHit') this.announce('Assommé !', 1.1);
    if (e.type === 'bet') this.announce(e.won ? 'Doublé !' : 'Pari perdu', 1);
    if (e.type === 'flowerDown') this.hintDone = true;
    if (e.type === 'stage' && TEXTS[e.stage]) this.announce(TEXTS[e.stage], 1.8);
  }

  update(dt, stage) {
    const { hunt } = this;
    const { lizard, player } = hunt;
    this.life.style.transform = `scaleX(${Math.max(0, lizard.life)})`;
    this.lifeBar.setAttribute('aria-valuenow', Math.round(Math.max(0, lizard.life) * 100));
    this.cells.forEach((c, i) => c.classList.toggle('on', lizard.sun * SEGMENTS > i + 0.4));
    this.horns.forEach((el, i) => el.classList.toggle('off', i >= lizard.horns.left));
    this.clock.textContent = minutes(HUNT.limit - hunt.time);
    if (player) {
      this.superButton.style.setProperty('--charge', player.super.toFixed(3));
      this.superButton.classList.toggle('pret', player.ready);
      this.superButton.setAttribute('aria-disabled', String(!player.ready));
    }
    this.red.style.opacity = String(Math.max(player && player.up && player.hp < player.maxHp * 0.3 ? 0.35 : 0, Number(this.red.style.opacity || 0) - dt * 2));
    this.#announceLeft -= dt;
    if (this.#announceLeft <= 0) this.banner.hidden = true;
    this.updateHint();
    this.updateBars(stage);
    this.updateNumbers(dt, stage);
    this.updateArrows(stage);
  }

  updateHint() {
    const { hunt } = this;
    const { player } = hunt;
    let text = '';
    if (player && !player.up) text = 'Tiens bon, un allié peut te relever';
    else if (!this.hintDone && hunt.stage === 'first' && hunt.time - hunt.log.stages.first > HINT_AFTER) text = 'Tape trois fois le pied de la fleur pour faire de l’ombre';
    this.hint.hidden = !text;
    if (text && this.hint.textContent !== text) this.hint.textContent = text;
  }

  updateBars(stage) {
    this.hunt.heroes.forEach((hero, i) => {
      const { el, fill, label } = this.bars[i];
      const p = stage.project(hero.x, hero.id === 'roz' ? 3.3 : 2.9, hero.z);
      el.style.transform = `translate(${p.x.toFixed(1)}px, ${(p.y - 26).toFixed(1)}px)`;
      const share = hero.up ? hero.hp / hero.maxHp : hero.revive;
      fill.style.transform = `scaleX(${Math.max(0, share).toFixed(3)})`;
      el.classList.toggle('bas', hero.up && share < 0.35);
      el.classList.toggle('relever', !hero.up);
      const name = hero === this.hunt.player ? 'Toi' : hero.spec.name;
      const text = hero.up ? name : `${name} à terre`;
      if (label.textContent !== text) label.textContent = text;
    });
  }

  updateNumbers(dt, stage) {
    this.#numbers = this.#numbers.filter((n) => {
      n.t += dt;
      if (n.t > NUMBER_LIFE) {
        n.el.remove();
        return false;
      }
      const p = stage.project(n.x, n.y + n.t * 2.4, n.z);
      n.el.style.transform = `translate(${p.x.toFixed(1)}px, ${p.y.toFixed(1)}px) translate(-50%, -50%) scale(${(1 + Math.max(0, 0.12 - n.t) * 5).toFixed(2)})`;
      n.el.style.opacity = n.t > NUMBER_LIFE * 0.7 ? '0.5' : '1';
      return true;
    });
  }

  updateArrows(stage) {
    const { hunt } = this;
    const { lizard, player } = hunt;
    const me = player ?? hunt.heroes[0];
    const ally = hunt.heroes.find((x) => !x.up && x !== me);
    const flower = lizard.full && ['first', 'ruins', 'final'].includes(hunt.stage)
      ? hunt.flowers.filter((f) => f.state === 'up' && distance(f, me) < 30).sort((a, b) => distance(a, me) - distance(b, me))[0] : null;
    this.point(this.arrows.lizard, hunt.over ? null : lizard, stage);
    this.point(this.arrows.ally, ally, stage);
    this.point(this.arrows.flower, flower, stage);
  }

  point(el, at, stage) {
    const p = at && stage.project(at.x, 1, at.z);
    el.hidden = !p || p.seen;
    if (el.hidden) return;
    const w = window.innerWidth;
    const tall = window.innerHeight;
    const x = Math.min(w - EDGE, Math.max(EDGE, p.x));
    const y = Math.min(tall - 230, Math.max(110, p.y));
    el.style.transform = `translate(${x.toFixed(0)}px, ${y.toFixed(0)}px)`;
    el.style.setProperty('--cap', `${Math.atan2(p.y - tall / 2, p.x - w / 2).toFixed(2)}rad`);
  }

  used(kind) { (kind === 'move' ? this.moveStick : this.fireStick).querySelector('span').hidden = true; }
}
