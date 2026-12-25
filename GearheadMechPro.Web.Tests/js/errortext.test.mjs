// What a person reads when a command fails: the message of the traceback, not its call stack.
// Run with: node --test GearheadMechPro.Web.Tests/js/errortext.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const source = await readFile(new URL('../../GearheadMechPro.Web/wwwroot/js/api.js', import.meta.url), 'utf8');
const { errorText } = await import('data:text/javascript;base64,' + Buffer.from(source).toString('base64'));

const python = 'Traceback (most recent call last):\n  File "<string>", line 2, in <module>\n  File "<string>", line 26, in call\n';

test('an error of the application is its message, without the call stack that follows it', () => {
  const text = python + 'CaeGlobals.CaeException: The file cannot be read. It is either corrupt or too old.\r\n' +
               '   at GearheadMechPro.Controller.OpenPmx(String fileName) in D:\\src\\Controller.cs:line 1164\r\n' +
               '   at System.Reflection.MethodBaseInvoker.InvokeWithFewArgs(Object obj)\r\n';
  assert.equal(errorText(text), 'The file cannot be read. It is either corrupt or too old.');
});

test('an error of the Python API is its message', () => {
  assert.equal(errorText(python + 'PythonAPIException: The analysis is already running.\n'), 'The analysis is already running.');
});

test('an error of the user\'s own script keeps its type', () => {
  assert.equal(errorText(python + "NameError: name 'stel' is not defined\n"), "NameError: name 'stel' is not defined");
  assert.equal(errorText('  File "<string>", line 1\n    print(\n         ^\nSyntaxError: \'(\' was never closed\n'), "SyntaxError: '(' was never closed");
});

test('a message of several lines is kept whole; plain and empty text pass through', () => {
  assert.equal(errorText(python + 'PythonAPIException: The section is missing.\nAssign one to Part-1.\n'), 'The section is missing. Assign one to Part-1.');
  assert.equal(errorText('The file missing.ghp does not exist.'), 'The file missing.ghp does not exist.');
  assert.equal(errorText(''), '');
  assert.equal(errorText(null), '');
});
