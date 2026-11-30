import assert from 'node:assert/strict';
import test from 'node:test';

import { getAriaValueNow, getAriaValueText } from '../src/Components/TextInput/TextMaskedValue.ts';

test('formats aria-valuetext from the displayed value', () => {
  assert.equal(getAriaValueText('1.23'), '1.23');
  assert.equal(getAriaValueText('1,234.56'), '1,234.56');
  assert.equal(getAriaValueText('1 234,56'), '1 234,56');
});

test('removes aria-valuetext for an empty displayed value', () => {
  assert.equal(getAriaValueText(''), null);
  assert.equal(getAriaValueText('   '), null);
});

test('returns the unmasked number value', () => {
  assert.equal(getAriaValueNow({ unmaskedValue: '777', typedValue: 777 }), '777');
});

test('preserves big-integer precision from unmaskedValue', () => {
  assert.equal(getAriaValueNow({ unmaskedValue: '9007199254740993', typedValue: 9007199254740992 }), '9007199254740993');
});

test('falls back to typedValue when unmaskedValue is empty', () => {
  assert.equal(getAriaValueNow({ unmaskedValue: '', typedValue: 42 }), '42');
});

test('removes aria-valuenow for an empty or non-numeric value', () => {
  assert.equal(getAriaValueNow({ unmaskedValue: '', typedValue: undefined }), null);
  assert.equal(getAriaValueNow({ unmaskedValue: '-', typedValue: undefined }), null);
});
