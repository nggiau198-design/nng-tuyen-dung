// UI interactions: theme, scroll effects, reveal animations, count-up, spotlight, toast, forms.
(() => {
    const html = document.documentElement;
    const reducedMQ = window.matchMedia('(prefers-reduced-motion: reduce)');
    // Motion is off when the OS asks for it or the visitor turned "Hiệu ứng động" off
    const motionOff = () => reducedMQ.matches || html.dataset.motion === 'off';
    const canHover = window.matchMedia('(hover: hover) and (pointer: fine)').matches;

    // ---------- Theme: mode (light / dark / auto) × colour theme × motion, saved per browser ----------
    const PREFS_KEY = 'nng-ui';
    const prefs = { mode: 'dark', accent: 'aurora', motion: 'on' };
    try { Object.assign(prefs, JSON.parse(localStorage.getItem(PREFS_KEY) || '{}')); } catch { /* storage blocked */ }
    const savePrefs = () => { try { localStorage.setItem(PREFS_KEY, JSON.stringify(prefs)); } catch { /* storage blocked */ } };
    const systemLight = window.matchMedia('(prefers-color-scheme: light)');
    const resolvedTheme = () => prefs.mode === 'auto' ? (systemLight.matches ? 'light' : 'dark') : prefs.mode;

    const syncThemeControls = () => {
        document.querySelectorAll('[data-set-mode]').forEach(b => {
            const on = b.dataset.setMode === prefs.mode;
            b.classList.toggle('active', on);
            b.setAttribute('aria-pressed', on);
        });
        document.querySelectorAll('[data-set-accent]').forEach(b => {
            const on = b.dataset.setAccent === prefs.accent;
            b.classList.toggle('active', on);
            b.setAttribute('aria-pressed', on);
        });
        document.querySelectorAll('[data-set-motion]').forEach(i => { i.checked = prefs.motion !== 'off'; });
    };
    const applyPrefs = () => {
        const theme = resolvedTheme();
        html.dataset.theme = theme;
        html.dataset.accent = prefs.accent;
        if (prefs.motion === 'off') html.dataset.motion = 'off'; else delete html.dataset.motion;
        document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme === 'light' ? '#f6f6fb' : '#0b0a1f');
        syncThemeControls();
    };

    // Swap the look with a circular reveal from the clicked control (View Transitions), or a quick cross-fade
    const changeLook = (update, origin) => {
        const apply = () => { update(); savePrefs(); applyPrefs(); };
        if (!document.startViewTransition || motionOff()) {
            html.classList.add('theme-switching');
            apply();
            setTimeout(() => html.classList.remove('theme-switching'), 480);
            return;
        }
        const cls = origin ? 'theme-vt' : 'accent-vt';
        if (origin) {
            const r = origin.getBoundingClientRect();
            const x = r.left + r.width / 2, y = r.top + r.height / 2;
            html.style.setProperty('--vt-x', `${x}px`);
            html.style.setProperty('--vt-y', `${y}px`);
            html.style.setProperty('--vt-r', `${Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y))}px`);
        }
        html.classList.add(cls);
        document.startViewTransition(apply).finished.finally(() => html.classList.remove(cls));
    };

    document.querySelectorAll('[data-theme-toggle]').forEach(btn => btn.addEventListener('click', () => {
        changeLook(() => { prefs.mode = resolvedTheme() === 'dark' ? 'light' : 'dark'; }, btn);
    }));
    document.querySelectorAll('[data-set-mode]').forEach(btn => btn.addEventListener('click', () => {
        const mode = btn.dataset.setMode;
        const willChange = (mode === 'auto' ? (systemLight.matches ? 'light' : 'dark') : mode) !== html.dataset.theme;
        changeLook(() => { prefs.mode = mode; }, willChange ? btn : null);
    }));
    document.querySelectorAll('[data-set-accent]').forEach(btn => btn.addEventListener('click', () => {
        changeLook(() => { prefs.accent = btn.dataset.setAccent; });
    }));
    document.querySelectorAll('[data-set-motion]').forEach(input => input.addEventListener('change', () => {
        prefs.motion = input.checked ? 'on' : 'off';
        savePrefs();
        applyPrefs();
        document.dispatchEvent(new CustomEvent('nng:motion'));
    }));
    systemLight.addEventListener('change', () => { if (prefs.mode === 'auto') changeLook(() => {}); });
    reducedMQ.addEventListener('change', () => document.dispatchEvent(new CustomEvent('nng:motion')));
    applyPrefs();

    // ---------- Navbar state, scroll progress, back-to-top ----------
    const nav = document.querySelector('.site-nav');
    const progress = document.querySelector('.scroll-progress');
    const toTop = document.querySelector('.to-top');
    let ticking = false;

    // Parallax: [data-parallax="0.1"] frames shift their image (or [data-parallax-target]) by up to 10% of their height
    const parallaxFrames = [...document.querySelectorAll('[data-parallax]')];
    const updateParallax = () => {
        const vh = window.innerHeight;
        const off = motionOff();
        parallaxFrames.forEach(frame => {
            const target = frame.querySelector('[data-parallax-target]') || frame.querySelector(':scope > img');
            if (!target) return;
            if (off) { target.style.translate = ''; return; }
            const r = frame.getBoundingClientRect();
            if (r.bottom < 0 || r.top > vh) return;
            const progress = (r.top + r.height / 2 - vh / 2) / (vh / 2 + r.height / 2);
            const amount = parseFloat(frame.dataset.parallax) || 0.1;
            target.style.translate = `0 ${(-progress * amount * r.height).toFixed(1)}px`;
        });
    };

    const onScroll = () => {
        const y = window.scrollY;
        nav?.classList.toggle('is-scrolled', y > 12);
        toTop?.classList.toggle('is-visible', y > 600);
        if (progress) {
            const max = document.documentElement.scrollHeight - window.innerHeight;
            progress.style.transform = `scaleX(${max > 0 ? y / max : 0})`;
        }
        updateParallax();
        ticking = false;
    };
    const requestTick = () => {
        if (!ticking) { requestAnimationFrame(onScroll); ticking = true; }
    };
    window.addEventListener('scroll', requestTick, { passive: true });
    window.addEventListener('resize', requestTick, { passive: true });
    onScroll();

    toTop?.addEventListener('click', () => window.scrollTo({ top: 0, behavior: motionOff() ? 'auto' : 'smooth' }));

    // ---------- Reveal on scroll (with stagger) ----------
    document.querySelectorAll('[data-stagger]').forEach(group => {
        group.querySelectorAll('[data-reveal]').forEach((el, i) => el.style.setProperty('--i', i));
    });

    const revealEls = document.querySelectorAll('[data-reveal]');
    if (motionOff() || !('IntersectionObserver' in window)) {
        revealEls.forEach(el => el.classList.add('is-visible'));
    } else {
        const io = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                entry.target.classList.add('is-visible');
                io.unobserve(entry.target);
            });
        }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });
        revealEls.forEach(el => io.observe(el));
    }

    // ---------- Count-up numbers: <span data-count="500" data-suffix="+">500+</span> ----------
    const countEls = [...document.querySelectorAll('[data-count]')].filter(el => isFinite(parseFloat(el.dataset.count)));
    const runCount = el => {
        const target = parseFloat(el.dataset.count);
        const suffix = el.dataset.suffix || '';
        const duration = 1600;
        const start = performance.now();
        const step = now => {
            const t = Math.min((now - start) / duration, 1);
            const eased = 1 - Math.pow(1 - t, 4);
            el.textContent = Math.round(target * eased) + suffix;
            if (t < 1) requestAnimationFrame(step);
        };
        requestAnimationFrame(step);
    };
    if (!motionOff() && 'IntersectionObserver' in window) {
        const co = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                runCount(entry.target);
                co.unobserve(entry.target);
            });
        }, { threshold: 0.6 });
        countEls.forEach(el => { el.textContent = '0' + (el.dataset.suffix || ''); co.observe(el); });
    }

    // ---------- Spotlight follows cursor ----------
    if (window.matchMedia('(hover: hover)').matches) {
        document.addEventListener('pointermove', e => {
            const card = e.target.closest?.('.spotlight');
            if (!card) return;
            const r = card.getBoundingClientRect();
            card.style.setProperty('--mx', `${e.clientX - r.left}px`);
            card.style.setProperty('--my', `${e.clientY - r.top}px`);
        }, { passive: true });
    }

    // ---------- Soft glow that trails the pointer ----------
    const glow = document.querySelector('.cursor-glow');
    if (glow && canHover) {
        let gx = innerWidth / 2, gy = innerHeight / 3, tx = gx, ty = gy, glowRaf = 0;
        const glowStep = () => {
            gx += (tx - gx) * 0.08;
            gy += (ty - gy) * 0.08;
            glow.style.transform = `translate(${gx.toFixed(1)}px, ${gy.toFixed(1)}px)`;
            glowRaf = Math.abs(tx - gx) + Math.abs(ty - gy) > 0.5 ? requestAnimationFrame(glowStep) : 0;
        };
        document.addEventListener('pointermove', e => {
            if (motionOff()) return;
            tx = e.clientX; ty = e.clientY;
            glow.classList.add('is-on');
            if (!glowRaf) glowRaf = requestAnimationFrame(glowStep);
        }, { passive: true });
        document.addEventListener('pointerleave', () => glow.classList.remove('is-on'));
    }

    // ---------- Magnetic buttons: pulled slightly toward the pointer ----------
    if (canHover) {
        document.querySelectorAll('.btn-glow, .btn-ghost, .slider-arrow, .social a, .icon-pill').forEach(el => {
            const strength = el.classList.contains('w-100') ? 0.06 : 0.25;
            el.addEventListener('pointermove', e => {
                if (motionOff()) return;
                const r = el.getBoundingClientRect();
                const dx = e.clientX - (r.left + r.width / 2);
                const dy = e.clientY - (r.top + r.height / 2);
                el.style.translate = `${(dx * strength).toFixed(1)}px ${(dy * strength * 1.3).toFixed(1)}px`;
            });
            el.addEventListener('pointerleave', () => { el.style.translate = ''; });
        });
    }

    // ---------- Broken images: thumbnails fall back to placeholder, covers are hidden ----------
    const onBrokenImage = img => {
        if (img.closest('.news-thumb')) {
            img.outerHTML = '<div class="thumb-fallback"><i class="far fa-newspaper"></i></div>';
        } else {
            img.closest('.article-cover')?.remove();
        }
    };
    document.querySelectorAll('.news-thumb img, .article-cover img').forEach(img => {
        if (img.complete && img.naturalWidth === 0) onBrokenImage(img);
        else img.addEventListener('error', () => onBrokenImage(img), { once: true });
    });

    // ---------- Showcase slider ----------
    document.querySelectorAll('[data-slider]').forEach(root => {
        const slides = [...root.querySelectorAll('.slide')];
        const bars = [...root.querySelectorAll('.slider-bar')];
        const counter = root.querySelector('.slider-count .cur');
        const cursor = root.querySelector('.slider-cursor');
        const scope = root.closest('section') || root;
        const TRANSITION_MS = 1300;
        let index = Math.max(0, slides.findIndex(s => s.classList.contains('is-active')));
        let busy = false;

        root.style.setProperty('--interval', `${parseInt(root.dataset.interval, 10) || 6000}ms`);
        const syncAutoplay = () => root.classList.toggle('no-autoplay', motionOff());
        syncAutoplay();
        document.addEventListener('nng:motion', syncAutoplay);

        const go = (to, dir) => {
            to = (to + slides.length) % slides.length;
            if (busy || to === index) return;
            busy = true;
            const from = slides[index];
            const next = slides[to];
            root.dataset.dir = dir || (to > index ? 'next' : 'prev');

            from.classList.remove('is-active');
            from.classList.add('is-leaving');
            from.setAttribute('aria-hidden', 'true');
            next.classList.add('is-active', 'is-entering');
            next.setAttribute('aria-hidden', 'false');
            bars.forEach((bar, i) => {
                bar.classList.toggle('is-active', i === to);
                bar.classList.toggle('is-done', i < to);
            });
            if (counter) {
                counter.textContent = String(to + 1).padStart(2, '0');
                counter.classList.remove('tick');
                void counter.offsetWidth; // restart the tick animation
                counter.classList.add('tick');
            }
            index = to;
            setTimeout(() => {
                from.classList.remove('is-leaving');
                next.classList.remove('is-entering');
                busy = false;
            }, motionOff() ? 0 : TRANSITION_MS);
        };
        const next = () => go(index + 1, 'next');
        const prev = () => go(index - 1, 'prev');

        scope.querySelector('[data-slider-next]')?.addEventListener('click', next);
        scope.querySelector('[data-slider-prev]')?.addEventListener('click', prev);
        bars.forEach((bar, i) => bar.addEventListener('click', e => { e.stopPropagation(); go(i); }));
        root.addEventListener('keydown', e => {
            if (e.key === 'ArrowRight') { e.preventDefault(); next(); }
            if (e.key === 'ArrowLeft') { e.preventDefault(); prev(); }
        });

        // Autoplay is driven by the active progress bar's fill animation
        root.addEventListener('animationend', e => {
            if (e.animationName === 'bar-fill' && !motionOff()) next();
        });

        // Pause while hovered, focused, off-screen or in a background tab
        const state = { hover: false, focus: false, visible: false };
        const syncPause = () => root.classList.toggle('is-paused', state.hover || state.focus || !state.visible || document.hidden);
        root.addEventListener('pointerenter', e => { if (e.pointerType === 'mouse') { state.hover = true; syncPause(); } });
        root.addEventListener('pointerleave', () => { state.hover = false; syncPause(); });
        // Only keyboard focus pauses; a mouse click also focuses the slider but shouldn't stop it
        root.addEventListener('focusin', () => { state.focus = root.matches(':focus-visible') || !!root.querySelector(':focus-visible'); syncPause(); });
        root.addEventListener('focusout', () => { state.focus = false; syncPause(); });
        document.addEventListener('visibilitychange', syncPause);
        if ('IntersectionObserver' in window) {
            new IntersectionObserver(([entry]) => {
                state.visible = entry.isIntersecting;
                // Start fetching the remaining slides once the slider is near
                if (state.visible) slides.forEach(s => { const img = s.querySelector('img'); if (img) img.loading = 'eager'; });
                syncPause();
            }, { threshold: 0.35 }).observe(root);
        } else {
            state.visible = true;
        }
        syncPause();

        // Swipe / drag, or click a half to go back / forward
        let startX = null;
        root.addEventListener('pointerdown', e => {
            if (e.button !== 0 || e.target.closest('.slider-ui')) return;
            startX = e.clientX;
            root.classList.add('is-pressing');
        });
        window.addEventListener('pointerup', e => {
            if (startX === null) return;
            const dx = e.clientX - startX;
            startX = null;
            root.classList.remove('is-pressing');
            if (Math.abs(dx) > 50) {
                dx < 0 ? next() : prev();
            } else if (Math.abs(dx) < 6 && root.contains(e.target)) {
                const r = root.getBoundingClientRect();
                e.clientX < r.left + r.width / 2 ? prev() : next();
            }
        });

        // Cursor-following arrow that eases toward the pointer
        if (cursor && window.matchMedia('(hover: hover)').matches) {
            let tx = 0, ty = 0, x = 0, y = 0, raf = 0;
            const follow = () => {
                x += (tx - x) * 0.18;
                y += (ty - y) * 0.18;
                cursor.style.transform = `translate(${x}px, ${y}px)`;
                raf = Math.abs(tx - x) + Math.abs(ty - y) > 0.2 ? requestAnimationFrame(follow) : 0;
            };
            root.addEventListener('pointermove', e => {
                const r = root.getBoundingClientRect();
                tx = e.clientX - r.left;
                ty = e.clientY - r.top;
                if (!root.classList.contains('cursor-on')) { x = tx; y = ty; }
                root.classList.toggle('cursor-on', !e.target.closest('.slider-ui'));
                cursor.classList.toggle('is-prev', tx < r.width / 2);
                if (!raf) raf = requestAnimationFrame(follow);
            });
            root.addEventListener('pointerleave', () => root.classList.remove('cursor-on'));
        }
    });

    // ---------- Toast ----------
    document.querySelectorAll('.toast-glass').forEach(toast => {
        const close = () => {
            if (toast.classList.contains('is-leaving')) return;
            toast.classList.add('is-leaving');
            toast.addEventListener('animationend', () => toast.remove(), { once: true });
        };
        toast.querySelector('.t-close')?.addEventListener('click', close);
        const ms = parseInt(toast.dataset.autohide, 10);
        if (ms) setTimeout(close, ms);
    });

    // ---------- File drop zone ----------
    document.querySelectorAll('.file-drop').forEach(zone => {
        const input = zone.querySelector('input[type=file]');
        const title = zone.querySelector('.fd-title');
        const sub = zone.querySelector('.fd-sub');
        const defaults = { title: title?.textContent, sub: sub?.textContent };

        const update = () => {
            const file = input.files?.[0];
            zone.classList.toggle('has-file', !!file);
            if (title) title.textContent = file ? file.name : defaults.title;
            if (sub) sub.textContent = file ? `${(file.size / 1024 / 1024).toFixed(2)} MB · ${zone.dataset.changeText || ""}` : defaults.sub;
        };
        input?.addEventListener('change', update);
        ['dragenter', 'dragover'].forEach(ev => zone.addEventListener(ev, () => zone.classList.add('is-drag')));
        ['dragleave', 'drop'].forEach(ev => zone.addEventListener(ev, () => zone.classList.remove('is-drag')));
    });

    // ---------- Loading state on submit ----------
    document.querySelectorAll('form[data-loading]').forEach(form => {
        form.addEventListener('submit', () => {
            const btn = form.querySelector('[type=submit]');
            if (!btn) return;
            btn.classList.add('is-loading');
            btn.innerHTML = `<span class="spinner"></span> ${form.dataset.loading}`;
        });
    });
})();
