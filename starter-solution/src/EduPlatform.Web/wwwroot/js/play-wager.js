// DecodeHall DH-1: "wager before you answer" (creative_feature.md §2.1).
// The answer step stays disabled until a chip level is picked. This is a UX nudge only:
// the server validates the wager and stores one attempt per drill regardless.
(function () {
    const form = document.getElementById('guess-form');
    if (!form) return;

    const step = document.getElementById('answer-step');
    const chips = form.querySelectorAll('input[name="Chips"]');

    function sync() {
        const picked = Array.from(chips).some(c => c.checked);
        step.disabled = !picked;
        step.classList.toggle('is-locked', !picked);
        if (picked) {
            const box = step.querySelector('textarea');
            if (box && document.activeElement && document.activeElement.name === 'Chips') box.focus();
        }
    }

    chips.forEach(c => c.addEventListener('change', sync));
    sync();

    // Double-submit guard: the second POST would be rejected as "already answered" anyway.
    form.addEventListener('submit', () => {
        const btn = form.querySelector('button[type="submit"]');
        if (btn) { btn.disabled = true; btn.textContent = 'Checking…'; }
    });
})();
