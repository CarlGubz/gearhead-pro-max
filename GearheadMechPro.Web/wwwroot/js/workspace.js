// Gearhead Mech Pro Web - the workspace box of the ribbon and its card, as the desktop application has them
// (UserControls/Theme/WorkspaceMenu.cs): what each workspace is for, in its own color, and which ribbon tabs it uses.

import { el, showMenu, closeMenu } from './util.js';

export const WORKSPACES = [
  { view: 'geometry', name: 'Geometry', tab: 'Geometry', color: '#2C8F98',
    description: 'Import, repair and prepare CAD and STL geometry',
    tabs: 'Geometry \u00b7 Edit \u00b7 View \u00b7 Tools',
    icon: 'M12 3l8 4.5v9L12 21l-8-4.5v-9zM4 7.5l8 4.5 8-4.5M12 12v9' },
  { view: 'femodel', name: 'FE Model', tab: 'Model', color: '#3076BA',
    description: 'Mesh, materials, sections, contact, steps, loads and analyses',
    tabs: 'Mesh \u00b7 Model \u00b7 Property \u00b7 Interaction \u00b7 Step \u00b7 Analysis',
    icon: 'M4 4h16v16H4zM4 9.3h16M4 14.7h16M9.3 4v16M14.7 4v16M4 9.3L9.3 4M4 14.7L14.7 4M4 20L20 4M9.3 20L20 9.3M14.7 20l5.3-5.3' },
  { view: 'results', name: 'Results', tab: 'Results', color: '#B0306E',
    description: 'Contour plots, animations, XY plots and result exports',
    tabs: 'Results \u00b7 View \u00b7 Tools',
    icon: 'M4 4v16h16M8 16v-4M12 16V8M16 16v-6M7 9l4-4 4 3 5-5' }
];
const NOTE = 'Every workspace works on the same model, history and selection; only the view and the ribbon tab change. ' +
             'The switcher is locked while a command is running.';
const SVG = 'http://www.w3.org/2000/svg';

export const workspaceOf = view => WORKSPACES.find(w => w.view === view) || WORKSPACES[0];

function icon(workspace) {
  const svg = document.createElementNS(SVG, 'svg');
  for (const [name, value] of Object.entries({ viewBox: '0 0 24 24', fill: 'none', stroke: 'currentColor', 'stroke-width': 1.5, 'stroke-linejoin': 'round' }))
    svg.setAttribute(name, value);
  const path = document.createElementNS(SVG, 'path');
  path.setAttribute('d', workspace.icon);
  svg.append(path);
  return svg;
}

export function renderWorkspaceBox(view) {
  const workspace = workspaceOf(view);
  const box = document.getElementById('workspaceBox');
  box.dataset.view = view;
  box.style.setProperty('--workspace', workspace.color);
  document.getElementById('workspaceName').textContent = workspace.name;
  document.getElementById('workspaceIcon').replaceChildren(icon(workspace));
}

// A card that was opened while a command was running opens up when the command ends, and the other way round
export function lockWorkspaceCard(locked) {
  for (const row of document.querySelectorAll('.workspace-card button')) row.disabled = locked;
}

// The card: a click or Enter picks a workspace, Up and Down move, Esc closes
export function showWorkspaceCard(anchor, { current, locked, onPick }) {
  const rows = WORKSPACES.map(workspace => {
    const isCurrent = workspace.view === current;
    const row = el('button', { class: isCurrent ? 'current' : '', role: 'menuitemradio', 'aria-checked': String(isCurrent), disabled: locked },
      el('span', { class: 'wicon' }, icon(workspace)),
      el('span', {}, el('span', { class: 'wtitle', text: workspace.name }), isCurrent ? el('span', { class: 'wbadge', text: 'Current' }) : null,
         el('div', { text: workspace.description }), el('div', { class: 'wtabs', text: workspace.tabs })));
    row.style.setProperty('--workspace', workspace.color);
    row.addEventListener('click', () => { closeMenu(); onPick(workspace.view); });
    return row;
  });
  const menu = showMenu(anchor, [{ node: el('div', { class: 'wcaption', text: 'WORKSPACE' }) }, ...rows.map(node => ({ node })),
                                 { node: el('div', { class: 'wnote', text: NOTE }) }], 'workspace-card');
  menu.addEventListener('keydown', event => {
    const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
    if (!step) return;
    event.preventDefault();
    const index = rows.indexOf(document.activeElement);
    rows[Math.max(0, Math.min(rows.length - 1, index + step))].focus();
  });
  rows.find(row => row.classList.contains('current'))?.focus();
}
