(function () {
    const body = document.getElementById('lines-body');
    const template = document.getElementById('line-template');
    const addBtn = document.getElementById('add-line');
    const totalEl = document.getElementById('purchase-total');
    const form = document.getElementById('purchase-form');
    if (!body || !template) return;

    const MAX_LINES = 50;
    const rows = () => body.querySelectorAll('tr.line-row');

    // ASP.NET binds a list only if the indexes are 0,1,2... with no gaps,
    // so renumber the field names whenever rows are added or removed.
    function reindex() {
        rows().forEach((row, i) => {
            row.querySelectorAll('[name]').forEach(el => {
                el.name = el.name.replace(/Lines\[[^\]]*\]/, 'Lines[' + i + ']');
            });
            const num = row.querySelector('.line-no');
            if (num) num.textContent = i + 1;
        });
    }

    const money = n => n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    function recalc() {
        let total = 0;
        rows().forEach(row => {
            const qty = parseFloat(row.querySelector('.line-qty').value) || 0;
            const cost = parseFloat(row.querySelector('.line-cost').value) || 0;
            const line = qty * cost;
            row.querySelector('.line-total').textContent = money(line);
            total += line;
        });
        totalEl.textContent = money(total);
    }

    addBtn.addEventListener('click', () => {
        if (rows().length >= MAX_LINES) return;
        body.appendChild(template.content.cloneNode(true));
        reindex();
        recalc();
        const all = rows();
        all[all.length - 1].querySelector('select').focus();
    });

    body.addEventListener('input', recalc);

    body.addEventListener('click', e => {
        const btn = e.target.closest('.remove-line');
        if (!btn || rows().length === 1) return;     // always keep at least one line
        btn.closest('tr.line-row').remove();
        reindex();
        recalc();
    });

    form.addEventListener('submit', reindex);

    reindex();
    recalc();
})();