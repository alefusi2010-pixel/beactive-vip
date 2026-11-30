// Menu mobile e sottomenu accessibili. Nessuna libreria.
(function () {
  var burger = document.querySelector('.burger');
  var nav = document.getElementById('nav');
  if (burger && nav) {
    burger.addEventListener('click', function () {
      var open = nav.classList.toggle('is-open');
      burger.setAttribute('aria-expanded', String(open));
      document.body.classList.toggle('no-scroll', open);
    });
  }
  document.querySelectorAll('.nav__toggle').forEach(function (btn) {
    btn.addEventListener('click', function (e) {
      e.stopPropagation();
      var item = btn.parentElement;
      var open = item.classList.toggle('is-open');
      btn.setAttribute('aria-expanded', String(open));
    });
  });
  document.addEventListener('click', function () {
    document.querySelectorAll('.nav__item--has-sub.is-open').forEach(function (i) {
      i.classList.remove('is-open');
      i.querySelector('.nav__toggle').setAttribute('aria-expanded', 'false');
    });
  });
  // Evento GA4 (via GTM) quando qualcuno usa la verifica copertura.
  window.dataLayer = window.dataLayer || [];
  document.querySelectorAll('.coverage__form').forEach(function (f) {
    f.addEventListener('submit', function () {
      window.dataLayer.push({ event: 'verifica_copertura', comune: (f.comune && f.comune.value) || '' });
    });
  });
})();
