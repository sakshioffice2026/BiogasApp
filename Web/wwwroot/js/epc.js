(function () {
    'use strict';

    function initConfirm() {
        document.addEventListener('submit', function (e) {
            var form = e.target;
            if (!form || !form.getAttribute) return;

            var message = form.getAttribute('data-confirm');
            if (message && !window.confirm(message)) {
                e.preventDefault();
            }
        });
    }

    function reindexStreams(body) {
        var rows = body.querySelectorAll('[data-stream-row]');
        Array.prototype.forEach.call(rows, function (row, i) {
            var inputs = row.querySelectorAll('input[name]');
            Array.prototype.forEach.call(inputs, function (input) {
                input.name = input.name.replace(/Streams\[\d+\]/, 'Streams[' + i + ']');
            });
        });
    }

    function initStreamRows() {
        document.addEventListener('click', function (e) {
            var add = e.target.closest('[data-stream-add]');
            if (add) {
                var body = document.querySelector('[data-stream-body]');
                if (!body) return;

                var index = body.querySelectorAll('[data-stream-row]').length;
                var url = add.getAttribute('data-url') + '?index=' + index;

                fetch(url, { credentials: 'same-origin' })
                    .then(function (r) { return r.text(); })
                    .then(function (html) {
                        body.insertAdjacentHTML('beforeend', html);
                    });
                return;
            }

            var remove = e.target.closest('[data-stream-remove]');
            if (remove) {
                var tbody = remove.closest('[data-stream-body]');
                var row = remove.closest('[data-stream-row]');
                if (!tbody || !row) return;

                row.parentNode.removeChild(row);
                reindexStreams(tbody);
            }
        });
    }

    function initUnitPanel() {
        var host = document.getElementById('unit-panel-host');
        if (!host) return;

        var links = document.querySelectorAll('[data-unit-link]');
        var requestId = 0;

        function setActive(link) {
            Array.prototype.forEach.call(links, function (l) {
                var li = l.closest('li');
                var on = l === link;
                if (li) li.classList.toggle('is-active', on);
                if (on) {
                    l.setAttribute('aria-current', 'true');
                } else {
                    l.removeAttribute('aria-current');
                }
            });
        }

        function closePanel() {
            requestId++;
            host.hidden = true;
            host.innerHTML = '';
            setActive(null);
        }

        function openPanel(link) {
            var url = link.getAttribute('data-panel-url');
            if (!url) {
                window.location.href = link.href;
                return;
            }

            var id = ++requestId;
            setActive(link);
            host.hidden = false;
            host.innerHTML = '<div class="card"><div class="empty">Loading ' + link.getAttribute('data-unit') + '...</div></div>';

            fetch(url, { credentials: 'same-origin' })
                .then(function (r) {
                    if (!r.ok) throw new Error('Request failed');
                    return r.text();
                })
                .then(function (html) {
                    if (id !== requestId) return;
                    host.innerHTML = html;
                    host.scrollIntoView({ behavior: 'smooth', block: 'start' });
                })
                .catch(function () {
                    if (id !== requestId) return;
                    window.location.href = link.href;
                });
        }

        document.addEventListener('click', function (e) {
            var closeBtn = e.target.closest('[data-unit-close]');
            if (closeBtn && host.contains(closeBtn)) {
                closePanel();
                return;
            }

            var link = e.target.closest('[data-unit-link]');
            if (!link) return;
            if (e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;

            e.preventDefault();
            openPanel(link);
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        initConfirm();
        initStreamRows();
        initUnitPanel();
    });
})();
