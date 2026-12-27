'use strict';
const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;

/* La pista: un rettilineo di notte in prospettiva. Si ferma fuori dallo schermo. */
const tela = document.getElementById('pista');
const c = tela.getContext('2d');
let L = 0, A = 0, strada = 0, velocita = 0, meta = .12, visibile = true, prima = 0, giro = 0;
let seme = 7;
const caso = () => (seme = seme * 16807 % 2147483647) / 2147483647;
const luci = Array.from({ length: 220 }, () => ({ x: caso(), y: caso() ** 3, r: .5 + caso() * 1.6, calda: caso() < .4 }));
const palazzi = Array.from({ length: 48 }, () => ({ w: .012 + caso() * .03, h: .015 + caso() * .075 }));
let palo = 0;

function misura() {
  const d = Math.min(devicePixelRatio || 1, 2);
  L = tela.clientWidth; A = tela.clientHeight;
  tela.width = L * d; tela.height = A * d;
  c.setTransform(d, 0, 0, d, 0, 0);
  disegna();
}

function disegna() {
  const fuga = L > 860 ? L * .7 : L * .5, orizzonte = A * .4;
  const mezza = L > 860 ? L * .42 : L * .75;
  // z va da 0 (orizzonte) a 1 (ai nostri piedi); il quadrato dà la prospettiva.
  const punto = (lato, z) => [fuga + lato * mezza * z * z + (L * .5 - fuga) * z * z * .5, orizzonte + (A - orizzonte) * z * z];
  const poligono = (colore, ...punti) => {
    c.fillStyle = colore; c.beginPath();
    punti.forEach(([x, y], i) => i ? c.lineTo(x, y) : c.moveTo(x, y));
    c.fill();
  };

  const cielo = c.createLinearGradient(0, 0, 0, orizzonte);
  cielo.addColorStop(0, '#0a0b0e'); cielo.addColorStop(1, '#1d1520');
  c.fillStyle = cielo; c.fillRect(0, 0, L, orizzonte + 1);
  c.fillStyle = '#0c0d11'; c.fillRect(0, orizzonte, L, A - orizzonte);
  let px = 0;
  for (const p of palazzi) {
    c.fillStyle = '#100e15'; c.fillRect(px * L, orizzonte - p.h * A, p.w * L, p.h * A);
    px += p.w * .82;
  }
  for (const l of luci) {
    c.fillStyle = l.calda ? 'rgba(255,186,110,.7)' : 'rgba(215,225,255,.35)';
    c.fillRect(l.x * L, orizzonte - 3 - l.y * A * .09, l.r, l.r);
  }
  const bagliore = c.createRadialGradient(fuga, orizzonte, 0, fuga, orizzonte, L * .34);
  bagliore.addColorStop(0, 'rgba(255,86,60,.22)'); bagliore.addColorStop(1, 'rgba(255,86,60,0)');
  c.fillStyle = bagliore; c.fillRect(0, 0, L, orizzonte * 1.5);
  poligono('#15171d', punto(-1, 0), punto(1, 0), punto(1, 1), punto(-1, 1));

  const tratti = 22;
  for (let i = -1; i < tratti; i++) {
    const a = Math.max(0, (i + strada) / tratti), b = Math.min(1, (i + strada + .5) / tratti);
    if (b <= a) continue;
    for (const lato of [-1, 1]) {
      poligono('#c9342b', punto(lato, a), punto(lato * 1.09, a), punto(lato * 1.09, b), punto(lato, b));
      const c2 = Math.min(1, b + .5 / tratti);
      poligono('#d9dbe0', punto(lato, b), punto(lato * 1.09, b), punto(lato * 1.09, c2), punto(lato, c2));
    }
    poligono('rgba(230,232,236,.55)', punto(-.008, a), punto(.008, a), punto(.008, b), punto(-.008, b));
  }
  for (const lato of [-1, 1]) {
    poligono('#262a34', punto(lato * 1.3, 0), punto(lato * 1.3, 1), [punto(lato * 1.3, 1)[0], punto(lato * 1.3, 1)[1] - A * .09]);
    c.strokeStyle = 'rgba(200,206,220,.3)'; c.lineWidth = 1.5; c.beginPath();
    c.moveTo(...punto(lato * 1.3, 0)); c.lineTo(punto(lato * 1.3, 1)[0], punto(lato * 1.3, 1)[1] - A * .09); c.stroke();
    for (let i = 0; i < 7; i++) {
      const z = (i + palo) / 7, [x, y] = punto(lato * 1.45, z), alto = A * .62 * z * z;
      if (alto < 2) continue;
      c.strokeStyle = '#353a46'; c.lineWidth = Math.max(1, 7 * z * z); c.beginPath(); c.moveTo(x, y); c.lineTo(x, y - alto); c.lineTo(x - lato * alto * .16, y - alto); c.stroke();
      const lx = x - lato * alto * .16, ly = y - alto, raggio = 3 + 46 * z * z;
      const alone = c.createRadialGradient(lx, ly, 0, lx, ly, raggio);
      alone.addColorStop(0, 'rgba(255,236,205,.95)'); alone.addColorStop(.18, 'rgba(255,200,140,.4)'); alone.addColorStop(1, 'rgba(255,200,140,0)');
      c.fillStyle = alone; c.fillRect(lx - raggio, ly - raggio, raggio * 2, raggio * 2);
    }
  }
  // Scie dei fari: si allungano con la velocità.
  c.globalCompositeOperation = 'lighter';
  for (const [lato, colore] of [[-.52, '255,59,48'], [-.4, '255,59,48'], [.45, '255,232,200'], [.57, '255,232,200']]) {
    const sfuma = c.createLinearGradient(0, orizzonte, 0, A);
    sfuma.addColorStop(0, `rgba(${colore},0)`); sfuma.addColorStop(1, `rgba(${colore},${.3 + velocita * .7})`);
    poligono(sfuma, punto(lato - .004, 0), punto(lato + .004, 0), punto(lato + .022, 1), punto(lato - .022, 1));
  }
  c.globalCompositeOperation = 'source-over';
}

function muovi(ora) {
  giro = 0;
  if (!visibile || document.hidden) return;
  const dt = Math.min((ora - prima) / 1000 || 0, .05); prima = ora;
  velocita += (meta - velocita) * dt * 1.4;
  strada = (strada + velocita * dt * 9) % 1;
  palo = (palo + velocita * dt * 1.5) % 1;
  disegna();
  giro = requestAnimationFrame(muovi);
}
const riparti = () => { if (!calmo && !giro && visibile) { prima = performance.now(); giro = requestAnimationFrame(muovi); } };

new IntersectionObserver(([e]) => { visibile = e.isIntersecting; riparti(); }).observe(tela);
addEventListener('resize', misura);
document.addEventListener('visibilitychange', riparti);
misura(); riparti();

/* La partenza: cinque luci, una alla volta, poi si spengono e la strada corre. */
const luciPonte = [...document.querySelectorAll('#semafori i')];
if (calmo) luciPonte.forEach(l => l.classList.add('acceso'));
else {
  luciPonte.forEach((l, i) => setTimeout(() => l.classList.add('acceso'), 500 + i * 650));
  setTimeout(() => { luciPonte.forEach(l => l.classList.remove('acceso')); meta = .5; }, 500 + 5 * 650 + 500);
}

/* La sessione: scorrendo, le impostazioni cambiano e poi tornano com'erano. */
const cruscotto = document.getElementById('cruscotto');
const stati = ['Gioco rilevato. Nessuna modifica.', 'PC preparato.', 'In pista. Nessuna notifica.', 'Gioco chiuso. Tutto com\'era.'];
const momenti = [...document.querySelectorAll('.momenti li')];
function mostra(n) {
  cruscotto.dataset.momento = n;
  document.getElementById('stato').textContent = stati[n];
  momenti.forEach((m, i) => m.classList.toggle('attivo', i === n));
  for (const cella of cruscotto.querySelectorAll('td')) {
    const modificato = n === 1 || n === 2;
    const testo = modificato ? cella.dataset.dopo : cella.dataset.prima;
    cella.classList.toggle('modificato', modificato);
    if (cella.textContent === testo) continue;
    cella.textContent = testo;
    cella.classList.remove('cambia'); void cella.offsetWidth; cella.classList.add('cambia');
  }
}
const guarda = new IntersectionObserver(voci => {
  for (const v of voci) if (v.isIntersecting) mostra(Number(v.target.dataset.momento));
}, { rootMargin: innerWidth > 860 ? '-45% 0px -54% 0px' : '-72% 0px -27% 0px' });
momenti.forEach(m => guarda.observe(m));
mostra(0);

/* Le schermate: schede con frecce da tastiera. */
const schede = [...document.querySelectorAll('[role="tab"]')];
const immagine = document.getElementById('schermata');
function scegli(s) {
  for (const t of schede) { t.setAttribute('aria-selected', t === s); }
  immagine.src = `assets/${s.dataset.img}.jpg`;
  immagine.alt = document.getElementById('didascalia').textContent = s.dataset.testo;
  document.getElementById('vista').setAttribute('aria-labelledby', s.id);
  immagine.classList.remove('entra'); void immagine.offsetWidth; immagine.classList.add('entra');
}
schede.forEach((s, i) => {
  s.addEventListener('click', () => scegli(s));
  s.addEventListener('keydown', e => {
    const passo = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (!passo) return;
    const altra = schede[(i + passo + schede.length) % schede.length];
    scegli(altra); altra.focus();
  });
});
