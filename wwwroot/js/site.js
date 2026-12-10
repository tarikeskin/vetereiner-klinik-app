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
