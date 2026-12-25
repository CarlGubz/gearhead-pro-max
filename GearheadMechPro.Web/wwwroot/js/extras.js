// Gearhead Mech Pro Web - the tools of the 3D view's tool bars that the Python API has no call for: the display
// toggles (edges, nodes, labels, part visibility), the Color by and Symbols lists, the section view, the animation of
// results and the XY plot of history outputs.

import { el, clear, dialog, toast, showMenu, py, debounce, download } from './util.js';
import { errorText } from './api.js';

async function webApp(ctx, args) {
  return ctx.session.tool('web_app', args);
}

// ---------------------------------------------------------------- display menu
export async function displayMenu(ctx, anchor) {
  if (!ctx.session) return;
  let state;
  try { state = await webApp(ctx, { action: 'view_items' }); }
  catch (error) { toast(error.message, 'error'); return; }
  const click = async name => {
    try { await webApp(ctx, { action: 'click', item: name }); }
    catch (error) { toast(error.message, 'error'); }
    ctx.viewport.request({});
    ctx.afterModelChange();
  };
  const items = [];
  const groups = [
    ['Edges', ['tsbShowWireframeEdges', 'tsbShowElementEdges', 'tsbShowModelEdges', 'tsbShowNoEdges', 'tsbShowNodes']],
    ['Parts', ['tsbShowAllParts', 'tsbHideAllParts', 'tsbInvertVisibleParts']],
    ['Labels', ['tsmiViewVertexIds', 'tsmiViewEdgeIds', 'tsmiViewSurfaceIds', 'tsmiViewPartIds', 'tsmiViewPartNames', 'tsmiViewNodeIds', 'tsmiViewElementIds']],
    ['Annotations', ['tsbArrangeAnnotations', 'tsbRemoveAnnotations']],
    ['Results', ['tsbResultsUndeformedWireframe', 'tsbResultsUndeformedSolid', 'tsbFirstStepIncrement', 'tsbPreviousStepIncrement', 'tsbNextStepIncrement', 'tsbLastStepIncrement']]
  ];
  for (const [caption, names] of groups) {
    const members = names.map(n => state.items.find(i => i.name === n)).filter(i => i && i.available);
    if (!members.length) continue;
    items.push({ caption });
    for (const item of members) items.push({ label: (item.checked ? '\u2713 ' : '\u2003') + item.text, disabled: !item.enabled, action: () => click(item.name) });
  }
  showMenu(anchor, items);
}

// ---------------------------------------------------------------- Color by and Symbols
// They stand beside the result controls, in the tool bars under the ribbon. The lists depend on the workspace and on
// the steps of the model, so they are read again whenever one of them may have changed
export async function renderDisplayBar(ctx) {
  const bar = document.getElementById('displayBar');
  const session = ctx.session;
  let combos = [];
  if (session) {
    try { combos = (await webApp(ctx, { action: 'view_items' })).combos; }
    catch { return; }    // busy: what the bar shows stays until the next change
  }
  if (session !== ctx.session || bar.contains(document.activeElement)) return;
  clear(bar);
  for (const c of combos) {
    if (!c.items.length) continue;
    const select = el('select', { disabled: !c.enabled }, c.items.map(value => el('option', { value, text: value })));
    select.value = c.selected;
    select.addEventListener('change', async () => {
      try { await webApp(ctx, { action: 'combo', combo: c.name, value: select.value }); }
      catch (error) { toast(error.message, 'error'); }
      select.blur();
      ctx.viewport.request({});
    });
    bar.append(el('label', {}, c.name === 'tscbColorBy' ? 'Color by' : 'Symbols', select));
  }
  bar.classList.toggle('hidden', !bar.childElementCount);
}

// ---------------------------------------------------------------- section view
export async function sectionDialog(ctx) {
  if (!ctx.session) return;
  let state;
  try { state = await webApp(ctx, { action: 'view_items' }); }
  catch (error) { toast(error.message, 'error'); return; }
  const section = state.section;
  const point = (section.point || [0, 0, 0]).slice();
  const normal = (section.normal || [0, 0, 1]).slice();
  const inputs = (values) => values.map(v => el('input', { type: 'number', step: 'any', value: Number(Number(v).toPrecision(8)), style: { width: '110px' } }));
  const pointInputs = inputs(point);
  const normalInputs = inputs(normal);
  const read = list => list.map(i => Number(i.value));
  const offset = el('input', { type: 'range', min: '-1', max: '1', step: '0.01', value: '0', style: { width: '100%' } });
  const offsetLabel = el('span', { class: 'muted', text: '0' });
  const status = el('div', { class: 'muted', text: section.active ? 'The section view is on.' : 'The section view is off.' });
  // The offset moves the plane along its normal, by up to the size of the model shown
  let span = 100;
  try {
    const box = await ctx.session.eval('[p.get_bounding_box() for p in [pmx.model.parts[n] for n in pmx.model.parts.get_names()][:1]]');
    if (Array.isArray(box) && box[0]) span = Math.max(...box[0].map(Math.abs)) || span;
  } catch { }
  const apply = async () => {
    const n = read(normalInputs);
    const length = Math.hypot(...n) || 1;
    const shift = Number(offset.value) * span;
    const p = read(pointInputs).map((v, i) => v + n[i] / length * shift);
    offsetLabel.textContent = shift.toPrecision(4);
    try {
      await webApp(ctx, { action: 'section', point: p, normal: n });
      status.textContent = 'The section view is on.';
      ctx.viewport.request({});
    } catch (error) { toast(error.message, 'error'); }
  };
  const live = debounce(apply, 120);
  offset.addEventListener('input', live);
  const preset = (vector) => () => { normalInputs.forEach((input, i) => { input.value = vector[i]; }); apply(); };
  dialog({
    title: 'Section view', wide: false,
    body: el('div', {},
      el('div', { class: 'form-grid' },
        el('label', { text: 'Point' }), el('div', { class: 'field' }, pointInputs,
          el('button', { class: 'btn', text: 'Pick', onclick: () => ctx.viewport.pickPoint(p => { pointInputs.forEach((input, i) => { input.value = p[i]; }); apply(); }) })),
        el('label', { text: 'Normal' }), el('div', { class: 'field' }, normalInputs),
        el('label', { text: 'Direction' }), el('div', { class: 'field' },
          el('button', { class: 'btn', text: 'X', onclick: preset([1, 0, 0]) }), el('button', { class: 'btn', text: 'Y', onclick: preset([0, 1, 0]) }),
          el('button', { class: 'btn', text: 'Z', onclick: preset([0, 0, 1]) }),
          el('button', { class: 'btn', text: 'Flip', onclick: () => { normalInputs.forEach(input => { input.value = -Number(input.value); }); apply(); } })),
        el('label', { text: 'Offset' }), el('div', {}, offset, offsetLabel)),
      el('p', { class: 'muted', text: 'The colors, the hatch and the element-wise cut are those of the section view settings of the desktop application.' }),
      status),
    buttons: [
      { label: 'Off', action: async () => { await webApp(ctx, { action: 'section_off' }); ctx.viewport.request({}); } },
      { label: 'Close' },
      { label: 'Apply', primary: true, action: async () => { await apply(); return false; } }
    ]
  });
}

// ---------------------------------------------------------------- animation
export async function animateDialog(ctx) {
  const results = ctx.treeData?.results;
  if (!results?.current) { toast('Open results first.', 'error'); return; }
  const mode = el('select', {}, el('option', { value: 'scale', text: 'Scale factor (mode shape, harmonic)' }),
                  el('option', { value: 'increments', text: 'Time increments' }));
  const frames = el('input', { type: 'number', min: '4', max: '60', value: '16', style: { width: '80px' } });
  const delay = el('input', { type: 'number', min: '20', max: '2000', value: '80', style: { width: '80px' } });
  const swing = el('label', {}, el('input', { type: 'checkbox', checked: true }), ' Swing both ways (-1 \u2026 1)');
  dialog({
    title: 'Animate results',
    body: el('div', { class: 'form-grid' }, el('label', { text: 'Animate' }), mode, el('label', { text: 'Frames (scale)' }), frames,
             el('label', { text: 'Frame time [ms]' }), delay, el('span'), swing,
             el('div', { class: 'hint', text: 'The frames are drawn by the session first, then played in the browser.' })),
    buttons: [{ label: 'Cancel' }, { label: 'Animate', primary: true, action: () => {
      playAnimation(ctx, mode.value, Math.max(4, Math.min(60, Number(frames.value) || 16)), Math.max(20, Number(delay.value) || 80),
                    swing.querySelector('input').checked);
    } }]
  });
}

async function playAnimation(ctx, mode, count, delay, swing) {
  const session = ctx.session;
  const viewport = ctx.viewport;
  const original = await session.eval('[pmx.view.deformation_type, pmx.view.deformation_factor, pmx.view.get_result_field()]').catch(() => null);
  const urls = [];
  let stopped = false;
  // The bar of its own survives the redraws of the results bar; while frames play, the view is not redrawn
  const bar = document.getElementById('animationBar');
  const progress = el('span', { class: 'muted', text: 'Drawing frames...' });
  const stop = el('button', { class: 'btn danger', text: 'Stop animation', onclick: () => { stopped = true; } });
  const save = el('button', { class: 'btn', text: 'Save frames', disabled: true, onclick: () => urls.forEach((u, i) => download(u, 'frame_' + String(i).padStart(3, '0') + '.png')) });
  clear(bar).append(el('span', { id: 'animationControls', style: { display: 'inline-flex', gap: '6px', alignItems: 'center' } }, stop, save, progress));
  bar.classList.remove('hidden');
  ctx.animating = true;
  try {
    const steps = [];
    if (mode === 'increments') {
      for (const s of ctx.treeData.results.steps) for (const i of s.increments) steps.push('pmx.view.set_result_increment(' + s.id + ', ' + i.id + ')');
    } else {
      const factor = Number(original?.[1]) || 1;
      await session.run('pmx.view.deformation_type = "UserDefined"');
      for (let k = 0; k < count; k++) {
        const phase = swing ? Math.sin(2 * Math.PI * k / count) : Math.sin(Math.PI * k / count);
        steps.push('pmx.view.deformation_factor = ' + py.num(Number((factor * phase).toPrecision(8))));
      }
    }
    for (let k = 0; k < steps.length && !stopped; k++) {
      try { await session.run(steps[k]); }
      catch (error) {
        // A negative factor may be refused: the swing then goes from 0 to the factor and back
        if (mode === 'scale') continue;
        throw error;
      }
      const frame = await session.render({});
      if (frame.url) urls.push(frame.url);
      progress.textContent = 'Drawing frame ' + (k + 1) + ' of ' + steps.length;
    }
    save.disabled = !urls.length;
    progress.textContent = urls.length + ' frames - playing';
    let index = 0;
    while (!stopped && urls.length) {
      viewport.image.src = urls[index];
      index = (index + 1) % urls.length;
      await new Promise(r => setTimeout(r, delay));
    }
  } catch (error) {
    toast(error.message, 'error');
  } finally {
    ctx.animating = false;
    clear(bar);
    bar.classList.add('hidden');
    if (original) {
      const field = original[2] || {};
      const restore = ['pmx.view.deformation_type = ' + py.str(original[0])];
      if (original[0] === 'UserDefined') restore.push('pmx.view.deformation_factor = ' + py.num(Number(original[1])));
      if (field.step_id !== undefined) restore.push('pmx.view.set_result_increment(' + field.step_id + ', ' + field.increment_id + ')');
      await session.run(restore.join('\n')).catch(() => { });
    }
    setTimeout(() => urls.forEach(u => URL.revokeObjectURL(u)), 60000);
    ctx.results.render();
    viewport.request({});
  }
}

// ---------------------------------------------------------------- XY plot of a history output
export async function historyPlot(ctx, name) {
  const source = 'import json as _gh_json\n' +
    'def _gh_history(name):\n' +
    '    h = pmx.results.current.history_outputs[name]\n' +
    '    def plain(v):\n' +
    '        try:\n' +
    '            return v.tolist()\n' +
    '        except Exception:\n' +
    '            return [plain(x) if hasattr(x, "__iter__") else float(x) for x in list(v)]\n' +
    '    out = {"name": str(h.name), "fields": []}\n' +
    '    for f in list(h.fields.get_names()):\n' +
    '        field = {"name": str(f), "components": []}\n' +
    '        for c in list(h.fields[f].components.get_names()):\n' +
    '            d = h.fields[f].components[c].get_data()\n' +
    '            field["components"].append({"name": str(c), "time": plain(d.time), "values": plain(d.values),\n' +
    '                                        "entries": [str(e) for e in list(d.entry_names)], "unit": str(d.unit)})\n' +
    '        out["fields"].append(field)\n' +
    '    return out\n' +
    'print(_gh_json.dumps(_gh_history(' + py.str(name) + ')))\n';
  let data;
  try {
    const result = await ctx.session.python(source, { timeout: 60 });
    if (result.failed) throw new Error(errorText(result.error));
    data = JSON.parse(result.output.trim().split('\n').pop());
  } catch (error) { toast(error.message, 'error'); return; }
  const fieldSelect = el('select', {}, data.fields.map(f => el('option', { value: f.name, text: f.name })));
  const componentSelect = el('select');
  const chart = el('div');
  const table = el('div', { style: { maxHeight: '180px', overflow: 'auto', marginTop: '8px' } });
  const fill = () => {
    const field = data.fields.find(f => f.name === fieldSelect.value);
    clear(componentSelect).append(...field.components.map(c => el('option', { value: c.name, text: c.name })));
    draw();
  };
  const draw = () => {
    const field = data.fields.find(f => f.name === fieldSelect.value);
    const component = field?.components.find(c => c.name === componentSelect.value);
    clear(chart);
    clear(table);
    if (!component) return;
    const series = toSeries(component);
    chart.append(svgChart(component.time, series, 'Time', component.name + (component.unit && component.unit !== '/' ? ' [' + component.unit + ']' : '')));
    const head = el('tr', {}, el('th', { text: 'Time' }), series.map(s => el('th', { text: s.name })));
    const rows = component.time.map((t, i) => el('tr', {}, el('td', { text: fmt(t) }), series.map(s => el('td', { text: fmt(s.values[i]) }))));
    table.append(el('table', { class: 'list' }, head, rows));
  };
  fieldSelect.addEventListener('change', fill);
  componentSelect.addEventListener('change', draw);
  dialog({
    title: 'History output - ' + data.name, wide: true,
    body: el('div', {}, el('div', { style: { display: 'flex', gap: '8px', marginBottom: '6px' } }, el('label', {}, 'Field ', fieldSelect), el('label', {}, 'Component ', componentSelect)), chart, table),
    buttons: [
      { label: 'Export CSV', action: async () => {
        const path = 'history_' + data.name.replace(/[^A-Za-z0-9_-]+/g, '_') + '.csv';
        // The work directory of a session is the user's workspace
        const code = 'import os\npmx.results.current.history_outputs.export_to_csv(os.path.join(pmx.work_directory, ' + py.str(path) + '), [' + py.str(data.name) + '])';
        try { await ctx.session.run(code); toast('Exported ' + path + ' into the workspace.'); }
        catch (error) { toast(error.message, 'error'); }
        return false;
      } },
      { label: 'Close' }
    ]
  });
  fill();
}

function toSeries(component) {
  const entries = component.entries.length ? component.entries : [component.name];
  const values = component.values;
  if (!Array.isArray(values[0])) return [{ name: entries[0], values }];
  return entries.slice(0, 30).map((entry, column) => ({ name: entry, values: values.map(row => row[column]) }));
}

function fmt(value) {
  return typeof value === 'number' ? String(Number(value.toPrecision(6))) : String(value ?? '');
}

const SVG = 'http://www.w3.org/2000/svg';
function svg(tag, attributes = {}, text) {
  const node = document.createElementNS(SVG, tag);
  for (const [k, v] of Object.entries(attributes)) node.setAttribute(k, v);
  if (text !== undefined) node.textContent = text;
  return node;
}

// A line chart of the series against the time values
function svgChart(time, series, xLabel, yLabel) {
  const width = 900, height = 360, left = 80, right = 170, top = 16, bottom = 44;
  const root = svg('svg', { viewBox: `0 0 ${width} ${height}`, width: '100%', style: 'background: var(--input); border: 1px solid var(--border); border-radius: 4px' });
  if (!series.flatMap(s => s.values).some(Number.isFinite)) { root.append(svg('text', { x: 20, y: 30, fill: 'currentColor' }, 'No data')); return root; }
  const x = time.map(Number);
  const ys = series.flatMap(s => s.values).filter(Number.isFinite);
  let yMin = Math.min(...ys), yMax = Math.max(...ys);
  if (yMin === yMax) { yMin -= 1; yMax += 1; }
  const xMin = Math.min(...x), xMax = Math.max(...x) === xMin ? xMin + 1 : Math.max(...x);
  const sx = v => left + (v - xMin) / (xMax - xMin) * (width - left - right);
  const sy = v => top + (1 - (v - yMin) / (yMax - yMin)) * (height - top - bottom);
  const colors = ['#2C8F98', '#F28C28', '#6A5ACD', '#2E7D32', '#C62828', '#8E6C3E', '#00838F', '#AD1457', '#5D4037', '#455A64'];
  for (let i = 0; i <= 5; i++) {
    const yv = yMin + (yMax - yMin) * i / 5, xv = xMin + (xMax - xMin) * i / 5;
    root.append(svg('line', { x1: left, x2: width - right, y1: sy(yv), y2: sy(yv), stroke: 'currentColor', 'stroke-opacity': 0.12 }));
    root.append(svg('text', { x: left - 6, y: sy(yv) + 4, 'text-anchor': 'end', 'font-size': 11, fill: 'currentColor' }, fmt(yv)));
    root.append(svg('text', { x: sx(xv), y: height - bottom + 16, 'text-anchor': 'middle', 'font-size': 11, fill: 'currentColor' }, fmt(xv)));
  }
  root.append(svg('text', { x: (left + width - right) / 2, y: height - 6, 'text-anchor': 'middle', 'font-size': 12, fill: 'currentColor' }, xLabel));
  root.append(svg('text', { x: 14, y: (top + height - bottom) / 2, transform: `rotate(-90 14 ${(top + height - bottom) / 2})`, 'text-anchor': 'middle', 'font-size': 12, fill: 'currentColor' }, yLabel));
  series.forEach((s, index) => {
    const color = colors[index % colors.length];
    const points = s.values.map((v, i) => Number.isFinite(v) ? sx(x[i]) + ',' + sy(v) : null).filter(Boolean).join(' ');
    root.append(svg('polyline', { points, fill: 'none', stroke: color, 'stroke-width': 1.8 }));
    // Markers show the data points, also when there is only one
    if (s.values.length <= 200) {
      s.values.forEach((v, i) => {
        if (Number.isFinite(v)) root.append(svg('circle', { cx: sx(x[i]), cy: sy(v), r: 2.8, fill: color }));
      });
    }
    if (index < 18) {
      root.append(svg('rect', { x: width - right + 12, y: top + index * 18, width: 12, height: 3, fill: color }));
      root.append(svg('text', { x: width - right + 30, y: top + index * 18 + 5, 'font-size': 11, fill: 'currentColor' }, s.name.length > 20 ? s.name.slice(0, 20) + '\u2026' : s.name));
    }
  });
  return root;
}
