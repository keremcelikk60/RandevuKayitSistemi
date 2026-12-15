// Randevu Kayıt Sistemi - ortak istemci betikleri
(function () {
    'use strict';

    // Silme ve iptal işlemlerinde sitenin tasarımına uygun onay penceresi:
    // <form data-confirm="Mesaj" data-confirm-title="Başlık" data-confirm-ok="Düğme metni">
    var dialog = null;
    var pendingForm = null;

    function buildDialog() {
        dialog = document.createElement('dialog');
        dialog.className = 'confirm-dialog';
        dialog.setAttribute('aria-labelledby', 'confirmTitle');
        dialog.innerHTML =
            '<div class="cd-icon" aria-hidden="true">' +
            '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 9v4"/><path d="M12 17h.01"/><circle cx="12" cy="12" r="9"/></svg>' +
            '</div>' +
            '<h2 id="confirmTitle" class="cd-title"></h2>' +
            '<p class="cd-text"></p>' +
            '<div class="cd-actions">' +
            '<button type="button" class="btn btn-outline-secondary" data-cd="cancel">Vazgeç</button>' +
            '<button type="button" class="btn btn-danger" data-cd="ok"></button>' +
            '</div>';
        document.body.appendChild(dialog);

        dialog.addEventListener('click', function (e) {
            var action = e.target.closest ? e.target.closest('[data-cd]') : null;
            if (action && action.getAttribute('data-cd') === 'ok' && pendingForm) {
                var form = pendingForm;
                pendingForm = null;
                dialog.close();
                form.submit(); // submit() olayı tekrar tetiklemez, onay döngüye girmez
            } else if (action || e.target === dialog) {
                pendingForm = null;
                dialog.close(); // Vazgeç veya pencere dışına tıklama
            }
        });
    }

    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement) || !form.dataset.confirm) {
            return;
        }

        // <dialog> desteklenmeyen eski tarayıcılarda standart onay kutusu kullanılır.
        if (typeof HTMLDialogElement !== 'function') {
            if (!window.confirm(form.dataset.confirm)) {
                e.preventDefault();
            }
            return;
        }

        e.preventDefault();
        if (!dialog) {
            buildDialog();
        }
        pendingForm = form;
        dialog.querySelector('.cd-title').textContent = form.dataset.confirmTitle || 'Silme onayı';
        dialog.querySelector('.cd-text').textContent = form.dataset.confirm;
        dialog.querySelector('[data-cd="ok"]').textContent = form.dataset.confirmOk || 'Evet, sil';
        dialog.showModal();
        dialog.querySelector('[data-cd="cancel"]').focus(); // güvenli seçenek odakta
    });

    // Randevu sayfasında seçilen saati özet çubuğunda göster: <span id="selectedTime">
    document.addEventListener('change', function (e) {
        var el = e.target;
        var target = document.getElementById('selectedTime');
        if (target && el instanceof HTMLInputElement && el.type === 'radio' && el.name === 'time') {
            target.textContent = el.value;
        }
    });

    // Seçim değişince formu otomatik gönder: <select data-auto-submit>
    document.addEventListener('change', function (e) {
        var el = e.target;
        if (!(el instanceof HTMLElement) || !el.hasAttribute('data-auto-submit') || !el.form) {
            return;
        }

        el.form.submit();
    });
})();

// Çalışma saati formunda, hastaların göreceği saatlerin canlı önizlemesi: <div data-slot-preview>
(function () {
    'use strict';
    var box = document.querySelector('[data-slot-preview]');
    var start = document.getElementById('Form_StartTime');
    var end = document.getElementById('Form_EndTime');
    var dur = document.getElementById('Form_SlotDurationMinutes');
    if (!box || !start || !end || !dur) {
        return;
    }

    var title = box.querySelector('.sp-title');
    var chips = box.querySelector('.sp-chips');

    function toMin(v) {
        var p = (v || '').split(':');
        return p.length < 2 ? NaN : parseInt(p[0], 10) * 60 + parseInt(p[1], 10);
    }

    function pad(n) {
        return (n < 10 ? '0' : '') + n;
    }

    function render() {
        var s = toMin(start.value), e = toMin(end.value), d = parseInt(dur.value, 10);
        chips.innerHTML = '';
        if (isNaN(s) || isNaN(e) || !d || e <= s || e - s < d) {
            box.classList.add('bad');
            title.textContent = 'Bu ayarla randevu saati oluşmaz: bitiş saati başlangıçtan en az bir randevu süresi sonra olmalı.';
            return;
        }
        box.classList.remove('bad');
        var count = 0;
        for (var t = s; t + d <= e; t += d) {
            var span = document.createElement('span');
            span.textContent = pad(Math.floor(t / 60)) + ':' + pad(t % 60);
            chips.appendChild(span);
            count++;
        }
        title.textContent = 'Hastaların göreceği saatler: bu gün için ' + count + ' randevu';
    }

    [start, end, dur].forEach(function (el) {
        el.addEventListener('input', render);
        el.addEventListener('change', render);
    });
    render();
})();

// Telefon alanı: yalnızca rakam, en fazla 11 hane (Türkiye numarası): <input data-phone>
document.addEventListener('input', function (e) {
    var el = e.target;
    if (el instanceof HTMLInputElement && el.hasAttribute('data-phone')) {
        var digits = el.value.replace(/\D/g, '').slice(0, 11);
        if (el.value !== digits) {
            el.value = digits;
        }
    }
});
