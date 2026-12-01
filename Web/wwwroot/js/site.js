(function () {
    'use strict';

    var STORE_KEY = 'ent.nav';

    function debounce(fn, wait) {
        var timer;
        return function () {
            window.clearTimeout(timer);
            timer = window.setTimeout(fn, wait);
        };
    }

    function norm(text) {
        return (text || '').toString().toLowerCase().replace(/\s+/g, ' ').trim();
    }

    /* ---------- shell: sidebar collapse (desktop) + drawer (mobile) ---------- */
    function initShell() {
        var toggle = document.querySelector('[data-ent-toggle]');
        if (!toggle || toggle.getAttribute('data-ent-bound') === '1') return !!toggle;
        toggle.setAttribute('data-ent-bound', '1');

        var root = document.documentElement;
        var body = document.body;
        var backdrop = document.querySelector('[data-ent-backdrop]');
        var sidebar = document.getElementById('entSidebar');
        var mobile = window.matchMedia('(max-width: 991.98px)');

        function setOpen(open) {
            body.classList.toggle('ent-nav-open', open);
            toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
        }

        function setCollapsed(collapsed) {
            root.classList.toggle('ent-collapsed', collapsed);
            toggle.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
            try { localStorage.setItem(STORE_KEY, collapsed ? 'collapsed' : 'expanded'); } catch (e) { }
        }

        toggle.addEventListener('click', function (e) {
            e.stopImmediatePropagation();
            if (mobile.matches) {
                setOpen(!body.classList.contains('ent-nav-open'));
                return;
            }
            setCollapsed(!root.classList.contains('ent-collapsed'));
        });

        if (backdrop) {
            backdrop.addEventListener('click', function (e) {
                e.stopImmediatePropagation();
                setOpen(false);
            });
        }

        if (sidebar) {
            sidebar.addEventListener('click', function (e) {
                var link = e.target.closest ? e.target.closest('a.ent-link') : null;
                if (link && mobile.matches) setOpen(false);
            });
        }

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && body.classList.contains('ent-nav-open')) {
                e.stopImmediatePropagation();
                setOpen(false);
                toggle.focus();
            }
        });

        var onChange = function () { setOpen(false); };
        if (mobile.addEventListener) {
            mobile.addEventListener('change', onChange);
        } else if (mobile.addListener) {
            mobile.addListener(onChange);
        }

        if (!mobile.matches) {
            toggle.setAttribute('aria-expanded', root.classList.contains('ent-collapsed') ? 'false' : 'true');
        }
        return true;
    }

    /* ---------- search ----------
       [data-ent-search]                       filters sidebar links (.ent-link) by label
       [data-ent-filter="<css selector>"]      filters rows/items matching the selector by text
       "/" or Ctrl/Cmd+K focuses the first search input on the page */
    function initSearch() {
        var inputs = document.querySelectorAll('[data-ent-search], [data-ent-filter]');
        if (!inputs.length) return;

        Array.prototype.forEach.call(inputs, function (input) {
            var targetSelector = input.getAttribute('data-ent-filter');
            var isNav = !targetSelector;

            function items() {
                if (isNav) {
                    return document.querySelectorAll('#entSidebar .ent-nav > li, #entSidebar a.ent-link');
                }
                return document.querySelectorAll(targetSelector);
            }

            function run() {
                var q = norm(input.value);
                var list = items();
                var shown = 0;

                Array.prototype.forEach.call(list, function (el) {
                    if (isNav && el.tagName === 'LI' && el.querySelector('a.ent-link')) return;
                    if (isNav && el.classList.contains('ent-nav__group')) return;

                    var match = q === '' || norm(el.textContent).indexOf(q) !== -1;
                    el.hidden = !match;
                    if (match) shown++;
                });

                if (isNav) {
                    Array.prototype.forEach.call(document.querySelectorAll('#entSidebar .ent-nav > li'), function (li) {
                        var link = li.querySelector('a.ent-link');
                        if (link) li.hidden = link.hidden;
                    });
                }

                var empty = input.getAttribute('data-ent-empty');
                if (empty) {
                    var node = document.querySelector(empty);
                    if (node) node.hidden = !(q !== '' && shown === 0);
                }
            }

            input.addEventListener('input', debounce(run, 80));
            input.addEventListener('keydown', function (e) {
                if (e.key === 'Escape' && input.value) {
                    input.value = '';
                    run();
                }
            });
        });

        document.addEventListener('keydown', function (e) {
            var tag = (e.target && e.target.tagName) || '';
            var typing = /^(INPUT|TEXTAREA|SELECT)$/.test(tag) || (e.target && e.target.isContentEditable);
            var hotkey = (e.key === '/' && !typing) || ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k');
            if (!hotkey) return;
            var first = document.querySelector('[data-ent-search], [data-ent-filter]');
            if (!first) return;
            e.preventDefault();
            first.focus();
            if (first.select) first.select();
        });
    }

    /* ---------- legacy: topbar scroll state ---------- */
    function initTopbar() {
        var bar = document.querySelector('.bp-topbar');
        if (!bar) return;

        function onScroll() {
            bar.classList.toggle('is-scrolled', window.scrollY > 4);
        }

        window.addEventListener('scroll', onScroll, { passive: true });
        onScroll();
    }

    /* ---------- legacy: pipeline rail ---------- */
    function initPipeline() {
        var list = document.querySelector('.bp-rail__list');
        if (!list) return;

        var nodes = list.querySelectorAll('.bp-node');
        if (!nodes.length) return;

        var active = list.querySelector('.bp-node.is-active');

        function dotCenter(node, horizontal, listRect) {
            var rect = node.querySelector('.bp-node__dot').getBoundingClientRect();
            return horizontal
                ? rect.left - listRect.left + rect.width / 2
                : rect.top - listRect.top + rect.height / 2;
        }

        function measure() {
            var horizontal = window.getComputedStyle(list).flexDirection === 'row';
            var listRect = list.getBoundingClientRect();
            var first = dotCenter(nodes[0], horizontal, listRect);
            var last = dotCenter(nodes[nodes.length - 1], horizontal, listRect);
            var current = active ? dotCenter(active, horizontal, listRect) : first;

            return {
                start: first,
                end: last,
                fill: Math.max(0, current - first)
            };
        }

        function apply(values, animate) {
            list.style.setProperty('--bp-start', values.start + 'px');
            list.style.setProperty('--bp-end', values.end + 'px');

            if (!animate) {
                list.style.setProperty('--bp-fill', values.fill + 'px');
                return;
            }

            list.style.setProperty('--bp-fill', '0px');
            window.requestAnimationFrame(function () {
                window.requestAnimationFrame(function () {
                    list.style.setProperty('--bp-fill', values.fill + 'px');
                });
            });
        }

        apply(measure(), true);

        window.addEventListener('resize', debounce(function () {
            apply(measure(), false);
        }, 120));

        if (document.fonts && document.fonts.ready) {
            document.fonts.ready.then(function () {
                apply(measure(), false);
            });
        }
    }

    /* ---------- flash messages ---------- */
    function initFlash() {
        var items = document.querySelectorAll('[data-bp-autohide]');
        Array.prototype.forEach.call(items, function (el) {
            window.setTimeout(function () {
                if (!document.body.contains(el)) return;
                if (window.bootstrap && window.bootstrap.Alert) {
                    window.bootstrap.Alert.getOrCreateInstance(el).close();
                } else {
                    el.remove();
                }
            }, 6000);
        });
    }

    /* Bind the shell immediately when its markup is already parsed, so these
       handlers run ahead of any later inline script bound to the same elements. */
    var shellReady = initShell();

    document.addEventListener('DOMContentLoaded', function () {
        if (!shellReady) initShell();
        initSearch();
        initTopbar();
        initPipeline();
        initFlash();
    });
})();