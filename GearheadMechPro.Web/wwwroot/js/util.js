// Gearhead Mech Pro Web - small DOM helpers: elements, menus, dialogs, toasts. Text is always set as text, never
// as markup, so a name from a model file can never become HTML.

export function el(tag, attributes = {}, ...children) {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(attributes || {})) {
    if (value === undefined || value === null || value === false) continue;
    if (key === 'class') node.className = value;
    else if (key === 'text') node.textContent = value;
    else if (key === 'style' && typeof value === 'object') Object.assign(node.style, value);
    else if (key.startsWith('on') && typeof value === 'function') node.addEventListener(key.substring(2), value);
    else if (key === 'dataset') Object.assign(node.dataset, value);
    else if (value === true) node.setAttribute(key, '');
    else node.setAttribute(key, value);
  }
  for (const child of children.flat()) {
    if (child === undefined || child === null || child === false) continue;
    node.append(child instanceof Node ? child : document.createTextNode(String(child)));
  }
  return node;
}

export function clear(node) {
  while (node.firstChild) node.removeChild(node.firstChild);
  return node;
}

export function toast(message, kind = 'info', milliseconds = 5000) {
  const host = document.getElementById('toasts');
  const node = el('div', { class: 'toast' + (kind === 'error' ? ' error' : '') , text: message });
  host.append(node);
  setTimeout(() => node.remove(), kind === 'error' ? Math.max(milliseconds, 9000) : milliseconds);
  node.addEventListener('click', () => node.remove());
}

export function debounce(action, milliseconds) {
  let timer = 0;
  return (...args) => {
    clearTimeout(timer);
    timer = setTimeout(() => action(...args), milliseconds);
  };
}

let openMenu = null;
export function closeMenu() {
  if (openMenu) { openMenu.remove(); openMenu = null; }
}
document.addEventListener('mousedown', event => {
  if (openMenu && !openMenu.contains(event.target)) closeMenu();
});
document.addEventListener('keydown', event => { if (event.key === 'Escape') closeMenu(); });

// items: { label, action, disabled, key } | '-' | { caption } | { node }
export function showMenu(anchorOrPoint, items, className = '') {
  closeMenu();
  const menu = el('div', { class: 'menu ' + className, role: 'menu' });
  for (const item of items) {
    if (!item) continue;
    if (item.node) { menu.append(item.node); continue; }
    if (item === '-') { menu.append(el('hr')); continue; }
    if (item.caption) { menu.append(el('div', { class: 'caption', text: item.caption })); continue; }
    const button = el('button', { disabled: !!item.disabled, role: 'menuitem' }, el('span', { text: item.label }),
                      item.key ? el('span', { class: 'key', text: item.key }) : null);
    button.addEventListener('click', () => { closeMenu(); item.action?.(); });
    menu.append(button);
  }
  document.body.append(menu);
  let x, y;
  if (anchorOrPoint instanceof Element) {
    const rect = anchorOrPoint.getBoundingClientRect();
    x = rect.left; y = rect.bottom + 2;
  } else ({ x, y } = anchorOrPoint);
  const width = menu.offsetWidth, height = menu.offsetHeight;
  menu.style.left = Math.max(4, Math.min(x, innerWidth - width - 4)) + 'px';
  menu.style.top = Math.max(4, Math.min(y, innerHeight - height - 4)) + 'px';
  openMenu = menu;
  return menu;
}

// A modal dialog. buttons: [{ label, primary, danger, action(close) -> false keeps it open }]
export function dialog({ title, body, buttons = [{ label: 'Close' }], wide = false, footer = null, onClose = null }) {
  const backdrop = el('div', { class: 'backdrop' });
  const box = el('div', { class: 'dialog' + (wide ? ' wide' : ''), role: 'dialog', 'aria-modal': 'true' });
  const close = () => { backdrop.remove(); document.removeEventListener('keydown', onKey); onClose?.(); };
  const onKey = event => { if (event.key === 'Escape') close(); };
  const head = el('div', { class: 'dhead' }, el('span', { class: 'title', text: title }),
                  el('button', { class: 'icon-btn', title: 'Close', onclick: close, text: '\u2715' }));
  const content = el('div', { class: 'dbody' }, body);
  const foot = el('div', { class: 'dfoot' });
  if (footer) foot.append(footer);
  foot.append(el('span', { class: 'grow' }));
  for (const definition of buttons) {
    const button = el('button', {
      class: 'btn' + (definition.primary ? ' primary' : '') + (definition.danger ? ' danger' : ''),
      text: definition.label
    });
    button.addEventListener('click', async () => {
      if (definition.action) {
        button.disabled = true;
        try {
          const keep = await definition.action(close, button);
          if (keep === false) return;
        } catch (error) {
          toast(error.message || String(error), 'error');
          return;
        } finally {
          button.disabled = false;
        }
      }
      close();
    });
    foot.append(button);
  }
  box.append(head, content, foot);
  backdrop.append(box);
  backdrop.addEventListener('mousedown', event => { if (event.target === backdrop) close(); });
  document.addEventListener('keydown', onKey);
  document.body.append(backdrop);
  const first = box.querySelector('input, select, textarea');
  if (first) setTimeout(() => first.focus(), 0);
  return { close, box, body: content };
}

export function prompt(title, label, value = '') {
  return new Promise(resolve => {
    const input = el('input', { type: 'text', value, style: { width: '100%' } });
    let done = false;
    const d = dialog({
      title,
      body: el('div', {}, el('div', { text: label, style: { marginBottom: '6px' } }), input),
      buttons: [
        { label: 'Cancel' },
        { label: 'OK', primary: true, action: () => { done = true; resolve(input.value); } }
      ],
      onClose: () => { if (!done) resolve(null); }
    });
    input.addEventListener('keydown', event => {
      if (event.key === 'Enter') { done = true; resolve(input.value); d.close(); }
    });
    setTimeout(() => input.select(), 0);
  });
}

export function confirmDialog(title, message, okLabel = 'OK', danger = false) {
  return new Promise(resolve => {
    let done = false;
    dialog({
      title,
      body: el('div', { text: message, style: { whiteSpace: 'pre-wrap' } }),
      buttons: [
        { label: 'Cancel' },
        { label: okLabel, primary: !danger, danger, action: () => { done = true; resolve(true); } }
      ],
      onClose: () => { if (!done) resolve(false); }
    });
  });
}

export function formatBytes(bytes) {
  if (bytes < 1024) return bytes + ' B';
  const units = ['KB', 'MB', 'GB', 'TB'];
  let value = bytes / 1024, unit = 0;
  while (value >= 1024 && unit < units.length - 1) { value /= 1024; unit++; }
  return value.toFixed(value < 10 ? 1 : 0) + ' ' + units[unit];
}

export function download(url, name) {
  const link = el('a', { href: url, download: name || '' });
  document.body.append(link);
  link.click();
  link.remove();
}

// Python literals for values typed in the browser
export const py = {
  str: value => JSON.stringify(String(value)).replace(/\u2028/g, '\\u2028').replace(/\u2029/g, '\\u2029'),
  list: values => '[' + values.map(v => typeof v === 'string' ? py.str(v) : py.num(v)).join(', ') + ']',
  num: value => {
    if (!Number.isFinite(value)) throw new Error('A number must be finite.');
    return String(value);
  },
  bool: value => value ? 'True' : 'False',
  // A value read back from the session (JSON) as Python source
  fromJson: value => {
    if (value === null || value === undefined) return 'None';
    if (typeof value === 'boolean') return value ? 'True' : 'False';
    if (typeof value === 'number') return String(value);
    if (typeof value === 'string') return py.str(value);
    if (Array.isArray(value)) return '[' + value.map(py.fromJson).join(', ') + ']';
    return '{' + Object.entries(value).map(([k, v]) => py.str(k) + ': ' + py.fromJson(v)).join(', ') + '}';
  }
};
