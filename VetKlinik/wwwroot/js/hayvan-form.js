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
