let revealObserver = null;
let countersDone = false;

export function initPage() {
    setupReveal();
    animateCounters();
}

function setupReveal() {
    if (revealObserver) {
        revealObserver.disconnect();
    }

    const targets = document.querySelectorAll('.reveal');
    if (!targets.length) return;

    if (!('IntersectionObserver' in window)) {
        targets.forEach(el => el.classList.add('is-visible'));
        return;
    }

    revealObserver = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('is-visible');
                revealObserver.unobserve(entry.target);
            }
        });
    }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });

    targets.forEach(el => revealObserver.observe(el));
}

function animateCounters() {
    if (countersDone) return;

    const counters = document.querySelectorAll('[data-count]');
    if (!counters.length) return;

    countersDone = true;

    counters.forEach(element => {
        const raw = element.getAttribute('data-count') || '';
        const match = raw.match(/^([\d.,]+)(.*)$/);
        if (!match) return;

        const target = parseFloat(match[1].replace(/,/g, ''));
        const suffix = match[2] || '';
        const decimals = match[1].includes('.') ? 1 : 0;
        if (!Number.isFinite(target)) return;

        const duration = 1100;
        const start = performance.now();
        element.textContent = `0${suffix}`;

        const tick = (now) => {
            const progress = Math.min((now - start) / duration, 1);
            const eased = 1 - Math.pow(1 - progress, 3);
            const value = target * eased;
            const formatted = decimals
                ? value.toFixed(decimals)
                : Math.round(value).toLocaleString('en-IN');
            element.textContent = `${formatted}${suffix}`;

            if (progress < 1) {
                requestAnimationFrame(tick);
            } else {
                element.textContent = `${target.toLocaleString('en-IN', {
                    minimumFractionDigits: decimals,
                    maximumFractionDigits: decimals
                })}${suffix}`;
            }
        };

        requestAnimationFrame(tick);
    });
}

export function scrollToId(id) {
    const element = document.getElementById(id);
    if (element) {
        element.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
}
