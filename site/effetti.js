'use strict';
/* Animazioni con GSAP e Lenis. Senza di loro, o con "riduci movimento", la pagina resta completa e ferma. */
if (window.gsap && window.Lenis && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
  gsap.registerPlugin(ScrollTrigger, SplitText);

  const lenis = new Lenis({ anchors: { offset: -70 } });
  lenis.on('scroll', ScrollTrigger.update);
  gsap.ticker.add(t => lenis.raf(t * 1000));
  gsap.ticker.lagSmoothing(0);

  document.fonts.ready.then(() => {
    const titolo = new SplitText('h1', { type: 'words,lines', mask: 'lines' });
    gsap.from(titolo.words, { yPercent: 110, duration: .8, ease: 'power4.out', stagger: .06 });
    gsap.from('.apertura > :is(.sotto, .azioni, .nota)', { y: 24, autoAlpha: 0, duration: .7, delay: .45, stagger: .1 });

    for (const h of document.querySelectorAll('main h2')) {
      const righe = new SplitText(h, { type: 'lines', mask: 'lines' });
      gsap.from(righe.lines, { yPercent: 105, duration: .9, ease: 'power4.out', stagger: .1, scrollTrigger: { trigger: h, start: 'top 85%' } });
    }

    ScrollTrigger.refresh();
  });

  // La finestra dell'app arriva inclinata e si raddrizza scorrendo.
  gsap.fromTo('.finestra', { rotateX: 16, scale: .94, transformPerspective: 1600, transformOrigin: '50% 0' },
    { rotateX: 0, scale: 1, ease: 'none', scrollTrigger: { start: 0, end: 420, scrub: .4 } });

  // La foto finale scorre più lenta della pagina.
  gsap.fromTo('.finale img', { scale: 1.2 }, { scale: 1, ease: 'none', scrollTrigger: { trigger: '.finale', start: 'top bottom', end: 'bottom bottom', scrub: true } });

  gsap.from('.limiti li', { x: -40, autoAlpha: 0, duration: .6, stagger: .09, scrollTrigger: { trigger: '.limiti ul', start: 'top 80%' } });
}
