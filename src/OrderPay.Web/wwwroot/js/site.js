// Çift tıklama koruması: aynı form iki kez gönderilmez (iki sipariş, iki kayıt oluşmasın).
// Doğrulama hatası varsa gönderim zaten iptal edilmiştir, form kilitlenmez.
$(document).on('submit', 'form[method=post]', function (e) {
    if (e.isDefaultPrevented()) return;
    var question = $(this).data('confirm');
    if (question && !$(this).data('sent') && !window.confirm(question)) {
        e.preventDefault();
        return;
    }
    if ($(this).data('sent')) {
        e.preventDefault();
        return;
    }
    $(this).data('sent', true);
});

// Geri tuşuyla dönülen sayfa bellekten açılır; kilit kalmasın.
window.addEventListener('pageshow', function (e) {
    if (e.persisted) $('form').removeData('sent');
});
