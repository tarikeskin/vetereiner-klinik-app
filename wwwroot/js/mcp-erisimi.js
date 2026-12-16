const baglantiBolumu = document.querySelector("[data-mcp-baglanti]");
const kopyalamaDurumu = document.getElementById("mcp-kopyalama-durum");

for (const dugme of baglantiBolumu.querySelectorAll("[data-mcp-kopyala]")) {
    const alan = document.getElementById(dugme.dataset.mcpKopyala);
    const onek = dugme.dataset.mcpOnek ?? "";
    dugme.hidden = false;

    dugme.addEventListener("click", async () => {
        try {
            await navigator.clipboard.writeText(onek + alan.value);
            kopyalamaDurumu.textContent = onek ? "Authorization değeri kopyalandı." : "Sunucu adresi kopyalandı.";
        } catch {
            alan.focus();
            alan.select();
            kopyalamaDurumu.textContent = onek
                ? "Anahtar seçildi. Kopyalayıp Bearer ve bir boşluktan sonra yapıştır."
                : "Adres seçildi. Seçili metni kopyalayabilirsin.";
        }
    });
}
