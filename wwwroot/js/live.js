(function () {
    'use strict';

    if (typeof signalR === 'undefined') {
        console.warn('SignalR client library not found; live updates are off.');
        return;
    }

    var dot = document.getElementById('live-dot');
    var label = document.getElementById('live-text');

    function setStatus(on, text) {
        if (dot) dot.classList.toggle('on', on);
        if (label) label.textContent = text;
    }

    function setText(key, value) {
        document.querySelectorAll('[data-live="' + key + '"]').forEach(function (el) {
            el.textContent = value;
        });
    }

    function setBadge(total, urgent) {
        document.querySelectorAll('[data-alert-badge]').forEach(function (el) {
            el.textContent = total;
            el.classList.toggle('d-none', total === 0);
            el.classList.toggle('badge-bad', urgent);
            el.classList.toggle('badge-warn', !urgent);
        });
    }

    function money(value) {
        return 'Rs ' + Number(value).toLocaleString('en-US',
            { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    // textContent, never innerHTML: server data can never inject markup into the page
    function showToast(title, message, style) {
        var host = document.getElementById('live-toasts');
        if (!host || typeof bootstrap === 'undefined') return;

        var toast = document.createElement('div');
        toast.className = 'toast align-items-center border-0 ' + style;
        toast.setAttribute('role', 'status');

        var row = document.createElement('div');
        row.className = 'd-flex';

        var body = document.createElement('div');
        body.className = 'toast-body';
        var strong = document.createElement('strong');
        strong.textContent = title;
        body.appendChild(strong);
        body.appendChild(document.createElement('br'));
        body.appendChild(document.createTextNode(message));

        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close me-2 m-auto' + (style.indexOf('warning') === -1 ? ' btn-close-white' : '');
        close.setAttribute('data-bs-dismiss', 'toast');
        close.setAttribute('aria-label', 'Close');

        row.appendChild(body);
        row.appendChild(close);
        toast.appendChild(row);
        host.appendChild(toast);

        toast.addEventListener('hidden.bs.toast', function () { toast.remove(); });
        new bootstrap.Toast(toast, { delay: 8000 }).show();
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/pharmacy')
        .withAutomaticReconnect()
        .build();

    // The server calls this by name: SendAsync("saleCompleted", update)
    connection.on('saleCompleted', function (u) {
        setBadge(u.lowStockCount + u.expiringSoonCount + u.expiredCount, u.hasUrgent);

        setText('todayTotal', money(u.todayTotal));
        setText('todayCount', u.todayCount);
        setText('lowStock', u.lowStockCount);
        setText('expiring', u.expiringSoonCount);

        showToast('New sale ' + u.invoice, money(u.total) + ' by ' + u.cashier, 'text-bg-success');

        (u.lowStock || []).forEach(function (m) {
            showToast('Low stock', m.name + ': ' + m.stock + ' left (reorder at ' + m.reorderLevel + ')',
                'text-bg-warning');
        });
    });

    connection.onreconnecting(function () { setStatus(false, 'Reconnecting...'); });
    connection.onreconnected(function () { setStatus(true, 'Live'); });
    connection.onclose(function () { setStatus(false, 'Offline'); });

    connection.start()
        .then(function () { setStatus(true, 'Live'); })
        .catch(function (err) {
            console.warn('Live updates unavailable:', err);
            setStatus(false, 'Offline');
        });
})();