// Gearhead Mech Pro Web - the application: the sessions of the user, the header bar with the File menu, the
// workspace box (Geometry, FE Model, Results), the ribbon, and the state that keeps the tree, the 3D view and the
// panels in step with the session's model.

import { el, clear, toast, showMenu, dialog, prompt, confirmDialog, download, py, debounce } from './util.js';
import { request, Session, errorText } from './api.js';
import { openApiDialog, describeCached, clearDescribeCache } from './apiform.js';
import { Viewport } from './viewport.js';
import { ModelTree } from './tree.js';
import { PropertyPanel } from './props.js';
import { Panels, join } from './panels.js';
import { buildRibbon, renderRibbon, layoutTabs } from './ribbon.js';
import { displayMenu, renderDisplayBar, sectionDialog, animateDialog, historyPlot } from './extras.js';
import { renderWorkspaceBox, showWorkspaceCard, lockWorkspaceCard, workspaceOf } from './workspace.js';
import { aboutWindow } from './about.js';

const MODEL_EXTENSIONS = ['.ghp', '.ghpm', '.pmx', '.pmh'];
const IMPORT_EXTENSIONS = ['.step', '.stp', '.iges', '.igs', '.brep', '.stl', '.unv', '.vol', '.inp', '.mesh', '.obj', '.pmp', '.3mf'];
const RESULT_EXTENSIONS = ['.frd', '.foam', '.odb', '.dat'];

const ctx = {
  me: null,
  session: null,
  sessions: [],
  currentView: 'geometry',
  treeData: null,
  selected: null,
  ribbonTab: localStorage.getItem('gearhead.ribbon') || 'Edit',
  lastStatus: null,
  lastState: null
};

ctx.display = anchor => displayMenu(ctx, anchor);
ctx.section = () => sectionDialog(ctx);
ctx.animate = () => animateDialog(ctx);
ctx.historyPlot = name => historyPlot(ctx, name);
ctx.chooseHistoryPlot = () => {
  const outputs = ctx.treeData?.results?.historyOutputs || [];
  if (!outputs.length) { toast('The results have no history outputs.', 'error'); return; }
  if (outputs.length === 1) return ctx.historyPlot(outputs[0].name);
  showMenu({ x: innerWidth / 2 - 100, y: 160 }, [{ caption: 'Plot the history output' }, ...outputs.map(o => ({ label: o.name, action: () => ctx.historyPlot(o.name) }))]);
};

// ---------------------------------------------------------------- status bar
ctx.status = {
  set(state, kind = 'ok') {
    document.getElementById('statusState').textContent = state;
    document.getElementById('statusDot').className = 'dot' + (kind === 'busy' ? ' busy' : kind === 'down' ? ' down' : '');
  },
  message(text) { document.getElementById('statusMessage').textContent = text || ''; },
  model(status) {
    const model = status?.model;
    document.getElementById('statusUnits').textContent = model?.unitSystem && model.unitSystem !== 'Undefined' ? 'Units: ' + model.unitSystem : '';
    document.getElementById('statusSpace').textContent = model?.modelSpace && model.modelSpace !== 'Undefined' ? model.modelSpace : '';
    document.getElementById('statusCommands').textContent = model ? model.commandCount + ' commands' : '';
  }
};

// ---------------------------------------------------------------- model refresh
ctx.refreshTree = async () => {
  if (!ctx.session) { ctx.treeData = null; ctx.tree.render(); return; }
  try {
    ctx.treeData = await ctx.session.tree();
    if (ctx.treeData.currentView && ctx.treeData.currentView !== ctx.currentView) setViewLocal(ctx.treeData.currentView);
  } catch (error) {
    if (error.status === 409 && error.body?.busy) return;
    ctx.status.message(error.message);
  }
  ctx.tree.render();
  ctx.results.render();
  ctx.panels.renderJobs();
};

// After anything that may have changed the model: the tree, the picture and the header follow
ctx.afterModelChange = debounce(async () => {
  await ctx.refreshTree();
  ctx.viewport.request({});
  renderDisplayBar(ctx);
  pollState(true);
}, 150);

function setViewLocal(view) {
  ctx.currentView = view;
  renderWorkspaceBox(view);
  document.getElementById('resultBar').classList.toggle('hidden', view !== 'results' || !ctx.treeData?.results?.current);
}

ctx.setView = async view => {
  setViewLocal(view);
  // A workspace opens its own ribbon tab, as on the desktop
  ctx.ribbonTab = workspaceOf(view).tab;
  localStorage.setItem('gearhead.ribbon', ctx.ribbonTab);
  renderRibbon(ctx, ctx.ribbonTabs, ctx.ribbonTab);
  ctx.tree.render();
  ctx.props.clear();
  if (!ctx.session) return;
  try {
    await ctx.session.run('pmx.view.current = ' + py.str(view));
  } catch (error) {
    toast(error.message, 'error');
  }
  ctx.results.render();
  ctx.viewport.request({});
  renderDisplayBar(ctx);
};

// ---------------------------------------------------------------- polling
// While Python runs, the worker tells an AI agent how to collect the answer; a person is told that it works
function busyText(reason) {
  const running = /^Automation call \d+ .*?running for ([\d.]+) s/.exec(reason || '');
  return running ? 'Working... (' + Math.round(running[1]) + ' s)' : reason || 'Busy';
}

let polling = false;
async function pollState(force = false) {
  if (!ctx.session || (polling && !force)) return;
  polling = true;
  const session = ctx.session;
  try {
    const [status, state] = await Promise.all([session.status(), session.state()]);
    if (session !== ctx.session) return;
    const s = state.result;
    const previous = ctx.lastStatus;
    ctx.lastStatus = status;
    ctx.lastState = s;
    document.getElementById('undoButton').disabled = !s.canUndo;
    document.getElementById('undoButton').title = s.undoText + ' (Ctrl+Z)';
    document.getElementById('redoButton').disabled = !s.canRedo;
    document.getElementById('redoButton').title = s.redoText + ' (Ctrl+Y)';
    const file = status.model?.fileName || '';
    const name = file ? file.split(/[\\/]/).pop() : (status.model?.name || 'Model');
    document.getElementById('docTab').textContent = name + (status.model?.hasUnsavedChanges ? ' *' : '');
    document.getElementById('docTab').title = file;
    document.title = name + ' - Gearhead Mech Pro';
    ctx.status.model(status);
    lockWorkspaceCard(!status.isIdle);
    if (status.isIdle) ctx.status.set('Ready');
    else ctx.status.set(busyText(status.busyReason), 'busy');
    await ctx.panels.pollOutput(s.outputSequence);
    // A change made elsewhere (a script, an agent on the /mcp endpoint, a finished analysis) shows up here
    const changed = previous && (previous.model?.commandCount !== status.model?.commandCount ||
                                 previous.model?.fileName !== status.model?.fileName ||
                                 previous.isIdle !== status.isIdle ||
                                 previous.model?.currentView !== status.model?.currentView);
    if (changed && status.isIdle && !ctx.animating) {
      await ctx.refreshTree();
      ctx.viewport.request({});
      renderDisplayBar(ctx);
    }
    const running = (ctx.treeData?.jobs || []).some(j => j.status === 'Running' || j.status === 'InQueue');
    if (running) ctx.jobs.monitor();
  } catch (error) {
    if (error.status === 410 || error.status === 404) {
      ctx.status.set('Session ended', 'down');
      ctx.viewport.showOverlay(error.message);
    } else ctx.status.set('No answer', 'down');
  } finally {
    polling = false;
  }
}
setInterval(() => pollState(), 2000);

// ---------------------------------------------------------------- sessions
async function loadSessions(selectId) {
  ctx.sessions = await request('GET', 'api/sessions');
  const select = clear(document.getElementById('sessionSelect'));
  for (const s of ctx.sessions) select.append(el('option', { value: s.id, text: s.name + (s.state !== 'Ready' ? ' (' + s.state + ')' : '') + (ctx.me?.isAdministrator && s.owner !== ctx.me.userName ? ' - ' + s.owner : '') }));
  if (!ctx.sessions.length) select.append(el('option', { value: '', text: 'No session' }));
  const id = selectId || localStorage.getItem('gearhead.session');
  const chosen = ctx.sessions.find(s => s.id === id && s.state === 'Ready') || ctx.sessions.find(s => s.state === 'Ready');
  if (chosen) {
    select.value = chosen.id;
    if (!ctx.session || ctx.session.id !== chosen.id) await useSession(chosen.id);
  } else {
    await useSession(null);
    showLanding();
  }
}

async function useSession(id) {
  ctx.session = id ? new Session(id) : null;
  ctx.treeData = null;
  ctx.lastStatus = null;
  ctx.selected = null;
  clearDescribeCache();
  if (id) localStorage.setItem('gearhead.session', id);
  ctx.panels.resetSession();
  ctx.props.clear();
  ctx.viewport.setSession(ctx.session);
  renderRibbon(ctx, ctx.ribbonTabs, ctx.ribbonTab);
  for (const id of ['saveButton', 'undoButton', 'redoButton']) document.getElementById(id).disabled = !ctx.session;
  document.getElementById('docTab').textContent = ctx.session ? 'Loading...' : 'No session';
  if (ctx.session) {
    await ctx.refreshTree();
    pollState(true);
  } else ctx.tree.render();
  renderDisplayBar(ctx);
}

async function newSession() {
  const name = await prompt('New session', 'A name for the session (each session runs one model in its own process).',
                            'Session ' + (ctx.sessions.length + 1));
  if (name === null) return;
  ctx.status.set('Starting a session...', 'busy');
  ctx.viewport.showOverlay('Starting Gearhead Mech Pro for this session...');
  try {
    const session = await request('POST', 'api/sessions', { name });
    await loadSessions(session.id);
    toast('Session ' + session.name + ' is ready.');
  } catch (error) {
    ctx.viewport.showOverlay(null);
    toast(error.message, 'error');
    ctx.status.set('Ready');
  }
}

async function closeSession() {
  if (!ctx.session) return;
  const unsaved = ctx.lastStatus?.model?.hasUnsavedChanges;
  if (!await confirmDialog('Close session', (unsaved ? 'The model has unsaved changes, which are lost.\n' : '') +
                           'Close this session and end its process?', 'Close session', !!unsaved)) return;
  await request('DELETE', ctx.session.base);
  localStorage.removeItem('gearhead.session');
  await loadSessions();
}

function showLanding() {
  ctx.viewport.showOverlay(null);
  const body = el('div', {},
    el('p', { text: 'A session runs Gearhead Mech Pro for you on the server: one model, with the meshers, CalculiX and the Python API. Your files are kept in your workspace.' }),
    el('p', { class: 'muted', text: 'Sample models are in the Models folder of your workspace.' }));
  dialog({
    title: 'Welcome to Gearhead Mech Pro', body,
    buttons: [{ label: 'Later' }, { label: 'Start a session', primary: true, action: () => { newSession(); } }]
  });
}

// ---------------------------------------------------------------- edit
ctx.undo = async () => {
  if (!ctx.session || !ctx.lastState?.canUndo) return;
  ctx.status.set('Undoing...', 'busy');
  try {
    await ctx.session.edit('undo');
    ctx.afterModelChange();
  } catch (error) { toast(error.message, 'error'); }
};
ctx.redo = async () => {
  if (!ctx.session || !ctx.lastState?.canRedo) return;
  try {
    await ctx.session.edit('redo');
    ctx.afterModelChange();
  } catch (error) { toast(error.message, 'error'); }
};
ctx.regenerate = () => {
  if (!ctx.session) return;
  const type = el('select', {}, ['All', 'PreProcess', 'Analysis', 'PostProcess'].map(t => el('option', { value: t, text: {
    All: 'All commands', PreProcess: 'Pre-processing commands only', Analysis: 'Analysis commands only', PostProcess: 'Post-processing commands only' }[t] })));
  dialog({
    title: 'Regenerate history',
    body: el('div', {}, el('p', { text: 'Rebuilds the model by replaying the command history.' }), el('label', {}, 'Replay ', type),
             el('p', { class: 'muted', text: 'To replay with other files or another mesh, edit the session journal in the script editor and run it on a new model.' })),
    buttons: [{ label: 'Cancel' }, { label: 'Regenerate', primary: true, action: async () => {
      ctx.status.set('Regenerating history...', 'busy');
      try {
        await ctx.session.edit('regenerate', type.value);
        toast('The history was regenerated.');
      } finally { ctx.afterModelChange(); }
    } }]
  });
};

// The model space and unit system of a new model, as the desktop asks for them (null when cancelled)
async function chooseModelProperties(title, intro) {
  const description = await describeCached(ctx.session, 'pmx.new_model');
  const member = description.members[0];
  const values = name => member.parameters.find(p => p.name === name)?.values || [];
  const space = el('select', {}, values('model_space').map(v => el('option', { value: v, text: v })));
  const units = el('select', {}, values('unit_system').map(v => el('option', { value: v, text: v })));
  units.value = values('unit_system').includes('MM_TON_S_C') ? 'MM_TON_S_C' : units.value;
  return new Promise(resolve => {
    let chosen = null;
    dialog({
      title,
      body: el('div', {}, intro ? el('p', { class: 'muted', text: intro }) : null,
               el('div', { class: 'form-grid' }, el('label', { text: 'Model space' }), space, el('label', { text: 'Unit system' }), units)),
      buttons: [{ label: 'Cancel' }, { label: 'OK', primary: true, action: () => { chosen = { space: space.value, units: units.value }; } }],
      onClose: () => resolve(chosen)
    });
  });
}

ctx.newModel = async () => {
  if (!ctx.session) return;
  const chosen = await chooseModelProperties('New model');
  if (!chosen) return;
  if (ctx.lastStatus?.model?.hasUnsavedChanges &&
      !await confirmDialog('Unsaved changes', 'The model has unsaved changes. Discard them?', 'Discard', true)) return;
  try {
    await ctx.session.run('pmx.new_model(' + py.str(chosen.space) + ', ' + py.str(chosen.units) + ', discard_changes=True)');
  } catch (error) { toast(error.message, 'error'); }
  ctx.afterModelChange();
  ctx.viewport.request({ zoom_to_fit: true });
};

// An import needs a model with a unit system; a session starts without one, so it is asked for first
async function ensureModel() {
  const model = ctx.lastStatus?.model;
  if (model && model.unitSystem !== 'Undefined' && model.modelSpace !== 'Undefined') return true;
  const chosen = await chooseModelProperties('Model properties', 'The model needs a model space and a unit system before the import. The numbers of the imported file are read in this unit system.');
  if (!chosen) return false;
  await ctx.session.run('pmx.model.properties.model_space = ' + py.str(chosen.space) + '\n' +
                        'pmx.model.properties.unit_system = ' + py.str(chosen.units));
  return true;
}

// ---------------------------------------------------------------- items
ctx.editItem = async (item, collectionPath) => {
  try {
    const description = await describeCached(ctx.session, collectionPath);
    const methods = (description.members || []).filter(m => m.kind === 'method').map(m => m.name);
    const type = item.item_type ? String(item.item_type).toLowerCase() : '';
    let method = methods.find(m => m === 'replace_' + type) || methods.find(m => m === 'replace');
    if (!method) method = methods.find(m => m.startsWith('replace'));
    if (!method) { openApiDialog(ctx, { path: item.path, title: item.name }); return; }
    // What the item holds now: its plain properties and its named values, shown as "keep: ..." in the form
    const itemDescription = await describeCached(ctx.session, item.path);
    const readable = (itemDescription.members || []).filter(m => m.kind !== 'method' && !/^[A-Z]/.test(m.returns || '')).map(m => m.name);
    const values = await ctx.session.inspect(item.path, readable);
    const current = { ...(values.members || {}), ...(values.values || {}) };
    openApiDialog(ctx, { path: collectionPath, method, title: 'Edit ' + item.name, filter: n => n.startsWith('replace'),
                         prefill: { old_name: item.name }, current: { name: item.name, ...current } });
  } catch (error) {
    toast(error.message, 'error');
  }
};

function allNames(type, view = 'femodel') {
  const branch = (ctx.treeData?.views?.[view] || []).find(b => b.type === type);
  const flat = nodes => (nodes || []).flatMap(n => n.group !== undefined ? flat(n.children) : [n]);
  return branch ? flat(branch.children) : [];
}

ctx.withStep = callback => {
  const steps = (ctx.treeData?.views?.femodel || []).find(b => b.type === 'steps')?.children || [];
  if (!steps.length) { toast('Create a step first (Step - Step).', 'error'); return; }
  const selectedStep = ctx.selected?.item?.path?.match(/^pmx\.model\.steps\['(.+?)'\]/)?.[1];
  if (selectedStep) return callback(selectedStep);
  if (steps.length === 1) return callback(steps[0].name);
  showMenu({ x: innerWidth / 2 - 100, y: 160 }, [{ caption: 'Choose the step' }, ...steps.map(s => ({ label: s.name, action: () => callback(s.name) }))]);
};

ctx.withJob = callback => {
  const jobs = ctx.treeData?.jobs || [];
  if (!jobs.length) { toast('Create an analysis first (Analysis - New).', 'error'); return; }
  const selected = ctx.selected?.collectionPath === 'pmx.jobs' ? ctx.selected.item.name : ctx.panels.selectedJob;
  if (selected && jobs.some(j => j.name === selected)) return callback(selected);
  if (jobs.length === 1) return callback(jobs[0].name);
  showMenu({ x: innerWidth / 2 - 100, y: 160 }, [{ caption: 'Choose the analysis' }, ...jobs.map(j => ({ label: j.name, action: () => callback(j.name) }))]);
};

ctx.meshParts = () => {
  const parts = allNames('parts', 'geometry').map(p => p.name);
  if (!parts.length) { toast('There is no geometry part to mesh. Import a geometry first.', 'error'); return; }
  const list = el('div', {}, parts.map(name => el('label', { style: { display: 'block' } }, el('input', { type: 'checkbox', value: name, checked: true }), ' ' + name)));
  dialog({
    title: 'Create mesh', body: el('div', {}, el('p', { class: 'muted', text: 'Meshes the parts with their mesh setup items (Mesh - Mesh Setup). Large parts take a while; the output shows the mesher.' }), list),
    buttons: [{ label: 'Cancel' }, { label: 'Mesh', primary: true, action: async () => {
      const names = [...list.querySelectorAll('input:checked')].map(i => i.value);
      if (!names.length) return false;
      ctx.status.set('Meshing...', 'busy');
      ctx.panels.showTab('output');
      const code = 'pmx.model.mesh.generate(' + py.list(names) + ')';
      const result = await ctx.session.python(code, { timeout: 30 });
      ctx.panels.echo(code, result);
      if (result.failed) toast(errorText(result.error), 'error'); else toast('Meshing finished.');
      ctx.afterModelChange();
    } }]
  });
};

ctx.showAllParts = async () => {
  const view = ctx.currentView;
  const path = view === 'geometry' ? 'pmx.model.geometry.parts' : view === 'results' ? null : 'pmx.model.parts';
  if (!path) return;
  const names = allNames('parts', view).map(p => p.name);
  if (!names.length) return;
  const code = path + '.show(' + py.list(names) + ')';
  const result = await ctx.session.python(code);
  ctx.panels.echo(code, result);
  ctx.afterModelChange();
};

// ---------------------------------------------------------------- analyses
ctx.jobs = {
  async run(name) {
    try {
      const answer = await ctx.session.tool('run_job', { name });
      toast('Analysis ' + name + ': ' + (answer.status || 'started'));
      ctx.panels.selectedJob = name;
      ctx.panels.showTab('jobs');
      ctx.afterModelChange();
      ctx.jobs.monitor();
    } catch (error) { toast(error.message, 'error'); }
  },
  async check(name) {
    ctx.panels.showTab('jobs');
    ctx.panels.setJobOutput('Checking the model of ' + name + '...');
    const result = await ctx.session.python('print(pmx.jobs[' + py.str(name) + '].check_model(timeout=300))', { timeout: 30 });
    if (result.failed) { ctx.panels.setJobOutput(result.error); toast(errorText(result.error), 'error'); }
    else { await ctx.jobs.showOutput(name); toast('Model check of ' + name + ': ' + (result.output || '').trim()); }
    ctx.afterModelChange();
  },
  async kill(name) {
    if (!await confirmDialog('Kill analysis', 'Kill the analysis ' + name + '?', 'Kill', true)) return;
    try { await ctx.session.run('pmx.jobs[' + py.str(name) + '].kill()'); toast(name + ' was killed.'); }
    catch (error) { toast(error.message, 'error'); }
    ctx.afterModelChange();
  },
  async openResults(name) {
    ctx.status.set('Opening results...', 'busy');
    try {
      await ctx.session.run('pmx.jobs.open_results(' + py.str(name) + ')', { timeout: 30 });
      await ctx.refreshTree();
      await ctx.setView('results');
      ctx.viewport.request({ zoom_to_fit: true });
    } catch (error) { toast(error.message, 'error'); }
  },
  async showOutput(name) {
    try {
      const answer = await ctx.session.tool('get_job', { name, include_output: true });
      const value = answer.value || {};
      ctx.panels.setJobOutput((value.output || '') + '\n\nStatus: ' + value.status + (value.is_up_to_date === false ? ' (results out of date)' : ''));
    } catch (error) { ctx.panels.setJobOutput(error.message); }
  },
  monitorBusy: false,
  async monitor() {
    if (ctx.jobs.monitorBusy) return;
    ctx.jobs.monitorBusy = true;
    try {
      const name = ctx.panels.selectedJob || (ctx.treeData?.jobs || []).find(j => j.status === 'Running')?.name;
      // The status first: this is not called again once it says finished, and the output must be the last one then
      await ctx.refreshTree();
      if (name) await ctx.jobs.showOutput(name);
    } finally { ctx.jobs.monitorBusy = false; }
  }
};

// ---------------------------------------------------------------- results bar
ctx.results = {
  render() {
    const bar = document.getElementById('resultBar');
    const results = ctx.treeData?.results;
    const show = ctx.currentView === 'results' && results?.current;
    bar.classList.toggle('hidden', !show);
    if (!show) return;
    clear(bar);
    const field = results.field || {};
    const fieldSelect = el('select', {}, results.fields.map(f => el('option', { value: f.name, text: f.name })));
    fieldSelect.value = field.field_name || results.fields[0]?.name || '';
    const componentSelect = el('select');
    const fillComponents = () => {
      clear(componentSelect).append(...(results.fields.find(f => f.name === fieldSelect.value)?.components || []).map(c => el('option', { value: c, text: c })));
    };
    fillComponents();
    if (field.component_name) componentSelect.value = field.component_name;
    fieldSelect.addEventListener('change', () => { fillComponents(); ctx.results.plot(fieldSelect.value, componentSelect.value); });
    componentSelect.addEventListener('change', () => ctx.results.plot(fieldSelect.value, componentSelect.value));
    const increments = el('select', {}, results.steps.flatMap(s => s.increments.map(i => el('option', { value: s.id + ':' + i.id, text: 'Step ' + s.id + ' \u00b7 Inc ' + i.id + ' (t=' + Number(i.time.toPrecision(6)) + ')' }))));
    if (field.step_id !== undefined) increments.value = field.step_id + ':' + field.increment_id;
    increments.addEventListener('change', () => {
      const [stepId, incrementId] = increments.value.split(':');
      ctx.results.apply('pmx.view.set_result_increment(' + Number(stepId) + ', ' + Number(incrementId) + ')');
    });
    const choice = (label, property, values) => {
      const select = el('select', {}, values.map(v => el('option', { value: v, text: v })));
      select.value = results.view?.[property] ?? values[0];
      select.addEventListener('change', () => ctx.results.apply('pmx.view.' + property + ' = ' + py.str(select.value)));
      return el('label', {}, label, select);
    };
    const factor = el('input', { type: 'number', step: 'any', value: results.view?.deformation_factor ?? '', title: 'Deformation scale factor (UserDefined)' });
    factor.addEventListener('change', () => ctx.results.apply('pmx.view.deformation_type = "UserDefined"\npmx.view.deformation_factor = ' + py.num(Number(factor.value))));
    const min = el('input', { type: 'number', step: 'any', placeholder: 'min' });
    const max = el('input', { type: 'number', step: 'any', placeholder: 'max' });
    bar.append(
      el('label', {}, 'Field', fieldSelect), componentSelect, increments,
      choice('Plot', 'result_type', ['Undeformed', 'Deformed', 'ColorContours', 'VectorPlot', 'TensorPlot']),
      choice('Scale', 'deformation_type', ['Undeformed', 'TrueScale', 'Automatic', 'Automatic025', 'Automatic05', 'Automatic2', 'Automatic5', 'UserDefined']),
      factor,
      choice('Undeformed', 'undeformed_model', ['None', 'WireframeBody', 'SolidBody']),
      el('label', {}, 'Legend', min, max),
      el('button', { class: 'btn', text: 'Set', onclick: () => {
        if (min.value === '' || max.value === '') { toast('Enter both legend limits.'); return; }
        ctx.results.apply('pmx.view.set_legend_range(' + py.num(Number(min.value)) + ', ' + py.num(Number(max.value)) + ')');
      } }),
      el('button', { class: 'btn', text: 'Auto', onclick: () => ctx.results.apply('pmx.view.reset_legend_range()') }),
      el('button', { class: 'btn', text: 'Min/Max', title: 'Min and max labels', onclick: () => ctx.results.apply('_mm = pmx.view.annotations.get_min_max()\npmx.view.annotations.show_min_max(not _mm[0], not _mm[1])') }),
      el('button', { class: 'btn', text: '\u25B6 Animate', title: 'Animate the deformation or the increments', onclick: () => ctx.animate() }),
      el('button', { class: 'btn', text: 'XY Plot', title: 'Plot a history output', onclick: () => ctx.chooseHistoryPlot() })
    );
  },
  async plot(field, component) {
    await ctx.results.apply('pmx.view.set_result_field(' + py.str(field) + ', ' + py.str(component) + ')');
  },
  async apply(code) {
    try {
      await ctx.session.run(code);
    } catch (error) { toast(error.message, 'error'); }
    await ctx.refreshTree();
    ctx.viewport.request({});
  }
};

// ---------------------------------------------------------------- files
ctx.files = {
  defaultCommand(name) {
    const ext = (name.match(/\.[^.]+$/)?.[0] || '').toLowerCase();
    if (MODEL_EXTENSIONS.includes(ext)) return { command: 'open', label: 'Open' };
    if (RESULT_EXTENSIONS.includes(ext)) return { command: 'open_results', label: 'Open results' };
    if (IMPORT_EXTENSIONS.includes(ext)) return { command: 'import', label: 'Import' };
    return null;
  },
  async runCommand(command, path) {
    if (!ctx.session) { toast('Start a session first.', 'error'); return; }
    let discard = false;
    if (command === 'open' && ctx.lastStatus?.model?.hasUnsavedChanges) {
      if (!await confirmDialog('Unsaved changes', 'The model has unsaved changes. Discard them and open ' + path + '?', 'Discard and open', true)) return;
      discard = true;
    }
    if ((command === 'import' || command === 'import_materials') && !await ensureModel()) return;
    ctx.status.set(command.replace('_', ' ') + '...', 'busy');
    try {
      const countParts = () => ctx.session.eval('len(pmx.model.geometry.parts.get_names()) + len(pmx.model.parts.get_names())');
      const partsBefore = command === 'import' ? await countParts() : 0;
      const answer = await ctx.session.fileCommand(command, path, discard);
      const result = answer.result;
      if (result && result.failed) { toast(errorText(result.error), 'error'); return; }
      // The engine reports a file it cannot read in its output only
      if (command === 'import' && !result?.running && await countParts() <= partsBefore) {
        toast('No part was imported from ' + path + '. The Output tab says why.', 'error');
        ctx.panels.showTab('output');
        ctx.afterModelChange();
        return;
      }
      if (result && result.running) toast('Still working; the view updates when it is done.');
      const verbs = { open: 'Opened ', import: 'Imported ', import_materials: 'Imported the materials of ', save: 'Saved ', open_results: 'Opened the results ', update_nodal_coordinates: 'Updated the nodes from ' };
      toast((verbs[command] || 'Exported ') + path);
      if (command === 'open_results') await ctx.setView('results');
      ctx.afterModelChange();
      if (command !== 'save' && !command.startsWith('export')) ctx.viewport.request({ zoom_to_fit: true });
    } catch (error) {
      toast(error.message, 'error');
    } finally {
      ctx.status.set('Ready');
    }
  },
  async upload(files, folder) {
    if (!files.length) return;
    const form = new FormData();
    for (const file of files) form.append('files', file, file.name);
    ctx.status.set('Uploading ' + files.length + ' file(s)...', 'busy');
    try {
      const answer = await request('POST', 'api/files/upload?path=' + encodeURIComponent(folder || ''), form);
      toast('Uploaded ' + answer.files.join(', '));
      return answer.files;
    } catch (error) {
      toast(error.message, 'error');
      return [];
    } finally { ctx.status.set('Ready'); }
  },
  async view(path) {
    const file = await request('GET', 'api/files/text?path=' + encodeURIComponent(path));
    dialog({ title: path, wide: true, body: el('pre', { class: 'code-preview', style: { maxHeight: '65vh', overflow: 'auto', margin: 0 }, text: file.text + (file.truncated ? '\n... (truncated)' : '') }),
             buttons: [{ label: 'Download', action: () => download('api/files/download?path=' + encodeURIComponent(path)) }, { label: 'Close' }] });
  },
  // A file dialog over the workspace: pick a file (open) or name one (save)
  async pick({ title, extensions = null, onPick, save = false, defaultName = '' }) {
    let folder = localStorage.getItem('gearhead.files.folder') || '';
    const list = el('table', { class: 'list' });
    const crumbs = el('div', { class: 'crumbs' });
    const nameInput = el('input', { type: 'text', value: defaultName, style: { flex: '1' } });
    const upload = el('input', { type: 'file', multiple: true, class: 'hidden' });
    let chosen = null;
    const load = async () => {
      let listing;
      try { listing = await request('GET', 'api/files?path=' + encodeURIComponent(folder)); }
      catch (error) { if (folder) { folder = ''; return load(); } throw error; }
      localStorage.setItem('gearhead.files.folder', folder);
      clear(crumbs).append(el('button', { text: 'Workspace', onclick: () => { folder = ''; load(); } }));
      let acc = '';
      for (const part of folder.split('/').filter(Boolean)) {
        acc = join(acc, part);
        const target = acc;
        crumbs.append('/', el('button', { text: part, onclick: () => { folder = target; load(); } }));
      }
      clear(list);
      for (const entry of listing.entries) {
        const ext = (entry.name.match(/\.[^.]+$/)?.[0] || '').toLowerCase();
        if (!entry.isDirectory && extensions && !extensions.includes(ext)) continue;
        const row = el('tr', { class: 'clickable' }, el('td', { text: (entry.isDirectory ? '\uD83D\uDCC1 ' : '\uD83D\uDCC4 ') + entry.name }),
                       el('td', { class: 'muted', text: entry.isDirectory ? '' : new Date(entry.modifiedUtc).toLocaleString() }));
        row.addEventListener('click', () => {
          if (entry.isDirectory) { folder = entry.path; load(); return; }
          for (const r of list.querySelectorAll('tr')) r.classList.remove('selected');
          row.classList.add('selected');
          chosen = entry.path;
          nameInput.value = entry.name;
        });
        row.addEventListener('dblclick', () => { if (!entry.isDirectory) { chosen = entry.path; finish(); } });
        list.append(row);
      }
      if (!list.childNodes.length) list.append(el('tr', {}, el('td', { class: 'muted', text: 'Nothing here' + (extensions ? ' of type ' + extensions.join(', ') : '') + '. Upload a file.' })));
    };
    upload.addEventListener('change', async () => {
      const written = await ctx.files.upload([...upload.files], folder);
      upload.value = '';
      await load();
      if (written.length === 1 && !save) { chosen = written[0]; nameInput.value = written[0].split('/').pop(); }
    });
    let d;
    const finish = () => {
      const path = save || !chosen ? join(folder, nameInput.value.trim()) : chosen;
      if (!nameInput.value.trim()) { toast('Choose a file.'); return false; }
      d.close();
      onPick(path);
      return true;
    };
    d = dialog({
      title, wide: true,
      body: el('div', {}, el('div', { class: 'toolbar' }, crumbs, el('span', { style: { flex: '1' } }),
                             el('button', { class: 'btn', text: 'Upload...', onclick: () => upload.click() }), upload),
               el('div', { style: { maxHeight: '50vh', overflow: 'auto', margin: '6px 0' } }, list),
               el('div', { style: { display: 'flex', gap: '6px', alignItems: 'center' } }, el('span', { text: 'File name' }), nameInput)),
      buttons: [{ label: 'Cancel' }, { label: save ? 'Save' : 'Open', primary: true, action: () => { finish(); return false; } }]
    });
    await load();
  },
  openDialog() {
    ctx.files.pick({ title: 'Open', extensions: [...MODEL_EXTENSIONS, ...RESULT_EXTENSIONS], onPick: path => ctx.files.runCommand(ctx.files.defaultCommand(path).command, path) });
  },
  importDialog() {
    ctx.files.pick({ title: 'Import', extensions: IMPORT_EXTENSIONS, onPick: path => ctx.files.runCommand('import', path) });
  },
  async save() {
    const file = ctx.lastStatus?.model?.fileName;
    if (!file) return ctx.files.saveAs('save', '.ghp');
    // The file of the model, which is in the workspace when it was opened from it
    const code = 'pmx.save(' + py.str(file) + ')';
    const result = await ctx.session.python(code, { timeout: 30 });
    ctx.panels.echo(code, result);
    if (result.failed) toast(errorText(result.error), 'error'); else toast('Saved ' + file.split(/[\\/]/).pop());
    ctx.afterModelChange();
  },
  saveAs(command, extension) {
    const file = ctx.lastStatus?.model?.fileName || '';
    const base = file ? file.split(/[\\/]/).pop().replace(/\.[^.]+$/, '') : (ctx.lastStatus?.model?.name || 'model');
    ctx.files.pick({ title: command === 'save' ? 'Save As' : 'Export', save: true, defaultName: base + extension,
                     extensions: command === 'save' ? ['.ghp', '.ghpm', '.pmx'] : null,
                     onPick: path => ctx.files.runCommand(command, /\.[^./]+$/.test(path) ? path : path + extension) });
  }
};

function fileMenu(anchor) {
  const has = !!ctx.session;
  showMenu(anchor, [
    { label: 'New Model...', action: () => ctx.newModel(), disabled: !has },
    { label: 'Open...', action: () => ctx.files.openDialog(), disabled: !has, key: 'Ctrl+O' },
    { label: 'Import...', action: () => ctx.files.importDialog(), disabled: !has },
    '-',
    { label: 'Save', action: () => ctx.files.save(), disabled: !has, key: 'Ctrl+S' },
    { label: 'Save As...', action: () => ctx.files.saveAs('save', '.ghp'), disabled: !has },
    '-',
    { caption: 'Export' },
    { label: 'CalculiX input file (.inp)...', action: () => ctx.files.saveAs('export_calculix', '.inp'), disabled: !has },
    { label: 'Abaqus input file (.inp)...', action: () => ctx.files.saveAs('export_abaqus', '.inp'), disabled: !has },
    { label: 'Model (.inp, .unv, ...)...', action: () => ctx.files.saveAs('export_model', '.inp'), disabled: !has },
    { label: '3MF (.3mf)...', action: () => ctx.files.saveAs('export_3mf', '.3mf'), disabled: !has },
    { label: 'Geometry, mesh, results...', action: () => openApiDialog(ctx, { path: 'pmx', filter: n => n.startsWith('export_'), title: 'Export' }), disabled: !has },
    { label: 'Parameters (.pmp)...', action: () => openApiDialog(ctx, { path: 'pmx.model.parameters', method: 'export_to_file', filter: n => /file/.test(n), title: 'Parameters' }), disabled: !has },
    { label: 'Python session journal (.py)', action: () => download(ctx.session.base + '/journal', 'session_journal.py'), disabled: !has },
    '-',
    { label: 'Open results...', action: () => ctx.files.pick({ title: 'Open results', extensions: RESULT_EXTENSIONS, onPick: path => ctx.files.runCommand('open_results', path) }), disabled: !has },
    { label: 'Workspace files', action: () => ctx.panels.showTab('files') },
    '-',
    { label: 'New session...', action: () => newSession() },
    { label: 'Close session', action: () => closeSession(), disabled: !has },
    ctx.me?.canSignOut ? '-' : null,
    ctx.me?.canSignOut ? { label: 'Sign Out', action: () => signOut() } : null
  ]);
}

// ---------------------------------------------------------------- tools and help dialogs
ctx.settingsDialog = async () => {
  const data = await request('GET', 'api/settings');
  const sections = Object.keys(data.settings);
  const select = el('select', {}, sections.map(s => el('option', { value: s, text: s })));
  const editor = el('textarea', { spellcheck: 'false', style: { width: '100%', height: '46vh' } });
  const edited = JSON.parse(JSON.stringify(data.overrides || {}));
  const show = () => { editor.value = JSON.stringify(edited[select.value] || data.settings[select.value] || {}, null, 2); };
  const keep = () => {
    try {
      const value = JSON.parse(editor.value);
      if (JSON.stringify(value) !== JSON.stringify(data.settings[select.value])) edited[select.value] = value;
      return true;
    } catch (error) { toast('The section is not valid JSON: ' + error.message, 'error'); return false; }
  };
  let previous = sections[0];
  select.addEventListener('change', () => {
    const now = select.value;
    select.value = previous;
    if (!keep()) return;
    select.value = previous = now;
    show();
  });
  show();
  dialog({
    title: 'Settings', wide: true,
    body: el('div', {}, el('p', { class: 'muted', text: 'Tools - Settings of the desktop application, as the settings.json sections your new sessions start with: graphics, colors, meshing, pre- and post-processing, the solver (processors, environment). The server sets the CalculiX executable and the work directory.' }),
             el('label', {}, 'Section ', select), editor),
    buttons: [
      { label: 'Reset all', danger: true, action: async () => { await request('DELETE', 'api/settings'); toast('Your settings were reset to the server defaults.'); } },
      { label: 'Cancel' },
      { label: 'Save', primary: true, action: async () => {
        if (!keep()) return false;
        await request('PUT', 'api/settings', edited);
        toast('Saved. The settings apply to sessions started from now on.');
      } }
    ]
  });
};

ctx.apiExplorer = async () => {
  if (!ctx.session) return;
  const pathInput = el('input', { type: 'text', value: 'pmx', class: 'mono', style: { flex: '1' } });
  const out = el('div', { style: { maxHeight: '60vh', overflow: 'auto' } });
  const go = async path => {
    pathInput.value = path;
    clear(out).append(el('div', { class: 'muted', text: 'Loading...' }));
    try {
      const d = await ctx.session.describe(path);
      clear(out);
      out.append(el('div', { class: 'muted', text: d.type + (d.names ? ' - items: ' + d.names.join(', ') : '') + (d.note ? ' - ' + d.note : '') }));
      const table = el('table', { class: 'list' });
      for (const m of d.members || []) {
        const row = el('tr', { class: 'clickable' }, el('td', { class: 'mono', text: m.name + (m.kind === 'method' ? '(' + (m.arguments || '') + ')' : '') }),
                       el('td', { class: 'muted', text: (m.returns ? '\u2192 ' + m.returns + '  ' : '') + (m.description || '') }));
        row.addEventListener('click', () => {
          if (m.kind === 'method') openApiDialog(ctx, { path: d.resolvedAs === 'member' ? path.replace(/\.[^.]+$/, '') : path, method: m.name });
          else go(path + '.' + m.name);
        });
        table.append(row);
      }
      out.append(table);
    } catch (error) { clear(out).append(el('div', { class: 'error-text', text: error.message })); }
  };
  pathInput.addEventListener('keydown', event => { if (event.key === 'Enter') go(pathInput.value); });
  dialog({ title: 'Python API explorer', wide: true,
           body: el('div', {}, el('div', { style: { display: 'flex', gap: '6px', marginBottom: '6px' } }, pathInput,
                                  el('button', { class: 'btn', text: 'Describe', onclick: () => go(pathInput.value) }),
                                  el('button', { class: 'btn', text: 'Up', onclick: () => go(pathInput.value.includes('.') ? pathInput.value.replace(/\.[^.]+$/, '') : 'pmx') })), out),
           buttons: [{ label: 'Close' }] });
  go('pmx');
};

ctx.automationDialog = async () => {
  if (!ctx.session) return;
  const config = await request('GET', ctx.session.base + '/mcp-config');
  dialog({ title: 'Automation server (MCP)', wide: true, body: el('div', {},
    el('p', { text: 'An AI assistant drives this session through the MCP endpoint of the server, with every tool of the desktop automation server: it sees and changes the model you see here.' }),
    el('div', { class: 'section', text: 'Endpoint' }), el('div', { class: 'code-preview', text: config.url }),
    el('p', { class: 'muted', text: config.note }),
    el('div', { class: 'section', text: 'Claude Code' }), el('div', { class: 'code-preview', text: config.claudeCode }),
    el('div', { class: 'section', text: 'MCP client configuration' }), el('div', { class: 'code-preview', text: JSON.stringify({ mcpServers: config.mcpServers }, null, 2) })),
    buttons: [{ label: 'Close' }] });
};

ctx.sessionLog = async () => {
  if (!ctx.session) return;
  const response = await request('GET', ctx.session.base + '/log', undefined, { raw: true });
  const text = await response.text();
  dialog({ title: 'Session log', wide: true, body: el('pre', { class: 'code-preview', style: { maxHeight: '65vh', overflow: 'auto', margin: 0 }, text: text.slice(-200000) }), buttons: [{ label: 'Close' }] });
};

ctx.guideDialog = async () => {
  let text = 'Start a session to read the guide.';
  if (ctx.session) { try { text = await ctx.session.tool('get_guide'); } catch (error) { text = error.message; } }
  dialog({ title: 'Guide', wide: true, body: el('div', {},
    el('p', { text: 'Gearhead Mech Pro Web runs the Gearhead Mech Pro engine on the server. Import a geometry (Geometry - Import), set up and create the mesh (Mesh), define materials and sections (Property), steps, boundary conditions and loads (Step), add and run an analysis (Analysis), and look at the results (Results). Every action is recorded in the command history (History tab) and can be undone, regenerated and exported as a Python journal.' }),
    el('div', { class: 'section', text: 'Python API guide' }),
    el('pre', { class: 'code-preview', style: { maxHeight: '50vh', overflow: 'auto' }, text: typeof text === 'string' ? text : JSON.stringify(text, null, 2) })),
    buttons: [{ label: 'Close' }] });
};

ctx.aboutDialog = async () => aboutWindow(await request('GET', 'api/info'));

// ---------------------------------------------------------------- account
async function signOut() {
  if (!await confirmDialog('Sign out', 'Sign out of Gearhead Mech Pro?\n\nYour sessions stay open on the server, with their models, and are ' +
                           'there when you sign in again. A session nobody uses for a while is saved to the autosave folder and closed.', 'Sign out')) return;
  if (ctx.me.authMode === 'OpenIdConnect') { location.href = 'account/logout'; return; }
  await request('POST', 'api/account/logout');
  location.href = 'login.html';
}

function renderAccount() {
  const me = ctx.me;
  const button = document.getElementById('accountButton');
  document.getElementById('accountInitials').textContent = me.initials;
  document.getElementById('accountName').textContent = me.displayName;
  button.title = 'Signed in as ' + (me.email || me.userName);
  button.classList.remove('hidden');
  button.addEventListener('click', () => showMenu(button, [
    { node: el('div', { class: 'account' }, el('div', { class: 'name', text: me.displayName }),
               el('div', { class: 'email', text: me.email || (me.userName !== me.displayName ? me.userName : '') }),
               el('div', { class: 'status', text: me.accountStatus + (me.isAdministrator ? ' \u00b7 administrator' : '') })) },
    '-',
    { label: 'Settings...', action: () => ctx.settingsDialog() },
    { label: 'Sessions...', action: () => sessionsDialog() },
    me.canSignOut ? '-' : null,
    me.canSignOut ? { label: 'Sign Out', action: () => signOut() } : null
  ]));
}

// ---------------------------------------------------------------- theme and keyboard
function applyTheme(theme) {
  document.documentElement.dataset.theme = theme;
  localStorage.setItem('gearhead.theme', theme);
  const button = document.getElementById('themeButton');
  button.textContent = theme === 'dark' ? '\u2600' : '\u263E';
  button.title = theme === 'dark' ? 'Light mode' : 'Dark mode';
}

document.addEventListener('keydown', event => {
  if (document.querySelector('.backdrop')) return;
  const typing = /INPUT|TEXTAREA|SELECT/.test(document.activeElement?.tagName || '');
  if (event.ctrlKey && event.key.toLowerCase() === 's') { event.preventDefault(); ctx.session && ctx.files.save(); }
  else if (event.ctrlKey && event.key.toLowerCase() === 'o') { event.preventDefault(); ctx.session && ctx.files.openDialog(); }
  else if (!typing && event.ctrlKey && event.key.toLowerCase() === 'z') { event.preventDefault(); ctx.undo(); }
  else if (!typing && event.ctrlKey && event.key.toLowerCase() === 'y') { event.preventDefault(); ctx.redo(); }
});

// ---------------------------------------------------------------- start
// A command that fails without a message of its own still tells the person why
window.addEventListener('unhandledrejection', event => {
  if (!event.reason?.message || event.reason.name === 'AbortError') return;
  event.preventDefault();
  toast(errorText(event.reason.message), 'error');
});

async function start() {
  applyTheme(localStorage.getItem('gearhead.theme') || 'light');
  ctx.viewport = new Viewport(ctx);
  ctx.tree = new ModelTree(ctx);
  ctx.props = new PropertyPanel(ctx);
  ctx.panels = new Panels(ctx);
  ctx.ribbonTabs = buildRibbon(ctx);
  renderRibbon(ctx, ctx.ribbonTabs, ctx.ribbonTab);

  document.getElementById('themeButton').addEventListener('click', () => applyTheme(document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark'));
  document.getElementById('fileMenuButton').addEventListener('click', event => fileMenu(event.currentTarget));
  document.getElementById('saveButton').addEventListener('click', () => ctx.files.save());
  document.getElementById('undoButton').addEventListener('click', () => ctx.undo());
  document.getElementById('redoButton').addEventListener('click', () => ctx.redo());
  document.getElementById('newSessionButton').addEventListener('click', () => newSession());
  document.getElementById('sessionSelect').addEventListener('change', event => useSession(event.target.value || null));
  document.getElementById('workspaceBox').addEventListener('click', event => showWorkspaceCard(event.currentTarget, {
    current: ctx.currentView, locked: !ctx.session || ctx.lastStatus?.isIdle === false, onPick: view => ctx.setView(view)
  }));
  new ResizeObserver(() => layoutTabs(ctx, ctx.ribbonTabs, ctx.ribbonTab)).observe(document.getElementById('tabs'));
  setViewLocal('geometry');

  try {
    ctx.me = await request('GET', 'api/me');
  } catch (error) {
    if (error.status !== 401) toast(error.message, 'error');
    return;
  }
  renderAccount();
  await loadSessions();
}

async function sessionsDialog() {
  const sessions = await request('GET', 'api/sessions');
  const table = el('table', { class: 'list' }, el('tr', {}, ['Name', 'Owner', 'State', 'Started', 'Last used', ''].map(h => el('th', { text: h }))));
  for (const s of sessions) {
    table.append(el('tr', {}, el('td', { text: s.name }), el('td', { text: s.owner }), el('td', { text: s.state + (s.error ? ': ' + s.error : '') }),
                    el('td', { text: new Date(s.createdUtc).toLocaleString() }), el('td', { text: new Date(s.lastActivityUtc).toLocaleString() }),
                    el('td', {}, el('button', { class: 'btn danger', text: 'Close', onclick: async () => {
                      if (!await confirmDialog('Close session', 'Close ' + s.name + '? Unsaved changes are lost.', 'Close', true)) return;
                      await request('DELETE', 'api/sessions/' + s.id);
                      d.close();
                      loadSessions();
                    } }))));
  }
  const d = dialog({ title: 'Sessions', wide: true, body: table, buttons: [{ label: 'Close' }] });
}

start();
