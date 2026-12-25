// Gearhead Mech Pro Web - Help - About: the product and its version on the left, and on the right the organizations
// that support the application, the copyright and the license, as in the About window of the desktop application.

import { el, dialog } from './util.js';

const SPONSORS = [
  ['KI', 'KIMM', 'Korean Institute of Machinery & Materials', 'https://www.kimm.re.kr/eng'],
  ['SD', 'SmartDO', 'Smart Design Optimization', 'https://www.smartdo.co/']
];
const CONTRIBUTORS = [['CG', 'Capgemini NL', 'Bidirectional mesh converter', 'https://www.capgemini.com/']];
const HOME_PAGE = 'https://github.com/CarlGubz/gearhead-pro-max';

const outside = { target: '_blank', rel: 'noopener noreferrer' };
const card = ([initials, name, description, href]) =>
  el('a', { class: 'about-card', href, ...outside }, el('span', { class: 'disc', text: initials }), el('span', {}, el('b', { text: name }), description));

export function aboutWindow(info) {
  dialog({
    title: 'About Gearhead Mech Pro',
    body: el('div', { class: 'about-window' },
      el('div', { class: 'brand-panel' }, el('img', { src: 'img/logo.png', alt: '' }), el('h2', { text: 'Gearhead Mech Pro' }),
         el('p', { text: 'The graphical pre- and post-processor for the free CalculiX finite element solver.' }),
         el('div', { class: 'foot', text: 'Web edition ' + (info.version || '') })),
      el('div', { class: 'about-content' },
         el('div', { class: 'muted', text: 'The organizations that support Gearhead Mech Pro.' }),
         el('h4', { text: 'SPONSORS' }), SPONSORS.map(card),
         el('h4', { text: 'TECHNOLOGY CONTRIBUTORS' }), CONTRIBUTORS.map(card),
         el('p', {}, el('b', { text: 'Copyright \u00a9 2016-2026 Matej Borovin\u0161ek' }), ' and contributors'),
         el('p', { class: 'muted', text: 'Free software under the GNU General Public License v3. It comes with absolutely no warranty. CalculiX is \u00a9 Guido Dhondt and Klaus Wittig.' }),
         el('a', { href: HOME_PAGE, ...outside, text: 'Project home page' })))
  });
}
