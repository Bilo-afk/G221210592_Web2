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

// Başarı bildirimlerini birkaç saniye sonra kapat
setTimeout(function () {
    $('.alert-success.alert-dismissible').each(function () {
        bootstrap.Alert.getOrCreateInstance(this).close();
    });
}, 6000);
