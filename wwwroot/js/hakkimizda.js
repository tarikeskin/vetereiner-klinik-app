const hikaye = document.querySelector('[data-klinik-hikaye]');

if (hikaye) {
    const hareketiAzalt = matchMedia('(prefers-reduced-motion: reduce)');

    if ('IntersectionObserver' in window) {
        const gozlemci = new IntersectionObserver((kayitlar) => {
            for (const kayit of kayitlar) {
                if (!kayit.isIntersecting) continue;
                kayit.target.classList.add('yazi-gorunur');
                gozlemci.unobserve(kayit.target);
            }
        }, { threshold: 0.12 });

        hikaye.classList.add('kaydirma-hazir');
        hikaye.querySelectorAll('[data-kaydirma-yazisi]').forEach((yazi) => gozlemci.observe(yazi));
    }

    const patikalar = Array.from(hikaye.querySelectorAll('[data-hayvan-yolu]'), (patika) => ({
        patika,
        hayvan: patika.querySelector('.klinik-hayvan'),
        ters: patika.dataset.hayvanYolu === 'kedi',
        kus: patika.dataset.hayvanYolu === 'kus'
    }));
    let kare = null;

    function hayvanlariKonumlandir() {
        kare = null;
        if (hareketiAzalt.matches) {
            patikalar.forEach(({ hayvan }) => hayvan.removeAttribute('style'));
            return;
        }

        const kenar = 8;
        const ekranYuksekligi = window.innerHeight;
        const kaydirma = window.scrollY;
        const sonKaydirma = document.documentElement.scrollHeight - ekranYuksekligi;
        const konumlar = patikalar.map(({ patika, hayvan, ters, kus }) => {
            const alan = patika.getBoundingClientRect();
            const orta = kaydirma + alan.top + alan.height / 2;
            const baslangic = Math.max(0, orta - ekranYuksekligi * .83);
            const bitis = Math.min(sonKaydirma, orta - ekranYuksekligi * .39);
            const ilerleme = Math.max(0, Math.min(1,
                (kaydirma - baslangic) / Math.max(1, bitis - baslangic)));
            const hayvanGenisligi = hayvan.offsetWidth;
            const mesafe = Math.max(0, alan.width - hayvanGenisligi - kenar * 2);
            const konum = mesafe * (ters ? 1 - ilerleme : ilerleme);
            const adimMesafesi = hayvanGenisligi * (kus ? .34 : .46);
            const dongu = ilerleme * Math.max(2, mesafe / adimMesafesi) * Math.PI * 2;
            const adim = Math.sin(dongu) * Math.min(1, ilerleme * 12, (1 - ilerleme) * 12);
            const sekme = kus ? Math.abs(adim) * 12 : adim ** 2 * 4;
            return { hayvan, konum, adim, sekme };
        });

        for (const { hayvan, konum, adim, sekme } of konumlar) {
            hayvan.style.setProperty('--yol-baslangici', `${kenar}px`);
            hayvan.style.setProperty('--yol-konumu', `${konum.toFixed(1)}px`);
            hayvan.style.setProperty('--adim', `${(adim * 25).toFixed(1)}deg`);
            hayvan.style.setProperty('--ters-adim', `${(-adim * 25).toFixed(1)}deg`);
            hayvan.style.setProperty('--sekme', `${(-sekme).toFixed(1)}px`);
            hayvan.style.setProperty('--kuyruk', `${(13 + adim * 11).toFixed(1)}deg`);
            hayvan.style.setProperty('--kanat', `${(-8 + adim * 13).toFixed(1)}deg`);
        }
    }

    function sonrakiKare() {
        if (kare === null) kare = requestAnimationFrame(hayvanlariKonumlandir);
    }

    window.addEventListener('scroll', sonrakiKare, { passive: true });
    window.addEventListener('resize', sonrakiKare);
    window.addEventListener('load', sonrakiKare);
    hareketiAzalt.addEventListener('change', sonrakiKare);
    sonrakiKare();
}
