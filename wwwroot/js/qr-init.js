(function () {
    var target = document.getElementById('qrCode');
    var data = document.getElementById('qrCodeData');
    if (!target || !data || typeof QRCode === 'undefined') return;
    new QRCode(target, { text: data.getAttribute('data-url'), width: 180, height: 180 });
})();