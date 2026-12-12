// SHOP DI PROVA: passaggi dell'ordine in alto, etichetta "Shop di prova", pallini delle offerte su telefono.
// Solo aggiunte all'aspetto: non cambia campi, pulsanti o invii del modulo.
(function () {
    function vis(id) {
        var e = document.getElementById(id);
        return !!(e && (e.offsetWidth || e.offsetHeight || e.getClientRects().length));
    }
    function trova(suffisso) { // pannelli asp: hanno l'id ContentPlaceHolder1_Nome
        return vis(suffisso) || vis('ContentPlaceHolder1_' + suffisso);
    }
    var nomi = ['Offerta', 'Copertura', 'Dati', 'Pagamento', 'Conferma'];

    function passoAttuale() {
        if (trova('PanelOfferte') || trova('PanelOfferteSpecial')) return 0;
        if (trova('PanelVerificaCoperturaNew') || trova('PanelVerificaCopertura') || vis('divDettagliCopertura')) return 1;
        if (vis('divPanelRiepilogo') || vis('divPanelMigrazione')) return 4;
        if (vis('divPanelPagamenti')) return 3;
        if (vis('divPanelInserimentoDati') || vis('divPanelSSO')) return 2;
        return -1;
    }

    function pronto() {
        if (!document.body.classList.contains('tema-vip')) return;
        var head = document.querySelector('.vip-header .vip-wrap');
        if (head && !head.querySelector('.sp-badge')) {
            var b = document.createElement('span');
            b.className = 'sp-badge';
            b.textContent = 'Shop di prova';
            var sec = head.querySelector('.vip-secure');
            head.insertBefore(b, sec || null);
        }

        // passaggi: solo nella pagina dell'ordine (c'è la fascia vip-intro)
        var intro = document.querySelector('.vip-intro');
        if (intro && !document.querySelector('.sp-passi')) {
            var nav = document.createElement('nav');
            nav.className = 'sp-passi';
            nav.setAttribute('aria-label', 'Passaggi dell\'ordine');
            var ol = document.createElement('ol');
            nomi.forEach(function (n) { var li = document.createElement('li'); var s = document.createElement('span'); s.textContent = n; li.appendChild(s); ol.appendChild(li); });
            nav.appendChild(ol);
            intro.parentNode.insertBefore(nav, intro.nextSibling);
            var ultimo = -2;
            var aggiorna = function () {
                var p = passoAttuale();
                if (p === ultimo) return;
                ultimo = p;
                nav.style.display = p < 0 ? 'none' : '';
                Array.prototype.forEach.call(ol.children, function (li, i) {
                    li.className = i < p ? 'fatto' : (i === p ? 'attuale' : '');
                    if (i === p) li.setAttribute('aria-current', 'step'); else li.removeAttribute('aria-current');
                });
            };
            aggiorna();
            setInterval(aggiorna, 500); // i pannelli cambiano anche senza ricaricare (ShowDatiInserimento ecc.)
        }

        // offerte su telefono: un pallino per ogni offerta davvero presente (prima erano sempre 5) e invito a scorrere
        var car = document.getElementById('carouselExampleIndicators');
        if (car) {
            var items = car.querySelectorAll('.carousel-item');
            var ind = car.querySelector('.carousel-indicators');
            if (ind && items.length) {
                ind.innerHTML = '';
                Array.prototype.forEach.call(items, function (it, i) {
                    var li = document.createElement('li');
                    li.setAttribute('data-target', '#carouselExampleIndicators');
                    li.setAttribute('data-slide-to', String(i));
                    li.setAttribute('aria-label', 'Offerta ' + (i + 1));
                    if (it.classList.contains('active')) li.className = 'active';
                    li.textContent = String(i + 1);
                    ind.appendChild(li);
                });
            }
            if (items.length > 1 && !document.querySelector('.sp-scorri')) {
                var p = document.createElement('p');
                p.className = 'sp-scorri';
                p.textContent = 'Scorri per vedere tutte le ' + items.length + ' offerte';
                car.parentNode.insertBefore(p, car);
            }
        }
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', pronto); else pronto();
})();
