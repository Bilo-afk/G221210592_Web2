// Hayvan formu: tür kısayol düğmeleri (jQuery)
$(function () {
    var $tur = $('#Tur');
    var $dugmeler = $('#turSecenekleri [data-tur]');

    function isaretle() {
        var deger = $.trim($tur.val()).toLocaleLowerCase('tr-TR');
        $dugmeler.each(function () {
            var secili = $(this).data('tur').toLocaleLowerCase('tr-TR') === deger;
            $(this).toggleClass('btn-success', secili).toggleClass('btn-outline-success', !secili);
        });
    }

    $dugmeler.on('click', function () {
        $tur.val($(this).data('tur')).trigger('change');
        $tur.valid && $tur.valid();
        isaretle();
    });
    $tur.on('input change', isaretle);
});

// Fotoğraf: seçilince önizleme, istemci tarafında boyut/tür kontrolü (asıl kontrol sunucuda FotografServisi'nde).
$(function () {
    var $foto = $('#foto'), $onizleme = $('#fotoOnizleme'), $hata = $('#fotoHata'), $kaldir = $('#fotoKaldir');
    if (!$foto.length) return;
    var enBuyuk = Number($foto.data('en-buyuk'));
    var turler = ['image/jpeg', 'image/png', 'image/webp'];
    var varsayilan = $onizleme.data('varsayilan') || '';

    function goster(src) { $onizleme.attr('src', src).toggleClass('d-none', !src); }

    $foto.on('change', function () {
        var dosya = this.files && this.files[0];
        $hata.text('');
        if (!dosya) { goster(varsayilan); return; }
        if ($.inArray(dosya.type, turler) < 0) { $hata.text('Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.'); this.value = ''; goster(varsayilan); return; }
        if (dosya.size > enBuyuk) { $hata.text('Fotoğraf en fazla 2 MB olabilir.'); this.value = ''; goster(varsayilan); return; }
        $kaldir.prop('checked', false);
        goster(URL.createObjectURL(dosya));
    });

    $kaldir.on('change', function () {
        $onizleme.toggleClass('opacity-25', this.checked);
    });
});
