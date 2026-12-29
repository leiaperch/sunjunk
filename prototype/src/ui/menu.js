import { HEROES, HERO_IDS, HUNT } from '../sim/config.js';
import { heroColor } from '../view/effects.js';
import { h, minutes } from './dom.js';
import { icon } from './icons.js';

const PITCH = {
  roz: ['Cogne avec sa portière et arrête les crachats de face.', 'plante la portière. Si le lézard fonce dedans, il est assommé.'],
  magpie: ['Chaque coup colle de la ferraille à son aimant : plus fort, mais plus lent.', 'lâche toute la ferraille d’un coup.'],
  carom: ['Tire des billes qui font plus mal à chaque rebond.', 'double les dégâts si la bille rebondit avant de toucher le point visé, sinon rien.'],
  drip: ['Peint le sable. Marcher dedans soigne toute l’équipe.', 'un grand rond qui soigne et relève les alliés à terre.'],
};
const touch = () => window.matchMedia('(pointer: coarse)').matches;

/** Teinte lisible sur le fond sombre du menu. */
const menuColor = (id) => (id === 'magpie' ? '#8aa2ff' : heroColor(id));

/** Écran de choix du champion. */
export class Menu {
  constructor({ onPick, onStart }) {
    this.onPick = onPick;
    this.name = h('h2');
    this.role = h('span', { class: 'role' });
    this.detail = h('p', { class: 'detail', 'aria-live': 'polite' });
    this.buttons = HERO_IDS.map((id) => h('button', {
      class: 'champ', type: 'button', role: 'radio', style: { '--teinte': menuColor(id) }, onclick: () => this.pick(id), onkeydown: (e) => this.arrow(e),
    }, HEROES[id].name));
    this.card = h('section', { class: 'fiche' },
      h('header', {}, this.name, this.role), this.detail,
      h('div', { class: 'rang', role: 'radiogroup', 'aria-label': 'Champion' }, this.buttons),
      h('button', { class: 'plaque', type: 'button', onclick: () => onStart(this.id) }, 'Chasser'),
      h('p', { class: 'commandes' }, touch()
        ? 'Pouce gauche pour bouger, pouce droit pour viser et relâcher. Un simple tap vise tout seul. Couche ton téléphone pour voir plus large.'
        : 'ZQSD ou flèches pour bouger, souris pour viser et taper, clic droit ou espace pour le super.'));
    this.root = h('main', { class: 'menu' }, h('h1', {}, 'La chasse au lézard'), this.card);
  }

  arrow(e) {
    const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
    if (!step) return;
    e.preventDefault();
    const next = (HERO_IDS.indexOf(this.id) + step + HERO_IDS.length) % HERO_IDS.length;
    this.pick(HERO_IDS[next]);
    this.buttons[next].focus();
  }

  pick(id) {
    this.id = id;
    const hero = HEROES[id];
    this.card.style.setProperty('--teinte', menuColor(id));
    this.name.textContent = hero.name;
    this.role.textContent = hero.role;
    this.detail.replaceChildren(PITCH[id][0], ' ', h('b', {}, `${hero.super.name} :`), ` ${PITCH[id][1]}`);
    this.buttons.forEach((b, i) => {
      b.setAttribute('aria-checked', String(HERO_IDS[i] === id));
      b.tabIndex = HERO_IDS[i] === id ? 0 : -1;
    });
    this.onPick(id);
  }
}

export function pauseCard({ sound, onResume, onSound, onQuit }) {
  const label = (on) => (on ? 'Couper le son' : 'Remettre le son');
  const soundButton = h('button', { class: 'plaque douce', type: 'button', onclick: () => { soundButton.textContent = label(onSound()); } }, label(sound));
  const resume = h('button', { class: 'plaque', type: 'button', onclick: onResume }, 'Reprendre');
  const root = h('div', { class: 'voile', role: 'dialog', 'aria-modal': 'true', 'aria-label': 'Pause' },
    h('div', { class: 'carte' }, h('h2', {}, 'Pause'), resume, soundButton,
      h('button', { class: 'plaque douce', type: 'button', onclick: onQuit }, 'Changer de champion')));
  return { root, focus: resume };
}

const LOOT = [['horns', 'horn', 'Cornes'], ['tail', 'tail', 'Queue'], ['machine', 'machine', 'Machine'], ['scrap', 'scrap', 'Ferraille']];

export function endCard(hunt, { onAgain, onQuit }) {
  const won = hunt.stage === 'won';
  const loot = hunt.loot();
  const again = h('button', { class: 'plaque', type: 'button', onclick: onAgain }, won ? 'Rechasser' : 'Prendre sa revanche');
  const kept = loot.horns + loot.tail + loot.scrap;
  const reason = hunt.time >= HUNT.limit ? 'Il s’est lassé et il est reparti.' : 'Toute la bande est à terre.';
  const text = won ? `Plié en ${minutes(hunt.time)}. Voilà ta part :` : `${reason} ${kept ? 'Tu gardes ce que vous avez arraché :' : 'Il faut casser une corne ou la queue pour rapporter quelque chose.'}`;
  const root = h('div', { class: 'voile', role: 'dialog', 'aria-modal': 'true', 'aria-label': won ? 'Victoire' : 'Défaite' },
    h('div', { class: `carte ${won ? '' : 'perdu'}` },
      h('h2', {}, won ? 'Belle prise !' : 'Il s’en tire'), h('p', {}, text),
      h('ul', { class: 'butin' }, LOOT.map(([key, name, label]) => h('li', { class: loot[key] ? '' : 'vide' }, icon(name), h('span', {}, h('b', {}, `×${loot[key]}`), label)))),
      again, h('button', { class: 'plaque douce', type: 'button', onclick: onQuit }, 'Changer de champion')));
  return { root, focus: again };
}
