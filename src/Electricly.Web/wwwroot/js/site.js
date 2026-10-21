// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Kartların fare konumuna göre 3B eğilmesi.
// CSS tek başına sabit bir eğim verir; buradaki kod eğimi imlece göre canlı günceller.
(function () {
    'use strict';

    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    var finePointer = window.matchMedia('(hover: hover) and (pointer: fine)');

    // Dokunmatik cihazlarda ve hareket azaltma tercihinde devreye girmez
    if (reduceMotion.matches || !finePointer.matches) {
        return;
    }

    var MAX_TILT = 6; // derece
    var activeCard = null;
    var pendingEvent = null;
    var frame = 0;

    function applyTilt() {
        frame = 0;

        var event = pendingEvent;
        pendingEvent = null;
        if (!event || !activeCard) {
            return;
        }

        var bounds = activeCard.getBoundingClientRect();
        if (!bounds.width || !bounds.height) {
            return;
        }

        // İmlecin kart içindeki konumu -0.5 ile 0.5 arasına indirgenir
        var relativeX = (event.clientX - bounds.left) / bounds.width - 0.5;
        var relativeY = (event.clientY - bounds.top) / bounds.height - 0.5;

        // Üst kenara gidince kart geriye yatar, sağa gidince sağa döner
        activeCard.style.setProperty('--tilt-x', (-relativeY * MAX_TILT).toFixed(2) + 'deg');
        activeCard.style.setProperty('--tilt-y', (relativeX * MAX_TILT).toFixed(2) + 'deg');
    }

    function releaseCard() {
        if (!activeCard) {
            return;
        }

        // Varsayılan değerlere dönülür; CSS geçişi yumuşak çıkışı sağlar
        activeCard.classList.remove('is-tilting');
        activeCard.style.removeProperty('--tilt-x');
        activeCard.style.removeProperty('--tilt-y');
        activeCard = null;
    }

    document.addEventListener('pointermove', function (event) {
        var card = event.target instanceof Element ? event.target.closest('.card') : null;

        if (card !== activeCard) {
            releaseCard();

            if (card) {
                activeCard = card;
                activeCard.classList.add('is-tilting');
            }
        }

        if (!activeCard) {
            return;
        }

        // Her fare hareketinde değil, kare başına bir kez hesaplanır
        pendingEvent = event;
        if (!frame) {
            frame = window.requestAnimationFrame(applyTilt);
        }
    }, { passive: true });

    // Sayfadan/pencereden çıkışta eğim sıfırlanır
    document.addEventListener('pointerleave', releaseCard);
    window.addEventListener('blur', releaseCard);
})();
