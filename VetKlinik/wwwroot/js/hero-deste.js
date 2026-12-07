// Ana sayfa hero: üst üste duran, kendiliğinden dönen fotoğraf destesi.
// Öndeki kart sola savrulup destenin arkasına geçer; tıklayınca hemen sıradakine geçer.
(function () {
    const deste = document.getElementById('heroDeste');
    if (!deste) return;

    const kartlar = Array.from(deste.querySelectorAll('.kart'));
    const noktalar = Array.from(document.querySelectorAll('.vk-deste-noktalar span'));
    const BEKLEME = 3800;   // her fotoğrafın önde kalma süresi (ms)
    const CIKIS = 700;      // savrulma animasyonu (CSS ile aynı)

    let sira = kartlar.map((_, i) => i);   // sira[0] = en öndeki kart
    let mesgul = false;
    let zamanlayici = null;

    function yerlestir() {
        sira.forEach((k, pos) => { kartlar[k].dataset.pos = Math.min(pos, 3); });
        noktalar.forEach((n, i) => n.classList.toggle('aktif', i === sira[0]));
    }

    function sonraki() {
        if (mesgul || kartlar.length < 2) return;
        mesgul = true;

        const on = kartlar[sira[0]];
        sira.push(sira.shift());
        yerlestir();
        on.dataset.pos = 'cikis';

        setTimeout(function () {
            // Arkaya geçerken görünmeden yer değiştirsin
            on.classList.add('anlik');
            on.dataset.pos = 3;
            void on.offsetWidth;
            on.classList.remove('anlik');
            mesgul = false;
        }, CIKIS);
    }

    function baslat() {
        dur();
        zamanlayici = setInterval(sonraki, BEKLEME);
    }
    function dur() { clearInterval(zamanlayici); }

    deste.addEventListener('click', sonraki);
    deste.addEventListener('mouseenter', dur);
    deste.addEventListener('mouseleave', baslat);
    document.addEventListener('visibilitychange', function () {
        document.hidden ? dur() : baslat();
    });

    // Açılış: kartlar sırayla aşağıdan gelip yelpaze gibi açılır
    kartlar.forEach(function (k) { k.dataset.pos = 'gizli'; });
    deste.classList.add('giris');
    setTimeout(function () {
        yerlestir();
        setTimeout(function () { deste.classList.remove('giris'); }, 1200);
        baslat();
    }, 200);
})();
