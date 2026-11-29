/**
 * admin-dashboard.js — Chart.js setup for the admin dashboard (Ch.20 §20.4, §20.7).
 * Data is embedded server-side as JSON in #dashboard-data (no extra request).
 */
(function () {
    'use strict';
    var el = document.getElementById('dashboard-data');
    if (!el || typeof Chart === 'undefined') return;
    var data = JSON.parse(el.textContent);

    var enrollCanvas = document.getElementById('enrollmentsChart');
    if (enrollCanvas) {
        new Chart(enrollCanvas, {
            type: 'bar',
            data: {
                labels: data.enrollments.dates.map(function (d) {
                    return new Date(d + 'T00:00:00Z').toLocaleDateString('en-US', { day: 'numeric', month: 'short', timeZone: 'UTC' });
                }),
                datasets: [{ label: 'Enrollments', data: data.enrollments.counts, backgroundColor: '#43A047', borderRadius: 4 }]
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
                    borderColor: '#2E7D32',
                    borderWidth: 1,
                    borderRadius: 4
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
