/* La pista in 3D dietro la sessione: scorrendo, l'auto fa un giro. Disegnata dal codice, senza modelli di altri.
   Senza WebGL la pagina resta com'è; con "riduci movimento" la scena è ferma. */
import * as THREE from './vendor/three.min.js';

const tela = document.getElementById('pista');
const sezione = document.getElementById('sessione');
const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;

let renderer;
try { renderer = new THREE.WebGLRenderer({ canvas: tela, antialias: true }); }
catch { tela.parentElement.remove(); }

if (renderer) avvia();

function avvia() {
  const FONDO = 0x0a0b0e;
  const scena = new THREE.Scene();
  scena.background = new THREE.Color(FONDO);
  scena.fog = new THREE.Fog(FONDO, 40, 190);
  const camera = new THREE.PerspectiveCamera(52, 1, .5, 400);

  const giro = new THREE.CatmullRomCurve3(
    [[0, 0], [70, -8], [118, 30], [96, 80], [52, 66], [30, 104], [58, 148], [10, 172], [-48, 146], [-40, 100], [-86, 74], [-92, 22], [-48, -4]]
      .map(([x, z]) => new THREE.Vector3(x, 0, z)), true, 'catmullrom', .5);
  const su = new THREE.Vector3(0, 1, 0);
  const u1 = u => ((u % 1) + 1) % 1;
  const lato = u => new THREE.Vector3().crossVectors(giro.getTangentAt(u1(u)), su).normalize();
  const punto = (u, scarto = 0, alto = 0) => giro.getPointAt(u1(u)).addScaledVector(lato(u), scarto).setY(alto);

  // Nastro lungo il giro fra due distanze dal centro; "colore" alterna le fasce dei cordoli.
  function nastro(da, a, alto, materiale, colore, pezzi = 700) {
    const pos = [], col = [];
    for (let i = 0; i < pezzi; i++) {
      const u = i / pezzi, v = (i + 1) / pezzi;
      const p = [punto(u, da, alto), punto(u, a, alto), punto(v, a, alto), punto(v, da, alto)];
      for (const k of [0, 1, 2, 0, 2, 3]) { pos.push(p[k].x, p[k].y, p[k].z); if (colore) col.push(...colore(i).toArray()); }
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    if (colore) g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
    const m = new THREE.Mesh(g, materiale);
    m.material.side = THREE.DoubleSide;
    scena.add(m);
    return m;
  }
  const piatto = (color, extra) => new THREE.MeshBasicMaterial({ color, ...extra });
  nastro(-6, 6, 0, piatto(0x1a1d25));
  const bordo = piatto(0xf2f3f5);
  nastro(-5.6, -5.25, .03, bordo);
  nastro(5.25, 5.6, .03, bordo);
  const rosso = new THREE.Color(0xd62f25), bianco = new THREE.Color(0xd9dbe0);
  for (const [da, a] of [[-7.2, -6], [6, 7.2]])
    nastro(da, a, .02, piatto(0xffffff, { vertexColors: true }), i => (i % 4 < 2 ? rosso : bianco));

  const griglia = new THREE.GridHelper(520, 80, 0x20242e, 0x161922);
  griglia.position.set(10, -.3, 80);
  scena.add(griglia);

  function scatola(dove, [x, y, z], misure, materiale) {
    const m = new THREE.Mesh(new THREE.BoxGeometry(...misure), materiale);
    m.position.set(x, y, z);
    dove.add(m);
    return m;
  }
  const orienta = (oggetto, u) => { oggetto.position.copy(punto(u)); oggetto.lookAt(punto(u).add(giro.getTangentAt(u1(u)))); };

  // Portale di partenza con le cinque luci, e traguardo a scacchi sotto.
  const portale = new THREE.Group();
  const ferro = piatto(0x2a2e39);
  scatola(portale, [-8, 4, 0], [.6, 8, .6], ferro);
  scatola(portale, [8, 4, 0], [.6, 8, .6], ferro);
  scatola(portale, [0, 8, 0], [16.6, 1.5, .8], ferro);
  const luci = [-4, -2, 0, 2, 4].map(x => {
    const l = new THREE.Mesh(new THREE.SphereGeometry(.45, 16, 12), piatto(0x3a1a1d));
    l.position.set(x, 8, -.5);
    portale.add(l);
    return l;
  });
  orienta(portale, .05);
  scena.add(portale);
  const traguardo = new THREE.Group();
  for (let i = 0; i < 14; i++) for (let j = 0; j < 3; j++)
    if ((i + j) % 2 === 0) scatola(traguardo, [-5.2 + i * .8, .05, j * .8], [.8, .02, .8], piatto(0xf2f3f5));
  orienta(traguardo, .045);
  scena.add(traguardo);

  // Lampioni bassi lungo il giro: danno il senso di velocità.
  const palo = piatto(0x2a2e39), lume = piatto(0xffd9a0);
  for (let i = 0; i < 46; i++) {
    const p = punto(i / 46, i % 2 ? 10.5 : -10.5);
    scatola(scena, [p.x, 1.6, p.z], [.18, 3.2, .18], palo);
    scatola(scena, [p.x, 3.3, p.z], [.5, .25, .5], lume);
  }

  // L'auto: poche forme semplici e due scie rosse.
  const auto = new THREE.Group();
  const carrozzeria = piatto(0xd62f25), scuro = piatto(0x07080a), fanale = piatto(0xff3b30);
  scatola(auto, [0, .6, 0], [1.5, .45, 3.6], carrozzeria);
  scatola(auto, [0, 1, -.35], [.85, .4, 1.3], scuro);
  scatola(auto, [0, .4, 2.1], [2.7, .12, .55], carrozzeria);
  scatola(auto, [0, 1.25, -1.9], [2.3, .12, .6], carrozzeria);
  for (const x of [-1.25, 1.25]) for (const z of [-1.35, 1.35]) {
    const r = new THREE.Mesh(new THREE.CylinderGeometry(.52, .52, .55, 20), scuro);
    r.rotation.z = Math.PI / 2;
    r.position.set(x, .52, z);
    auto.add(r);
  }
  for (const x of [-.55, .55]) {
    scatola(auto, [x, .65, -1.82], [.28, .16, .06], fanale);
    scatola(auto, [x, .62, -5], [.1, .04, 6], piatto(0xff3b30, { transparent: true, opacity: .35 }));
  }
  scena.add(auto);

  const tinte = [0xf2f3f5, 0xff3b30, 0xff3b30, 0x35c985].map(c => new THREE.Color(c));
  let meta = 0, ora = 0, visibile = false, inCorso = false, momento = 0;

  function misura() {
    const l = tela.clientWidth, h = tela.clientHeight;
    renderer.setPixelRatio(Math.min(devicePixelRatio, l < 700 ? 1.5 : 2));
    renderer.setSize(l, h, false);
    camera.aspect = l / h;
    // Sui computer la pista sta a sinistra del centro, per non finire sotto il riquadro delle impostazioni.
    if (l > 860) camera.setViewOffset(l, h, l * .08, 0, l, h); else camera.setViewOffset(l, h, 0, -h * .12, l, h);
    camera.updateProjectionMatrix();
    disegna();
  }
  function avanzamento() {
    if (calmo) return .015;
    const r = sezione.getBoundingClientRect();
    return Math.min(1, Math.max(0, -r.top / (r.height - innerHeight)));
  }
  function disegna() {
    const u = ora * .99;
    orienta(auto, u + .022);
    const stretto = camera.aspect < 1;
    camera.position.copy(punto(u - .012, 0, stretto ? 15 : 9));
    camera.lookAt(punto(u + .055, 0, 0));
    bordo.color.lerp(tinte[momento], calmo ? 1 : .12);
    // Le luci si accendono una alla volta e si spengono al via.
    const accese = ora < .1 ? Math.min(5, Math.floor(ora / .014) + 1) : 0;
    luci.forEach((l, i) => l.material.color.set(i < accese ? 0xff3b30 : 0x3a1a1d));
    renderer.render(scena, camera);
  }
  function passo() {
    meta = avanzamento();
    momento = Number(document.getElementById('cruscotto').dataset.momento);
    ora += (meta - ora) * .09;
    const fermo = Math.abs(meta - ora) < .0004 && bordo.color.getHex() === tinte[momento].getHex();
    if (fermo) ora = meta;
    disegna();
    inCorso = visibile && !fermo;
    if (inCorso) requestAnimationFrame(passo);
  }
  const sveglia = () => { if (visibile && !inCorso && !calmo) { inCorso = true; requestAnimationFrame(passo); } };

  new ResizeObserver(misura).observe(tela);
  new IntersectionObserver(([v]) => { visibile = v.isIntersecting; sveglia(); }).observe(sezione);
  addEventListener('scroll', sveglia, { passive: true });
  ora = avanzamento();
  misura();
  tela.parentElement.classList.add('pronta');
}
