const form = document.querySelector("#plan-form");
if (form) {
    const service = form.elements.service;
    const date = form.elements.date;
    const status = document.querySelector("#saved");
    const removeButton = document.querySelector("#remove-plan");
    const key = "pati-ziyaret-plani";
    const today = new Date();
    date.min = [today.getFullYear(), String(today.getMonth() + 1).padStart(2, "0"), String(today.getDate()).padStart(2, "0")].join("-");
    function updateEstimate() {
        const option = service.selectedOptions[0];
        document.querySelector("#estimate").textContent = option.dataset.duration + " dakika · Örnek ücret " + option.dataset.price + " ₺";
    }
    function showPlan(plan) {
        const option = Array.from(service.options).find(item => item.value === plan.service);
        if (!option || !/^\d{4}-\d{2}-\d{2}$/.test(plan.date)) return;
        status.textContent = "Kayıtlı planın · " + option.text + " · " + plan.date.split("-").reverse().join(".");
        removeButton.hidden = false;
        service.value = plan.service;
        date.value = plan.date;
    }
    try {
        const saved = JSON.parse(localStorage.getItem(key));
        if (saved) showPlan(saved);
    } catch { status.textContent = "Kayıtlı plana erişilemedi."; }
    const requested = new URLSearchParams(location.search).get("hizmet");
    if (Array.from(service.options).some(option => option.value === requested)) service.value = requested;
    service.addEventListener("change", updateEstimate);
    updateEstimate();
    form.hidden = false;
    form.addEventListener("submit", event => {
        event.preventDefault();
        const plan = {service: service.value, date: date.value};
        try {
            localStorage.setItem(key, JSON.stringify(plan));
            showPlan(plan);
        } catch { status.textContent = "Tarayıcı planı kaydedemedi."; }
    });
    removeButton.addEventListener("click", () => {
        try {
            localStorage.removeItem(key);
            date.value = "";
            removeButton.hidden = true;
            status.textContent = "Plan kaldırıldı.";
            date.focus();
        } catch { status.textContent = "Plan kaldırılamadı."; }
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
