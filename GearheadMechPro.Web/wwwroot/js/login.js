// Gearhead Mech Pro Web - the sign-in page (Authentication:Mode Local): Sign in and Create account in one window, as
// the desktop application has them. Create account is there when the administrator allows it.

import { validateRegistration, passwordStrength } from './accountrules.js';

const byId = id => document.getElementById(id);
const theme = localStorage.getItem('gearhead.theme');
if (theme) document.documentElement.dataset.theme = theme;

const signIn = { form: byId('signInForm'), message: byId('signInMessage'), fields: { Email: byId('signInEmail'), Password: byId('signInPassword') } };
const signUp = { form: byId('signUpForm'), message: byId('signUpMessage'), fields: {
  FullName: byId('signUpName'), Email: byId('signUpEmail'), Password: byId('signUpPassword'), ConfirmPassword: byId('signUpConfirm') } };
const STRENGTHS = ['Use letters and numbers', 'Weak', 'Fair', 'Good', 'Strong'];

function show(view) {
  const up = view === signUp;
  signIn.form.classList.toggle('hidden', up);
  signUp.form.classList.toggle('hidden', !up);
  byId('signInTab').setAttribute('aria-selected', String(!up));
  byId('signUpTab').setAttribute('aria-selected', String(up));
  byId('title').textContent = up ? 'Create your account' : 'Sign in';
  byId('subtitle').textContent = up ? 'It takes less than a minute.' : 'Welcome back. Sign in to continue.';
  setMessage(view, '');
  Object.values(view.fields).find(field => !field.value)?.focus();
}

function setMessage(view, text, { field = null, information = false } = {}) {
  view.message.textContent = text;
  view.message.classList.toggle('information', information);
  for (const [name, input] of Object.entries(view.fields)) input.setAttribute('aria-invalid', String(!!text && name === field));
  if (field) view.fields[field]?.focus();
}

async function post(url, body) {
  const response = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-Gearhead-Request': '1' },
    body: JSON.stringify(body)
  });
  let answer = {};
  try { answer = await response.json(); } catch { }
  return { ok: response.ok, status: response.status, answer };
}

function openApplication() {
  const target = new URLSearchParams(location.search).get('ReturnUrl');
  location.href = target && target.startsWith('/') && !target.startsWith('//') ? target : './';
}

// Runs a request with the button of the form busy, and shows what went wrong
async function submit(view, busyText, action) {
  const button = view.form.querySelector('.submit');
  const text = button.textContent;
  button.disabled = true;
  button.textContent = busyText;
  try {
    await action();
  } catch {
    setMessage(view, 'The server does not answer. Check the connection and try again.');
  } finally {
    button.disabled = false;
    button.textContent = text;
  }
}

signIn.form.addEventListener('submit', event => {
  event.preventDefault();
  const userName = signIn.fields.Email.value.trim(), password = signIn.fields.Password.value;
  if (!userName) { setMessage(signIn, 'Enter your email address or user name.', { field: 'Email' }); return; }
  if (!password) { setMessage(signIn, 'Enter your password.', { field: 'Password' }); return; }
  setMessage(signIn, '');
  submit(signIn, 'Signing in\u2026', async () => {
    const { ok, answer } = await post('api/account/login', { userName, password, rememberMe: byId('signInKeep').checked });
    if (ok) {
      localStorage.setItem('gearhead.lastEmail', userName);
      openApplication();
      return;
    }
    signIn.fields.Password.value = '';
    setMessage(signIn, answer.error || 'The sign-in failed.', { field: answer.field in signIn.fields ? answer.field : null });
  });
});

signUp.form.addEventListener('submit', event => {
  event.preventDefault();
  const { FullName, Email, Password, ConfirmPassword } = signUp.fields;
  const invalid = validateRegistration({ fullName: FullName.value, email: Email.value, password: Password.value, confirm: ConfirmPassword.value });
  if (invalid) { setMessage(signUp, invalid.error, { field: invalid.field }); return; }
  setMessage(signUp, '');
  submit(signUp, 'Creating account\u2026', async () => {
    const { ok, status, answer } = await post('api/account/register', {
      fullName: FullName.value.trim(), email: Email.value.trim(), password: Password.value, rememberMe: byId('signUpKeep').checked
    });
    if (!ok) {
      setMessage(signUp, answer.error || 'The account could not be created.', { field: answer.field in signUp.fields ? answer.field : null });
      return;
    }
    localStorage.setItem('gearhead.lastEmail', Email.value.trim());
    if (status !== 202) { openApplication(); return; }
    // Created, but the email has to be confirmed before the first sign-in
    signIn.fields.Email.value = Email.value.trim();
    Password.value = ConfirmPassword.value = '';
    show(signIn);
    setMessage(signIn, answer.message, { information: true });
  });
});

signUp.fields.Password.addEventListener('input', () => {
  const level = passwordStrength(signUp.fields.Password.value);
  byId('strength').dataset.level = level;
  byId('strengthText').textContent = STRENGTHS[level];
});

for (const input of [signIn.fields.Password, signUp.fields.Password, signUp.fields.ConfirmPassword]) {
  const reveal = document.createElement('button');
  reveal.type = 'button';
  reveal.className = 'reveal';
  reveal.textContent = 'Show';
  reveal.tabIndex = -1;
  reveal.addEventListener('click', () => {
    const hidden = input.type === 'password';
    input.type = hidden ? 'text' : 'password';
    reveal.textContent = hidden ? 'Hide' : 'Show';
    input.focus();
  });
  input.after(reveal);
}
for (const view of [signIn, signUp]) {
  for (const input of Object.values(view.fields)) input.addEventListener('input', () => { if (view.message.textContent) setMessage(view, ''); });
}
byId('signInTab').addEventListener('click', () => show(signIn));
byId('signUpTab').addEventListener('click', () => show(signUp));
byId('toSignUp').querySelector('button').addEventListener('click', () => show(signUp));
byId('toSignIn').addEventListener('click', () => show(signIn));

signIn.fields.Email.value = localStorage.getItem('gearhead.lastEmail') || '';
show(signIn);

fetch('api/info').then(r => r.json()).then(info => {
  if (info.authMode === 'OpenIdConnect') { location.href = 'account/login'; return; }
  if (info.authMode !== 'Local') { location.href = './'; return; }
  byId('version').textContent = 'Web edition ' + (info.version || '');
  byId('authTabs').classList.toggle('hidden', !info.registrationEnabled);
  byId('toSignUp').classList.toggle('hidden', !info.registrationEnabled);
  byId('notice').textContent = info.onlineAccounts
    ? 'Online accounts: the same email and password as in the desktop application.'
    : info.registrationEnabled ? 'Accounts are kept on this server.' : 'Accounts are set up by the administrator of this server.';
}).catch(() => setMessage(signIn, 'The server does not answer. Check the connection and try again.'));
