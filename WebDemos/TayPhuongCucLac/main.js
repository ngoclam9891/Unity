import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';

// ---------------------------------------------------------------- constants
const PR = 32;              // pond radius
const WATER_Y = -1.2;
const AVENUES = [0, Math.PI / 2, Math.PI, Math.PI * 1.5];   // +X, +Z(south), -X, -Z(north)
const MOBILE = matchMedia('(max-width: 700px)').matches;
const REDUCED = matchMedia('(prefers-reduced-motion: reduce)').matches;
const rand = mulberry32(108);
function mulberry32(a) { return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
const R = (a, b) => a + (b - a) * rand();
const polar = (r, a, y = 0) => new THREE.Vector3(r * Math.cos(a), y, r * Math.sin(a));
const nearAvenue = (r, a, half) => AVENUES.some(b => { let d = Math.atan2(Math.sin(a - b), Math.cos(a - b)); return Math.abs(d) < Math.PI / 2 && Math.abs(Math.sin(d)) * r < half; });

// ---------------------------------------------------------------- renderer
const canvas = document.getElementById('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(devicePixelRatio, MOBILE ? 1.5 : 2));
renderer.setSize(innerWidth, innerHeight);
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 0.85;
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;

const scene = new THREE.Scene();
const HORIZON = new THREE.Color('#f8d49c');
scene.fog = new THREE.Fog(HORIZON, 260, 950);

const camera = new THREE.PerspectiveCamera(50, innerWidth / innerHeight, 0.5, 2000);
camera.position.set(0, 20, 82);
const controls = new OrbitControls(camera, canvas);
controls.target.set(0, 6, 0);
controls.enableDamping = true;
controls.maxPolarAngle = 1.48;
controls.minDistance = 10;
controls.maxDistance = 320;
controls.autoRotate = !REDUCED;
controls.autoRotateSpeed = 0.35;

// ---------------------------------------------------------------- sky
const glowDir = new THREE.Vector3(0, 0.42, -1).normalize();
const skyMat = new THREE.ShaderMaterial({
  side: THREE.BackSide, depthWrite: false, fog: false,
  uniforms: { top: { value: new THREE.Color('#79a9f2') }, hor: { value: HORIZON }, low: { value: new THREE.Color('#fff1dc') }, gdir: { value: glowDir }, time: { value: 0 } },
  vertexShader: `varying vec3 vd; void main(){ vd = normalize((modelMatrix*vec4(position,1.)).xyz - cameraPosition); gl_Position = projectionMatrix*viewMatrix*modelMatrix*vec4(position,1.); gl_Position.z = gl_Position.w; }`,
  fragmentShader: `uniform vec3 top,hor,low,gdir; uniform float time; varying vec3 vd;
    void main(){ vec3 d = normalize(vd); float h = d.y;
      vec3 c = h > 0. ? mix(hor, top, pow(smoothstep(0.,.75,h), .7)) : mix(hor, low, smoothstep(0.,-.2,h));
      float g = max(dot(d, gdir), 0.);
      vec3 ax = normalize(cross(gdir, vec3(0,1,0))); vec3 ay = cross(ax, gdir);
      float ang = atan(dot(d, ay), dot(d, ax));
      float rays = pow(.5 + .5*sin(ang*18. + time*.05), 6.) * pow(g, 3.) * .35;
      c += vec3(1.,.82,.5) * (pow(g, 6.)*.22 + pow(g, 60.)*.9 + rays*.6);
      gl_FragColor = vec4(c, 1.); }`
});
const sky = new THREE.Mesh(new THREE.SphereGeometry(1000, 48, 24), skyMat);
scene.add(sky);

// environment map from the sky (gold needs something to reflect)
const pmrem = new THREE.PMREMGenerator(renderer);
// a studio-like environment gives gold, silver and gems crisp highlights to reflect
scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.03).texture;
scene.environmentIntensity = 0.85;

// ---------------------------------------------------------------- lights
scene.add(new THREE.HemisphereLight('#fff4de', '#b9853a', 0.55));
const sun = new THREE.DirectionalLight('#fff0d8', 3.0);
sun.position.set(70, 120, 90);
sun.castShadow = true;
sun.shadow.mapSize.set(MOBILE ? 1024 : 2048, MOBILE ? 1024 : 2048);
Object.assign(sun.shadow.camera, { left: -70, right: 70, top: 70, bottom: -70, near: 10, far: 400 });
sun.shadow.bias = -0.0004;
sun.shadow.normalBias = 0.05;
scene.add(sun);
const buddhaLight = new THREE.PointLight('#ffcf80', 250, 90, 1.6);
buddhaLight.position.set(0, 18, 10);
scene.add(buddhaLight);

// ---------------------------------------------------------------- procedural textures
function canvasTex(size, draw, repeat = 1) {
  const c = document.createElement('canvas'); c.width = c.height = size;
  draw(c.getContext('2d'), size);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace; t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(repeat, repeat);
  t.anisotropy = 8;
  return t;
}
const groundTex = canvasTex(512, (g, s) => {
  g.fillStyle = '#e2ad4c'; g.fillRect(0, 0, s, s);
  for (let i = 0; i < 4000; i++) { g.fillStyle = `rgba(${255},${R(200, 240) | 0},${R(120, 180) | 0},${R(0.05, 0.25)})`; g.fillRect(R(0, s), R(0, s), 2, 2); }
  g.strokeStyle = 'rgba(140,80,10,.45)'; g.lineWidth = 3; g.strokeRect(0, 0, s, s);
  g.strokeStyle = 'rgba(255,240,200,.5)'; g.lineWidth = 2; g.strokeRect(6, 6, s - 12, s - 12);
  // inlaid jewel diamond in the corners
  [[0, 0], [s, 0], [0, s], [s, s]].forEach(([x, y]) => { g.fillStyle = '#3b63d6'; g.beginPath(); g.moveTo(x, y - 26); g.lineTo(x + 26, y); g.lineTo(x, y + 26); g.lineTo(x - 26, y); g.fill(); g.fillStyle = '#7fe3c0'; g.beginPath(); g.arc(x, y, 9, 0, 7); g.fill(); });
  // lotus rosette in the middle
  g.save(); g.translate(s / 2, s / 2); g.fillStyle = 'rgba(255,236,190,.55)';
  for (let k = 0; k < 8; k++) { g.rotate(Math.PI / 4); g.beginPath(); g.ellipse(0, -46, 16, 44, 0, 0, 7); g.fill(); }
  g.restore();
}, 1);
const sandTex = canvasTex(256, (g, s) => {
  g.fillStyle = '#e9b24a'; g.fillRect(0, 0, s, s);
  for (let i = 0; i < 5000; i++) { const v = R(0, 1); g.fillStyle = v > .97 ? '#fff6d0' : `rgba(${v > .5 ? 255 : 170},${(R(120, 210)) | 0},40,.35)`; g.fillRect(R(0, s), R(0, s), v > .97 ? 2 : 1, v > .97 ? 2 : 1); }
}, 14);
const softTex = canvasTex(128, (g, s) => {
  const gr = g.createRadialGradient(s / 2, s / 2, 0, s / 2, s / 2, s / 2);
  gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(.4, 'rgba(255,250,240,.6)'); gr.addColorStop(1, 'rgba(255,245,230,0)');
  g.fillStyle = gr; g.fillRect(0, 0, s, s);
});
const flowerTex = canvasTex(64, (g, s) => {
  g.translate(s / 2, s / 2);
  for (let k = 0; k < 5; k++) { g.rotate(Math.PI * 2 / 5); const gr = g.createLinearGradient(0, 0, 0, -28); gr.addColorStop(0, '#fff'); gr.addColorStop(1, '#ffe6ee'); g.fillStyle = gr; g.beginPath(); g.ellipse(0, -14, 8, 15, 0, 0, 7); g.fill(); }
  g.fillStyle = '#ffd25a'; g.beginPath(); g.arc(0, 0, 5, 0, 7); g.fill();
});

// ---------------------------------------------------------------- the seven treasures (thất bảo)
const lapisTex = canvasTex(512, (g, s) => {
  g.fillStyle = '#1a3a9e'; g.fillRect(0, 0, s, s);
  for (let i = 0; i < 70; i++) { g.strokeStyle = `rgba(${R(40, 90) | 0},${R(80, 130) | 0},255,${R(.15, .4)})`; g.lineWidth = R(2, 10); g.beginPath(); g.moveTo(R(0, s), R(0, s)); g.bezierCurveTo(R(0, s), R(0, s), R(0, s), R(0, s), R(0, s), R(0, s)); g.stroke(); }
  for (let i = 0; i < 900; i++) { g.fillStyle = `rgba(255,${R(200, 235) | 0},120,${R(.5, 1)})`; const r = R(.6, 2.2); g.beginPath(); g.arc(R(0, s), R(0, s), r, 0, 7); g.fill(); }  // pyrite flecks
});
const agateTex = canvasTex(512, (g, s) => {
  const band = ['#8c2410', '#c5501f', '#ee9a5a', '#f8e6cc', '#b23a17', '#e07a3c', '#fff3e0', '#7a1e0c'];
  g.fillStyle = band[0]; g.fillRect(0, 0, s, s);
  for (const [cx, cy] of [[s * .3, s * .35], [s * .78, s * .7]]) {
    for (let k = 34; k > 0; k--) {
      g.fillStyle = band[k % band.length]; g.beginPath();
      for (let i = 0; i <= 64; i++) { const a = i / 64 * Math.PI * 2, r = k * 9 * (1 + .12 * Math.sin(a * 3 + k * .4) + .06 * Math.sin(a * 7)); g.lineTo(cx + r * Math.cos(a), cy + r * .75 * Math.sin(a)); }
      g.fill();
    }
  }
});
// Blender meshes carry no UVs: map these textures by world position instead
function worldMap(mat, scale) {
  mat.onBeforeCompile = sh => {
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP;')
      .replace('#include <project_vertex>', `#include <project_vertex>
        #ifdef USE_INSTANCING
          vWP = (modelMatrix * instanceMatrix * vec4(transformed, 1.)).xyz;
        #else
          vWP = (modelMatrix * vec4(transformed, 1.)).xyz;
        #endif`);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP;')
      .replace('#include <map_fragment>', `diffuseColor *= texture2D(map, vec2(vWP.x + vWP.y * .61, vWP.z - vWP.y * .37) * ${scale.toFixed(3)});`);
  };
  mat.customProgramCacheKey = () => 'worldMap' + scale;
  return mat;
}
const P = o => new THREE.MeshPhysicalMaterial({ side: THREE.DoubleSide, ...o });
const T = {
  gold: P({ color: '#ffc04d', metalness: 1, roughness: .17 }),
  silver: P({ color: '#eef1f6', metalness: 1, roughness: .14 }),
  lapis: worldMap(P({ map: lapisTex, roughness: .2, clearcoat: 1, clearcoatRoughness: .06 }), 0.18),
  crystal: MOBILE
    ? P({ color: '#e6f7ff', transparent: true, opacity: .45, roughness: .04, clearcoat: 1 })
    : P({ color: '#e8f8ff', transmission: .92, thickness: 1.2, ior: 1.6, roughness: .04, attenuationColor: '#bfe9ff', attenuationDistance: 1.2, dispersion: 5, specularIntensity: 1, clearcoat: 1 }),
  nacre: P({ color: '#f4efe9', roughness: .22, metalness: .15, iridescence: 1, iridescenceIOR: 1.8, iridescenceThicknessRange: [180, 900], sheen: .6, sheenColor: new THREE.Color('#ffd6ef'), clearcoat: .7 }),
  coral: P({ color: '#c3122c', roughness: .26, clearcoat: 1, clearcoatRoughness: .12, sheen: .4, sheenColor: new THREE.Color('#ff9a9a') }),
  agate: worldMap(P({ map: agateTex, roughness: .16, clearcoat: 1, clearcoatRoughness: .05 }), 0.12),
};
const TKEYS = ['gold', 'silver', 'lapis', 'crystal', 'nacre', 'coral', 'agate'];
const TNAME = { gold: 'vàng', silver: 'bạc', lapis: 'lưu ly', crystal: 'pha lê', nacre: 'xà cừ', coral: 'xích châu', agate: 'mã não' };

// ---------------------------------------------------------------- labels (chú thích)
const labelLayer = document.getElementById('labels');
const labels = [];
function label(text, pos, major = false) {
  const el = document.createElement('div');
  el.className = 'lbl' + (major ? ' major' : '');
  el.textContent = text;
  labelLayer.appendChild(el);
  labels.push({ el, pos, major });
}
const _v = new THREE.Vector3(), _d = new THREE.Vector3(), _o = new THREE.Vector3();
// cheap occlusion: spheres standing in for the statues on their thrones
const occluders = [];
function occluded(pos, dist) {
  _d.copy(pos).sub(camera.position).divideScalar(dist);
  for (const o of occluders) {
    _o.copy(o.c).sub(camera.position);
    const t = _o.dot(_d);
    if (t > 0 && t < dist - o.r * 0.3 && _o.lengthSq() - t * t < o.r * o.r && o.c.distanceTo(pos) > o.r) return true;
  }
  return false;
}
function updateLabels() {
  if (labelLayer.hidden) return;
  for (const l of labels) {
    _v.copy(l.pos).project(camera);
    const dist = camera.position.distanceTo(l.pos);
    const show = _v.z < 1 && Math.abs(_v.x) < 1.1 && Math.abs(_v.y) < 1.1 && dist < (l.major ? 400 : 62) && !occluded(l.pos, dist);
    l.el.style.display = show ? '' : 'none';
    if (show) l.el.style.transform = `translate(${(_v.x * .5 + .5) * innerWidth}px, ${(-_v.y * .5 + .5) * innerHeight}px) translate(-50%, -100%)`;
  }
}

// ---------------------------------------------------------------- ground, pond, water
const whiteJade = new THREE.MeshStandardMaterial({ color: '#f4efe3', roughness: 0.35 });
const ground = new THREE.Mesh(new THREE.RingGeometry(PR, 700, 128, 8), new THREE.MeshStandardMaterial({ map: groundTex, color: '#ffffff', metalness: 0.75, roughness: 0.32 }));
groundTex.repeat.set(1400 / 7, 1400 / 7);
ground.rotation.x = -Math.PI / 2; ground.receiveShadow = true;
scene.add(ground);

// raised curb around the pond, built of the seven treasures in turn
const CURB_H = 0.35;
function curbArc(a0, a1, mat) {
  const len = a1 - a0, seg = Math.max(4, Math.round(len * 40)), g = new THREE.Group();
  const top = new THREE.Mesh(new THREE.RingGeometry(PR - 0.3, PR + 1.6, seg, 1, -a1, len), mat);
  top.rotation.x = -Math.PI / 2; top.position.y = CURB_H;
  const outer = new THREE.Mesh(new THREE.CylinderGeometry(PR + 1.6, PR + 1.6, CURB_H, seg, 1, true, Math.PI / 2 - a1, len), mat);
  outer.position.y = CURB_H / 2;
  const inner = new THREE.Mesh(new THREE.CylinderGeometry(PR - 0.3, PR - 0.3, CURB_H - WATER_Y, seg, 1, true, Math.PI / 2 - a1, len), mat);
  inner.position.y = (CURB_H + WATER_Y) / 2;
  g.add(top, outer, inner);
  g.traverse(o => { o.receiveShadow = true; o.castShadow = true; });
  scene.add(g);
}
AVENUES.forEach((b, q) => {
  const a0 = b + 0.13, a1 = b + Math.PI / 2 - 0.13, step = (a1 - a0) / 7;
  TKEYS.forEach((k, i) => {
    curbArc(a0 + i * step + 0.004, a0 + (i + 1) * step - 0.004, T[k]);
    if (q === 0) label(TNAME[k][0].toUpperCase() + TNAME[k].slice(1), polar(PR + 0.65, a0 + (i + .5) * step, CURB_H + 0.25));
  });
});
const wall = new THREE.Mesh(new THREE.CylinderGeometry(PR - 0.3, PR - 0.3, 2.2, 160, 1, true), new THREE.MeshStandardMaterial({ color: '#e9e2d0', roughness: .5, side: THREE.BackSide }));
wall.position.y = WATER_Y - 1.1; scene.add(wall);

const causticUniforms = { time: { value: 0 } };
const sandMat = new THREE.MeshStandardMaterial({ map: sandTex, metalness: .5, roughness: .45, emissive: '#000000' });
sandMat.onBeforeCompile = s => {
  s.uniforms.time = causticUniforms.time;
  s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vW;').replace('#include <worldpos_vertex>', '#include <worldpos_vertex>\nvW = (modelMatrix*vec4(transformed,1.)).xz;');
  s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec2 vW; uniform float time;')
    .replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
      vec2 p = vW*.35; float c = 0.;
      for(int i=0;i<3;i++){ p += vec2(sin(p.y*1.7+time*.8), cos(p.x*1.3-time*.6))*.6; c += abs(sin(p.x+p.y)); }
      totalEmissiveRadiance += vec3(1.,.8,.45) * pow(1. - c/3., 4.) * 1.3;`);
};
const sand = new THREE.Mesh(new THREE.CircleGeometry(PR, 96), sandMat);
sand.rotation.x = -Math.PI / 2; sand.position.y = -3.2; scene.add(sand);

const waterMat = new THREE.ShaderMaterial({
  transparent: true, depthWrite: false, fog: false,
  uniforms: { time: { value: 0 }, top: skyMat.uniforms.top, hor: { value: HORIZON }, sunDir: { value: sun.position.clone().normalize() }, tint: { value: new THREE.Color('#5fc9c0') } },
  vertexShader: `varying vec3 wp; void main(){ wp = (modelMatrix*vec4(position,1.)).xyz; gl_Position = projectionMatrix*viewMatrix*vec4(wp,1.); }`,
  fragmentShader: `uniform float time; uniform vec3 top,hor,sunDir,tint; varying vec3 wp;
    vec2 grad(vec2 p){ vec2 g = vec2(0.); float a = .5;
      for(int i=0;i<4;i++){ float f = pow(1.9, float(i));
        g += a*vec2(cos(p.x*f*.7 + time*(.9+.2*float(i)) + p.y*f*.3), cos(p.y*f*.8 - time*(.7+.25*float(i)) + p.x*f*.2))*f; a *= .45; }
      return g; }
    void main(){ vec3 n = normalize(vec3(-grad(wp.xz*.6).x*.06, 1., -grad(wp.xz*.6).y*.06));
      vec3 v = normalize(cameraPosition - wp);
      float fr = .03 + .97*pow(1. - max(dot(n, v), 0.), 5.);
      vec3 r = reflect(-v, n);
      vec3 skyc = mix(hor, top, pow(clamp(r.y, 0., 1.), .6));
      float sp = pow(max(dot(r, sunDir), 0.), 220.)*3.;
      vec3 c = mix(tint*.9, skyc, fr) + sp*vec3(1.,.9,.7);
      float a = mix(.38, .92, fr);
      gl_FragColor = vec4(c, a); }`
});
const water = new THREE.Mesh(new THREE.CircleGeometry(PR, 128), waterMat);
water.rotation.x = -Math.PI / 2; water.position.y = WATER_Y; water.renderOrder = 2; scene.add(water);

// islands for the three sages
const islands = [{ x: 0, z: -2, r: 11.5, s: 4.8, fig: 8.2, petal: '#ffc7a8' }, { x: -18, z: -6, r: 6, s: 2.4, fig: 4.3, petal: '#ffffff' }, { x: 18, z: -6, r: 6, s: 2.4, fig: 4.3, petal: '#cfe3ff' }];
islands.forEach(i => {
  const m = new THREE.Mesh(new THREE.CylinderGeometry(i.r, i.r * 1.15, 4, 64), whiteJade);
  m.position.set(i.x, -1.4, i.z); m.receiveShadow = m.castShadow = true; scene.add(m);
  const band = new THREE.Mesh(new THREE.TorusGeometry(i.r + .02, .18, 8, 96), new THREE.MeshStandardMaterial({ color: '#ffc95e', metalness: 1, roughness: .25 }));
  band.rotation.x = Math.PI / 2; band.position.set(i.x, 0.55, i.z); scene.add(band);
});

// avenues paved in silver jade
const pathMat = new THREE.MeshStandardMaterial({ color: '#f6f0e4', roughness: .35, metalness: .2, polygonOffset: true, polygonOffsetFactor: -2 });
AVENUES.forEach(a => {
  const len = a === Math.PI * 1.5 ? 100 : 230;
  const p = new THREE.Mesh(new THREE.PlaneGeometry(9, len), pathMat);
  p.rotation.set(-Math.PI / 2, 0, -a + Math.PI / 2);
  p.position.copy(polar(PR + 1.6 + len / 2, a, 0.03)); p.receiveShadow = true; scene.add(p);
});

// ---------------------------------------------------------------- GLB assets via InstancedMesh
const tmpM = new THREE.Matrix4(), tmpQ = new THREE.Quaternion(), tmpS = new THREE.Vector3(), tmpP = new THREE.Vector3(), UP = new THREE.Vector3(0, 1, 0);
const compose = (pos, rotY = 0, s = 1) => new THREE.Matrix4().compose(pos, tmpQ.setFromAxisAngle(UP, rotY).clone(), tmpS.set(s, s, s).clone());
const faceCenter = p => Math.atan2(-p.x, -p.z);

function tintEmissive(mat) {
  if (mat.userData.tinted) return;
  mat.userData.tinted = true;
  mat.onBeforeCompile = s => { s.fragmentShader = s.fragmentShader.replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n#ifdef USE_COLOR\ntotalEmissiveRadiance *= vColor.rgb;\n#endif'); };
  mat.customProgramCacheKey = () => 'tintE';
}

let gltf;
function parts(name) {
  const root = gltf.scene.getObjectByName(name);
  root.updateMatrixWorld(true);
  const inv = root.matrixWorld.clone().invert(), out = [];
  root.traverse(o => { if (o.isMesh) out.push({ name: o.name, geo: o.geometry.clone().applyMatrix4(new THREE.Matrix4().multiplyMatrices(inv, o.matrixWorld)), mat: o.material }); });
  return out;
}
function instanced(name, matrices, { color, shadow = true, mat } = {}) {
  return parts(name).map(p => {
    const im = new THREE.InstancedMesh(p.geo, (mat && mat(p.name)) || p.mat, matrices.length);
    matrices.forEach((m, i) => { im.setMatrixAt(i, m); if (color) { const c = color(p.name, i); if (c) im.setColorAt(i, c); } });
    im.castShadow = shadow; im.receiveShadow = true;
    im.frustumCulled = false;
    scene.add(im);
    return im;
  });
}

const animated = { lotus: [], lotusData: [], sky: [], skyData: [] };

function buildWorld() {
  // materials from Blender
  const mats = {};
  gltf.scene.traverse(o => { if (o.isMesh) mats[o.material.name] = o.material; });
  mats.Petal.color.set('#ffffff'); mats.Petal.emissive.set('#ffffff'); mats.Petal.emissiveIntensity = .16; mats.Petal.side = THREE.DoubleSide; tintEmissive(mats.Petal);
  mats.Jewel.emissiveIntensity = .9; tintEmissive(mats.Jewel);
  mats.Statue.color.set('#ffc457'); mats.Statue.metalness = 1; mats.Statue.roughness = .24; mats.Statue.emissive.set('#000000');
  mats.HaloGold.color.set('#9a6a22'); mats.HaloGold.roughness = .5; mats.HaloGold.metalness = .9; mats.HaloGold.emissive.set('#5a2a08'); mats.HaloGold.emissiveIntensity = .25; mats.HaloGold.side = THREE.DoubleSide;
  mats.Pad.side = THREE.DoubleSide;
  mats.Gold.color.set('#ffc04d'); mats.Gold.roughness = .18;

  // --- lotuses and pads in the pond
  const LOTUS = ['#8db8ff', '#ffd45a', '#ff7b8c', '#ffffff'].map(c => new THREE.Color(c));
  const lot = [], pads = [];
  const free = (x, z, pad) => Math.hypot(x, z) < PR - 2.5 && islands.every(i => Math.hypot(x - i.x, z - i.z) > i.r + pad) && !nearAvenue(Math.hypot(x, z), Math.atan2(z, x), 5);
  for (let t = 0; lot.length < (MOBILE ? 70 : 110) && t < 5000; t++) {
    const x = R(-PR, PR), z = R(-PR, PR);
    if (!free(x, z, 1.8) || lot.some(l => Math.hypot(l.x - x, l.z - z) < 2.6)) continue;
    lot.push({ x, z, s: R(0.9, 1.7), rot: R(0, 6.3), c: LOTUS[lot.length % 4], ph: R(0, 6.3) });
  }
  for (let t = 0; pads.length < 220 && t < 6000; t++) {
    const x = R(-PR, PR), z = R(-PR, PR);
    if (!free(x, z, 1.0)) continue;
    pads.push(compose(new THREE.Vector3(x, WATER_Y + 0.05, z), R(0, 6.3), R(0.9, 1.8)));
  }
  lot.forEach(l => pads.push(compose(new THREE.Vector3(l.x, WATER_Y + 0.04, l.z), l.rot, l.s * 1.2)));
  instanced('LotusPad', pads, { shadow: false });
  animated.lotus = instanced('Lotus', lot.map(l => compose(new THREE.Vector3(l.x, WATER_Y + 0.05, l.z), l.rot, l.s)), { color: (n, i) => n.includes('petal') ? lot[i].c : null });
  animated.lotusData = lot;

  // --- thrones, the three sages and their carved halos
  instanced('Throne', islands.map(i => compose(new THREE.Vector3(i.x, 0.6 + 0.7 * i.s, i.z), 0, i.s)), { color: (n, k) => n.includes('petal') ? new THREE.Color(islands[k].petal) : null });
  const sage = islands.map(i => compose(new THREE.Vector3(i.x, 0.6 + 1.44 * i.s, i.z), 0, i.fig));
  instanced('Buddha', [sage[0]]);
  instanced('Bodhisattva', [sage[1], sage[2]]);
  instanced('Halo', sage, { shadow: false });
  islands.forEach(i => occluders.push({ c: new THREE.Vector3(i.x, 0.6 + 1.44 * i.s + 0.55 * i.fig, i.z), r: 0.62 * i.fig }, { c: new THREE.Vector3(i.x, 0.6 + 0.9 * i.s, i.z), r: 1.15 * i.s }));
  islands.forEach(i => addHalo(new THREE.Vector3(i.x, 0.6 + 1.44 * i.s + 1.24 * i.fig, i.z - 0.15 * i.fig), 0.85 * i.fig, 0.3, 0));
  label('Đức Phật A Di Đà', new THREE.Vector3(0, 0.6 + 1.44 * islands[0].s + 1.62 * islands[0].fig, islands[0].z), true);
  label('Quán Thế Âm Bồ Tát', new THREE.Vector3(islands[2].x, 0.6 + 1.44 * islands[2].s + 1.7 * islands[2].fig, islands[2].z), true);
  label('Đại Thế Chí Bồ Tát', new THREE.Vector3(islands[1].x, 0.6 + 1.44 * islands[1].s + 1.7 * islands[1].fig, islands[1].z), true);
  label('Ao thất bảo · nước tám công đức · đáy cát vàng', new THREE.Vector3(-14, 0.5, 18));

  // --- four stairways (avenue order: +X, +Z, -X, -Z)
  const STAIR = [['silver', 'Thềm bạc'], ['gold', 'Thềm vàng'], ['crystal', 'Thềm pha lê'], ['lapis', 'Thềm lưu ly']];
  AVENUES.forEach((a, i) => {
    const p = polar(PR + 0.2, a);
    instanced('Stairs', [compose(p, faceCenter(p))], { mat: n => n.includes('steps') ? T[STAIR[i][0]] : null });
    label(STAIR[i][1], polar(PR - 1.5, a, 0.6));
  });

  // --- railings: on the pond curb, and two outer rings
  const rails = [];
  [[PR - 0.05, 5, CURB_H], [52, 6, 0], [100, 6, 0]].forEach(([r, gap, y]) => {
    const n = Math.round(Math.PI * 2 * r / 4), chord = 2 * r * Math.sin(Math.PI / n);
    for (let k = 0; k < n; k++) {
      const a = (k + .5) / n * Math.PI * 2;
      if (nearAvenue(r, a, gap)) continue;
      rails.push(new THREE.Matrix4().compose(polar(r, a, y), tmpQ.setFromAxisAngle(UP, -a - Math.PI / 2).clone(), new THREE.Vector3(chord / 4.2, 1, 1)));
    }
  });
  instanced('Railing', rails);

  // --- seven rows of jewel trees, each row of one treasure, with jewel nets between
  const ROWS = TKEYS;   // gold, silver, lapis, crystal, nacre, coral, agate
  const trunkOf = k => (k === 'gold' ? T.silver : T.gold);
  const beadsC = [], beadsP = [];
  for (let row = 0; row < 7; row++) {
    const r = 58 + row * 6.5, n = Math.round(Math.PI * 2 * r / 9);
    const kept = [], mats4 = [];
    for (let k = 0; k < n; k++) {
      const a = (k + (row % 2) * .5) / n * Math.PI * 2;
      if (nearAvenue(r, a, 6.5) || (Math.abs(Math.sin(a - Math.PI * 1.5)) < .2 && Math.cos(a - Math.PI * 1.5) > 0 && r > 85)) { kept.push(null); continue; }
      const p = polar(r, a);
      mats4.push(compose(p, R(0, 6.3), R(0.95, 1.1)));
      kept.push(p);
    }
    const key = ROWS[row];
    instanced('JewelTree', mats4, { shadow: row < 3, mat: nm => nm.includes('leaves') ? T[key] : nm.includes('trunk') ? trunkOf(key) : nm.includes('jewels') ? (row % 2 ? T.coral : T.nacre) : null });
    // label the row where it crosses the south avenue's side
    const la = Math.PI / 2 + 0.16 + row * 0.012;
    label(`Hàng cây ${TNAME[key]}`, polar(r, la, 7.2));
    for (let k = 0; k < n; k++) {
      const a = kept[k], b = kept[(k + 1) % n];
      if (!a || !b) continue;
      [4.6, 3.6].forEach((h, s) => {
        for (let j = 1; j < 10; j++) {
          const t = j / 10, p = a.clone().lerp(b, t); p.y = h - Math.sin(Math.PI * t) * 0.9;
          ((j + s) % 2 ? beadsC : beadsP).push(compose(p, 0, j === 5 ? 1.8 : 1));
        }
      });
    }
  }
  // scattered trees out in the golden plain, grouped by treasure
  const scattered = TKEYS.map(() => []);
  for (let t = 0; t < (MOBILE ? 0 : 90); t++) {
    const r = R(112, 250), a = R(0, 6.3);
    if (nearAvenue(r, a, 9) || Math.hypot(r * Math.cos(a), r * Math.sin(a) + 130) < 45) continue;
    scattered[t % 7].push(compose(polar(r, a), R(0, 6.3), R(1.0, 1.5)));
  }
  scattered.forEach((m, i) => m.length && instanced('JewelTree', m, { shadow: false, mat: nm => nm.includes('leaves') ? T[TKEYS[i]] : nm.includes('trunk') ? T.gold : null }));
  const beadGeo = new THREE.IcosahedronGeometry(0.12, 1);
  [[beadsC, T.coral], [beadsP, T.nacre]].forEach(([list, m]) => {
    const im = new THREE.InstancedMesh(beadGeo, m, list.length);
    list.forEach((mm, i) => im.setMatrixAt(i, mm));
    scene.add(im);
  });
  label('Lưới báu: chuỗi xích châu và ngọc xà cừ', polar(61.25, Math.PI / 2 - 0.2, 5.6));

  // --- pavilions, each adorned with a different treasure
  const pavGroups = TKEYS.map(() => []);
  for (let k = 0; k < 8; k++) { const p = polar(44, (k + .5) * Math.PI / 4); pavGroups[k % 7].push(compose(p, faceCenter(p), 1.35)); }
  for (let k = 0; k < 14; k++) {
    const a = (k + .5) / 14 * Math.PI * 2;
    if (Math.abs(Math.sin(a - Math.PI * 1.5)) < .3 && Math.cos(a - Math.PI * 1.5) > 0) continue;
    const p = polar(150 + (k % 2) * 30, a); pavGroups[(k + 3) % 7].push(compose(p, faceCenter(p), 2.2));
  }
  pavGroups[0].push(compose(new THREE.Vector3(-48, 0, -122), 0, 2.2), compose(new THREE.Vector3(48, 0, -122), 0, 2.2));
  pavGroups.forEach((m, i) => m.length && instanced('Pavilion', m, { mat: nm => nm.endsWith('roof') ? T[TKEYS[i]] : nm.endsWith('red') ? T.coral : nm.endsWith('lapis') ? T.lapis : null }));
  for (let k = 0; k < 7; k++) { const a = (k + .5) * Math.PI / 4; if (Math.sin(a) > 0.3) label(`Lầu các mái ${TNAME[TKEYS[k % 7]]}`, polar(44, a, 13.5)); }
  instanced('Palace', [compose(new THREE.Vector3(0, 0, -132), 0, 2.8)], { mat: nm => nm.endsWith('red') ? T.coral : nm.endsWith('lapis') ? T.lapis : null });
  label('Cung điện bảy báu', new THREE.Vector3(0, 30, -132));

  // floating pavilions on clouds
  const skyPav = [];
  for (let k = 0; k < 7; k++) {
    const a = -Math.PI / 2 + (k - 3) * 0.42, r = 250 + (k % 2) * 40, y = 55 + (k % 3) * 16;
    const p = polar(r, a, y); skyPav.push({ p, a: faceCenter(p), s: 3 + (k % 2), ph: k });
    addCloud(p.clone().add(new THREE.Vector3(0, -2, 0)), 70, 6, 0.95);
  }
  animated.sky = instanced('Pavilion', skyPav.map(o => compose(o.p, o.a, o.s)), { shadow: false });
  animated.skyData = skyPav;
}

// ---------------------------------------------------------------- halos (camera-facing glow discs)
const halos = [];
function addHalo(pos, size, strength, kind) {
  const m = new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false,
    uniforms: { time: { value: 0 }, k: { value: kind }, str: { value: strength } },
    vertexShader: `varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.); }`,
    fragmentShader: `uniform float time,k,str; varying vec2 vUv;
      void main(){ vec2 p = vUv*2.-1.; float r = length(p); float a = atan(p.y,p.x);
        float glow = k>1.5 ? 0. : exp(-r*r*5.);
        float ring = k<.5 ? smoothstep(.06,0.,abs(r-.82))*.9 + smoothstep(.04,0.,abs(r-.62))*.5 : 0.;
        float rays = pow(.5+.5*sin(a*(k>1.5?36.:24.) + time*(k>1.5?.04:.25)), k>1.5?10.:6.) * (1.-r) * (k>.5?1.:.4);
        float v = (glow*.8 + ring + rays*.8) * smoothstep(1.,.75,r) * str;
        gl_FragColor = vec4(vec3(1.,.82,.48)*v, 1.); }`
  });
  const h = new THREE.Mesh(new THREE.PlaneGeometry(size, size), m);
  h.position.copy(pos); h.renderOrder = 3; scene.add(h); halos.push(h);
}

// ---------------------------------------------------------------- clouds
const clouds = [];
function addCloud(center, spread, count, opacity) {
  for (let i = 0; i < count; i++) {
    const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: softTex, color: new THREE.Color().setHSL(.1, .6, R(.93, 1)), transparent: true, opacity: opacity * R(.6, 1), depthWrite: false, fog: false }));
    s.position.copy(center).add(new THREE.Vector3(R(-1, 1) * spread * .5, R(-1, 1) * spread * .06, R(-1, 1) * spread * .3));
    const sc = spread * R(.45, .9); s.scale.set(sc, sc * .45, 1);
    scene.add(s); clouds.push(s);
  }
}
for (let i = 0; i < 46; i++) { const a = i / 46 * Math.PI * 2; addCloud(polar(R(430, 560), a, R(-6, 26)), 220, 3, 0.85); }
for (let i = 0; i < 10; i++) addCloud(polar(R(160, 300), R(0, 6.3), R(70, 120)), 120, 4, 0.55);

// ---------------------------------------------------------------- rain of mandarava flowers & light motes
const FL = MOBILE ? 900 : 2000, flowerPos = new Float32Array(FL * 3), flowerCol = new Float32Array(FL * 3), flowerV = [];
const FCOL = ['#ffffff', '#ffd1e0', '#ffe39a', '#ffc2c2'].map(c => new THREE.Color(c));
for (let i = 0; i < FL; i++) {
  flowerPos.set([R(-110, 110), R(0, 90), R(-110, 110)], i * 3);
  const c = FCOL[i % 4]; flowerCol.set([c.r, c.g, c.b], i * 3);
  flowerV.push({ v: R(1.2, 2.6), ph: R(0, 6.3), w: R(.4, 1.2) });
}
const flowerGeo = new THREE.BufferGeometry();
flowerGeo.setAttribute('position', new THREE.BufferAttribute(flowerPos, 3));
flowerGeo.setAttribute('color', new THREE.BufferAttribute(flowerCol, 3));
const flowers = new THREE.Points(flowerGeo, new THREE.PointsMaterial({ map: flowerTex, size: 1.0, vertexColors: true, transparent: true, alphaTest: .2, depthWrite: false }));
flowers.frustumCulled = false; scene.add(flowers);

const MO = 500, motePos = new Float32Array(MO * 3);
for (let i = 0; i < MO; i++) { const r = Math.sqrt(rand()) * 45, a = R(0, 6.3); motePos.set([r * Math.cos(a), R(-1, 30), r * Math.sin(a)], i * 3); }
const moteGeo = new THREE.BufferGeometry(); moteGeo.setAttribute('position', new THREE.BufferAttribute(motePos, 3));
const motes = new THREE.Points(moteGeo, new THREE.PointsMaterial({ map: softTex, size: .9, color: '#ffe0a0', transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
motes.frustumCulled = false; scene.add(motes);

// ---------------------------------------------------------------- white cranes
const birds = [];
{
  const white = new THREE.MeshStandardMaterial({ color: '#ffffff', roughness: .6, side: THREE.DoubleSide, emissive: '#fff2dd', emissiveIntensity: .25 });
  const wingGeo = new THREE.BufferGeometry();
  wingGeo.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, -.5, 0, 0, .6, 2.6, 0, .1, 0, 0, .6, 2.6, 0, .1, 2.0, 0, .9], 3));
  wingGeo.computeVertexNormals();
  const bodyGeo = new THREE.ConeGeometry(.22, 2.4, 6); bodyGeo.rotateX(Math.PI / 2);
  for (let f = 0; f < 3; f++) {
    const radius = 70 + f * 45, h = 26 + f * 9, speed = .05 - f * .008, base = f * 2.1;
    for (let k = 0; k < 7; k++) {
      const g = new THREE.Group();
      g.add(new THREE.Mesh(bodyGeo, white));
      const L = new THREE.Mesh(wingGeo, white), Rw = new THREE.Mesh(wingGeo, white); Rw.scale.x = -1;
      g.add(L, Rw);
      const row = Math.ceil(k / 2), side = k % 2 ? 1 : -1;
      birds.push({ g, L, R: Rw, radius: radius + side * row * 3, h: h + R(-1, 1), speed, a0: base - row * 0.05, ph: R(0, 6.3) });
      scene.add(g);
    }
  }
}

// ---------------------------------------------------------------- post processing
// multisampled render target: keeps edges sharp through post-processing
const composer = new EffectComposer(renderer, new THREE.WebGLRenderTarget(innerWidth, innerHeight, { type: THREE.HalfFloatType, samples: MOBILE ? 2 : 4 }));
composer.setPixelRatio(renderer.getPixelRatio());
composer.setSize(innerWidth, innerHeight);
composer.addPass(new RenderPass(scene, camera));
const bloom = new UnrealBloomPass(new THREE.Vector2(innerWidth, innerHeight), 0.14, 0.3, 1.25);
composer.addPass(bloom);
composer.addPass(new OutputPass());

// ---------------------------------------------------------------- camera views
const VIEWS = [
  { p: [110, 75, 150], t: [0, 4, -20] },
  { p: [0, 13, 40], t: [0, 12, -2] },
  { p: [6, 4.5, 35], t: [0, -0.5, 12] },
  { p: [55, 30, -40], t: [0, 14, -132] },
  { p: [37, 19, 37], t: [20, 0, 20] },
];
let tween = null;
function goView(i) {
  const v = VIEWS[i];
  tween = { start: performance.now(), p0: camera.position.clone(), t0: controls.target.clone(), p1: new THREE.Vector3(...v.p), t1: new THREE.Vector3(...v.t) };
}
document.querySelectorAll('[data-view]').forEach(b => b.addEventListener('click', () => goView(+b.dataset.view)));
const lblBtn = document.getElementById('lbl');
lblBtn.addEventListener('click', () => { labelLayer.hidden = !labelLayer.hidden; lblBtn.setAttribute('aria-pressed', String(!labelLayer.hidden)); });
const rotBtn = document.getElementById('rot');
rotBtn.setAttribute('aria-pressed', String(controls.autoRotate));
rotBtn.addEventListener('click', () => { controls.autoRotate = !controls.autoRotate; rotBtn.setAttribute('aria-pressed', String(controls.autoRotate)); });

// ---------------------------------------------------------------- ambient music (generated, no files)
let audio = null;
function startAudio() {
  const ctx = new (window.AudioContext || window.webkitAudioContext)();
  const master = ctx.createGain(); master.gain.value = 0; master.connect(ctx.destination);
  master.gain.linearRampToValueAtTime(0.5, ctx.currentTime + 3);
  const delay = ctx.createDelay(2); delay.delayTime.value = .55;
  const fb = ctx.createGain(); fb.gain.value = .45; const wet = ctx.createGain(); wet.gain.value = .4;
  delay.connect(fb); fb.connect(delay); delay.connect(wet); wet.connect(master);
  // drone
  [110, 164.81, 220.5].forEach((f, i) => {
    const o = ctx.createOscillator(), g = ctx.createGain(), lp = ctx.createBiquadFilter();
    o.type = i === 1 ? 'triangle' : 'sine'; o.frequency.value = f; lp.type = 'lowpass'; lp.frequency.value = 600;
    g.gain.value = .05; o.connect(lp); lp.connect(g); g.connect(master); o.start();
    const lfo = ctx.createOscillator(), lg = ctx.createGain(); lfo.frequency.value = .05 + i * .03; lg.gain.value = .025; lfo.connect(lg); lg.connect(g.gain); lfo.start();
  });
  // bells on a pentatonic scale
  const SC = [440, 493.88, 554.37, 659.25, 739.99, 880, 987.77, 1108.73];
  const bell = () => {
    const t = ctx.currentTime, f = SC[(Math.random() * SC.length) | 0];
    [1, 2.76, 5.4].forEach((m, i) => {
      const o = ctx.createOscillator(), g = ctx.createGain();
      o.frequency.value = f * m; g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(.08 / (i + 1), t + .01); g.gain.exponentialRampToValueAtTime(.0001, t + 4 / (i + 1));
      o.connect(g); g.connect(master); g.connect(delay); o.start(t); o.stop(t + 4.2);
    });
    audio.timer = setTimeout(bell, 900 + Math.random() * 2600);
  };
  audio = { ctx, master, timer: 0 };
  bell();
}
const sndBtn = document.getElementById('snd');
sndBtn.addEventListener('click', async () => {
  try {
    if (!audio) startAudio();
    else if (audio.ctx.state === 'running') await audio.ctx.suspend();
    else await audio.ctx.resume();
    sndBtn.setAttribute('aria-pressed', String(audio.ctx.state === 'running'));
  } catch (e) { sndBtn.textContent = 'Âm thanh không khả dụng'; }
});

// ---------------------------------------------------------------- loop
const clock = new THREE.Clock();
function frame() {
  const dt = Math.min(clock.getDelta(), 0.05), t = clock.elapsedTime;
  skyMat.uniforms.time.value = t; waterMat.uniforms.time.value = t; causticUniforms.time.value = t;
  halos.forEach(h => { h.quaternion.copy(camera.quaternion); h.material.uniforms.time.value = t; });

  if (tween) {
    tween.t = Math.min(1, (performance.now() - tween.start) / 2600);
    const e = tween.t < .5 ? 4 * tween.t ** 3 : 1 - (-2 * tween.t + 2) ** 3 / 2;
    camera.position.lerpVectors(tween.p0, tween.p1, e); controls.target.lerpVectors(tween.t0, tween.t1, e);
    if (tween.t >= 1) tween = null;
  }

  // lotus bobbing and slow turning
  if (animated.lotus.length) {
    animated.lotusData.forEach((l, i) => {
      tmpM.compose(tmpP.set(l.x, WATER_Y + 0.05 + Math.sin(t * .8 + l.ph) * .05, l.z), tmpQ.setFromAxisAngle(UP, l.rot + Math.sin(t * .2 + l.ph) * .15), tmpS.set(l.s, l.s, l.s));
      animated.lotus.forEach(im => im.setMatrixAt(i, tmpM));
    });
    animated.lotus.forEach(im => { im.instanceMatrix.needsUpdate = true; });
    animated.skyData.forEach((o, i) => {
      tmpM.compose(tmpP.copy(o.p).setY(o.p.y + Math.sin(t * .3 + o.ph) * 2), tmpQ.setFromAxisAngle(UP, o.a), tmpS.set(o.s, o.s, o.s));
      animated.sky.forEach(im => im.setMatrixAt(i, tmpM));
    });
    animated.sky.forEach(im => { im.instanceMatrix.needsUpdate = true; });
  }

  // flowers drift down around the view target
  const cx = controls.target.x, cz = controls.target.z;
  for (let i = 0; i < FL; i++) {
    const v = flowerV[i], k = i * 3;
    flowerPos[k + 1] -= v.v * dt;
    flowerPos[k] += Math.sin(t * v.w + v.ph) * .6 * dt; flowerPos[k + 2] += Math.cos(t * v.w * .8 + v.ph) * .6 * dt;
    if (flowerPos[k + 1] < -1) { flowerPos[k + 1] = R(70, 95); flowerPos[k] = cx + R(-110, 110); flowerPos[k + 2] = cz + R(-110, 110); }
  }
  flowerGeo.attributes.position.needsUpdate = true;
  for (let i = 0; i < MO; i++) { motePos[i * 3 + 1] += dt * .6; if (motePos[i * 3 + 1] > 32) motePos[i * 3 + 1] = -1; }
  moteGeo.attributes.position.needsUpdate = true;

  birds.forEach(b => {
    const a = b.a0 + t * b.speed;
    b.g.position.set(Math.cos(a) * b.radius, b.h + Math.sin(t * .5 + b.ph) * 1.5, Math.sin(a) * b.radius);
    b.g.rotation.y = -a;   // heading along the circle
    const flap = Math.sin(t * 3.2 + b.ph) * .55;
    b.L.rotation.z = flap; b.R.rotation.z = -flap;
  });

  updateLabels();
  controls.update();
  composer.render();
  requestAnimationFrame(frame);
}

addEventListener('resize', () => {
  camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix();
  renderer.setSize(innerWidth, innerHeight); composer.setSize(innerWidth, innerHeight);
});

// ---------------------------------------------------------------- load
const lbar = document.getElementById('lbar'), ltxt = document.getElementById('ltxt');
function onModel(g) {
  gltf = g;
  buildWorld();
  document.getElementById('load').classList.add('done');
  requestAnimationFrame(frame);
  window.__ready = true; window.__goView = goView;
}
const onModelError = err => { ltxt.textContent = 'Không tải được mô hình: ' + (err.message || err); console.error(err); };
const inlineModel = document.getElementById('model-data');
if (inlineModel) {
  // standalone build: the glTF is embedded in the page, so it opens from file:// too
  new GLTFLoader().parse(inlineModel.textContent, '', onModel, onModelError);
} else {
  new GLTFLoader().load('./models/pureland.json', onModel, e => {
    if (e.total) { const p = e.loaded / e.total * 100; lbar.style.width = p + '%'; ltxt.textContent = `Đang tải mô hình… ${p.toFixed(0)}%`; }
    else ltxt.textContent = `Đang tải mô hình… ${(e.loaded / 1048576).toFixed(1)} MB`;
  }, onModelError);
}
