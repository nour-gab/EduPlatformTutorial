// site.js — Ch.14: HTMX active chip tracking
// HTMX hx-push-url updates the URL; we sync the .active class on the chips.

document.addEventListener('htmx:afterRequest', function (e) {
    var url = e.detail.pathInfo ? e.detail.pathInfo.requestPath : '';
    var params = new URLSearchParams(url.split('?')[1] || '');
    var activeSlug = params.get('categorySlug') || '';

    document.querySelectorAll('.category-chip').forEach(function (chip) {
        var chipSlug = new URLSearchParams((chip.getAttribute('href') || '').split('?')[1]).get('categorySlug') || '';
        chip.classList.toggle('active', chipSlug === activeSlug);
    });
});

// Ch.14 §14.6.1 — popstate: re-render grid when user presses back/forward
window.addEventListener('popstate', function () {
    var params = new URLSearchParams(window.location.search);
    var categorySlug = params.get('categorySlug') || '';
    var grid = document.getElementById('popular-grid');
    if (grid) {
        htmx.ajax('GET', '/Home/PopularGrid?categorySlug=' + encodeURIComponent(categorySlug), { target: grid, swap: 'innerHTML' });
    }
});


// UI-1: icon rail slides in on small screens (burger button in the top bar).
(function () {
    var btn = document.getElementById('rail-toggle');
    var rail = document.getElementById('rail');
    if (!btn || !rail) return;
    var desktop = window.matchMedia('(min-width: 992px)');
    btn.setAttribute('aria-expanded', desktop.matches ? 'true' : 'false');
    btn.addEventListener('click', function () {
        // Desktop: hide/show the rail. Phone/tablet: slide it over the page.
        var open = desktop.matches
            ? !document.body.classList.toggle('rail-hidden')
            : rail.classList.toggle('is-open');
        btn.setAttribute('aria-expanded', open ? 'true' : 'false');
    });
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && rail.classList.contains('is-open')) {
            rail.classList.remove('is-open');
            btn.setAttribute('aria-expanded', 'false');
            btn.focus();
        }
    });
})();
