// Yönetim paneli: sayaçlar (data-sayac) sayfa açılınca 0'dan değerine kadar sayar.
(function () {
    const sayaclar = document.querySelectorAll('[data-sayac]');
    if (!sayaclar.length || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const SURE = 900;
    sayaclar.forEach(el => {
        const hedef = parseInt(el.dataset.sayac, 10) || 0;
        if (hedef === 0) return;
        const baslangic = performance.now();
        el.textContent = '0';
        const adim = simdi => {
            const t = Math.min(1, (simdi - baslangic) / SURE);
            const yumusak = 1 - Math.pow(1 - t, 3); // easeOutCubic
            el.textContent = Math.round(hedef * yumusak).toLocaleString('tr-TR');
            if (t < 1) requestAnimationFrame(adim);
        };
        requestAnimationFrame(adim);
    });
})();
