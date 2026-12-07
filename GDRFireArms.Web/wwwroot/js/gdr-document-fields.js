(() => {
    "use strict";
    function field(scope, name) {
        return Array.from(scope.querySelectorAll('input,select')).find(e =>
            e.name === name || e.name.endsWith('.' + name));
    }
    function label(input, text) {
        const l = input?.parentElement?.querySelector('label');
        if (!l) return;
        if (!l.dataset.gdrOriginal) l.dataset.gdrOriginal = l.textContent;
        l.textContent = text ?? l.dataset.gdrOriginal;
    }
    function update(select) {
        const scope = select.closest('.document-row') || select.closest('form');
        if (!scope) return;
        const number = field(scope, 'DocumentNumber');
        const issuer = field(scope, 'IssuedBy');
        const date = field(scope, 'IssueDate');
        const expiry = field(scope, 'ExpirationDate');
        if (!number || !issuer || !date || !expiry) return;
        const declaration = select.value === 'Declaration' || select.value === '13';
        label(number, declaration ? 'N. protocollo (facoltativo)' : null);
        label(issuer, declaration ? 'Denuncia presso' : null);
        label(date, declaration ? 'In data' : null);
        number.required = !declaration;
        issuer.required = true;
        date.required = true;
        expiry.disabled = declaration;
        expiry.parentElement.classList.toggle('d-none', declaration);
        if (declaration) expiry.value = '';
    }
    function scan() {
        document.querySelectorAll('select').forEach(s => {
            if (s.name === 'Type' || /^Documents\[\d+\]\.Type$/.test(s.name)) update(s);
        });
    }
    document.addEventListener('change', e => {
        if (e.target instanceof HTMLSelectElement) scan();
    });
    document.addEventListener('reset', () => setTimeout(scan, 0));
    function init() {
        scan();
        const rows = document.getElementById('documentRows');
        if (rows) new MutationObserver(records => {
            if (records.some(r => Array.from(r.addedNodes).some(n => n.nodeType === 1 && n.classList.contains('document-row')))) scan();
        }).observe(rows, {childList:true});
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();