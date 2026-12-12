(() => {
    const form = document.querySelector('#rapor-filtreleri');
    const button = form.querySelector('button');
    const status = document.querySelector('#rapor-durum');
    const error = document.querySelector('#rapor-hata');
    const results = document.querySelector('#rapor-sonucu');
    const receipts = document.querySelector('#rapor-tablo');
    const tableBody = receipts.querySelector('tbody');
    const currency = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });
    const number = new Intl.NumberFormat('tr-TR');

    async function loadReport() {
        if (button.disabled) return;
        const params = new URLSearchParams(new FormData(form));
        error.hidden = true;
        results.hidden = true;
        if (params.get('baslangic') > params.get('bitis')) {
            error.textContent = 'Bitiş tarihi başlangıç tarihiyle aynı gün veya daha sonra olmalı.';
            error.hidden = false;
            status.textContent = '';
            return;
        }

        button.disabled = true;
        status.textContent = 'Rapor yükleniyor…';
        try {
            if (!params.get('hizmetId')) params.delete('hizmetId');
            const response = await fetch(`${form.action}?${params}`, { headers: { Accept: 'application/json' } });
            if (!response.ok) throw new Error('Rapor alınamadı.');
            const report = await response.json();

            document.querySelector('#rapor-toplam').textContent = number.format(report.toplamRandevu);
            document.querySelector('#rapor-tamamlanan').textContent = number.format(report.tamamlananRandevu);
            document.querySelector('#rapor-ciro').textContent = currency.format(report.ciro);

            tableBody.replaceChildren();
            for (const service of report.hizmetler) {
                const row = tableBody.insertRow();
                const name = document.createElement('th');
                name.scope = 'row';
                name.textContent = service.hizmetAdi;
                row.append(name);
                for (const value of [service.toplamRandevu, service.bekleyen, service.onaylanan,
                    service.reddedilen, service.tamamlanan]) {
                    row.insertCell().textContent = number.format(value);
                }
                row.insertCell().textContent = currency.format(service.ciro);
            }

            receipts.hidden = report.hizmetler.length === 0;
            status.textContent = receipts.hidden ? 'Bu filtrelerle eşleşen randevu bulunamadı.' : '';
            results.hidden = false;
        } catch {
            status.textContent = '';
            error.textContent = 'Rapor alınamadı. Yönetici oturumunu kontrol edip tekrar dene.';
            error.hidden = false;
        } finally {
            button.disabled = false;
        }
    }

    form.addEventListener('submit', event => {
        event.preventDefault();
        loadReport();
    });
    loadReport();
})();
