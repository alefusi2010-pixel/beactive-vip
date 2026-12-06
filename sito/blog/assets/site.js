/* Schede offerte su mobile: scorrimento orizzontale, parte dalla 2ª scheda (Full) e mostra i puntini di navigazione. */
(function () {
  'use strict';
  function init(root) {
    [].forEach.call((root || document).querySelectorAll('.offer-grid'), function (g) {
      if (g.__car) return;
      g.__car = true;
      var cards = [].filter.call(g.children, function (c) { return c.classList.contains('offer'); });
      if (cards.length < 2) return;
      var dots = document.createElement('div');
      dots.className = 'offer-dots';
      cards.forEach(function (c, i) {
        var b = document.createElement('button');
        b.type = 'button';
        var n = c.querySelector('.name');
        b.setAttribute('aria-label', 'Mostra ' + (n ? n.textContent : 'offerta ' + (i + 1)));
        b.addEventListener('click', function () { vai(i, true); });
        dots.appendChild(b);
      });
      g.parentNode.insertBefore(dots, g.nextSibling);
      function scorre() { return getComputedStyle(g).display === 'flex'; }
      function vai(i, morbido) {
        var c = cards[i];
        g.scrollTo({ left: c.offsetLeft - (g.clientWidth - c.offsetWidth) / 2, behavior: morbido ? 'smooth' : 'auto' });
      }
      function aggiorna() {
        var centro = g.scrollLeft + g.clientWidth / 2, migliore = 0, dist = 1e9;
        cards.forEach(function (c, i) {
          var d = Math.abs(c.offsetLeft + c.offsetWidth / 2 - centro);
          if (d < dist) { dist = d; migliore = i; }
        });
        [].forEach.call(dots.children, function (b, i) { b.setAttribute('aria-current', i === migliore ? 'true' : 'false'); });
      }
      g.addEventListener('scroll', function () { window.requestAnimationFrame(aggiorna); }, { passive: true });
      if (scorre()) vai(1, false);
      aggiorna();
    });
  }
  window.SiteJS = { init: init };
  if (document.readyState !== 'loading') init(document); else document.addEventListener('DOMContentLoaded', function () { init(document); });
})();
