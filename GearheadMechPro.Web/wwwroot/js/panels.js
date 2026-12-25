// Gearhead Mech Pro Web - the panels under the 3D view: the output window, the Python console and script editor of
// the desktop application, the command history, the analyses with their monitor, and the files of the workspace.

import { el, clear, toast, prompt, confirmDialog, dialog, formatBytes, download, py } from './util.js';
import { request, errorText } from './api.js';
import { openApiDialog } from './apiform.js';

export class Panels {
  constructor(ctx) {
    this.ctx = ctx;
    this.outputSince = 0;
    this.consoleHistory = JSON.parse(localStorage.getItem('gearhead.console.history') || '[]');
    this.consoleIndex = this.consoleHistory.length;
    this.filesPath = '';
    this.selectedJob = null;
    this.bindTabs();
    this.bindOutput();
    this.bindConsole();
    this.bindEditor();
    this.bindHistory();
    this.bindJobs();
    this.bindFiles();
  }

  // ---- tabs ----
  bindTabs() {
    const tabs = document.getElementById('bottomTabs');
    tabs.addEventListener('click', event => {
      const button = event.target.closest('button[data-tab]');
      if (button) this.showTab(button.dataset.tab);
    });
    const app = document.getElementById('app');
    // The style sheet gives the panel a quarter of the window at most, until the user sets a height
    const apply = height => app.style.setProperty('--bottom-height', height + 'px');
    const resize = change => {
      const height = Math.max(110, Math.min(innerHeight - 330, document.getElementById('bottomPanel').offsetHeight + change));
      localStorage.setItem('gearhead.output.height', height);
      apply(height);
    };
    const stored = parseInt(localStorage.getItem('gearhead.output.height'), 10);
    if (stored) apply(Math.max(110, Math.min(innerHeight - 330, stored)));
    document.getElementById('bottomGrow').addEventListener('click', () => resize(80));
    document.getElementById('bottomShrink').addEventListener('click', () => resize(-80));
  }

  showTab(name) {
    for (const button of document.querySelectorAll('#bottomTabs button[data-tab]')) button.classList.toggle('active', button.dataset.tab === name);
    for (const page of document.querySelectorAll('#bottomPanel .tabpage')) page.classList.toggle('hidden', page.dataset.page !== name);
    if (name === 'history') this.loadHistory();
    if (name === 'jobs') this.renderJobs();
    if (name === 'files') this.loadFiles();
    if (name === 'console') document.getElementById('consoleInput').focus();
  }

  // ---- output ----
  bindOutput() {
    document.getElementById('outputClear').addEventListener('click', () => clear(document.getElementById('outputLog')));
  }

  resetSession() {
    this.outputSince = 0;
    clear(document.getElementById('outputLog'));
    clear(document.getElementById('jobsLog'));
  }

  async pollOutput(lastSequence) {
    if (!this.ctx.session || lastSequence <= this.outputSince) return;
    const answer = await this.ctx.session.output(this.outputSince);
    const data = answer.result;
    const log = document.getElementById('outputLog');
    for (const line of data.lines || []) {
      log.append(el('div', { class: line.isError ? 'err' : '', text: line.text }));
      this.ctx.status.message(line.text.replace(/^\S+\s+\S+\s+\S*\s*/, ''));
    }
    while (log.childNodes.length > 3000) log.firstChild.remove();
    this.outputSince = data.next;
    if (document.getElementById('outputFollow').checked) log.scrollTop = log.scrollHeight;
    if (data.last > data.next) this.pollOutput(data.last);
  }

  // ---- console ----
  bindConsole() {
    const input = document.getElementById('consoleInput');
    input.addEventListener('keydown', event => {
      if (event.key === 'Enter' && !event.shiftKey) { event.preventDefault(); this.runConsole(); }
      else if (event.key === 'ArrowUp' && !input.value.includes('\n')) {
        if (this.consoleIndex > 0) { this.consoleIndex--; input.value = this.consoleHistory[this.consoleIndex]; }
        event.preventDefault();
      } else if (event.key === 'ArrowDown' && !input.value.includes('\n')) {
        if (this.consoleIndex < this.consoleHistory.length) {
          this.consoleIndex++;
          input.value = this.consoleHistory[this.consoleIndex] || '';
        }
        event.preventDefault();
      }
    });
    document.getElementById('consoleRun').addEventListener('click', () => this.runConsole());
  }

  setConsoleInput(code) {
    this.showTab('console');
    const input = document.getElementById('consoleInput');
    input.value = code;
    input.focus();
  }

  async runConsole() {
    const input = document.getElementById('consoleInput');
    const source = input.value;
    if (!source.trim() || !this.ctx.session) return;
    this.consoleHistory.push(source);
    if (this.consoleHistory.length > 200) this.consoleHistory.shift();
    localStorage.setItem('gearhead.console.history', JSON.stringify(this.consoleHistory));
    this.consoleIndex = this.consoleHistory.length;
    input.value = '';
    // A single expression shows its value, as the console of the desktop does
    const isExpression = !source.includes('\n') && !/^\s*(import|from|for|while|if|def|class|with|try|print|del|pass|return)\b/.test(source) &&
                         !/(^|[^=!<>])=($|[^=])/.test(source.replace(/\([^()]*\)/g, '()').replace(/\[[^\[\]]*\]/g, '[]'));
    const code = isExpression ? '_ = ' + source.trim() + '\nif _ is not None: print(repr(_))' : source;
    await this.execute(code, source, 'commands');
  }

  async execute(code, shown, record) {
    const log = document.getElementById('consoleLog');
    log.append(el('div', { class: 'in', text: '>>> ' + shown.replace(/\n/g, '\n... ') }));
    let stop = null;
    try {
      const result = await this.ctx.session.python(code, {
        record, timeout: 30, onRunning: callId => {
          if (stop) return;
          stop = el('button', { class: 'btn danger', text: 'Stop call ' + callId, onclick: () => this.ctx.session.cancel(callId) });
          log.append(el('div', { class: 'note' }, 'Still running... ', stop));
          log.scrollTop = log.scrollHeight;
        }
      });
      this.appendResult(result);
      this.ctx.afterModelChange();
    } catch (error) {
      log.append(el('div', { class: 'err', text: error.message }));
    } finally {
      stop?.remove();
      log.scrollTop = log.scrollHeight;
    }
  }

  appendResult(result) {
    const log = document.getElementById('consoleLog');
    if (result.output) log.append(el('div', { text: result.output.replace(/\n$/, '') }));
    if (result.stderr) log.append(el('div', { class: 'err', text: result.stderr.replace(/\n$/, '') }));
    if (result.failed) log.append(el('div', { class: 'err', text: result.error.replace(/\n$/, '') }));
    if (result.recordedCommands && result.recordedCommands.length)
      log.append(el('div', { class: 'note', text: 'Recorded: ' + result.recordedCommands.map(c => c.description).join('; ') }));
    while (log.childNodes.length > 2000) log.firstChild.remove();
  }

  // What a dialog ran, in the console, so the user learns the call
  echo(code, result) {
    const log = document.getElementById('consoleLog');
    log.append(el('div', { class: 'in', text: '>>> ' + code }));
    this.appendResult(result);
    log.scrollTop = log.scrollHeight;
  }

  // ---- script editor ----
  bindEditor() {
    const text = document.getElementById('editorText');
    text.value = localStorage.getItem('gearhead.editor') || '';
    text.addEventListener('input', () => localStorage.setItem('gearhead.editor', text.value));
    text.addEventListener('keydown', event => {
      if (event.key === 'Tab') {
        event.preventDefault();
        const start = text.selectionStart;
        text.setRangeText('    ', start, text.selectionEnd, 'end');
      }
    });
    document.getElementById('editorRun').addEventListener('click', () => this.runEditor('script'));
    document.getElementById('editorRunCommands').addEventListener('click', () => this.runEditor('commands'));
    document.getElementById('editorOpen').addEventListener('click', () => this.ctx.files.pick({ title: 'Open a Python script', extensions: ['.py'], onPick: async path => {
      const file = await request('GET', 'api/files/text?path=' + encodeURIComponent(path));
      text.value = file.text;
      localStorage.setItem('gearhead.editor', text.value);
      document.getElementById('editorFile').textContent = path;
    } }));
    document.getElementById('editorSave').addEventListener('click', async () => {
      const current = document.getElementById('editorFile').textContent || 'script.py';
      const path = await prompt('Save script', 'Workspace path of the .py file', current);
      if (!path) return;
      await request('PUT', 'api/files/text', { path, text: text.value });
      document.getElementById('editorFile').textContent = path;
      toast('Saved ' + path + '.');
    });
    document.getElementById('editorJournal').addEventListener('click', async () => {
      if (!this.ctx.session) return;
      const response = await request('GET', this.ctx.session.base + '/journal', undefined, { raw: true });
      text.value = await response.text();
      localStorage.setItem('gearhead.editor', text.value);
      document.getElementById('editorFile').textContent = 'session journal';
    });
  }

  async runEditor(record) {
    if (!this.ctx.session) return;
    const source = document.getElementById('editorText').value;
    if (!source.trim()) return;
    this.showTab('console');
    await this.execute(source, record === 'script' ? '# script (' + source.split('\n').length + ' lines), recorded as one command' : '# script (' + source.split('\n').length + ' lines)', record);
  }

  // ---- history ----
  bindHistory() {
    document.getElementById('historyRefresh').addEventListener('click', () => this.loadHistory());
    document.getElementById('historyRegenerate').addEventListener('click', () => this.ctx.regenerate());
    document.getElementById('historyJournal').addEventListener('click', () => {
      if (this.ctx.session) download(this.ctx.session.base + '/journal', 'session_journal.py');
    });
  }

  async loadHistory() {
    if (!this.ctx.session) return;
    const table = document.getElementById('historyTable');
    try {
      const history = await this.ctx.session.history(0);
      clear(table).append(el('tr', {}, el('th', { text: '#' }), el('th', { text: 'Command' }), el('th', { text: 'Time' })));
      const commands = history.commands || history.history || [];
      commands.forEach((command, index) => {
        table.append(el('tr', {}, el('td', { text: String(command.index ?? index + 1) }),
                        el('td', { text: command.description || command.type || '' }),
                        el('td', { class: 'muted', text: command.dateTime || command.time || '' })));
      });
      document.getElementById('historyInfo').textContent = (history.commandCount ?? commands.length) + ' command(s). Undo removes the last one; Regenerate replays them all.';
      table.parentElement.scrollTop = table.parentElement.scrollHeight;
    } catch (error) {
      clear(table).append(el('tr', {}, el('td', { class: 'error-text', text: error.message })));
    }
  }

  // ---- analyses ----
  bindJobs() {
    document.getElementById('jobsNew').addEventListener('click', () => openApiDialog(this.ctx, { path: 'pmx.jobs', method: 'add', title: 'Analyses', filter: n => n === 'add' }));
    document.getElementById('jobsRun').addEventListener('click', () => this.selectedJob && this.ctx.jobs.run(this.selectedJob));
    document.getElementById('jobsCheck').addEventListener('click', () => this.selectedJob && this.ctx.jobs.check(this.selectedJob));
    document.getElementById('jobsKill').addEventListener('click', () => this.selectedJob && this.ctx.jobs.kill(this.selectedJob));
    document.getElementById('jobsResults').addEventListener('click', () => this.selectedJob && this.ctx.jobs.openResults(this.selectedJob));
    document.getElementById('jobsOutput').addEventListener('click', () => this.selectedJob && this.ctx.jobs.showOutput(this.selectedJob));
  }

  renderJobs() {
    const jobs = this.ctx.treeData?.jobs || [];
    const table = document.getElementById('jobsTable');
    clear(table).append(el('tr', {}, el('th', { text: 'Analysis' }), el('th', { text: 'Status' }), el('th', { text: 'Results' })));
    if (!this.selectedJob && jobs.length) this.selectedJob = jobs[0].name;
    for (const job of jobs) {
      const row = el('tr', { class: 'clickable' + (job.name === this.selectedJob ? ' selected' : '') },
                     el('td', { text: job.name }), el('td', { text: job.status }),
                     el('td', { class: 'muted', text: job.status === 'OK' || job.status === 'FailedWithResults' ? (job.isUpToDate ? 'up to date' : 'out of date') : '' }));
      row.addEventListener('click', () => { this.selectedJob = job.name; this.renderJobs(); this.ctx.jobs.showOutput(job.name); });
      table.append(row);
    }
    if (!jobs.length) table.append(el('tr', {}, el('td', { colspan: '3', class: 'muted', text: 'No analysis yet. New analysis... adds one.' })));
    const running = jobs.filter(j => j.status === 'Running' || j.status === 'InQueue');
    document.getElementById('jobsInfo').textContent = running.length ? running.map(j => j.name).join(', ') + ' running' : '';
  }

  setJobOutput(text) {
    const log = document.getElementById('jobsLog');
    log.textContent = text || '';
    log.scrollTop = log.scrollHeight;
  }

  // ---- files ----
  bindFiles() {
    document.getElementById('filesRefresh').addEventListener('click', () => this.loadFiles());
    document.getElementById('filesUp').addEventListener('click', () => {
      this.filesPath = this.filesPath.split('/').slice(0, -1).join('/');
      this.loadFiles();
    });
    document.getElementById('filesNewFolder').addEventListener('click', async () => {
      const name = await prompt('New folder', 'Folder name', 'New folder');
      if (!name) return;
      await request('POST', 'api/files/folder', { path: join(this.filesPath, name) });
      this.loadFiles();
    });
    const input = document.getElementById('filesInput');
    document.getElementById('filesUpload').addEventListener('click', () => input.click());
    input.addEventListener('change', async () => {
      await this.ctx.files.upload([...input.files], this.filesPath);
      input.value = '';
      this.loadFiles();
    });
    const page = document.getElementById('filesPage');
    page.addEventListener('dragover', event => { event.preventDefault(); page.classList.add('over'); });
    page.addEventListener('dragleave', () => page.classList.remove('over'));
    page.addEventListener('drop', async event => {
      event.preventDefault();
      page.classList.remove('over');
      await this.ctx.files.upload([...event.dataTransfer.files], this.filesPath);
      this.loadFiles();
    });
  }

  async loadFiles() {
    const table = document.getElementById('filesTable');
    let listing;
    try {
      listing = await request('GET', 'api/files?path=' + encodeURIComponent(this.filesPath));
    } catch (error) {
      if (error.status === 404 && this.filesPath) { this.filesPath = ''; return this.loadFiles(); }
      clear(table).append(el('tr', {}, el('td', { class: 'error-text', text: error.message })));
      return;
    }
    const crumbs = clear(document.getElementById('filesCrumbs'));
    crumbs.append(el('button', { text: 'Workspace', onclick: () => { this.filesPath = ''; this.loadFiles(); } }));
    let acc = '';
    for (const part of (listing.path || '').split('/').filter(Boolean)) {
      acc = join(acc, part);
      const target = acc;
      crumbs.append('/', el('button', { text: part, onclick: () => { this.filesPath = target; this.loadFiles(); } }));
    }
    clear(table).append(el('tr', {}, el('th', { text: 'Name' }), el('th', { text: 'Size' }), el('th', { text: 'Modified' }), el('th', { text: '' })));
    for (const entry of listing.entries) {
      const actions = el('td', { style: { whiteSpace: 'nowrap' } });
      const row = el('tr', { class: 'clickable' },
                     el('td', { text: (entry.isDirectory ? '\uD83D\uDCC1 ' : '\uD83D\uDCC4 ') + entry.name }),
                     el('td', { class: 'muted', text: entry.isDirectory ? '' : formatBytes(entry.size) }),
                     el('td', { class: 'muted', text: new Date(entry.modifiedUtc).toLocaleString() }), actions);
      if (entry.isDirectory) {
        row.addEventListener('dblclick', () => { this.filesPath = entry.path; this.loadFiles(); });
        row.addEventListener('click', () => { this.filesPath = entry.path; this.loadFiles(); });
      } else {
        const open = this.ctx.files.defaultCommand(entry.name);
        if (open) actions.append(el('button', { class: 'icon-btn', text: open.label, onclick: () => this.ctx.files.runCommand(open.command, entry.path) }));
        if (/\.(py|inp|dat|txt|log|sta|cvg|json|pmp|csv)$/i.test(entry.name))
          actions.append(el('button', { class: 'icon-btn', text: 'View', onclick: () => this.ctx.files.view(entry.path) }));
        actions.append(el('button', { class: 'icon-btn', text: 'Download', onclick: () => download('api/files/download?path=' + encodeURIComponent(entry.path), entry.name) }));
      }
      actions.append(el('button', { class: 'icon-btn', text: 'Rename', onclick: async event => {
        event.stopPropagation();
        const name = await prompt('Rename', 'New name', entry.name);
        if (!name || name === entry.name) return;
        await request('POST', 'api/files/move', { from: entry.path, to: join(this.filesPath, name) });
        this.loadFiles();
      } }));
      actions.append(el('button', { class: 'icon-btn', text: 'Delete', onclick: async event => {
        event.stopPropagation();
        if (!await confirmDialog('Delete', 'Delete ' + entry.path + (entry.isDirectory ? ' and everything in it' : '') + '?', 'Delete', true)) return;
        await request('DELETE', 'api/files?path=' + encodeURIComponent(entry.path));
        this.loadFiles();
      } }));
      table.append(row);
    }
    if (!listing.entries.length) table.append(el('tr', {}, el('td', { colspan: '4', class: 'muted', text: 'Empty. Drop files here or use Upload.' })));
  }
}

export function join(folder, name) {
  return folder ? folder.replace(/\/$/, '') + '/' + name : name;
}

export { errorText, py, dialog };
