// Gearhead Mech Pro Web - the property panel: what an item of the tree holds, read through the API, with its
// commands. Editing goes through the replace_* call of its collection, the same command the desktop's edit dialog
// records.

import { el, clear, toast } from './util.js';
import { describeCached, openApiDialog } from './apiform.js';

export class PropertyPanel {
  constructor(ctx) {
    this.ctx = ctx;
    this.root = document.getElementById('props');
    this.token = 0;
  }

  clear(text = 'Select an item in the tree.') {
    this.token++;
    clear(this.root).append(el('div', { class: 'muted', text }));
  }

  async showCollection(branch) {
    const token = ++this.token;
    clear(this.root).append(el('h3', { text: branch.label }), el('div', { class: 'path', text: branch.path }),
                            el('div', { class: 'muted', text: 'Loading...' }));
    let description;
    try {
      description = await describeCached(this.ctx.session, branch.path);
    } catch (error) {
      if (token === this.token) clear(this.root).append(el('div', { class: 'error-text', text: error.message }));
      return;
    }
    if (token !== this.token) return;
    const methods = (description.members || []).filter(m => m.kind === 'method');
    const creators = methods.filter(m => m.name.startsWith('add'));
    const tools = methods.filter(m => !m.name.startsWith('add') && !m.name.startsWith('replace') &&
                                      !['help', 'get_names', 'contains', 'get', 'first', 'last'].includes(m.name));
    clear(this.root).append(el('h3', { text: branch.label }), el('div', { class: 'path', text: branch.path }));
    if (creators.length) {
      this.root.append(el('div', { class: 'section', text: 'Create' }));
      this.root.append(el('div', { class: 'actions' }, creators.map(m => el('button', {
        class: 'btn', text: m.name.replace(/^add_?/, '').replace(/_/g, ' ') || 'add', title: m.description || m.name,
        onclick: () => openApiDialog(this.ctx, { path: branch.path, method: m.name, title: branch.label })
      }))));
    }
    if (tools.length) {
      this.root.append(el('div', { class: 'section', text: 'Commands' }));
      this.root.append(el('div', { class: 'actions' }, tools.map(m => el('button', {
        class: 'btn', text: m.name.replace(/_/g, ' '), title: m.description || m.name,
        onclick: () => openApiDialog(this.ctx, { path: branch.path, method: m.name, title: branch.label })
      }))));
    }
    this.root.append(el('div', { class: 'section', text: 'Items' }),
                     el('div', { class: 'desc', text: countLeaves(branch.children) + ' item(s).' }));
  }

  async showItem(item, collectionPath) {
    const token = ++this.token;
    clear(this.root).append(el('h3', { text: item.name }), el('div', { class: 'path', text: item.path }),
                            el('div', { class: 'muted', text: 'Loading...' }));
    let description, values;
    try {
      description = await describeCached(this.ctx.session, item.path);
      // Plain values only: a property that returns an API object (a step's loads) is a branch of the tree
      const readable = (description.members || []).filter(m => m.kind !== 'method' && !/^[A-Z]/.test(m.returns || ''))
                                                     .map(m => m.name);
      values = await this.ctx.session.inspect(item.path, readable);
    } catch (error) {
      if (token === this.token) clear(this.root).append(el('h3', { text: item.name }), el('div', { class: 'error-text', text: error.message }));
      return;
    }
    if (token !== this.token) return;
    clear(this.root);
    this.root.append(el('h3', { text: item.name }), el('div', { class: 'path', text: item.path }));
    const actions = el('div', { class: 'actions' },
      el('button', { class: 'btn primary', text: 'Edit...', onclick: () => this.ctx.editItem(item, collectionPath) }));
    if (item.path.startsWith('pmx.results.current.history_outputs['))
      actions.append(el('button', { class: 'btn', text: 'Plot', onclick: () => this.ctx.historyPlot(item.name) }));
    this.root.append(actions);

    const table = el('table');
    const addRow = (name, value) => table.append(el('tr', {}, el('td', { text: name.replace(/_/g, ' ') }),
                                                       el('td', { class: typeof value === 'string' && value.length > 60 ? 'mono' : '', text: format(value) })));
    for (const [name, value] of Object.entries(values.members || {})) addRow(name, value);
    const named = Object.entries(values.values || {});
    if (named.length) {
      table.append(el('tr', {}, el('td', { colspan: '2', class: 'section', text: 'Values' })));
      for (const [name, value] of named) addRow(name, value);
    }
    for (const [name, error] of Object.entries(values.errors || {})) {
      table.append(el('tr', {}, el('td', { text: name }), el('td', { class: 'error-text', text: error })));
    }
    this.root.append(el('div', { class: 'section', text: 'Properties' }), table);

    // The item's own methods (a job's run, a material's get_properties, a result field's get_data, ...)
    const methods = (description.members || []).filter(m => m.kind === 'method' && m.name !== 'help');
    if (methods.length) {
      this.root.append(el('div', { class: 'section', text: 'Commands' }));
      this.root.append(el('div', { class: 'actions' }, methods.map(m => el('button', {
        class: 'btn', text: m.name.replace(/_/g, ' '), title: m.description || m.name,
        onclick: () => openApiDialog(this.ctx, { path: item.path, method: m.name, title: item.name })
      }))));
    }
  }
}

function format(value) {
  if (value === null || value === undefined) return '-';
  if (typeof value === 'boolean') return value ? 'Yes' : 'No';
  if (typeof value === 'number') return Number.isInteger(value) ? String(value) : String(Number(value.toPrecision(8)));
  if (Array.isArray(value)) {
    const text = JSON.stringify(value);
    return text.length > 400 ? text.substring(0, 400) + '...' : text;
  }
  if (typeof value === 'object') return JSON.stringify(value);
  return String(value);
}

function countLeaves(children) {
  let count = 0;
  for (const child of children || []) count += child.group !== undefined ? countLeaves(child.children) : 1;
  return count;
}

export async function editValues(ctx, item) {
  try {
    return await ctx.session.inspect(item.path, []);
  } catch (error) {
    toast(error.message, 'error');
    return { values: {} };
  }
}
