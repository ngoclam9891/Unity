# Tây Phương Cực Lạc: Blender + Three.js demo

An interpretation of the Pure Land described in the Amitabha Sutra: the seven-jewel pond with golden sand and four-colour lotuses, the Three Sages on lotus thrones, four stairways of gold, silver, lapis and crystal, seven rows of railings, jewel trees and pearl nets, pavilions, a rain of mandarava flowers and white cranes.

- `blender/build_assets.py`: builds every model procedurally in Blender (bmesh, solidify, voxel remesh) and exports `models/pureland.glb` and `models/pureland.json` (the same glTF, embedded as JSON; the page loads this one).
- `index.html` + `main.js`: the Three.js scene (InstancedMesh, water/sky shaders, bloom, generated ambient sound).
- `lib/`: vendored three.js r170 and the addons it uses.

## Rebuild the models
```bash
pip install bpy==5.3.0          # or use: blender -b -P blender/build_assets.py -- models/pureland.glb
python blender/build_assets.py models/pureland.glb
```

## Run
```bash
python3 -m http.server 8000     # then open http://localhost:8000
```
