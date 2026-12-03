(function () {
    'use strict';

    var form = document.getElementById('riskForm');
    if (!form) { return; }

    var runBtn = document.getElementById('riskRun');
    var statusEl = document.getElementById('riskStatus');
    var rangesBody = document.getElementById('riskRanges');
    var casesBody = document.getElementById('riskCases');
    var itemsBody = document.getElementById('riskItems');
    var emptyEl = document.getElementById('riskEmpty');
    var canvas = document.getElementById('riskTornado');

    var chart = null;
    var lastResult = null;

    var METRICS = {
        npv: { name: 'NPV', digits: 0, unit: '', get: function (m) { return m.npv; } },
        irr: { name: 'IRR', digits: 2, unit: '%', get: function (m) { return m.irrPercent; } }
    };

    // ---------------------------------------------------------------- helpers

    function fmt(value, digits) {
        if (value === null || value === undefined || isNaN(value)) { return 'n/a'; }
        return Number(value).toLocaleString(undefined, {
            minimumFractionDigits: digits,
            maximumFractionDigits: digits
        });
    }

    function pct(value) {
        return (value > 0 ? '+' : '') + value + '%';
    }

    function setStatus(message, isError) {
        statusEl.textContent = message || '';
        statusEl.classList.toggle('text-danger', !!isError);
    }

    function selectedMetric() {
        var checked = document.querySelector('input[name="riskMetric"]:checked');
        return METRICS[checked ? checked.value : 'npv'];
    }

    function addRow(tbody, cells) {
        var tr = document.createElement('tr');
        cells.forEach(function (c, i) {
            var td = document.createElement('td');
            td.textContent = c;
            if (i > 0) { td.className = 'text-end'; }
            tr.appendChild(td);
        });
        tbody.appendChild(tr);
    }

    // ---------------------------------------------------------------- request

    function readRanges() {
        var ranges = [];
        var rows = rangesBody.querySelectorAll('tr');

        for (var i = 0; i < rows.length; i++) {
            var tr = rows[i];
            var low = parseFloat(tr.querySelector('.js-low').value);
            var high = parseFloat(tr.querySelector('.js-high').value);

            if (isNaN(low) || isNaN(high)) {
                setStatus('Enter a number in every range field.', true);
                return null;
            }
            if (low <= -100 || high <= -100) {
                setStatus('A decrease cannot be 100% or more.', true);
                return null;
            }

            ranges.push({
                key: tr.getAttribute('data-key'),
                label: tr.getAttribute('data-label'),
                lowPercent: low,
                highPercent: high
            });
        }
        return ranges;
    }

    function readNumber(id, label, min, max) {
        var value = parseFloat(document.getElementById(id).value);
        if (isNaN(value) || value < min || value > max) {
            setStatus(label + ' must be between ' + min + ' and ' + max + '.', true);
            return null;
        }
        return value;
    }

    function readInputs() {
        var cbg = readNumber('riskCbg', 'CBG price', 0, 1000000);
        var fom = cbg === null ? null : readNumber('riskFom', 'FOM price', 0, 1000000);
        var disc = fom === null ? null : readNumber('riskDisc', 'Discount rate', 0, 100);
        var life = disc === null ? null : readNumber('riskLife', 'Project life', 1, 50);
        var debt = life === null ? null : readNumber('riskDebt', 'Debt ratio', 0, 100);
        var rate = debt === null ? null : readNumber('riskInt', 'Interest rate', 0, 100);

        if (rate === null) { return null; }

        return {
            cbgSellingPricePerKg: cbg,
            fomSellingPricePerTon: fom,
            discountRatePercent: disc,
            projectLifeYears: Math.round(life),
            debtRatioPercent: debt,
            interestRatePercent: rate
        };
    }

    function run() {
        var ranges = readRanges();
        if (!ranges) { return; }

        var inputs = readInputs();
        if (!inputs) { return; }

        var tokenInput = form.querySelector('input[name="__RequestVerificationToken"]');
        var headers = { 'Content-Type': 'application/json' };
        if (tokenInput) { headers.RequestVerificationToken = tokenInput.value; }

        var payload = {
            projectId: form.getAttribute('data-project-id'),
            runId: form.getAttribute('data-run-id') || null,
            financialInputs: inputs,
            ranges: ranges
        };

        runBtn.disabled = true;
        setStatus('Running analysis...', false);

        fetch(form.getAttribute('data-url'), {
            method: 'POST',
            headers: headers,
            credentials: 'same-origin',
            body: JSON.stringify(payload)
        })
            .then(function (res) {
                if (res.ok) { return res.json(); }
                return res.json().catch(function () { return {}; }).then(function (body) {
                    throw new Error(body && body.error ? body.error : 'HTTP ' + res.status);
                });
            })
            .then(function (result) {
                lastResult = result;
                render(result);
                setStatus('Done.', false);
            })
            .catch(function (err) {
                var msg = err && err.message && err.message.indexOf('HTTP') !== 0
                    ? err.message
                    : 'Analysis failed. Check the inputs and try again.';
                setStatus(msg, true);
            })
            .then(function () {
                runBtn.disabled = false;
            });
    }

    // ---------------------------------------------------------------- render

    function render(result) {
        renderBase(result.base);
        renderCases(result.cases || []);
        renderItems(result.items || []);
        drawChart(result);
    }

    function renderBase(base) {
        var map = {
            irr: fmt(base.irrPercent, 2) + (base.irrPercent == null ? '' : '%'),
            npv: fmt(base.npv, 0),
            payback: fmt(base.paybackYears, 2),
            dscr: fmt(base.minDscr, 2)
        };
        Object.keys(map).forEach(function (key) {
            var el = document.querySelector('[data-base="' + key + '"]');
            if (el) { el.textContent = map[key]; }
        });
    }

    function renderCases(cases) {
        casesBody.textContent = '';
        cases.forEach(function (c) {
            var m = c.metrics;
            addRow(casesBody, [c.name, fmt(m.irrPercent, 2), fmt(m.npv, 0), fmt(m.paybackYears, 2), fmt(m.minDscr, 2)]);
        });
    }

    function renderItems(items) {
        itemsBody.textContent = '';
        items.forEach(function (i) {
            addRow(itemsBody, [
                i.label + ' (' + pct(i.lowPercent) + ' / ' + pct(i.highPercent) + ')',
                fmt(i.atLow.irrPercent, 2),
                fmt(i.atHigh.irrPercent, 2),
                fmt(i.atLow.npv, 0),
                fmt(i.atHigh.npv, 0)
            ]);
        });
    }

    // ---------------------------------------------------------------- chart

    function destroyChart() {
        if (chart) { chart.destroy(); chart = null; }
    }

    function drawChart(result) {
        var cfg = selectedMetric();
        var base = cfg.get(result.base);

        destroyChart();

        if (typeof Chart === 'undefined') {
            emptyEl.textContent = 'Chart library is not loaded. Tables below still show the results.';
            emptyEl.classList.remove('d-none');
            return;
        }
        if (base === null || base === undefined) {
            emptyEl.textContent = cfg.name + ' is not available for the base case.';
            emptyEl.classList.remove('d-none');
            return;
        }

        var rows = (result.items || []).map(function (item) {
            var lo = cfg.get(item.atLow);
            var hi = cfg.get(item.atHigh);
            var ok = lo !== null && lo !== undefined && hi !== null && hi !== undefined;
            var dLo = ok ? lo - base : 0;
            var dHi = ok ? hi - base : 0;
            return {
                label: item.label + ' (' + pct(item.lowPercent) + ' / ' + pct(item.highPercent) + ')',
                below: Math.min(dLo, dHi, 0),
                above: Math.max(dLo, dHi, 0)
            };
        });

        // Largest total swing on top for the selected metric.
        rows.sort(function (a, b) {
            return (b.above - b.below) - (a.above - a.below);
        });

        emptyEl.classList.add('d-none');

        chart = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: rows.map(function (r) { return r.label; }),
                datasets: [
                    { label: 'Below base', data: rows.map(function (r) { return r.below; }), backgroundColor: '#d9534f' },
                    { label: 'Above base', data: rows.map(function (r) { return r.above; }), backgroundColor: '#2e9d5b' }
                ]
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                maintainAspectRatio: false,
                scales: {
                    x: { stacked: true, title: { display: true, text: 'Change in ' + cfg.name + ' vs base' } },
                    y: { stacked: true }
                },
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: {
                        filter: function (item) { return item.raw !== 0; },
                        callbacks: {
                            label: function (ctx) {
                                var v = ctx.raw;
                                return ctx.dataset.label + ': ' + (v > 0 ? '+' : '') + fmt(v, cfg.digits) + cfg.unit +
                                    ' (result ' + fmt(base + v, cfg.digits) + cfg.unit + ')';
                            }
                        }
                    }
                }
            }
        });
    }

    // ---------------------------------------------------------------- events

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        run();
    });

    document.querySelectorAll('input[name="riskMetric"]').forEach(function (radio) {
        radio.addEventListener('change', function () {
            if (lastResult) { drawChart(lastResult); }
        });
    });

    run();
})();
