// Gearhead Mech Pro Web - the model tree: the Geometry, FE Model and Results trees of the desktop application, read
// from pmx.model.tree (with the groups the user made) and from the collections of the API.

import { el, clear, showMenu, prompt, confirmDialog, toast, py } from './util.js';
import { errorText } from './api.js';
import { openApiDialog } from './apiform.js';

export class ModelTree {
  constructor(ctx) {
    this.ctx = ctx;
    this.root = document.getElementById('tree');
    this.expanded = new Set(JSON.parse(localStorage.getItem('gearhead.tree.expanded') || '[]'));
    this.selectedPath = null;
    document.getElementById('treeRefresh').addEventListener('click', () => ctx.refreshTree());
    document.getElementById('treeCollapse').addEventListener('click', () => {
      this.expanded.clear();
      this.save();
      this.render();
    });
  }

  save() { localStorage.setItem('gearhead.tree.expanded', JSON.stringify([...this.expanded].slice(-400))); }

  render() {
    clear(this.root);
    const data = this.ctx.treeData;
    const view = this.ctx.currentView;
    document.getElementById('treeTitle').textContent =
      { geometry: 'Geometry', femodel: 'FE Model', results: 'Results' }[view] || 'Model';
    if (!data) {
      this.root.append(el('div', { class: 'muted', style: { padding: '8px' }, text: this.ctx.session ? 'Loading...' : 'No session.' }));
      return;
    }
    if (!data.model.open) {
      this.root.append(el('div', { class: 'muted', style: { padding: '8px' },
                                   text: 'No model is open. Use File - New, Open or Import.' }));
      return;
    }
    if (view === 'results') this.renderResults(data.results);
    for (const branch of data.views[view] || []) this.root.append(this.branchNode(branch, view));
  }

  renderResults(results) {
    if (!results || !results.current) {
      this.root.append(el('div', { class: 'muted', style: { padding: '8px' }, text: 'No results are open. Run an analysis or use Results - Open.' }));
      return;
    }
    const fieldNode = { key: 'results:fields', label: 'Field outputs', count: results.fields.length };
    const fields = results.fields.map(field => ({
      key: 'results:field:' + field.name, label: field.name, leaf: false,
      children: field.components.map(component => ({
        key: 'results:component:' + field.name + ':' + component, label: component, leaf: true,
        selected: results.field?.field_name === field.name && results.field?.component_name === component,
        onclick: () => this.ctx.results.plot(field.name, component)
      }))
    }));
    this.root.append(this.simpleNode({ ...fieldNode, children: fields }));
    const derived = results.fieldOutputs.map(o => ({ key: 'results:fo:' + o.name, label: o.name, leaf: true, path: o.path,
                                                     onclick: () => this.select({ name: o.name, path: o.path }, 'pmx.results.current.field_outputs') }));
    this.root.append(this.simpleNode({ key: 'results:fieldOutputs', label: 'Result field outputs', count: derived.length, children: derived,
                                        menu: () => [{ label: 'Create...', action: () => openApiDialog(this.ctx, { path: 'pmx.results.current.field_outputs', title: 'Result field outputs' }) }] }));
    const histories = results.historyOutputs.map(o => ({ key: 'results:ho:' + o.name, label: o.name, leaf: true,
                                                         onclick: () => this.select({ name: o.name, path: o.path }, 'pmx.results.current.history_outputs'),
                                                         ondblclick: () => this.ctx.historyPlot(o.name),
                                                         menu: () => [{ label: 'Plot', action: () => this.ctx.historyPlot(o.name) },
                                                                      { label: 'All commands...', action: () => openApiDialog(this.ctx, { path: o.path, title: o.name }) }] }));
    this.root.append(this.simpleNode({ key: 'results:historyOutputs', label: 'History outputs', count: histories.length, children: histories,
                                        menu: () => [{ label: 'Create...', action: () => openApiDialog(this.ctx, { path: 'pmx.results.current.history_outputs', title: 'History outputs' }) }] }));
  }

  simpleNode(node) {
    const open = this.expanded.has(node.key) || node.leaf;
    const row = el('div', { class: 'trow' + (node.selected ? ' selected' : '') },
                   el('span', { class: 'twist', text: node.leaf ? '' : (open ? '\u25BE' : '\u25B8') }),
                   el('span', { class: 'tlabel', text: node.label }),
                   node.count !== undefined ? el('span', { class: 'tcount', text: '(' + node.count + ')' }) : null);
    const wrap = el('div', { class: 'tnode' }, row);
    const children = el('div', { class: 'tchildren' + (open && !node.leaf ? '' : ' hidden') });
    for (const child of node.children || []) children.append(this.simpleNode(child));
    wrap.append(children);
    row.addEventListener('click', () => {
      if (node.onclick) node.onclick();
      if (!node.leaf) {
        if (this.expanded.has(node.key)) this.expanded.delete(node.key); else this.expanded.add(node.key);
        this.save();
        children.classList.toggle('hidden');
        row.querySelector('.twist').textContent = children.classList.contains('hidden') ? '\u25B8' : '\u25BE';
      }
    });
    if (node.ondblclick) row.addEventListener('dblclick', node.ondblclick);
    if (node.menu) row.addEventListener('contextmenu', event => { event.preventDefault(); showMenu({ x: event.clientX, y: event.clientY }, node.menu()); });
    return wrap;
  }

  // A collection: Parts, Materials, Loads of a step, ...
  branchNode(branch, view) {
    const key = view + ':' + branch.path;
    const count = countItems(branch.children);
    const open = this.expanded.has(key);
    const row = el('div', { class: 'trow' + (this.selectedPath === branch.path ? ' selected' : '') },
                   el('span', { class: 'twist', text: open ? '\u25BE' : '\u25B8' }),
                   el('span', { class: 'tlabel', text: branch.label }),
                   el('span', { class: 'tcount', text: '(' + count + ')' }));
    const wrap = el('div', { class: 'tnode' }, row);
    const children = el('div', { class: 'tchildren' + (open ? '' : ' hidden') });
    for (const entry of branch.children) {
      if (branch.type === 'steps') children.append(this.stepNode(entry, view));
      else children.append(this.entryNode(entry, branch, view));
    }
    wrap.append(children);
    row.addEventListener('click', () => {
      if (open || !this.expanded.has(key)) {
        if (this.expanded.has(key)) this.expanded.delete(key); else this.expanded.add(key);
      }
      this.save();
      this.selectCollection(branch);
      this.render();
    });
    row.addEventListener('contextmenu', event => {
      event.preventDefault();
      showMenu({ x: event.clientX, y: event.clientY }, this.collectionMenu(branch));
    });
    return wrap;
  }

  stepNode(step, view) {
    const key = view + ':' + step.path;
    const open = this.expanded.has(key);
    const row = this.itemRow(step, open, true);
    const wrap = el('div', { class: 'tnode' }, row);
    const children = el('div', { class: 'tchildren' + (open ? '' : ' hidden') });
    for (const branch of step.children || []) children.append(this.branchNode(branch, view));
    wrap.append(children);
    row.querySelector('.twist').addEventListener('click', event => {
      event.stopPropagation();
      if (this.expanded.has(key)) this.expanded.delete(key); else this.expanded.add(key);
      this.save();
      this.render();
    });
    row.addEventListener('click', () => this.select(step, 'pmx.model.steps'));
    row.addEventListener('contextmenu', event => {
      event.preventDefault();
      showMenu({ x: event.clientX, y: event.clientY }, this.itemMenu(step, { path: 'pmx.model.steps', type: 'steps' }));
    });
    return wrap;
  }

  entryNode(entry, branch, view) {
    if (entry.group !== undefined) {
      const key = view + ':' + branch.path + ':group:' + entry.groupId;
      const open = this.expanded.has(key);
      const row = el('div', { class: 'trow' }, el('span', { class: 'twist', text: open ? '\u25BE' : '\u25B8' }),
                     el('span', { class: 'tlabel', text: '\uD83D\uDDC0 ' + entry.group }),
                     el('span', { class: 'tcount', text: '(' + countItems(entry.children) + ')' }));
      const wrap = el('div', { class: 'tnode' }, row);
      const children = el('div', { class: 'tchildren' + (open ? '' : ' hidden') });
      for (const child of entry.children) children.append(this.entryNode(child, branch, view));
      wrap.append(children);
      row.addEventListener('click', () => {
        if (this.expanded.has(key)) this.expanded.delete(key); else this.expanded.add(key);
        this.save();
        this.render();
      });
      return wrap;
    }
    const row = this.itemRow(entry, false, false);
    row.addEventListener('click', () => this.select(entry, branch.path, branch));
    row.addEventListener('dblclick', () => this.ctx.editItem(entry, branch.path));
    row.addEventListener('contextmenu', event => {
      event.preventDefault();
      this.select(entry, branch.path, branch);
      showMenu({ x: event.clientX, y: event.clientY }, this.itemMenu(entry, branch));
    });
    return el('div', { class: 'tnode' }, row);
  }

  itemRow(item, open, expandable) {
    const classes = ['trow'];
    if (item.active === false) classes.push('inactive');
    if (item.valid === false) classes.push('invalid');
    if (this.selectedPath === item.path) classes.push('selected');
    const status = item.status;
    return el('div', { class: classes.join(' '), title: item.path },
              el('span', { class: 'twist', text: expandable ? (open ? '\u25BE' : '\u25B8') : '' }),
              el('span', { class: 'tlabel', text: item.name }),
              item.visible === false ? el('span', { class: 'badge', text: 'hidden' }) : null,
              status && status !== 'None' ? el('span', { class: 'badge ' + (status === 'OK' ? 'ok' : status === 'Running' || status === 'InQueue' ? 'run' : 'bad'), text: status }) : null);
  }

  select(item, collectionPath, branch) {
    this.selectedPath = item.path;
    this.ctx.selected = { item, collectionPath, branch };
    this.render();
    this.ctx.props.showItem(item, collectionPath);
  }

  selectCollection(branch) {
    this.selectedPath = branch.path;
    this.ctx.selected = { collection: branch };
    this.ctx.props.showCollection(branch);
  }

  collectionMenu(branch) {
    return [
      { label: 'Create...', action: () => openApiDialog(this.ctx, { path: branch.path, title: branch.label, filter: n => n.startsWith('add') }) },
      { label: 'All commands...', action: () => openApiDialog(this.ctx, { path: branch.path, title: branch.label }) },
      '-',
      { label: 'New group...', disabled: !treeGroupable(branch), action: () => this.newGroup(branch) },
      { label: 'Refresh', action: () => this.ctx.refreshTree() }
    ];
  }

  itemMenu(item, branch) {
    const path = branch.path;
    const name = py.str(item.name);
    const run = async (code, label) => {
      const result = await this.ctx.session.python(code);
      this.ctx.panels.echo(code, result);
      if (result.failed) toast(errorText(result.error), 'error');
      else { toast(label + ': done.'); this.ctx.afterModelChange(); }
    };
    const isPart = /parts$/.test(path);
    const isJob = path === 'pmx.jobs';
    const items = [
      { label: 'Edit...', action: () => this.ctx.editItem(item, path) },
      { label: 'Duplicate', action: () => run(path + '.duplicate(' + name + ')', 'Duplicate') },
      { label: 'Rename...', action: async () => {
        const newName = await prompt('Rename', 'New name of ' + item.name, item.name);
        if (newName && newName !== item.name) run(path + '.rename(' + name + ', ' + py.str(newName) + ')', 'Rename');
      } },
      { label: 'Delete', action: async () => {
        if (await confirmDialog('Delete', 'Delete ' + item.name + '?', 'Delete', true)) run(path + '.remove(' + name + ')', 'Delete');
      } }
    ];
    if (item.active !== undefined && !isJob) {
      items.push('-', item.active
        ? { label: 'Deactivate', action: () => run(path + '.deactivate(' + name + ')', 'Deactivate') }
        : { label: 'Activate', action: () => run(path + '.activate(' + name + ')', 'Activate') });
    }
    if (isPart) {
      items.push('-',
        { label: 'Hide', action: () => run(path + '.hide(' + name + ')', 'Hide') },
        { label: 'Show', action: () => run(path + '.show(' + name + ')', 'Show') },
        { label: 'Color...', action: () => openApiDialog(this.ctx, { path, method: 'set_color', prefill: { part_names: item.name } }) },
        { label: 'Transparency...', action: () => openApiDialog(this.ctx, { path, method: 'set_opacity', prefill: { part_names: item.name } }) });
      if (path === 'pmx.model.geometry.parts')
        items.push({ label: 'Mesh', action: () => run('pmx.model.mesh.generate(' + name + ')', 'Mesh') });
    }
    if (isJob) {
      items.push('-',
        { label: 'Run', action: () => this.ctx.jobs.run(item.name) },
        { label: 'Check model', action: () => this.ctx.jobs.check(item.name) },
        { label: 'Kill', action: () => this.ctx.jobs.kill(item.name) },
        { label: 'Open results', action: () => this.ctx.jobs.openResults(item.name) },
        { label: 'Show output', action: () => this.ctx.jobs.showOutput(item.name) });
    }
    items.push('-', { label: 'All commands...', action: () => openApiDialog(this.ctx, { path: item.path, title: item.name }) });
    return items;
  }

  async newGroup(branch) {
    const name = await prompt('New group', 'Group name', 'Group-1');
    if (!name) return;
    const view = this.ctx.currentView;
    const step = branch.step ? ', step_name=' + py.str(branch.step) : '';
    const code = 'pmx.model.tree.add_group(' + py.str(view) + ', ' + py.str(branch.type) + ', ' + py.str(name) + step + ')';
    const result = await this.ctx.session.python(code);
    this.ctx.panels.echo(code, result);
    if (result.failed) toast(errorText(result.error), 'error');
    else this.ctx.afterModelChange();
  }
}

function treeGroupable(branch) { return branch.type && branch.type !== 'steps'; }

function countItems(children) {
  let count = 0;
  for (const child of children || []) count += child.group !== undefined ? countItems(child.children) : 1;
  return count;
}
