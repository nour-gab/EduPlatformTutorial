/**
 * admin-dashboard.js — Chart.js setup for the admin dashboard (Ch.20 §20.4, §20.7).
 * Data is embedded server-side as JSON in #dashboard-data (no extra request).
 */
(function () {
    'use strict';
    var el = document.getElementById('dashboard-data');
    if (!el || typeof Chart === 'undefined') return;
    var data = JSON.parse(el.textContent);

    // UI-1: charts follow the theme (Poppins, ink outlines, pastel fills) and respect reduced motion.
    var css = getComputedStyle(document.documentElement);
    var ink = css.getPropertyValue('--ink').trim() || '#24204A';
    Chart.defaults.font.family = css.getPropertyValue('--bs-body-font-family').trim() || 'Poppins, sans-serif';
    Chart.defaults.color = ink;
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) Chart.defaults.animation = false;

    var enrollCanvas = document.getElementById('enrollmentsChart');
    if (enrollCanvas) {
        new Chart(enrollCanvas, {
            type: 'bar',
            data: {
                labels: data.enrollments.dates.map(function (d) {
                    return new Date(d + 'T00:00:00Z').toLocaleDateString('en-US', { day: 'numeric', month: 'short', timeZone: 'UTC' });
                }),
                datasets: [{ label: 'Enrollments', data: data.enrollments.counts, backgroundColor: css.getPropertyValue('--purple').trim() || '#D9BCFA', borderColor: ink, borderWidth: 1.5, borderRadius: 6 }]
            },
            options: {
                plugins: { legend: { display: false } },
                scales: { x: { grid: { display: false } }, y: { beginAtZero: true, ticks: { precision: 0 } } }
            }
        });
    }

    var catCanvas = document.getElementById('categoriesChart');
    if (catCanvas) {
        new Chart(catCanvas, {
            type: 'bar',
            data: {
                labels: data.categories.names,
                datasets: [{
                    label: 'Revenue (USD)',
                    data: data.categories.revenue,
                    backgroundColor: data.categories.colors,
                    borderColor: ink,
                    borderWidth: 1.5,
                    borderRadius: 6
                }]
            },
            options: {
                indexAxis: 'y',
                plugins: { legend: { display: false } },
                scales: { x: { beginAtZero: true }, y: { grid: { display: false } } }
            }
        });
    }
})();
