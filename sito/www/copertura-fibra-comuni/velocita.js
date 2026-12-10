/* Schede velocita' delle pagine comuni: contatori e barre partono quando la scheda e' visibile (come sulla pagina Flexy) */
(function () {
  var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  function fmt(n) { return String(n).replace(/\B(?=(\d{3})+(?!\d))/g, '.'); }
  function animateCount(el, target, duration) {
    var start = null;
    function step(ts) {
      if (!start) start = ts;
      var p = Math.min((ts - start) / duration, 1), e = 1 - Math.pow(1 - p, 3);
      el.textContent = fmt(Math.round(target * e));
      if (p < 1) requestAnimationFrame(step);
    }
    requestAnimationFrame(step);
  }
  function run(card) {
    [].forEach.call(card.querySelectorAll('[data-bar]'), function (b) { b.classList.add('is-visible'); });
    [].forEach.call(card.querySelectorAll('.speed-count'), function (c) {
      var t = parseInt(c.getAttribute('data-target'), 10) || 0;
      if (reduceMotion) c.textContent = fmt(t); else animateCount(c, t, 1200);
    });
  }
  var cards = document.querySelectorAll('.speed-card');
  if (!cards.length) return;
  if (reduceMotion || !('IntersectionObserver' in window)) { [].forEach.call(cards, run); return; }
  var io = new IntersectionObserver(function (entries) {
    entries.forEach(function (e) { if (e.isIntersecting) { run(e.target); io.unobserve(e.target); } });
  }, { threshold: .4 });
  [].forEach.call(cards, function (c) { io.observe(c); });
})();
