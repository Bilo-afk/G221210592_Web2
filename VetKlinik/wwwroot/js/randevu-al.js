/*
 * Randevu alma sihirbazı (jQuery + AJAX)
 * 1) Hizmet seçilince  GET /api/veterinerler?hizmetId=..          → veteriner kartları
 * 2) Veteriner + tarih → GET /api/veterinerler/{id}/musait-saatler → boş saat düğmeleri
 * Son kontrol (çakışma, mesai) yine sunucuda RandevuServisi tarafından yapılır.
 */
$(function () {
    var $form = $('#randevuForm');
    var $vetKutusu = $('#veterinerler');
    var $saatKutusu = $('#saatler');
    var $tarih = $('#Tarih');
    var $saat = $('#Saat');
    var istenenVetId = String($vetKutusu.data('secili') || '');
    var istenenSaat = $saat.val();
    var saatIstegi = null;
    // Düzenleme sayfasında randevunun kendi saati de boş sayılsın diye API'ye gönderilir.
    var haricRandevuId = $form.data('haric-randevu') || null;

    function secili(ad) { return $form.find('input[name="' + ad + '"]:checked'); }

    function bilgi($kutu, metin, ikon) {
        $kutu.html('<div class="col-12 text-muted small" style="grid-column:1/-1">' +
            (ikon ? '<i class="bi ' + ikon + ' me-1"></i>' : '') + metin + '</div>');
    }

    function yukleniyor($kutu) {
        $kutu.html('<div class="col-12 small text-muted" style="grid-column:1/-1">' +
            '<span class="spinner-border spinner-border-sm text-success me-2"></span>Yükleniyor...</div>');
    }

    function basHarfler(adSoyad) {
        return $.map(adSoyad.split(' '), function (p) { return p.charAt(0); }).join('').substring(0, 2);
    }

    // ---- Veterinerler ----
    function veterinerleriGetir() {
        var hizmetId = secili('HizmetId').val();
        $saat.val('');
        if (!hizmetId) { bilgi($vetKutusu, 'Önce bir hizmet seçin.'); guncelle(); return; }

        var onceki = secili('VeterinerId').val() || istenenVetId;
        yukleniyor($vetKutusu);

        $.getJSON('/api/veterinerler', { hizmetId: hizmetId })
            .done(function (liste) {
                if (!liste.length) { bilgi($vetKutusu, 'Bu hizmeti şu an veren veteriner yok.', 'bi-exclamation-circle'); guncelle(); return; }

                $vetKutusu.empty();
                $.each(liste, function (_, v) {
                    var gunler = $.map(v.calismaSaatleri, function (c) { return c.gun.substring(0, 3); });
                    gunler = $.grep(gunler, function (g, i) { return $.inArray(g, gunler) === i; });

                    var $input = $('<input type="radio" name="VeterinerId">').val(v.id).attr('data-ad', v.adSoyad);
                    if (String(v.id) === String(onceki) || liste.length === 1) $input.prop('checked', true);

                    var $icerik = $('<span class="icerik">')
                        .append($('<span class="vk-avatar" style="width:44px;height:44px">').text(basHarfler(v.adSoyad)))
                        .append($('<span class="min-w-0">')
                            .append($('<span class="baslik d-block text-truncate">').text('Vet. Hek. ' + v.adSoyad))
                            .append($('<span class="alt d-block">').text(v.uzmanlikAlani))
                            .append($('<span class="alt d-block">').html('<i class="bi bi-calendar-week me-1"></i>' +
                                (gunler.length ? gunler.join(', ') : 'Çalışma saati yok'))));

                    $('<div class="col-sm-6">').append($('<label class="vk-choice">').append($input, $icerik)).appendTo($vetKutusu);
                });
                istenenVetId = '';
                saatleriGetir();
            })
            .fail(function () { bilgi($vetKutusu, 'Veteriner listesi alınamadı. Sayfayı yenileyin.', 'bi-wifi-off'); });
    }

    // ---- Boş saatler ----
    function saatleriGetir() {
        var vetId = secili('VeterinerId').val();
        var hizmetId = secili('HizmetId').val();
        var tarih = $tarih.val();
        var korunacak = $saat.val() || istenenSaat;
        $saat.val('');
        guncelle();

        if (!vetId || !hizmetId) { bilgi($saatKutusu, 'Veteriner seçildiğinde boş saatler burada görünür.'); return; }
        if (!tarih) { bilgi($saatKutusu, 'Bir tarih seçin.'); return; }

        if (saatIstegi) saatIstegi.abort();
        yukleniyor($saatKutusu);
        saatIstegi = $.getJSON('/api/veterinerler/' + vetId + '/musait-saatler', $.extend({ hizmetId: hizmetId, tarih: tarih }, haricRandevuId ? { haricRandevuId: haricRandevuId } : {}))
            .done(function (sonuc) {
                if (!sonuc.saatler.length) {
                    bilgi($saatKutusu, 'Bu tarihte boş saat yok (veteriner çalışmıyor ya da tüm saatler dolu). Başka bir gün deneyin.', 'bi-calendar-x');
                    return;
                }
                $saatKutusu.empty();
                $.each(sonuc.saatler, function (_, s) {
                    var $d = $('<button type="button" class="vk-slot">').text(s).attr('data-saat', s);
                    if (s === korunacak) { $d.addClass('secili'); $saat.val(s); }
                    $saatKutusu.append($d);
                });
                istenenSaat = '';
                guncelle();
            })
            .fail(function (xhr, durum) {
                if (durum !== 'abort') bilgi($saatKutusu, 'Saatler alınamadı.', 'bi-wifi-off');
            });
    }

    // ---- Özet + adım göstergesi ----
    function guncelle() {
        var $hayvan = secili('HayvanId'), $hizmet = secili('HizmetId'), $vet = secili('VeterinerId');
        var tarih = $tarih.val(), saat = $saat.val();

        $('#ozetHayvan').text($hayvan.data('ad') || '-');
        $('#ozetHizmet').text($hizmet.data('ad') || '-');
        $('#ozetVeteriner').text($vet.data('ad') || '-');
        $('#ozetSure').text($hizmet.length ? $hizmet.data('sure') + ' dk' : '-');
        $('#ozetUcret').text($hizmet.data('ucret') || '-');
        $('#ozetTarih').text(tarih ? new Date(tarih + 'T00:00:00').toLocaleDateString('tr-TR', { weekday: 'short', day: 'numeric', month: 'long', year: 'numeric' }) : '-');
        if (saat && $hizmet.length) {
            var p = saat.split(':'), bitis = new Date(2000, 0, 1, +p[0], +p[1] + (+$hizmet.data('sure')));
            $('#ozetSaat').text(saat + ' – ' + ('0' + bitis.getHours()).slice(-2) + ':' + ('0' + bitis.getMinutes()).slice(-2));
        } else {
            $('#ozetSaat').text('-');
        }

        var durum = { hayvan: $hayvan.length > 0, hizmet: $hizmet.length > 0, veteriner: $vet.length > 0, saat: !!(tarih && saat) };
        $('#adimlar .adim').each(function () { $(this).toggleClass('tamam', durum[$(this).data('adim')]); });
        $('#gonder').prop('disabled', !(durum.hayvan && durum.hizmet && durum.veteriner && durum.saat));
        $('#hizliTarih [data-tarih]').each(function () {
            var aktif = $(this).data('tarih') === tarih;
            $(this).toggleClass('btn-success', aktif).toggleClass('btn-outline-success', !aktif);
        });
    }

    // ---- Olaylar ----
    $form.on('change', 'input[name="HayvanId"]', guncelle);
    $form.on('change', 'input[name="HizmetId"]', veterinerleriGetir);
    $form.on('change', 'input[name="VeterinerId"]', saatleriGetir);
    $tarih.on('change', saatleriGetir);
    $('#hizliTarih').on('click', '[data-tarih]', function () { $tarih.val($(this).data('tarih')).trigger('change'); });
    $saatKutusu.on('click', '.vk-slot', function () {
        $saatKutusu.find('.vk-slot').removeClass('secili');
        $(this).addClass('secili');
        $saat.val($(this).data('saat'));
        guncelle();
    });
    $form.on('submit', function () {
        $('#gonder').prop('disabled', true).html('<span class="spinner-border spinner-border-sm me-2"></span>Gönderiliyor...');
    });

    // Sayfa açılışı (önceden seçili hizmet/veteriner varsa doğrudan yükle)
    if (secili('HizmetId').length) veterinerleriGetir(); else guncelle();
});
