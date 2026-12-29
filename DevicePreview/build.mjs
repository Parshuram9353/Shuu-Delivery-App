import * as esbuild from 'esbuild';
import fs from 'node:fs';

const result = await esbuild.build({
  entryPoints: ['src/main.js'],
  bundle: true,
  minify: true,
  format: 'iife',
  target: 'es2018',
  write: false,
  logLevel: 'info',
});

const js = result.outputFiles[0].text;
const template = fs.readFileSync('web/index.html', 'utf8');
// Function replacer avoids $-pattern substitution in the bundled code.
const html = template.replace('/*__BUNDLE__*/', () => js);

fs.mkdirSync('dist', { recursive: true });
fs.writeFileSync('dist/index.html', html);
fs.mkdirSync('android/assets/www', { recursive: true });
fs.writeFileSync('android/assets/www/index.html', html);
console.log(`Built dist/index.html (${(html.length / 1024).toFixed(0)} KB, single file, fully offline)`);
