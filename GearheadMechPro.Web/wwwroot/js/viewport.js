// Gearhead Mech Pro Web - the 3D view. It is drawn by the session's own VTK renderer, the one the desktop
// application draws with, so every symbol, contour, legend, annotation and section view looks as it does there.
// The browser sends what its mouse did - rotate, pan, zoom about the pointer - and shows the picture it gets back.
// Requests are coalesced: while a picture is on its way, the movements add up and go out together.

import { el, clear, toast, py, download } from './util.js';
import { describeCached } from './apiform.js';

const ORIENTATIONS = [
  ['Front', 'F'], ['Back', 'Bk'], ['Top', 'T'], ['Bottom', 'Bo'], ['Left', 'L'], ['Right', 'R'],
  ['Isometric', 'Iso'], ['IsometricNegative', '-Iso'], ['Normal', 'N'], ['Vertical', 'V']
];
// The size of the buttons of the floating view tool bar, its padding and its distance to the edge of the view
const TOOL = { width: 31, height: 27, frame: 6, margin: 8 };
const TARGETS = ['nodes', 'elements', 'surfaces', 'edges', 'parts', 'geometry', 'geometry_surfaces'];

export class Viewport {
  constructor(ctx) {
    this.ctx = ctx;
    this.host = document.getElementById('viewport');
    this.image = document.getElementById('viewImage');
    this.overlay = document.getElementById('viewOverlay');
    this.busy = document.getElementById('viewBusy');
    this.pickBar = document.getElementById('pickBar');
    this.session = null;
    this.width = 0;
    this.height = 0;
    this.camera = null;
    this.pending = null;
    this.inFlight = false;
    this.lastUrl = null;
    this.pick = null;
    this.pointPick = null;
    this.tools = document.getElementById('viewTools');
    this.toolsWidth = 0;
    this.buildToolbar();
    this.layoutTools();
    this.bindMouse();
    new ResizeObserver(() => this.onResize()).observe(this.host);
  }

  setSession(session) {
    this.session = session;
    this.camera = null;
    this.cancelPick();
    if (!session) this.showOverlay('Start or choose a session to see the model.');
    else { this.showOverlay(null); this.request({ size: true }); }
  }

  showOverlay(text) {
    this.overlay.textContent = text || '';
    this.overlay.classList.toggle('hidden', !text);
  }

  buildToolbar() {
    const button = (label, title, action, kind = '') => this.tools.append(el('button', { class: 'icon-btn ' + kind, text: label, title, onclick: action }));
    button('\u2922', 'Zoom to fit (double click)', () => this.request({ zoom_to_fit: true }), 'symbol');
    ORIENTATIONS.forEach(([orientation, label], index) =>
      button(label, orientation + ' view', () => this.request({ orientation }), index === 0 ? 'group' : ''));
    button('\u2316', 'Select: pick in the 3D view and highlight the selection', () => this.startPick({ target: null, onDone: null }), 'symbol group');
    button('\u25D1', 'Display: edges, nodes, labels, part visibility', event => this.ctx.display(event.currentTarget), 'symbol');
    button('\u2702', 'Section view', () => this.ctx.section(), 'symbol');
    button('\u2399', 'Capture the viewport as a PNG', () => this.capture(), 'symbol group');
    button('\u21BB', 'Redraw', () => this.request({}), 'symbol');
  }

  // As few columns as the height of the view allows, each as low as it can be. The width goes to the session with the
  // size of the picture, so that the coordinate system and the status block are drawn clear of the tool bar
  layoutTools() {
    const count = this.tools.childElementCount;
    const available = Math.max(1, Math.floor((this.host.clientHeight - 2 * TOOL.margin - TOOL.frame) / TOOL.height));
    const columns = Math.ceil(count / Math.min(count, available));
    this.tools.style.gridTemplateRows = 'repeat(' + Math.ceil(count / columns) + ', ' + (TOOL.height - 1) + 'px)';
    this.toolsWidth = columns * TOOL.width + TOOL.frame + TOOL.margin;
  }

  // ---- drawing ----

  onResize() {
    this.layoutTools();
    clearTimeout(this.resizeTimer);
    this.resizeTimer = setTimeout(() => this.request({ size: true }), 150);
  }

  // Adds a change of the camera and draws as soon as the previous picture is in
  request(change) {
    if (!this.session) return;
    const p = this.pending || { azimuth: 0, elevation: 0, pan_x: 0, pan_y: 0, zoom: 1 };
    if (change.azimuth) p.azimuth += change.azimuth;
    if (change.elevation) p.elevation += change.elevation;
    if (change.pan_x) p.pan_x += change.pan_x;
    if (change.pan_y) p.pan_y += change.pan_y;
    if (change.zoom) { p.zoom *= change.zoom; p.zoom_x = change.zoom_x; p.zoom_y = change.zoom_y; }
    if (change.orientation) { p.orientation = change.orientation; p.zoom_to_fit = true; }
    if (change.zoom_to_fit) p.zoom_to_fit = true;
    if (change.size) p.size = true;
    if (change.camera) p.camera = change.camera;
    this.pending = p;
    if (!this.inFlight) this.flush();
  }

  async flush() {
    if (!this.pending || !this.session) return;
    // An animation plays its own frames; the camera keeps its moves for the first frame after it
    if (this.ctx.animating) {
      if (!this.waitingForAnimation) {
        this.waitingForAnimation = true;
        setTimeout(() => { this.waitingForAnimation = false; this.flush(); }, 250);
      }
      return;
    }
    const p = this.pending;
    this.pending = null;
    this.inFlight = true;
    const args = {};
    const width = Math.max(64, Math.round(this.host.clientWidth));
    const height = Math.max(64, Math.round(this.host.clientHeight));
    if (p.size || width !== this.width || height !== this.height) {
      args.width = width;
      args.height = height;
      args.right_overlay = this.toolsWidth;
    }
    if (p.camera) args.camera = p.camera;
    if (p.orientation) args.orientation = p.orientation;
    if (p.zoom_to_fit) args.zoom_to_fit = true;
    if (p.azimuth) args.azimuth = p.azimuth;
    if (p.elevation) args.elevation = p.elevation;
    if (p.pan_x) args.pan_x = p.pan_x * this.scaleX();
    if (p.pan_y) args.pan_y = p.pan_y * this.scaleY();
    if (p.zoom !== 1) {
      args.zoom = p.zoom;
      args.zoom_x = (p.zoom_x ?? width / 2) * this.scaleX();
      args.zoom_y = (p.zoom_y ?? height / 2) * this.scaleY();
    }
    const session = this.session;
    try {
      const frame = await session.render(args);
      if (session !== this.session) return;
      this.width = frame.width || width;
      this.height = frame.height || height;
      this.camera = frame.camera;
      if (frame.url) {
        const old = this.lastUrl;
        this.image.src = frame.url;
        this.lastUrl = frame.url;
        if (old) setTimeout(() => URL.revokeObjectURL(old), 1000);
      }
      this.setBusy(null);
    } catch (error) {
      if (error.status === 409 && /busy/i.test(error.message)) this.setBusy('Busy - the view updates when the session is free');
      else if (error.status === 410) this.showOverlay(error.message);
      else this.setBusy(error.message);
    } finally {
      this.inFlight = false;
      if (this.pending) this.flush();
    }
  }

  setBusy(text) {
    this.busy.textContent = text || '';
    this.busy.classList.toggle('hidden', !text);
  }

  // Pixels of the picture per pixel of the page: the server may have drawn a smaller picture than asked for
  scaleX() { return this.width && this.host.clientWidth ? this.width / this.host.clientWidth : 1; }
  scaleY() { return this.height && this.host.clientHeight ? this.height / this.host.clientHeight : 1; }

  capture() {
    if (!this.session) return;
    download(this.session.base + '/capture?magnification=2', 'viewport.png');
  }

  // ---- mouse ----

  bindMouse() {
    const host = this.host;
    let drag = null;
    host.addEventListener('contextmenu', event => event.preventDefault());
    host.addEventListener('pointerdown', event => {
      if (!this.session) return;
      host.focus();
      host.setPointerCapture(event.pointerId);
      const pan = event.button === 2 || event.button === 1 || event.shiftKey && !this.pick;
      drag = { x: event.offsetX, y: event.offsetY, startX: event.offsetX, startY: event.offsetY, pan,
               button: event.button, shift: event.shiftKey, ctrl: event.ctrlKey, moved: false, box: null };
      host.classList.add('dragging');
    });
    host.addEventListener('pointermove', event => {
      if (!drag) return;
      const dx = event.offsetX - drag.x, dy = event.offsetY - drag.y;
      if (Math.abs(event.offsetX - drag.startX) + Math.abs(event.offsetY - drag.startY) > 3) drag.moved = true;
      drag.x = event.offsetX;
      drag.y = event.offsetY;
      if ((this.pick || this.pointPick) && drag.button === 0) {
        // In a pick a drag draws a box
        if (!drag.moved || this.pointPick) return;
        if (!drag.box) { drag.box = el('div', { class: 'box' }); host.append(drag.box); }
        const left = Math.min(drag.startX, drag.x), top = Math.min(drag.startY, drag.y);
        Object.assign(drag.box.style, { left: left + 'px', top: top + 'px', width: Math.abs(drag.x - drag.startX) + 'px',
                                        height: Math.abs(drag.y - drag.startY) + 'px' });
        return;
      }
      if (drag.pan) this.request({ pan_x: dx, pan_y: dy });
      else {
        // As the trackball of the desktop view: 200 degrees across the whole view
        this.request({ azimuth: -dx * 200 / Math.max(1, host.clientWidth), elevation: dy * 200 / Math.max(1, host.clientHeight) });
      }
    });
    const end = event => {
      if (!drag) return;
      host.classList.remove('dragging');
      const d = drag;
      drag = null;
      d.box?.remove();
      if (d.button !== 0) return;
      if (this.pointPick && !d.moved) this.doPointPick(event.offsetX, event.offsetY);
      else if (this.pick) {
        const operation = event.ctrlKey ? 'Subtract' : (event.shiftKey || this.pick.items.length === 0 ? 'Add' : 'Add');
        if (!d.moved) this.doPick(d.startX, d.startY, null, null, operation);
        else this.doPick(d.startX, d.startY, d.x, d.y, operation);
      }
    };
    host.addEventListener('pointerup', end);
    host.addEventListener('pointercancel', end);
    host.addEventListener('wheel', event => {
      if (!this.session) return;
      event.preventDefault();
      const factor = Math.pow(1.0015, -event.deltaY * (event.deltaMode === 1 ? 33 : 1));
      this.request({ zoom: factor, zoom_x: event.offsetX, zoom_y: event.offsetY });
    }, { passive: false });
    host.addEventListener('dblclick', () => this.request({ zoom_to_fit: true }));
  }

  // ---- picking ----

  // A single point in model coordinates, for an argument that takes a point
  pickPoint(onPoint) {
    this.cancelPick();
    this.hideDialogs();
    this.pointPick = onPoint;
    this.host.classList.add('picking');
    this.showPickBar(el('span', { text: 'Click a point on the model.' }),
                     el('button', { class: 'btn', text: 'Cancel', onclick: () => this.cancelPick() }));
  }

  async doPointPick(x, y) {
    const answer = await this.session.pick({ x: Math.round(x * this.scaleX()), y: Math.round(y * this.scaleY()) });
    const result = answer.result;
    if (!result?.hit) { toast('Nothing is under the pointer.'); return; }
    const callback = this.pointPick;
    this.cancelPick();
    callback(result.point.map(v => Number(v.toPrecision(10))));
  }

  /**
   * Builds a selection from picks, as the selection toolbar of the desktop does: a click picks, a drag picks by
   * area, Ctrl takes away. onDone gets the Python expression of the selection; without onDone the selection is
   * only highlighted (the Select button of the toolbar).
   */
  async startPick({ target, onDone }) {
    if (!this.session) return;
    this.cancelPick();
    let selectBy = [];
    try {
      const description = await describeCached(this.session, 'pmx.create.selection_by_pick');
      const member = (description.members || [])[0];
      selectBy = member?.parameters?.find(p => p.name === 'select_by')?.values || [];
    } catch { }
    const view = this.ctx.currentView;
    const geometry = view === 'geometry';
    const targetSelect = el('select', {}, TARGETS.map(t => el('option', { value: t, text: t.replace('_', ' ') })));
    targetSelect.value = target || (geometry ? 'geometry' : 'nodes');
    const bySelect = el('select', {}, selectBy.map(v => el('option', { value: v, text: v })));
    const defaultBy = { nodes: 'Node', elements: 'Element', surfaces: 'Surface', edges: 'Edge', parts: 'Part',
                        geometry: 'GeometrySurface', geometry_surfaces: 'GeometrySurface' };
    const syncBy = () => { bySelect.value = geometry && !targetSelect.value.startsWith('geometry') ? 'GeometrySurface' : defaultBy[targetSelect.value]; };
    syncBy();
    targetSelect.addEventListener('change', () => { syncBy(); this.pick.items = []; this.updatePickBar(); });
    const angle = el('input', { type: 'number', step: '1', min: '0', max: '180', placeholder: 'angle', style: { width: '70px' }, title: 'Angle for the ...Angle modes' });
    const count = el('span', { class: 'muted' });
    this.hideDialogs();
    this.pick = { view, targetSelect, bySelect, angle, count, items: [], onDone };
    this.host.classList.add('picking');
    this.showPickBar(
      el('label', {}, 'Select', targetSelect), el('label', {}, 'by', bySelect), angle, count,
      el('span', { class: 'muted', text: 'Click: add \u00b7 Ctrl+click: remove \u00b7 Drag: box', style: { fontSize: '11px' } }),
      el('span', { style: { flex: '1' } }),
      el('button', { class: 'btn', text: 'Preview', onclick: () => this.previewPick() }),
      el('button', { class: 'btn', text: 'Undo pick', onclick: () => { this.pick.items.pop(); this.updatePickBar(); this.highlightPick(); } }),
      el('button', { class: 'btn', text: 'Clear', onclick: () => { this.pick.items = []; this.updatePickBar(); this.highlightPick(); } }),
      onDone ? el('button', { class: 'btn primary', text: 'Use selection', onclick: () => this.finishPick() }) : null,
      el('button', { class: 'btn', text: onDone ? 'Cancel' : 'Done', onclick: () => this.cancelPick() })
    );
    this.updatePickBar();
  }

  showPickBar(...children) {
    clear(this.pickBar).append(...children.filter(child => child));
    this.pickBar.classList.remove('hidden');
  }

  updatePickBar() {
    if (this.pick) this.pick.count.textContent = this.pick.items.length + ' pick' + (this.pick.items.length === 1 ? '' : 's');
  }

  async doPick(x1, y1, x2, y2, operation) {
    const args = { x: Math.round(x1 * this.scaleX()), y: Math.round(y1 * this.scaleY()) };
    if (x2 !== null) { args.x2 = Math.round(x2 * this.scaleX()); args.y2 = Math.round(y2 * this.scaleY()); }
    try {
      const answer = await this.session.pick(args);
      const result = answer.result;
      if (!result?.hit) { toast('Nothing is under the pointer.'); return; }
      if (result.kind === 'point') this.pick.items.push({ kind: 'point', point: result.point, direction: result.direction, operation });
      else this.pick.items.push({ kind: 'area', planes: result.planes, completelyInside: result.completelyInside, operation });
      this.updatePickBar();
      await this.highlightPick();
    } catch (error) {
      toast(error.message, 'error');
    }
  }

  // The Python expression of the picks
  pickExpression() {
    const p = this.pick;
    if (!p || p.items.length === 0) return null;
    const target = p.targetSelect.value, by = p.bySelect.value;
    const angle = p.angle.value !== '' ? ', angle_deg=' + py.num(Number(p.angle.value)) : '';
    const round = values => '[' + values.map(v => py.num(Number(Number(v).toPrecision(12)))).join(', ') + ']';
    let expression = '';
    p.items.forEach((item, index) => {
      if (index === 0) {
        expression = item.kind === 'point'
          ? 'pmx.create.selection_by_pick(' + py.str(p.view) + ', ' + py.str(target) + ', ' + round(item.point) + ', ' + py.str(by) + angle + ', direction=' + round(item.direction) + ')'
          : 'pmx.create.selection_by_area(' + py.str(p.view) + ', ' + py.str(target) + ', [' + item.planes.map(round).join(', ') + '], ' + py.str(by) + angle + ', completely_inside=' + py.bool(item.completelyInside) + ')';
      } else {
        expression += item.kind === 'point'
          ? '.add_by_pick(' + round(item.point) + ', ' + py.str(by) + angle + ', direction=' + round(item.direction) + ', operation=' + py.str(item.operation) + ')'
          : '.add_by_area([' + item.planes.map(round).join(', ') + '], ' + py.str(by) + angle + ', completely_inside=' + py.bool(item.completelyInside) + ', operation=' + py.str(item.operation) + ')';
      }
    });
    return expression;
  }

  async highlightPick() {
    const expression = this.pickExpression();
    try {
      await this.session.run(expression ? 'pmx.selection.highlight(' + expression + ')' : 'pmx.selection.clear_highlight()');
    } catch (error) {
      toast(error.message, 'error');
    }
    this.request({});
  }

  async previewPick() {
    const expression = this.pickExpression();
    if (!expression) { toast('Pick something first.'); return; }
    try {
      const result = await this.session.python('print(repr((' + expression + ').preview()))');
      toast(result.failed ? result.error : (result.output || '').trim(), result.failed ? 'error' : 'info', 12000);
    } catch (error) {
      toast(error.message, 'error');
    }
  }

  finishPick() {
    const expression = this.pickExpression();
    if (!expression) { toast('Pick something first.'); return; }
    const onDone = this.pick.onDone;
    this.cancelPick();
    onDone?.(expression);
  }

  // The dialog that asked for the pick steps aside while the user picks in the view, and comes back after
  hideDialogs() {
    this.hiddenDialogs = [...document.querySelectorAll('.backdrop')].filter(b => b.style.display !== 'none');
    for (const backdrop of this.hiddenDialogs) backdrop.style.display = 'none';
  }

  cancelPick() {
    for (const backdrop of this.hiddenDialogs || []) backdrop.style.display = '';
    this.hiddenDialogs = [];
    const hadPick = !!this.pick;
    this.pick = null;
    this.pointPick = null;
    this.host.classList.remove('picking');
    this.pickBar.classList.add('hidden');
    clear(this.pickBar);
    if (hadPick && this.session) {
      this.session.run('pmx.selection.clear_highlight()').catch(() => { }).finally(() => this.request({}));
    }
  }
}
