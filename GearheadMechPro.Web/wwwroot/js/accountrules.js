// Gearhead Mech Pro Web - the rules of the Create account form, as the desktop application checks them
// (GearheadMechPro/Accounts/LocalAccountStore.cs). The server checks them again; here they answer while typing.

export const MIN_PASSWORD_LENGTH = 8;

const isLetter = c => /\p{L}/u.test(c);
const isDigit = c => /\p{Nd}/u.test(c);

export function validateFullName(name) {
  name = (name || '').trim();
  if (!name) return 'Enter your name.';
  return name.length > 100 ? 'The name is too long.' : null;
}

export function validateEmail(email) {
  email = (email || '').trim();
  if (!email) return 'Enter your email address.';
  return email.length > 254 || !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email) ? 'Enter a valid email address.' : null;
}

export function validatePassword(password) {
  password = password || '';
  if (password.length < MIN_PASSWORD_LENGTH) return 'Use at least ' + MIN_PASSWORD_LENGTH + ' characters.';
  const characters = [...password];
  return characters.some(isLetter) && characters.some(isDigit) ? null : 'Use both letters and numbers.';
}

// 0 = empty, 1 = weak, 2 = fair, 3 = good, 4 = strong
export function passwordStrength(password) {
  if (!password) return 0;
  if (validatePassword(password)) return 1;
  const characters = [...password];
  let score = 1;
  if (password.length >= 12) score++;
  if (characters.some(c => /\p{Lu}/u.test(c)) && characters.some(c => /\p{Ll}/u.test(c))) score++;
  if (characters.some(isDigit)) score++;
  if (characters.some(c => !isLetter(c) && !isDigit(c))) score++;
  return Math.max(1, Math.min(4, score - 1));
}

// The first error of the form with the field it belongs to, or null
export function validateRegistration({ fullName, email, password, confirm }) {
  let error;
  if ((error = validateFullName(fullName))) return { field: 'FullName', error };
  if ((error = validateEmail(email))) return { field: 'Email', error };
  if ((error = validatePassword(password))) return { field: 'Password', error };
  return password !== confirm ? { field: 'ConfirmPassword', error: 'The passwords do not match.' } : null;
}
