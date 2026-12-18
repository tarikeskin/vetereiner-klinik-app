(() => {
    const ac = document.querySelector('#pati-asistan-ac');
    const panel = document.querySelector('#pati-asistan');
    const sohbet = panel.querySelector('#asistan-sohbet');
    const soruFormu = panel.querySelector('#asistan-soru-formu');
    const soruAlani = panel.querySelector('#asistan-soru');
    const gonder = soruFormu.querySelector('button[type="submit"]');
    const mesajlar = panel.querySelector('#asistan-mesajlar');
    const sohbetDurumu = panel.querySelector('#asistan-sohbet-durum');
    const sohbetRandevusu = panel.querySelector('#asistan-sohbet-randevu');
    const randevuSablonu = panel.querySelector('#asistan-sohbet-randevu-sablonu');
    const hizliIslemler = panel.querySelector('#asistan-hizli');
    const modlar = panel.querySelectorAll('[data-asistan-mod]');
    let hayvanSecimleri = null;

    ac.hidden = false;
    ac.addEventListener('click', () => {
        panel.showModal();
        if (!sohbet.hidden) soruAlani.focus();
    });
    panel.querySelector('.pati-asistan-kapat').addEventListener('click', () => panel.close());

    const asiFormu = panel.querySelector('#asistan-asi-formu');
    const alanlar = panel.querySelector('#asistan-hizli-alanlar');
    const hayvan = panel.querySelector('#asistan-hayvan');
    const randevuFormu = panel.querySelector('#asistan-randevu-formu');
    const saatler = panel.querySelector('#asistan-saatler');
    const slot = panel.querySelector('#asistan-slot');
    const durum = panel.querySelector('#asistan-durum');
    const sonuc = panel.querySelector('#asistan-sonuc');
    const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeZone: 'UTC' });

    async function jsonIstek(adres, ayarlar) {
        const yanit = await fetch(adres, { ...ayarlar, headers: { Accept: 'application/json' } });
        if (yanit.redirected) throw new Error('Devam etmek için üye oturumunu yeniden aç.');
        const json = yanit.headers.get('Content-Type')?.includes('application/json');
        const veri = json ? await yanit.json() : null;
        if (!yanit.ok || veri == null)
            throw new Error(veri?.hata ?? 'İşlem tamamlanamadı. Seçimini kontrol edip tekrar dene.');
        return { veri, yanit };
    }

    function hataMesaji(hata) {
        return hata instanceof TypeError ? 'Bağlantıyı kontrol edip tekrar dene.' : hata.message;
    }

    function mesajiEkle(metin, kullanici = false) {
        const mesaj = document.createElement('p');
        mesaj.className = kullanici ? 'pati-asistan-mesaj pati-asistan-mesaj--kullanici' : 'pati-asistan-mesaj';
        const gonderen = document.createElement('span');
        gonderen.className = 'visually-hidden';
        gonderen.textContent = kullanici ? 'Sen. ' : 'Pati Asistanı. ';
        mesaj.append(gonderen, metin);
        mesajlar.append(mesaj);
    }

    function tarihYaz(tarihMetni) {
        return tarihBicimi.format(new Date(tarihMetni + 'T00:00:00Z'));
    }

    function hayvanEtiketi(evcilHayvan) {
        return `${evcilHayvan.ad} · ${evcilHayvan.tur} · ${evcilHayvan.irk} · ${tarihYaz(evcilHayvan.dogumTarihi)}`;
    }

    function saatleriDoldur(secim, hekimler) {
        secim.replaceChildren(new Option('Veteriner ve saat seç', ''));
        for (const hekim of hekimler) {
            for (const saat of hekim.saatler) {
                secim.add(new Option(`${saat} · ${hekim.ad}`, `${hekim.veterinerId}|${saat}`));
            }
        }
    }

    function randevuBaglantisi(adres) {
        const baglanti = document.createElement('a');
        baglanti.href = adres;
        baglanti.textContent = 'Randevuyu aç';
        baglanti.className = 'card-action card-action--primary';
        return baglanti;
    }

    function sohbetRandevusunuGoster(randevu) {
        const form = randevuSablonu.content.querySelector('form').cloneNode(true);
        const formAlanlari = form.querySelector('fieldset');
        const hayvanSecimi = form.elements.namedItem('evcilHayvanId');
        form.elements.namedItem('hizmetId').value = randevu.hizmetId;
        form.elements.namedItem('tarih').value = randevu.tarih;
        form.querySelector('[data-randevu-ozeti]').textContent = `${randevu.hizmetAdi} · ${tarihYaz(randevu.tarih)}`;

        hayvanSecimi.add(new Option('Evcil hayvan seç', ''));
        for (const evcilHayvan of randevu.hayvanlar)
            hayvanSecimi.add(new Option(hayvanEtiketi(evcilHayvan), evcilHayvan.id));
        if (randevu.evcilHayvanId) hayvanSecimi.value = randevu.evcilHayvanId;
        saatleriDoldur(form.elements.namedItem('slot'), randevu.veterinerler);

        form.addEventListener('submit', async olay => {
            olay.preventDefault();
            if (formAlanlari.disabled || gonder.disabled) return;
            const formVerisi = new FormData(form);
            formAlanlari.disabled = true;
            gonder.disabled = true;
            for (const dugme of modlar) dugme.disabled = true;
            sohbetDurumu.textContent = 'Randevu talebi gönderiliyor…';
            try {
                const { yanit } = await jsonIstek(form.action, { method: 'POST', body: formVerisi });
                form.remove();
                mesajiEkle('Talebin Bekliyor durumunda kaydedildi.');
                mesajlar.append(randevuBaglantisi(yanit.headers.get('Location')));
            } catch (hata) {
                mesajiEkle(hataMesaji(hata));
            } finally {
                sohbetDurumu.textContent = '';
                formAlanlari.disabled = false;
                gonder.disabled = false;
                for (const dugme of modlar) dugme.disabled = false;
                mesajlar.scrollTop = mesajlar.scrollHeight;
            }
        });
        sohbetRandevusu.replaceChildren(form);
    }

    async function sor(soru, hayvanSecimi = null) {
        if (gonder.disabled || !soru.trim()) return;
        const formVerisi = new FormData(soruFormu);
        formVerisi.set('soru', soru);
        if (hayvanSecimi) formVerisi.set('evcilHayvanId', hayvanSecimi.id);

        hayvanSecimleri?.remove();
        hayvanSecimleri = null;
        sohbetRandevusu.replaceChildren();
        mesajiEkle(hayvanSecimi ? hayvanSecimi.ad : soru, true);
        if (!hayvanSecimi) soruAlani.value = '';
        gonder.disabled = true;
        sohbetDurumu.textContent = 'Yanıt hazırlanıyor…';
        mesajlar.scrollTop = mesajlar.scrollHeight;
        try {
            const { veri } = await jsonIstek(soruFormu.action, { method: 'POST', body: formVerisi });
            mesajiEkle(veri.metin);
            if (veri.kaynak) {
                const kaynakBaglantisi = document.createElement('a');
                kaynakBaglantisi.href = veri.kaynak.url;
                kaynakBaglantisi.target = '_blank';
                kaynakBaglantisi.rel = 'noopener noreferrer';
                kaynakBaglantisi.className = 'pati-asistan-saglik';
                kaynakBaglantisi.textContent = `Kaynak · ${veri.kaynak.baslik}`;
                mesajlar.append(kaynakBaglantisi);
            }
            if (veri.randevu) sohbetRandevusunuGoster(veri.randevu);
            if (veri.randevuDetayi) mesajlar.append(randevuBaglantisi(veri.randevuDetayi));
            if (veri.saglikKayitlari) {
                const baglanti = document.createElement('a');
                baglanti.href = veri.saglikKayitlari;
                baglanti.className = 'pati-asistan-saglik';
                baglanti.textContent = 'Sağlık kayıtlarını aç ↗';
                mesajlar.append(baglanti);
            }
            if (veri.secenekler?.length) {
                hayvanSecimleri = document.createElement('div');
                hayvanSecimleri.className = 'pati-asistan-hayvan-secimleri';
                for (const evcilHayvan of veri.secenekler) {
                    const secenek = document.createElement('button');
                    secenek.type = 'button';
                    secenek.className = 'card-action';
                    secenek.textContent = hayvanEtiketi(evcilHayvan);
                    secenek.addEventListener('click', () => sor(soru, evcilHayvan));
                    hayvanSecimleri.append(secenek);
                }
                mesajlar.append(hayvanSecimleri);
            }
        } catch (hata) {
            mesajiEkle(hataMesaji(hata));
            if (!soruAlani.value) soruAlani.value = soru;
        } finally {
            sohbetDurumu.textContent = '';
            gonder.disabled = false;
            mesajlar.scrollTop = mesajlar.scrollHeight;
        }
    }

    soruFormu.addEventListener('submit', olay => {
        olay.preventDefault();
        sor(soruAlani.value.trim());
    });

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
        for (const dugme of modlar) dugme.disabled = true;
        durumYaz('Bilgiler alınıyor…');
        try {
            const { veri, yanit } = await jsonIstek(adres, ayarlar);
            durumYaz();
            goster(veri, yanit);
        } catch (hata) {
            durumYaz(hataMesaji(hata), true);
        } finally {
            alanlar.disabled = false;
            for (const dugme of modlar) dugme.disabled = false;
        }
    }

    for (const dugme of modlar) {
        dugme.addEventListener('click', () => {
            for (const secenek of modlar) secenek.setAttribute('aria-pressed', String(secenek === dugme));
            const mod = dugme.dataset.asistanMod;
            sohbet.hidden = mod !== 'sohbet';
            if (hizliIslemler) {
                hizliIslemler.hidden = !sohbet.hidden;
                asiFormu.hidden = mod !== 'asi';
                if (randevuFormu) randevuFormu.hidden = mod !== 'randevu';
                secimiTemizle();
            }
            if (!sohbet.hidden) soruAlani.focus();
        });
    }
    if (!asiFormu) return;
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
            satir.textContent = `${kayit.ad} · ${tarihYaz(tarihAl(kayit))}`;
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
            saatleriDoldur(slot, hekimler);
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
            sonuc.append(randevuBaglantisi(yanit.headers.get('Location')));
        });
    });
})();
