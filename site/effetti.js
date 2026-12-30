'use strict';
/* Animazioni con GSAP e Lenis. Senza di loro, o con "riduci movimento", la pagina resta completa e ferma. */
if (window.gsap && window.Lenis && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
  gsap.registerPlugin(ScrollTrigger, SplitText);

  const lenis = new Lenis({ anchors: { offset: -70 } });
  lenis.on('scroll', ScrollTrigger.update);
  gsap.ticker.add(t => lenis.raf(t * 1000));
  gsap.ticker.lagSmoothing(0);

  document.fonts.ready.then(() => {
    const titolo = new SplitText('h1', { type: 'chars,words', mask: 'words' });
    gsap.from(titolo.chars, { yPercent: 110, duration: .8, ease: 'power4.out', stagger: .025 });
    gsap.from('.apertura-testo > :not(h1)', { y: 24, autoAlpha: 0, duration: .7, delay: .45, stagger: .1 });

    for (const h of document.querySelectorAll('main h2:not(.frase)')) {
      const righe = new SplitText(h, { type: 'lines', mask: 'lines' });
      gsap.from(righe.lines, { yPercent: 105, duration: .9, ease: 'power4.out', stagger: .1, scrollTrigger: { trigger: h, start: 'top 85%' } });
    }

    // La frase si accende parola per parola. Valori misurati sul riferimento: da 0,14 a 1, dal 95% al 38% dello schermo.
    const frase = new SplitText('.frase', { type: 'words' });
    gsap.fromTo(frase.words, { opacity: .14 }, { opacity: 1, ease: 'none', duration: 3, stagger: 1,
      scrollTrigger: { trigger: '.frase', start: 'top 95%', end: 'bottom 38%', scrub: true } });
    ScrollTrigger.refresh();
  });

  // La foto si assesta all'arrivo e, scorrendo, si avvicina mentre il testo si allontana.
  gsap.from('.sfondo', { scale: 1.15, duration: 2.4, ease: 'power2.out' });
  const fuori = { trigger: '.apertura', start: 'top top', end: 'bottom top', scrub: true };
  gsap.fromTo('.sfondo', { yPercent: 0 }, { yPercent: 18, ease: 'none', scrollTrigger: fuori });
  gsap.to('.apertura-testo', { y: -90, autoAlpha: .15, ease: 'none', scrollTrigger: fuori });

  // La schermata si raddrizza mentre arriva.
  gsap.from('#vista img', { rotateX: 14, scale: .94, transformPerspective: 1400, transformOrigin: '50% 100%', ease: 'none',
    scrollTrigger: { trigger: '#vista', start: 'top bottom', end: 'top 65%', scrub: .4 } });

  // Le foto a tutta larghezza scorrono più lente della pagina.
  for (const foto of document.querySelectorAll('.fascia img'))
    gsap.fromTo(foto, { yPercent: -8 }, { yPercent: 8, ease: 'none', scrollTrigger: { trigger: foto.parentElement, start: 'top bottom', end: 'bottom top', scrub: true } });

  gsap.from('.limiti li', { x: -40, autoAlpha: 0, duration: .6, stagger: .09, scrollTrigger: { trigger: '.limiti ul', start: 'top 80%' } });
}
