const NS = 'http://www.w3.org/2000/svg';

/** Chaque icône est une liste de tracés : [chemin, couleur de remplissage, couleur de trait]. */
const ICONS = {
  sun: [['M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10z', 'currentColor'], ['M12 1v3M12 20v3M1 12h3M20 12h3M4 4l2 2M18 18l2 2M4 20l2-2M18 6l2-2', 'none', 'currentColor']],
  horn: [['M3 20c9 1 17-5 18-17-3 6-8 8-14 8-3 3-4 6-4 9z', 'currentColor']],
  tail: [['M2 15c5 5 11 3 13-3l2-1c-1 8-10 13-15 9z', '#8fe01e'], ['M17 2l2 3 4 0-2 4 1 4-4-1-4 2 0-4-3-3 4-1z', '#ffd23a']],
  machine: [['M4 13h16v7H4z', '#7a5cf0'], ['M12 3a6 6 0 1 0 0 12 6 6 0 0 0 0-12z', '#ff4fa0'], ['M12 6a3 3 0 1 0 0 6 3 3 0 0 0 0-6z', '#fff6e0']],
  scrap: [['M4 9l7-5 8 3 1 8-7 6-8-3z', '#19b8a6'], ['M9 10l5-1 2 4-4 3-4-2z', '#fff6e0']],
  lizard: [['M3 13c0-5 5-8 10-7l5-3-1 5 5 3-5 2c0 5-5 7-9 7s-5-3-5-7z', 'currentColor']],
  flower: [['M12 2l3 5 6 0-3 5 3 5-6 0-3 5-3-5-6 0 3-5-3-5 6 0z', 'currentColor'], ['M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z', '#2a1650']],
  heart: [['M12 21C4 15 2 11 2 8a5 5 0 0 1 10-2 5 5 0 0 1 10 2c0 3-2 7-10 13z', 'currentColor']],
  pause: [['M5 3h5v18H5zM14 3h5v18h-5z', 'currentColor']],
  roz: [['M5 21V9l5-6h9v18z', 'none', 'currentColor'], ['M8 10l3-4h5v5H8zM13 14h4v2h-4z', 'currentColor']],
  magpie: [['M4 3h5v9a3 3 0 0 0 6 0V3h5v9a8 8 0 0 1-16 0z', 'currentColor']],
  carom: [['M3 20l6-9 5 7 7-14', 'none', 'currentColor'], ['M20 1a3 3 0 1 0 0 6 3 3 0 0 0 0-6z', 'currentColor']],
  drip: [['M12 2c5 7 7 9 7 13a7 7 0 0 1-14 0c0-4 2-6 7-13z', 'currentColor']],
};

export function icon(name) {
  const svg = document.createElementNS(NS, 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('aria-hidden', 'true');
  for (const [d, fill, stroke] of ICONS[name]) {
    const path = document.createElementNS(NS, 'path');
    path.setAttribute('d', d);
    path.setAttribute('fill', fill);
    if (stroke) {
      path.setAttribute('stroke', stroke);
      path.setAttribute('stroke-width', '2.4');
      path.setAttribute('stroke-linejoin', 'round');
      path.setAttribute('stroke-linecap', 'round');
    }
    svg.append(path);
  }
  return svg;
}
