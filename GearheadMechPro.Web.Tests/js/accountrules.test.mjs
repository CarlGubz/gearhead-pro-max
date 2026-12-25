// The rules of the Create account form must answer what the server answers (AccountTests.cs, AccountRuleTests).
// Run with: node --test GearheadMechPro.Web.Tests/js/accountrules.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

// The files of wwwroot are modules without a package.json, so the source is loaded as one
const source = await readFile(new URL('../../GearheadMechPro.Web/wwwroot/js/accountrules.js', import.meta.url), 'utf8');
const rules = await import('data:text/javascript;base64,' + Buffer.from(source).toString('base64'));

test('an email needs a name, an at sign and a domain', () => {
  for (const email of ['jane@example.com', '  jane@example.com  ', 'jane.doe+cad@mail.example.co']) assert.equal(rules.validateEmail(email), null, email);
  for (const email of ['', null, 'jane', 'jane@example', 'jane doe@example.com', 'jane@@example.com']) assert.ok(rules.validateEmail(email), email);
});

test('a password needs eight characters with letters and numbers', () => {
  const table = {
    'Bracket2026': null, 'abcdefg1': null, 'abcdef1': 'Use at least 8 characters.', '': 'Use at least 8 characters.',
    'abcdefgh': 'Use both letters and numbers.', '12345678': 'Use both letters and numbers.'
  };
  for (const [password, error] of Object.entries(table)) assert.equal(rules.validatePassword(password), error, password);
});

test('the strength meter rises with length and variety', () => {
  const table = { '': 0, 'abc': 1, 'abcdefgh': 1, 'abcdefg1': 1, 'Abcdefg1': 2, 'Abcdefg1!': 3, 'Abcdefghijk1!': 4 };
  for (const [password, strength] of Object.entries(table)) assert.equal(rules.passwordStrength(password), strength, password);
});

test('the first wrong field is reported', () => {
  const form = { fullName: 'Jane Doe', email: 'jane@example.com', password: 'Bracket2026', confirm: 'Bracket2026' };
  assert.equal(rules.validateRegistration(form), null);
  assert.equal(rules.validateRegistration({ ...form, fullName: ' ' }).field, 'FullName');
  assert.equal(rules.validateRegistration({ ...form, email: 'jane' }).field, 'Email');
  assert.equal(rules.validateRegistration({ ...form, password: 'short' }).field, 'Password');
  assert.equal(rules.validateRegistration({ ...form, confirm: 'other' }).field, 'ConfirmPassword');
});
