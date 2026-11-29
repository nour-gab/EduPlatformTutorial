// wwwroot/js/lesson-progress.js — Ch.18 §18.4 (wired up in Ch.21)
// While the lesson page is open and visible, send a 1-minute study heartbeat every 60 s.
// The server clamps the value and adds it to CourseProgress + the WeeklyActivity rollup.
(function () {
    'use strict';
    var player = document.getElementById('lesson-player');
    var token = document.querySelector('input[name="__RequestVerificationToken"]');
    if (!player || !token) return;

    setInterval(function () {
        if (document.visibilityState !== 'visible') return; // background tabs don't count
        fetch('/MyCourses/RecordProgress', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: new URLSearchParams({
                courseSlug: player.dataset.courseSlug,
                lessonId: player.dataset.lessonId,
                minutes: 1,
                __RequestVerificationToken: token.value
            })
        });
    }, 60000);
})();
