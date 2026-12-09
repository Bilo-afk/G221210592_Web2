// Silme / durum değiştirme gibi geri alınamayan işlemler için onay iste.
$(document).on('submit', 'form[data-onay]', function (e) {
    if (!confirm($(this).data('onay'))) {
        e.preventDefault();
    }
});

// Şifre alanlarında göster/gizle düğmesi
$(document).on('click', '.sifre-goster', function () {
    const input = $(this).siblings('input');
    const gizli = input.attr('type') === 'password';
    input.attr('type', gizli ? 'text' : 'password');
    $(this).find('i').toggleClass('bi-eye bi-eye-slash');
    $(this).attr('aria-label', gizli ? 'Şifreyi gizle' : 'Şifreyi göster');
});

// Sayfa kaydırılınca üst menüye ince gölge ver
(function () {
    const header = document.querySelector('header.sticky-top');
    if (!header) return;
    const guncelle = () => header.classList.toggle('vk-header-kaydi', window.scrollY > 8);
    window.addEventListener('scroll', guncelle, { passive: true });
    guncelle();
})();

// Kartlar ekrana girdikçe aşağıdan sırayla belirsin
(function () {
    if (!('IntersectionObserver' in window)) return;
    const kartlar = document.querySelectorAll('main .card-hover, main .vk-feature, main .vk-step, main .vk-service, main .vk-vet, main .vk-appt');
    if (!kartlar.length) return;

    const gozlemci = new IntersectionObserver(function (girdiler) {
        // Aynı anda görünen kartlara kısa aralıklarla gecikme ver
        girdiler.filter(g => g.isIntersecting).forEach(function (g, sira) {
            const kart = g.target;
            kart.style.setProperty('--gecikme', (sira * 0.08) + 's');
            kart.classList.add('gorundu');
            gozlemci.unobserve(kart);
            // Animasyon bitince sınıfları kaldır; fare efektleri gecikmesiz çalışsın
            setTimeout(function () {
                kart.classList.remove('vk-sahne', 'gorundu');
                kart.style.removeProperty('--gecikme');
            }, 800 + sira * 80);
        });
    }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });

    kartlar.forEach(function (k) {
        k.classList.add('vk-sahne');
        gozlemci.observe(k);
    });
})();

// Başarı bildirimlerini birkaç saniye sonra kapat
setTimeout(function () {
    $('.alert-success.alert-dismissible').each(function () {
        bootstrap.Alert.getOrCreateInstance(this).close();
    });
}, 6000);
