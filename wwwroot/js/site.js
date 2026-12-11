let kartAciliyor = false;
document.addEventListener("click", (olay) => {
    if (olay.defaultPrevented || olay.button !== 0 || olay.altKey || olay.ctrlKey || olay.metaKey || olay.shiftKey) return;
    const baglanti = olay.target instanceof Element ? olay.target.closest("a[href]") : null;
    const kart = baglanti?.closest(".card-journey");
    if (!kart || (baglanti.target && baglanti.target !== "_self") || baglanti.hasAttribute("download")) return;
    if (typeof kart.animate !== "function" || matchMedia("(prefers-reduced-motion: reduce)").matches) return;

    const hedef = new URL(baglanti.href);
    if (hedef.origin !== location.origin || (hedef.pathname === location.pathname && hedef.search === location.search)) return;

    olay.preventDefault();
    if (kartAciliyor) return;
    kartAciliyor = true;
    kart.classList.add("card-journey--opening");
    const acilis = kart.animate([
        { translate: "0 0", scale: "1", opacity: 1 },
        { translate: "0 -6px", scale: "1.025", opacity: .84 }
    ], { duration: 150, easing: "cubic-bezier(.2, .7, .25, 1)" });

    const ayrintiyiAc = () => {
        kartAciliyor = false;
        kart.classList.remove("card-journey--opening");
        location.assign(hedef.href);
    };
    acilis.finished.then(ayrintiyiAc, ayrintiyiAc);
});

const parolaButonu = document.querySelector("[data-password-toggle]");
if (parolaButonu) {
    const parola = document.getElementById(parolaButonu.getAttribute("aria-controls"));
    parolaButonu.hidden = false;
    parolaButonu.addEventListener("click", () => {
        const goster = parola.type === "password";
        parola.type = goster ? "text" : "password";
        parolaButonu.textContent = goster ? "Gizle" : "Göster";
        parolaButonu.setAttribute("aria-label", goster ? "Parolayı gizle" : "Parolayı göster");
    });
}

const hareketButonu = document.querySelector("[data-motion-toggle]");
if (hareketButonu) {
    const arkaPlan = document.getElementById(hareketButonu.getAttribute("aria-controls"));
    hareketButonu.hidden = false;
    hareketButonu.addEventListener("click", () => {
        const duraklatildi = arkaPlan.classList.toggle("auth-backdrop--paused");
        const etiket = duraklatildi ? "Arka plan hareketini başlat" : "Arka plan hareketini duraklat";
        hareketButonu.classList.toggle("auth-motion-toggle--paused", duraklatildi);
        hareketButonu.setAttribute("aria-label", etiket);
        hareketButonu.title = etiket;
    });
}

const planHizmeti = document.querySelector("#plan-hizmet");
if (planHizmeti) {
    const tahmin = document.querySelector("#estimate");
    planHizmeti.addEventListener("change", () => {
        const secim = planHizmeti.selectedOptions[0];
        tahmin.textContent = secim.dataset.duration + " dakika · Örnek ücret " + secim.dataset.price;
    });
}

const asiFormu = document.querySelector("[data-asi-formu]");
if (asiFormu) {
    const uygulama = asiFormu.elements.namedItem("Form.UygulamaTarihi");
    const sonrakiDoz = asiFormu.elements.namedItem("Form.SonrakiDozTarihi");

    function dozTarihiniKontrolEt() {
        const gecersiz = sonrakiDoz.valueAsNumber <= uygulama.valueAsNumber;
        sonrakiDoz.setCustomValidity(gecersiz ? "Sonraki doz tarihi, uygulama tarihinden sonra olmalı." : "");
    }

    asiFormu.addEventListener("input", dozTarihiniKontrolEt);
    dozTarihiniKontrolEt();
}
