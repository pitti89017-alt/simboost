'use strict';
const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;

/* La partenza: cinque luci, una alla volta, poi si spengono e la strada corre. */
const luciPonte = [...document.querySelectorAll('#semafori i')];
if (calmo) luciPonte.forEach(l => l.classList.add('acceso'));
else {
  luciPonte.forEach((l, i) => setTimeout(() => l.classList.add('acceso'), 500 + i * 650));
  setTimeout(() => luciPonte.forEach(l => l.classList.remove('acceso')), 500 + 5 * 650 + 500);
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
