// Gearhead Mech Pro Web - the dialog that calls any method of the Python API. It is built from describe_api, which
// is read off the API itself, so every create, edit and tool dialog of the desktop application has a form here:
// the parameters with their defaults and allowed values, the call it makes, and its result. The call goes into the
// command history exactly as the desktop dialog's command would.

import { el, clear, dialog, toast, py, showMenu } from './util.js';
import { errorText } from './api.js';

const HIDDEN_METHODS = new Set(['help', 'get_names', 'contains', 'get', 'first', 'last']);
const describeCache = new Map();

export async function describeCached(session, path) {
  const key = session.id + '|' + path;
  if (!describeCache.has(key)) describeCache.set(key, session.describe(path));
  try {
    return await describeCache.get(key);
  } catch (error) {
    describeCache.delete(key);
    throw error;
  }
}

export function clearDescribeCache() { describeCache.clear(); }

// "name: str, properties: MaterialProperty or list[MaterialProperty], description: str = None" -> { name: 'str', ... }
export function parseSignature(signature) {
  const types = {};
  if (!signature) return types;
  let depth = 0, current = '';
  const parts = [];
  for (const c of signature) {
    if (c === '[' || c === '(' || c === '{') depth++;
    if (c === ']' || c === ')' || c === '}') depth--;
    if (c === ',' && depth === 0) { parts.push(current); current = ''; } else current += c;
  }
  parts.push(current);
  for (const part of parts) {
    const match = /^\s*([A-Za-z_][A-Za-z0-9_]*)\s*:\s*([^=]+?)\s*(=.*)?$/.exec(part);
    if (match) types[match[1]] = match[2].trim();
  }
  return types;
}

function kindOf(parameter, type) {
  if (parameter.values && parameter.values.length) return 'enum';
  if (!type) return 'expr';
  if (/^bool\b/.test(type)) return 'bool';
  if (/^str(\s|$)/.test(type) && !/list/.test(type)) return 'str';
  if (/Selection|Region/.test(type)) return 'selection';
  return 'expr';
}

function guessTarget(path, method) {
  const text = (path + '.' + method).toLowerCase();
  if (text.includes('node_set')) return 'nodes';
  if (text.includes('element_set') || text.includes('sections')) return 'elements';
  if (text.includes('surface')) return 'surfaces';
  if (text.includes('setup_items') || text.includes('geometry')) return 'geometry';
  if (text.includes('parts')) return 'parts';
  return 'nodes';
}

/**
 * Opens the dialog.
 *   path      the API object, e.g. pmx.model.materials or pmx.model.steps['Step-1'].loads
 *   method    the method to show first (optional)
 *   filter    which methods to offer: a function of the method name (optional)
 *   prefill   values of parameters: { name: value } - a JS value, or { source: 'python expression' }
 */
export async function openApiDialog(ctx, { path, title, method, filter, prefill = {}, current: currentValues = {} }) {
  const session = ctx.session;
  if (!session) { toast('Start a session first.', 'error'); return; }
  let description;
  try {
    description = await describeCached(session, path);
  } catch (error) {
    toast(error.message, 'error');
    return;
  }
  const methods = (description.members || []).filter(m => m.kind === 'method' && !HIDDEN_METHODS.has(m.name) &&
                                                          (!filter || filter(m.name)));
  if (methods.length === 0) { toast('There is nothing to call on ' + path + '.', 'error'); return; }

  const chips = el('div', { class: 'method-list' });
  const header = el('div');
  const form = el('div', { class: 'form-grid' });
  const preview = el('div', { class: 'code-preview' });
  const resultBox = el('div', { class: 'code-preview hidden' });
  const body = el('div', {}, chips, header, form, preview, resultBox);
  let current = null;
  let fields = [];

  const groups = [
    ['Create', methods.filter(m => m.name.startsWith('add'))],
    ['Edit', methods.filter(m => m.name.startsWith('replace') || m.name.startsWith('set_'))],
    ['Other', methods.filter(m => !m.name.startsWith('add') && !m.name.startsWith('replace') && !m.name.startsWith('set_'))]
  ];
  for (const [caption, list] of groups) {
    if (!list.length) continue;
    if (methods.length > 6) chips.append(el('div', { class: 'group-caption', text: caption }));
    for (const m of list) {
      chips.append(el('button', { text: m.name.replace(/_/g, ' '), dataset: { method: m.name }, title: m.name,
                                  onclick: () => select(m) }));
    }
  }

  function buildCode() {
    if (!current) return '';
    const args = [];
    for (const field of fields) {
      const value = field.read();
      if (value === undefined) continue;
      args.push(field.name + '=' + value);
    }
    return path + '.' + current.name + '(' + args.join(', ') + ')';
  }

  function update() {
    try {
      preview.textContent = buildCode();
      preview.classList.remove('error-text');
    } catch (error) {
      preview.textContent = error.message;
      preview.classList.add('error-text');
    }
  }

  function select(member) {
    current = member;
    for (const chip of chips.querySelectorAll('button')) chip.classList.toggle('active', chip.dataset.method === member.name);
    clear(header);
    header.append(el('div', { class: 'muted', text: member.description || '', style: { margin: '4px 0 8px' } }));
    if (member.example) header.append(el('div', { class: 'mono muted', text: 'Example: ' + member.example, style: { marginBottom: '8px', fontSize: '11.5px' } }));
    clear(form);
    fields = [];
    const types = parseSignature(member.arguments);
    for (const parameter of member.parameters || []) {
      const type = types[parameter.name] || '';
      const kind = kindOf(parameter, type);
      const initial = prefill[parameter.name];
      const field = makeField(ctx, parameter, kind, type, initial, path, member.name, update, currentValues[parameter.name]);
      fields.push(field);
      form.append(el('label', { text: parameter.name.replace(/_/g, ' ') + (parameter.isOptional ? '' : ' *'),
                                title: parameter.name }), field.node);
      const hint = [type, parameter.isOptional ? 'default ' + parameter.default : 'required'].filter(Boolean).join(' \u00b7 ');
      form.append(el('div', { class: 'hint', text: hint }));
    }
    if (!(member.parameters || []).length) form.append(el('div', { class: 'muted', text: 'No arguments.', style: { gridColumn: '1 / 3' } }));
    resultBox.classList.add('hidden');
    update();
  }

  const d = dialog({
    title: title || path,
    body,
    wide: true,
    footer: el('button', { class: 'btn', text: 'Copy to console', onclick: () => {
      ctx.panels.setConsoleInput(buildCode());
      d.close();
    } }),
    buttons: [
      { label: 'Close' },
      {
        label: 'Run', primary: true, action: async () => {
          const code = buildCode();
          resultBox.classList.remove('hidden', 'error-text');
          resultBox.textContent = 'Running...';
          const result = await session.python(isExpressionCall(current) ? 'print(repr(' + code + '))' : code,
                                              { timeout: 120 });
          ctx.panels.echo(code, result);
          if (result.failed) {
            resultBox.classList.add('error-text');
            resultBox.textContent = errorText(result.error);
            return false;
          }
          ctx.afterModelChange();
          if (isExpressionCall(current)) {
            resultBox.textContent = (result.output || '').trim() || 'Done.';
            return false;
          }
          toast(current.name.replace(/_/g, ' ') + ': done.');
          return true;
        }
      }
    ]
  });

  const first = methods.find(m => m.name === method) || methods[0];
  select(first);
  return d;
}

// Calls that answer something worth reading (get_*, check_*, preview...) show the answer instead of closing
function isExpressionCall(member) {
  return member && /^(get_|is_|check|preview|repair_preview|contains|find_|search)/.test(member.name) &&
         !/^find_edges_by_angle$/.test(member.name);
}

function makeField(ctx, parameter, kind, type, initial, path, methodName, onChange, currentValue) {
  const name = parameter.name;
  let input;
  let read;
  const wrap = el('div', { class: 'field' });
  if (kind === 'enum' || kind === 'bool') {
    const values = kind === 'bool' ? ['True', 'False'] : parameter.values;
    input = el('select', {}, el('option', { value: '', text: parameter.isOptional ? '(default)' : '(choose)' }),
               values.map(v => el('option', { value: v, text: v })));
    if (initial !== undefined && initial !== null) {
      input.value = kind === 'bool' ? (initial === true || initial === 'True' ? 'True' : initial === false || initial === 'False' ? 'False' : '')
                                    : String(initial.source ?? initial);
    }
    read = () => {
      if (input.value === '') {
        if (!parameter.isOptional) throw new Error('Choose a value for ' + name + '.');
        return undefined;
      }
      return kind === 'bool' ? input.value : py.str(input.value);
    };
    wrap.append(input);
  } else if (kind === 'str') {
    input = el('input', { type: 'text', placeholder: parameter.isOptional ? String(parameter.default ?? '') : '' });
    if (initial !== undefined && initial !== null) input.value = initial.source !== undefined ? initial.source : String(initial);
    read = () => {
      if (input.value === '') {
        if (!parameter.isOptional) throw new Error('Enter ' + name + '.');
        return undefined;
      }
      return py.str(input.value);
    };
    wrap.append(input);
  } else {
    input = el('input', { type: 'text', class: 'mono', spellcheck: 'false',
                          placeholder: parameter.isOptional ? 'Python value, default ' + parameter.default : 'Python value' });
    if (initial !== undefined && initial !== null) input.value = initial.source !== undefined ? initial.source : py.fromJson(initial);
    read = () => {
      const value = input.value.trim();
      if (value === '') {
        if (!parameter.isOptional) throw new Error('Enter ' + name + '.');
        return undefined;
      }
      return value;
    };
    wrap.append(input);
    if (kind === 'selection') {
      wrap.append(el('button', { class: 'btn', text: 'Pick...', title: 'Pick in the 3D view', onclick: () => {
        ctx.viewport.startPick({
          target: guessTarget(path, methodName),
          onDone: expression => { input.value = expression; onChange(); }
        });
      } }));
      wrap.append(el('button', { class: 'btn', text: 'Region...', title: 'An existing set, surface or reference point',
                                 onclick: event => regionMenu(ctx, event.currentTarget, expression => {
                                   input.value = expression; onChange();
                                 }) }));
    } else if (/list\[float\]|list\[list\[float\]\]/.test(type)) {
      wrap.append(el('button', { class: 'btn', text: 'Point', title: 'Pick a point in the 3D view', onclick: () => {
        ctx.viewport.pickPoint(point => {
          input.value = /list\[list/.test(type) ? (input.value ? input.value.replace(/\]\s*$/, ', ' + py.fromJson(point) + ']') : '[' + py.fromJson(point) + ']')
                                                : py.fromJson(point);
          onChange();
        });
      } }));
    } else if (/MaterialProperty|SurfaceInteractionProperty|Damping|StepControlParameter|EnvironmentVariable|SplitTool|DampingRatio/.test(type)) {
      wrap.append(el('button', { class: 'btn', text: 'Create...', title: 'Build it with pmx.create', onclick: async () => {
        await openApiDialogForCreate(ctx, type, expression => {
          input.value = /list\[/.test(type) && input.value.trim()
            ? input.value.trim().replace(/^\[?/, '[').replace(/\]?$/, '') + ', ' + expression + ']'
            : (/list\[/.test(type) ? '[' + expression + ']' : expression);
          onChange();
        });
      } }));
    }
  }
  // An edit shows what the item holds now; a field left empty keeps it, as replace_* keeps what it is not given
  if (currentValue !== undefined && currentValue !== null) {
    const shown = typeof currentValue === 'string' ? currentValue : py.fromJson(currentValue);
    if (input.tagName === 'SELECT') input.options[0].text = '(keep: ' + shown + ')';
    else input.placeholder = 'keep: ' + (shown.length > 80 ? shown.substring(0, 80) + '...' : shown);
    input.title = 'Now: ' + shown;
  }
  input.addEventListener('input', onChange);
  input.addEventListener('change', onChange);
  return { name, node: wrap, read, input };
}

// The existing regions a load, a boundary condition or a section can be applied to
function regionMenu(ctx, anchor, onPick) {
  const model = ctx.treeData?.views?.femodel || [];
  const find = type => (model.find(b => b.type === type)?.children || []).flatMap(flatten);
  const items = [];
  const add = (caption, type, regionType) => {
    const names = find(type).map(n => n.name);
    if (!names.length) return;
    items.push({ caption });
    for (const name of names) items.push({ label: name, action: () => onPick('pmx.create.region(' + py.str(regionType) + ', ' + py.str(name) + ')') });
  };
  add('Node sets', 'node_sets', 'NodeSetName');
  add('Element sets', 'element_sets', 'ElementSetName');
  add('Surfaces', 'surfaces', 'SurfaceName');
  add('Reference points', 'reference_points', 'ReferencePointName');
  add('Parts', 'parts', 'PartName');
  items.push('-', { label: 'Whole model', action: () => onPick('pmx.create.region("WholeModel")') });
  showMenu(anchor, items);
}

function flatten(node) {
  if (node.children && node.group !== undefined) return node.children.flatMap(flatten);
  return [node];
}

// A dialog over pmx.create for the detached parts a method takes (material properties, friction, damping...)
async function openApiDialogForCreate(ctx, type, onCreated) {
  const description = await describeCached(ctx.session, 'pmx.create');
  const wanted = type.replace(/list\[|\]|\s+or\s+.*/g, '').trim();
  const options = (description.members || []).filter(m => m.kind === 'method' && (m.returns || '') === wanted);
  if (!options.length) { toast('Nothing in pmx.create makes a ' + wanted + '.', 'error'); return; }
  let chosen = options[0];
  const chips = el('div', { class: 'method-list' });
  const form = el('div', { class: 'form-grid' });
  const preview = el('div', { class: 'code-preview' });
  let fields = [];
  const build = () => 'pmx.create.' + chosen.name + '(' + fields.map(f => {
    const v = f.read();
    return v === undefined ? null : f.name + '=' + v;
  }).filter(Boolean).join(', ') + ')';
  const update = () => { try { preview.textContent = build(); } catch (error) { preview.textContent = error.message; } };
  const select = member => {
    chosen = member;
    for (const chip of chips.querySelectorAll('button')) chip.classList.toggle('active', chip.dataset.method === member.name);
    clear(form);
    fields = [];
    const types = parseSignature(member.arguments);
    for (const parameter of member.parameters || []) {
      const t = types[parameter.name] || '';
      const field = makeField(ctx, parameter, kindOf(parameter, t), t, undefined, 'pmx.create', member.name, update);
      fields.push(field);
      form.append(el('label', { text: parameter.name.replace(/_/g, ' ') + (parameter.isOptional ? '' : ' *') }), field.node);
      form.append(el('div', { class: 'hint', text: t + (parameter.isOptional ? ' \u00b7 default ' + parameter.default : '') }));
    }
    update();
  };
  for (const m of options) chips.append(el('button', { text: m.name.replace(/_/g, ' '), dataset: { method: m.name }, onclick: () => select(m) }));
  dialog({
    title: 'Create ' + wanted,
    body: el('div', {}, chips, form, preview),
    wide: true,
    buttons: [{ label: 'Cancel' }, { label: 'Insert', primary: true, action: () => { onCreated(build()); } }]
  });
  select(chosen);
}
