// Gearhead Mech Pro Web - the client of the host's REST API (/api) and of the session's worker tools.

export class ApiError extends Error {
  constructor(message, status, body) {
    super(message);
    this.status = status;
    this.body = body;
  }
}

export async function request(method, url, body, { raw = false, signal } = {}) {
  const options = { method, headers: { 'X-Gearhead-Request': '1' }, signal, credentials: 'same-origin' };
  if (body instanceof FormData) options.body = body;
  else if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }
  const response = await fetch(url, options);
  if (response.status === 401) {
    const info = await fetch('api/info').then(r => r.json()).catch(() => ({}));
    if (info.authMode === 'OpenIdConnect') location.href = 'account/login?returnUrl=' + encodeURIComponent(location.pathname);
    else if (info.authMode === 'Local') location.href = 'login.html';
    throw new ApiError('Please sign in.', 401);
  }
  if (!response.ok) {
    let message = response.status + ' ' + response.statusText;
    let data = null;
    try {
      data = await response.json();
      message = data.error || data.title || (data.result && typeof data.result === 'string' ? data.result : message);
    } catch { }
    throw new ApiError(message, response.status, data);
  }
  if (raw) return response;
  if (response.status === 204) return null;
  const type = response.headers.get('Content-Type') || '';
  return type.includes('json') ? response.json() : response.text();
}

// A worker tool answers { isError, result, images }; a Python run that failed is reported in its result
function toolError(answer) {
  const result = answer.result;
  if (typeof result === 'string') return result;
  return result?.error || JSON.stringify(result);
}

/** The tools of one session's worker. */
export class Session {
  constructor(id) {
    this.id = id;
    this.base = 'api/sessions/' + encodeURIComponent(id);
  }

  async tool(name, args = {}) {
    const answer = await request('POST', this.base + '/tools/' + name, args);
    if (answer.isError) throw new ApiError(toolError(answer), 409, answer);
    return answer.result;
  }

  // Runs Python. A call that outlasts its wait is answered with running and a callId and collected here, so the
  // caller always gets the finished answer; onRunning is told the call id meanwhile (to offer a Stop button)
  async python(source, { record = 'commands', timeout = 60, onRunning } = {}) {
    let result = await this.tool('run_python', { source, record, timeout });
    while (result && result.running) {
      onRunning?.(result.callId);
      result = await this.tool('get_call', { call_id: result.callId, timeout: 60 });
    }
    return result;
  }

  // Python that must succeed: throws with the traceback when it failed
  async run(source, options) {
    const result = await this.python(source, options);
    if (result.failed) throw new ApiError(errorText(result.error) || 'The Python call failed.', 409, result);
    return result;
  }

  async eval(expression) {
    let result = await this.tool('eval_expression', { expression, timeout: 60 });
    while (result && result.running) result = await this.tool('get_call', { call_id: result.callId, timeout: 60 });
    if (result.failed) throw new ApiError(errorText(result.error) || 'The expression failed.', 409, result);
    return result.value;
  }

  describe(path) { return this.tool('describe_api', { path }); }
  status() { return this.tool('get_status'); }
  history(limit = 0) { return this.tool('get_history', { limit }); }
  cancel(callId) { return this.tool('cancel_call', { call_id: callId }); }
  tree() { return request('GET', this.base + '/tree'); }
  inspect(path, members) { return request('POST', this.base + '/inspect', { path, members }); }
  state() { return request('GET', this.base + '/state'); }
  output(since) { return request('GET', this.base + '/output?since=' + since); }
  edit(action, regenerateType) {
    return request('POST', this.base + '/edit/' + action, regenerateType ? { regenerate_type: regenerateType } : {});
  }
  pick(args) { return request('POST', this.base + '/pick', args); }
  fileCommand(command, path, discardChanges = false) {
    return request('POST', this.base + '/files/' + command, { path, discardChanges });
  }

  // Moves the camera and draws: { url, width, height, camera } (url is a blob: URL to revoke later)
  async render(args) {
    const response = await request('POST', this.base + '/render', args, { raw: true });
    const width = parseInt(response.headers.get('X-Viewport-Width') || '0', 10);
    const height = parseInt(response.headers.get('X-Viewport-Height') || '0', 10);
    let camera = null;
    try { camera = JSON.parse(response.headers.get('X-Camera') || 'null'); } catch { }
    const type = response.headers.get('Content-Type') || '';
    if (!type.startsWith('image/')) return { url: null, width, height, camera };
    const blob = await response.blob();
    return { url: URL.createObjectURL(blob), width, height, camera };
  }
}

// The message of a Python traceback for a person: without the call stack, which follows the message when the error
// comes from the application itself, and without the name of the application's own exception types
export function errorText(text) {
  const lines = String(text || '').split(/\r?\n/).filter(l => l.trim() && !/^\s/.test(l) && !/^(Traceback|---)/.test(l));
  const start = lines.findLastIndex(l => /^[\w.]*(Error|Exception|Interrupt|Exit|Warning)(:|$)/.test(l));
  return lines.slice(Math.max(start, 0)).join(' ').replace(/^(PythonAPIException|(CaeGlobals|System)\.[\w.]*Exception): /, '');
}
