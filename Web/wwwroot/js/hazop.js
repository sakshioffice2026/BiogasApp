(function () {
    'use strict';

    var root = document.getElementById('hazop-study');
    if (!root) return;

    var studyId = root.getAttribute('data-study-id');
    var readOnly = root.getAttribute('data-readonly') === '1';
    var urls = {
        save: root.getAttribute('data-save-url'),
        add: root.getAttribute('data-add-url'),
        del: root.getAttribute('data-delete-url'),
        status: root.getAttribute('data-status-url'),
        revision: root.getAttribute('data-revision-url'),
        study: root.getAttribute('data-study-page')
    };

    var tokenInput = root.querySelector('input[name="__RequestVerificationToken"]');

    function post(url, body) {
        var headers = { 'Content-Type': 'application/json' };
        if (tokenInput) headers['RequestVerificationToken'] = tokenInput.value;

        return fetch(url, {
            method: 'POST',
            headers: headers,
            credentials: 'same-origin',
            body: JSON.stringify(body)
        }).then(function (res) {
            if (res.ok) return res.json();
            return res.text().then(function (text) {
                throw new Error(text || ('Request failed (' + res.status + ')'));
            });
        });
    }

    function setMsg(el, text, isError) {
        if (!el) return;
        el.textContent = text || '';
        el.classList.toggle('text-danger', !!isError);
        el.classList.toggle('text-muted', !isError);
    }

    function field(row, name) {
        return row.querySelector('[data-f="' + name + '"]');
    }

    function levelClass(level) {
        if (level === 'High') return 'text-bg-danger';
        if (level === 'Medium') return 'text-bg-warning';
        return 'text-bg-success';
    }

    function studyUrl(id, nodeId) {
        var url = urls.study + (urls.study.indexOf('?') >= 0 ? '&' : '?') + 'id=' + encodeURIComponent(id);
        if (nodeId) url += '&nodeId=' + encodeURIComponent(nodeId);
        return url;
    }

    function currentNodeId() {
        var add = root.querySelector('.hz-add');
        return add ? add.getAttribute('data-node-id') : null;
    }

    // ---- dirty tracking
    root.addEventListener('input', function (e) {
        var row = e.target.closest('.hz-row');
        if (row) row.classList.add('is-dirty');
    });
    root.addEventListener('change', function (e) {
        var row = e.target.closest('.hz-row');
        if (row) row.classList.add('is-dirty');
    });

    // ---- actions
    function saveRow(row, btn) {
        var msg = row.querySelector('[data-role="msg"]');
        var statusValue = field(row, 'astatus').value;

        var request = {
            deviationId: row.getAttribute('data-id'),
            causes: field(row, 'causes').value,
            consequences: field(row, 'consequences').value,
            safeguards: field(row, 'safeguards').value,
            severity: parseInt(field(row, 'severity').value, 10),
            likelihood: parseInt(field(row, 'likelihood').value, 10),
            recommendedAction: field(row, 'recommended').value,
            actionOwner: field(row, 'owner').value,
            actionDueDate: field(row, 'due').value || null,
            actionStatus: statusValue || null,
            isReviewed: field(row, 'reviewed').checked
        };

        btn.disabled = true;
        setMsg(msg, 'Saving...', false);

        post(urls.save, request).then(function (saved) {
            var score = row.querySelector('[data-role="score"]');
            var level = row.querySelector('[data-role="level"]');
            if (score) score.textContent = saved.riskScore;
            if (level) {
                level.textContent = saved.riskLevel;
                level.className = 'badge ' + levelClass(saved.riskLevel);
            }
            row.classList.remove('is-dirty');
            setMsg(msg, 'Saved.', false);
        }).catch(function (err) {
            setMsg(msg, err.message, true);
        }).then(function () {
            btn.disabled = false;
        });
    }

    function deleteRow(row, btn) {
        if (!window.confirm('Delete this row?')) return;

        var msg = row.querySelector('[data-role="msg"]');
        btn.disabled = true;
        setMsg(msg, 'Deleting...', false);

        post(urls.del, { id: row.getAttribute('data-id') }).then(function () {
            row.parentNode.removeChild(row);
        }).catch(function (err) {
            setMsg(msg, err.message, true);
            btn.disabled = false;
        });
    }

    function addRow(btn) {
        var box = btn.closest('.hz-add');
        var msg = document.getElementById('hz-add-msg');

        var request = {
            hazopNodeId: box.getAttribute('data-node-id'),
            guideWord: box.querySelector('[data-a="guide"]').value,
            parameter: box.querySelector('[data-a="parameter"]').value,
            deviation: box.querySelector('[data-a="deviation"]').value || null
        };

        btn.disabled = true;
        setMsg(msg, 'Adding...', false);

        post(urls.add, request).then(function () {
            window.location.href = studyUrl(studyId, request.hazopNodeId);
        }).catch(function (err) {
            setMsg(msg, err.message, true);
            btn.disabled = false;
        });
    }

    function setStatus(btn) {
        var msg = document.getElementById('hz-status-msg');
        var remarks = document.getElementById('hz-remarks');

        var request = {
            studyId: studyId,
            status: btn.getAttribute('data-status'),
            remarks: remarks ? (remarks.value || null) : null
        };

        btn.disabled = true;
        setMsg(msg, 'Updating...', false);

        post(urls.status, request).then(function () {
            window.location.href = studyUrl(studyId, currentNodeId());
        }).catch(function (err) {
            setMsg(msg, err.message, true);
            btn.disabled = false;
        });
    }

    function newRevision(btn) {
        if (!window.confirm('Create a new HAZOP revision from this study?')) return;

        btn.disabled = true;

        post(urls.revision, { id: studyId }).then(function (res) {
            window.location.href = studyUrl(res.id, null);
        }).catch(function (err) {
            window.alert(err.message);
            btn.disabled = false;
        });
    }

    root.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-hz]');
        if (!btn || !root.contains(btn)) return;

        var action = btn.getAttribute('data-hz');
        var row = btn.closest('.hz-row');

        if (action === 'new-revision') return newRevision(btn);
        if (readOnly) return;

        if (action === 'save' && row) return saveRow(row, btn);
        if (action === 'delete' && row) return deleteRow(row, btn);
        if (action === 'add') return addRow(btn);
        if (action === 'status') return setStatus(btn);
    });

    window.addEventListener('beforeunload', function (e) {
        if (root.querySelector('.hz-row.is-dirty')) {
            e.preventDefault();
            e.returnValue = '';
        }
    });
})();
