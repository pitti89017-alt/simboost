'use strict';
const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;

/* La sessione: scorrendo, le impostazioni cambiano e poi tornano com'erano. */
const cruscotto = document.getElementById('cruscotto');
const stati = ['Gioco rilevato. Nessuna modifica.', 'PC preparato.', 'In pista. Nessuna notifica.', 'Gioco chiuso. Tutto com\'era.'];
const momenti = [...document.querySelectorAll('.momenti li')];
const quadri = [...document.querySelectorAll('.schermo > *')];
function mostra(n) {
  cruscotto.dataset.momento = n;
  document.getElementById('stato').textContent = stati[n];
  momenti.forEach((m, i) => m.classList.toggle('attivo', i === n));
  quadri.forEach((q, i) => {
    q.classList.toggle('su', i === n);
    if (q.tagName !== 'VIDEO' || calmo) return;
    if (i === n) q.play().catch(() => {}); else q.pause();
  });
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
