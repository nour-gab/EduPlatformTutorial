/**
 * wizard.js — Instructor course wizard (Ch.19 §19.4–19.5).
 * - Next/Back buttons move between Bootstrap pill tabs.
 * - Slug auto-fills from the title until the user edits it.
 * - Lesson rows are cloned from a server-rendered <template> (same markup as the
 *   LessonRow editor template) and renumbered so names stay Lessons[0..n-1].
 * - The Review tab shows a live summary.
 */
(function () {
    'use strict';

    var form = document.getElementById('wizard-form');
    if (!form) return;

    // ── Tabs ──────────────────────────────────────────────────────────────────
    var tabButtons = Array.prototype.slice.call(document.querySelectorAll('#wizard-tabs .nav-link'));

    function activeIndex() {
        return tabButtons.findIndex(function (b) { return b.classList.contains('active'); });
    }

    function goTo(index) {
        if (index < 0 || index >= tabButtons.length) return;
        bootstrap.Tab.getOrCreateInstance(tabButtons[index]).show();
    }

    form.addEventListener('click', function (e) {
        if (e.target.closest('[data-wizard-next]')) goTo(activeIndex() + 1);
        if (e.target.closest('[data-wizard-prev]')) goTo(activeIndex() - 1);
    });

    // ── Slug from title ───────────────────────────────────────────────────────
    var title = form.querySelector('[name="Title"]');
    var slug = document.getElementById('slug-input');
    var slugTouched = slug && slug.value.length > 0;

    if (title && slug) {
        slug.addEventListener('input', function () { slugTouched = true; });
        title.addEventListener('input', function () {
            if (slugTouched) return;
            slug.value = title.value.toLowerCase().trim()
                .replace(/[^a-z0-9]+/g, '-')
                .replace(/^-+|-+$/g, '');
        });
    }

    // ── Lesson rows ───────────────────────────────────────────────────────────
    var container = document.getElementById('lessons-container');
    var template = document.getElementById('lesson-row-template');

    function renumber() {
        container.querySelectorAll('.lesson-row').forEach(function (row, i) {
            row.querySelectorAll('[name]').forEach(function (el) {
                el.name = el.name.replace(/^Lessons\[[^\]]*\]/, 'Lessons[' + i + ']');
            });
            var badge = row.querySelector('.lesson-number');
            if (badge) badge.textContent = '#' + (i + 1);
        });
    }

    document.getElementById('add-lesson-btn').addEventListener('click', function () {
        container.appendChild(template.content.cloneNode(true));
        renumber();
        var rows = container.querySelectorAll('.lesson-row');
        rows[rows.length - 1].querySelector('input[type="text"]').focus();
    });

    container.addEventListener('click', function (e) {
        var btn = e.target.closest('.remove-lesson-btn');
        if (!btn) return;
        btn.closest('.lesson-row').remove();
        renumber();
    });

    // ── Review summary ────────────────────────────────────────────────────────
    function fieldText(name) {
        var el = form.querySelector('[name="' + name + '"]');
        if (!el) return '';
        if (el.tagName === 'SELECT') return el.selectedIndex >= 0 && el.value ? el.options[el.selectedIndex].text : '—';
        return el.value || '—';
    }

    var reviewTab = tabButtons[tabButtons.length - 1];
    reviewTab.addEventListener('shown.bs.tab', function () {
        ['Title', 'Slug', 'CategoryId', 'PriceAmount', 'PriceCurrency'].forEach(function (name) {
            var dd = form.querySelector('[data-summary="' + name + '"]');
            if (dd) dd.textContent = fieldText(name);
        });
        var titled = Array.prototype.filter.call(
            container.querySelectorAll('.lesson-row input[type="text"]'),
            function (i) { return i.value.trim().length > 0; }).length;
        form.querySelector('[data-summary="LessonCount"]').textContent =
            titled + (titled === 0 ? ' (add at least one before publishing)' : '');
    });
})();
