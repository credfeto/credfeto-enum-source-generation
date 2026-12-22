// Maintain in repo: funfair-server-template
// ESLint flat config, translated from the former .github/linters/.eslintrc.yml.
// The root eslint.config.cjs is a symlink to this file.
'use strict';

const tsParser = require('@typescript-eslint/parser');

/** @type {import('eslint').Linter.Config[]} */
module.exports = [
  {
    files: ['**/*.js', '**/*.jsx', '**/*.ts', '**/*.tsx'],
    languageOptions: {
      ecmaVersion: 2018,
      sourceType: 'module',
      parser: tsParser,
      // The legacy browser, es6 and jest environments are not carried over: they only declared globals for no-undef,
      // which no rule here enables.
      globals: {
        Atomics: 'readonly',
        SharedArrayBuffer: 'readonly',
      },
    },
    // The legacy config registered the @typescript-eslint plugin but enabled none of its rules, so it is not loaded.
    rules: {},
  },
];
