// Gearhead Mech Pro Web - sign-in page (Authentication:Mode Local)

const form = document.getElementById('loginForm');
const error = document.getElementById('loginError');
const mode = document.getElementById('loginMode');
const theme = localStorage.getItem('gearhead.theme');
if (theme) document.documentElement.dataset.theme = theme;

fetch('api/info').then(r => r.json()).then(info => {
  if (info.authMode === 'OpenIdConnect') location.href = 'account/login';
  else if (info.authMode !== 'Local') location.href = './';
  else mode.textContent = 'Gearhead Mech Pro Web ' + (info.version || '');
}).catch(() => { });

form.addEventListener('submit', async event => {
  event.preventDefault();
  error.textContent = '';
  const response = await fetch('api/account/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-Gearhead-Request': '1' },
    body: JSON.stringify({
      userName: document.getElementById('userName').value,
      password: document.getElementById('password').value,
      rememberMe: document.getElementById('remember').checked
    })
  });
  if (response.ok) {
    const target = new URLSearchParams(location.search).get('ReturnUrl');
    location.href = target && target.startsWith('/') && !target.startsWith('//') ? target : './';
    return;
  }
  let message = 'The sign-in failed.';
  try { message = (await response.json()).error || message; } catch { }
  error.textContent = message;
});
