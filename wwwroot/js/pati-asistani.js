(() => {
    const ac = document.querySelector('#pati-asistan-ac');
    const panel = document.querySelector('#pati-asistan');
    ac.hidden = false;
    ac.addEventListener('click', () => panel.showModal());
    panel.querySelector('.pati-asistan-kapat').addEventListener('click', () => panel.close());

    const asiFormu = panel.querySelector('#asistan-asi-formu');
    if (!asiFormu) return;

    const alanlar = panel.querySelector('fieldset');
    const hayvan = panel.querySelector('#asistan-hayvan');
    const randevuFormu = panel.querySelector('#asistan-randevu-formu');
    const saatler = panel.querySelector('#asistan-saatler');
    const slot = panel.querySelector('#asistan-slot');
    const durum = panel.querySelector('#asistan-durum');
    const sonuc = panel.querySelector('#asistan-sonuc');
    const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeZone: 'UTC' });

    function durumYaz(mesaj = '', hata = false) {
        durum.textContent = mesaj;
        durum.toggleAttribute('data-hata', hata);
    }

    function secimiTemizle() {
        if (slot) {
            slot.replaceChildren();
            slot.disabled = true;
            saatler.hidden = true;
        }
        sonuc.replaceChildren();
        durumYaz();
    }

    async function istek(adres, ayarlar, goster) {
        alanlar.disabled = true;
        durumYaz('Bilgiler alınıyor…');
        try {
            const yanit = await fetch(adres, { ...ayarlar, headers: { Accept: 'application/json' } });
            const json = yanit.headers.get('Content-Type')?.includes('application/json');
            const veri = json ? await yanit.json() : null;
            if (yanit.redirected) throw new Error('Devam etmek için üye oturumunu yeniden aç.');
            if (!yanit.ok || veri == null) throw new Error(veri?.hata ?? 'İşlem tamamlanamadı. Seçimini kontrol edip tekrar dene.');
            durumYaz();
            goster(veri, yanit);
        } catch (hata) {
            durumYaz(hata instanceof TypeError ? 'Bağlantıyı kontrol edip tekrar dene.' : hata.message, true);
        } finally {
            alanlar.disabled = false;
        }
    }

    const modlar = panel.querySelectorAll('[data-asistan-mod]');
    for (const dugme of modlar) {
        dugme.addEventListener('click', () => {
            for (const secenek of modlar) secenek.setAttribute('aria-pressed', String(secenek === dugme));
            asiFormu.hidden = dugme.dataset.asistanMod !== 'asi';
            if (randevuFormu) randevuFormu.hidden = !asiFormu.hidden;
            secimiTemizle();
        });
    }
    hayvan.addEventListener('change', secimiTemizle);

    function asiListesi(baslik, kayitlar, tarihAl, bosMesaj) {
        const etiket = document.createElement('h3');
        etiket.textContent = baslik;
        sonuc.append(etiket);
        if (kayitlar.length === 0) {
            const bos = document.createElement('p');
            bos.textContent = bosMesaj;
            sonuc.append(bos);
            return;
        }
        const liste = document.createElement('ul');
        for (const kayit of kayitlar) {
            const satir = document.createElement('li');
            satir.textContent = `${kayit.ad} · ${tarihBicimi.format(new Date(tarihAl(kayit) + 'T00:00:00Z'))}`;
            liste.append(satir);
        }
        sonuc.append(liste);
    }

    asiFormu.addEventListener('submit', olay => {
        olay.preventDefault();
        secimiTemizle();
        istek(`${asiFormu.action}?${new URLSearchParams({ evcilHayvanId: hayvan.value })}`, {}, veri => {
            asiListesi('Sonraki dozlar', veri.sonrakiDozlar, kayit => kayit.tarih, 'Planlanmış sonraki doz yok.');
            asiListesi('Aşı geçmişi', veri.gecmis, kayit => kayit.uygulamaTarihi, 'Henüz aşı kaydı yok.');
        });
    });

    if (!randevuFormu) return;
    const hizmet = randevuFormu.elements.namedItem('hizmetId');
    const tarih = randevuFormu.elements.namedItem('tarih');
    hizmet.addEventListener('change', secimiTemizle);
    tarih.addEventListener('input', secimiTemizle);

    panel.querySelector('#asistan-saat-ara').addEventListener('click', () => {
        if (!tarih.reportValidity()) return;
        secimiTemizle();
        const filtreler = new URLSearchParams({ evcilHayvanId: hayvan.value, hizmetId: hizmet.value, tarih: tarih.value });
        istek(`${randevuFormu.dataset.saatlerUrl}?${filtreler}`, {}, hekimler => {
            if (hekimler.length === 0) {
                durumYaz('Bu tarihte uygun saat bulunamadı. Başka bir tarih seçebilirsin.');
                return;
            }
            slot.add(new Option('Veteriner ve saat seç', ''));
            for (const hekim of hekimler) {
                for (const saat of hekim.saatler) {
                    slot.add(new Option(`${saat} · ${hekim.ad}`, `${hekim.veterinerId}|${saat}`));
                }
            }
            saatler.hidden = false;
            slot.disabled = false;
        });
    });

    randevuFormu.addEventListener('submit', olay => {
        olay.preventDefault();
        if (slot.disabled || !slot.value) return;
        const formVerisi = new FormData(randevuFormu);
        formVerisi.set('evcilHayvanId', hayvan.value);
        istek(randevuFormu.action, { method: 'POST', body: formVerisi }, (_, yanit) => {
            secimiTemizle();
            durumYaz('Talebin onaya gönderildi.');
            const baglanti = document.createElement('a');
            baglanti.href = yanit.headers.get('Location');
            baglanti.textContent = 'Randevuyu aç';
            baglanti.className = 'card-action card-action--primary';
            sonuc.append(baglanti);
        });
    });
})();
