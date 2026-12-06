/*
 * Rapor ekranı: /api/raporlar/* uçlarından jQuery ($.getJSON) ile veri çekip
 * Chart.js grafikleri ve tablolar oluşturur.
 */
$(function () {
    var marka = '#0d9488', markaAcik = '#99f6e4', yazi = '#64748b', cizgi = '#eef2f5';
    // Durum renkleri sayfadaki rozetlerle aynı (renk + etiket birlikte; renk tek başına anlam taşımaz)
    var durumRenk = { 'Bekliyor': '#d97706', 'Onaylandı': '#0d9488', 'Reddedildi': '#e11d48', 'İptal Edildi': '#94a3b8', 'Tamamlandı': '#4f46e5' };
    var grafikler = {};
    var tl = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 0 });
    var sayi = new Intl.NumberFormat('tr-TR');

    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.color = yazi;

    function kacis(m) { return $('<div>').text(m == null ? '' : m).html(); }

    function grafik(id, ayar) {
        if (grafikler[id]) grafikler[id].destroy();
        grafikler[id] = new Chart(document.getElementById(id), ayar);
    }

    function eksenler(yFormat) {
        return {
            x: { grid: { display: false }, border: { display: false } },
            y: { beginAtZero: true, grid: { color: cizgi }, border: { display: false },
                 ticks: { precision: 0, callback: yFormat || function (v) { return sayi.format(v); } } }
        };
    }

    function hataGoster(xhr) {
        var mesaj = xhr.status === 401 || xhr.status === 403 ? 'Raporları görmek için Admin olarak giriş yapmalısınız.' : 'Rapor verisi alınamadı (' + xhr.status + ').';
        $('#raporHata').text(mesaj).removeClass('d-none');
    }

    function ozet() {
        return $.getJSON('/api/raporlar/ozet').done(function (o) {
            $.each(o, function (alan, deger) {
                if (typeof deger === 'number') $('[data-kpi="' + alan + '"]').text(alan === 'tamamlananCiro' ? tl.format(deger) : sayi.format(deger));
            });
            var toplam = o.toplamRandevu || 1, $l = $('#durumListesi').empty();
            $.each(o.durumDagilimi, function (_, d) {
                var oran = Math.round(d.sayi * 100 / toplam);
                $l.append(
                    '<div><div class="d-flex justify-content-between small mb-1"><span class="fw-semibold">' +
                    '<span class="d-inline-block rounded-circle me-2" style="width:9px;height:9px;background:' + (durumRenk[d.durum] || yazi) + '"></span>' +
                    kacis(d.durum) + '</span><span class="text-muted">' + d.sayi + ' · %' + oran + '</span></div>' +
                    '<div class="vk-bar"><div style="width:' + oran + '%;background:' + (durumRenk[d.durum] || yazi) + '"></div></div></div>');
            });
        });
    }

    function aylik() {
        return $.getJSON('/api/raporlar/aylik', { yil: $('#yilSecimi').val() }).done(function (liste) {
            var etiketler = $.map(liste, function (a) { return a.donem.substring(0, 3); });
            grafik('aylikGrafik', {
                type: 'bar',
                data: { labels: etiketler, datasets: [{ label: 'Randevu', data: $.map(liste, function (a) { return a.randevuSayisi; }),
                        backgroundColor: marka, hoverBackgroundColor: '#0f766e', borderRadius: 4, maxBarThickness: 28 }] },
                options: { maintainAspectRatio: false, plugins: { legend: { display: false },
                           tooltip: { callbacks: { title: function (i) { return liste[i[0].dataIndex].donem; } } } }, scales: eksenler() }
            });
            grafik('ciroGrafik', {
                type: 'line',
                data: { labels: etiketler, datasets: [{ label: 'Ciro', data: $.map(liste, function (a) { return a.ciro; }),
                        borderColor: marka, backgroundColor: 'rgba(13,148,136,.08)', fill: true, borderWidth: 2, tension: .3,
                        pointRadius: 4, pointHoverRadius: 6, pointBackgroundColor: '#fff', pointBorderWidth: 2 }] },
                options: { maintainAspectRatio: false, interaction: { mode: 'index', intersect: false },
                           plugins: { legend: { display: false }, tooltip: { callbacks: {
                               title: function (i) { return liste[i[0].dataIndex].donem; },
                               label: function (c) { return ' ' + tl.format(c.parsed.y); } } } },
                           scales: eksenler(function (v) { return tl.format(v); }) }
            });
        });
    }

    function turler() {
        return $.getJSON('/api/raporlar/tur-dagilimi').done(function (liste) {
            grafik('turGrafik', {
                type: 'bar',
                data: { labels: $.map(liste, function (t) { return t.tur; }),
                        datasets: [{ label: 'Hayvan', data: $.map(liste, function (t) { return t.hayvanSayisi; }),
                                     backgroundColor: marka, borderRadius: 4, maxBarThickness: 22 }] },
                options: { indexAxis: 'y', maintainAspectRatio: false, plugins: { legend: { display: false } },
                           scales: { x: { beginAtZero: true, grid: { color: cizgi }, border: { display: false }, ticks: { precision: 0 } },
                                     y: { grid: { display: false }, border: { display: false } } } }
            });
        });
    }

    function veterinerler() {
        return $.getJSON('/api/raporlar/veteriner-performans').done(function (liste) {
            var $t = $('#vetTablo').empty();
            if (!liste.length) { $t.html('<tr><td colspan="5" class="text-muted small">Kayıt yok.</td></tr>'); return; }
            $.each(liste, function (_, v) {
                var oran = v.toplamRandevu ? Math.round(v.tamamlanan * 100 / v.toplamRandevu) : 0;
                $t.append('<tr><td><div class="fw-semibold">' + kacis(v.veteriner) + '</div><div class="small text-muted">' + kacis(v.uzmanlikAlani) + '</div></td>' +
                    '<td class="text-end fw-semibold">' + v.toplamRandevu + '</td>' +
                    '<td><div class="d-flex align-items-center gap-2"><div class="vk-bar flex-grow-1"><div style="width:' + oran + '%"></div></div><span class="small text-muted">%' + oran + '</span></div></td>' +
                    '<td class="text-end">' + v.bekleyen + '</td><td class="text-end fw-semibold">' + tl.format(v.ciro) + '</td></tr>');
            });
        });
    }

    function hizmetler() {
        return $.getJSON('/api/raporlar/hizmet-istatistik').done(function (liste) {
            var $t = $('#hizmetTablo').empty();
            if (!liste.length) { $t.html('<tr><td colspan="4" class="text-muted small">Kayıt yok.</td></tr>'); return; }
            $.each(liste, function (_, h) {
                $t.append('<tr><td class="fw-semibold">' + kacis(h.hizmet) + '</td><td class="text-end">' + h.randevuSayisi +
                    '</td><td class="text-end">' + h.ortalamaGunlukTalep.toLocaleString('tr-TR') + '</td><td class="text-end fw-semibold">' + tl.format(h.ciro) + '</td></tr>');
            });
        });
    }

    function asilar() {
        return $.getJSON('/api/raporlar/yaklasan-asilar', { gun: 30 }).done(function (liste) {
            var $t = $('#asiTablo').empty();
            if (!liste.length) { $t.html('<tr><td colspan="5" class="text-muted small">30 gün içinde dozu gelen aşı yok.</td></tr>'); return; }
            $.each(liste, function (_, a) {
                var sinif = a.kalanGun < 0 ? 'Reddedildi' : a.kalanGun <= 7 ? 'Bekliyor' : 'Onaylandi';
                var metin = a.kalanGun < 0 ? (-a.kalanGun) + ' gün gecikti' : a.kalanGun === 0 ? 'Bugün' : a.kalanGun + ' gün kaldı';
                $t.append('<tr><td class="fw-semibold">' + kacis(a.hayvan) + '</td><td class="small">' + kacis(a.sahip) + '</td><td>' + kacis(a.asiAdi) +
                    '</td><td class="small">' + new Date(a.sonrakiDoz + 'T00:00:00').toLocaleDateString('tr-TR') +
                    '</td><td><span class="vk-durum ' + sinif + '">' + metin + '</span></td></tr>');
            });
        });
    }

    function hepsiniYukle() {
        $('#raporHata').addClass('d-none');
        $.when(ozet(), aylik(), turler(), veterinerler(), hizmetler(), asilar()).fail(hataGoster);
    }

    $('#yilSecimi').on('change', function () { aylik().fail(hataGoster); });
    $('#yenile').on('click', hepsiniYukle);
    hepsiniYukle();
});
