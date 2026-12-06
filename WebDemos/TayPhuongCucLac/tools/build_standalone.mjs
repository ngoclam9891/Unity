// Builds dist/TayPhuongCucLac.html: one self-contained file (three.js, scene code
// and the glTF model all inlined) that opens by double-click, no server needed.
//   npm install --no-save esbuild && node tools/build_standalone.mjs
import { build } from 'esbuild';
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const lib = path.join(root, 'lib');

const res = await build({
  entryPoints: [path.join(root, 'main.js')],
  bundle: true, minify: true, format: 'iife', write: false, target: 'es2020',
  plugins: [{
    name: 'three-local',
    setup(b) {
      b.onResolve({ filter: /^three$/ }, () => ({ path: path.join(lib, 'three.module.min.js') }));
      b.onResolve({ filter: /^three\/addons\// }, a => ({ path: path.join(lib, 'addons', a.path.slice('three/addons/'.length)) }));
    },
  }],
});
const js = res.outputFiles[0].text.replace(/<\/script/gi, '<\\/script');
const model = readFileSync(path.join(root, 'models', 'pureland.json'), 'utf8');

let html = readFileSync(path.join(root, 'index.html'), 'utf8');
html = html.replace(/<script type="importmap">[\s\S]*?<\/script>\s*/, '');
html = html.replace('<script type="module" src="./main.js"></script>',
  () => `<script id="model-data" type="application/json">${model}</script>\n<script>${js}</script>`);

mkdirSync(path.join(root, 'dist'), { recursive: true });
const out = path.join(root, 'dist', 'TayPhuongCucLac.html');
writeFileSync(out, html);
console.log('wrote', out, (html.length / 1048576).toFixed(1) + ' MB');
