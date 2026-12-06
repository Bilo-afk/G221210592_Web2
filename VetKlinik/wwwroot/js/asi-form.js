// Aşı formu: uygulama tarihine X ay ekleyerek "sonraki doz" alanını doldurur (jQuery)
$(function () {
    function ikiHane(n) { return (n < 10 ? '0' : '') + n; }

    $('.sonraki-doz').on('click', function () {
        var uygulama = $('#UygulamaTarihi').val();
        if (!uygulama) { $('#UygulamaTarihi').trigger('focus'); return; }

        var d = new Date(uygulama + 'T00:00:00');
        d.setMonth(d.getMonth() + parseInt($(this).data('ay'), 10));
        $('#SonrakiDozTarihi').val(d.getFullYear() + '-' + ikiHane(d.getMonth() + 1) + '-' + ikiHane(d.getDate())).trigger('change');

        $('.sonraki-doz').removeClass('btn-success').addClass('btn-outline-success');
        $(this).removeClass('btn-outline-success').addClass('btn-success');
    });
});
