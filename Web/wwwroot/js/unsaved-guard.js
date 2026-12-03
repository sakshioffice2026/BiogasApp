(function () {
    "use strict";

    // Forms that should warn before the user leaves with unsaved changes.
    var SELECTOR = "form.pj-form, form.fs-form, form[data-mx-form], form[data-unsaved-guard]";
    var forms = document.querySelectorAll(SELECTOR);
    if (!forms.length) { return; }

    var dirty = false;
    var submitting = false;

    function markDirty(e) {
        if (e && e.target && e.target.type === "hidden") { return; }
        dirty = true;
    }

    forms.forEach(function (form) {
        form.addEventListener("input", markDirty);
        form.addEventListener("change", markDirty);

        form.addEventListener("submit", function () {
            submitting = true;
            dirty = false;
        });

        // Preset or wizard buttons that fill fields still raise input events, so nothing else is needed.
    });

    window.addEventListener("beforeunload", function (e) {
        if (!dirty || submitting) { return; }
        e.preventDefault();
        e.returnValue = "";
    });

    // Ask before following an in-page link that would drop the entered values.
    document.addEventListener("click", function (e) {
        if (!dirty || submitting) { return; }

        var link = e.target.closest ? e.target.closest("a[href]") : null;
        if (!link) { return; }

        var href = link.getAttribute("href") || "";
        if (href.charAt(0) === "#" || href.indexOf("javascript:") === 0) { return; }
        if (link.target === "_blank") { return; }

        // Links inside the form itself (Cancel, Back) are handled by the user's intent.
        var message = "You have unsaved changes. If you leave this page they will be lost.\n\nLeave without saving?";
        if (!window.confirm(message)) {
            e.preventDefault();
            e.stopPropagation();
        } else {
            dirty = false;
        }
    }, true);
})();
