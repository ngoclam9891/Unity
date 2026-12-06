# Tây Phương Cực Lạc: Blender + Three.js demo

An interpretation of the Pure Land described in the Amitabha Sutra: the seven-jewel pond with golden sand and four-colour lotuses, the Three Sages on lotus thrones, four stairways of gold, silver, lapis and crystal, seven rows of railings, jewel trees and pearl nets, pavilions, a rain of mandarava flowers and white cranes.

- `blender/build_assets.py`: builds every model procedurally in Blender (bmesh, solidify) and exports `models/pureland.glb` and `models/pureland.json` (the same glTF, embedded as JSON; the page loads this one).
- `blender/statue_sdf.py`: sculpts the Buddha and Bodhisattva statues as signed distance fields (face, snail-shell curls, robe folds, dhyana mudra), meshed with marching cubes (needs numpy, scipy, scikit-image).
- `index.html` + `main.js`: the Three.js scene (InstancedMesh, water/sky shaders, bloom, generated ambient sound).
- `lib/`: vendored three.js r170 and the addons it uses.

## Rebuild the models
```bash
pip install bpy==5.3.0 numpy scipy scikit-image   # or use: blender -b -P blender/build_assets.py -- models/pureland.glb
python blender/build_assets.py models/pureland.glb
```

## Run without a server
Open `dist/TayPhuongCucLac.html` by double-click: it is one self-contained file (three.js, code and model inlined). Rebuild it after changes with:
```bash
npm install --no-save esbuild && node tools/build_standalone.mjs
```

## Run with a server
```bash
python3 -m http.server 8000     # then open http://localhost:8000
```
