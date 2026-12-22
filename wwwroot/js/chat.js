// Q&A chat widget: talks to POST /Chat/Ask, keeps the conversation for this tab (sessionStorage).
(() => {
    const root = document.querySelector('[data-chat]');
    if (!root) return;

    const panel = root.querySelector('.chat-panel');
    const toggle = root.querySelector('[data-chat-toggle]');
    const log = root.querySelector('[data-chat-log]');
    const suggest = root.querySelector('[data-chat-suggest]');
    const form = root.querySelector('[data-chat-form]');
    const input = form.querySelector('input');
    const sendBtn = form.querySelector('button');
    const greeting = root.querySelector('[data-chat-greeting]');
    const starterChips = suggest.innerHTML;
    const txt = root.dataset;
    const STORE = `nng-chat-${txt.lang}`;
    const SEEN = 'nng-chat-seen';

    // turns: { role: 'user' | 'assistant', text, jobs? }
    let turns = [];
    let busy = false;

    const store = {
        load() { try { return JSON.parse(sessionStorage.getItem(STORE) || '[]'); } catch { return []; } },
        save() { try { sessionStorage.setItem(STORE, JSON.stringify(turns.slice(-30))); } catch { /* storage blocked */ } },
        seen() { try { return localStorage.getItem(SEEN) === '1'; } catch { return true; } },
        markSeen() { try { localStorage.setItem(SEEN, '1'); } catch { /* storage blocked */ } },
    };

    // ---------- Rendering ----------
    const escapeHtml = s => s.replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    // Plain text → safe HTML: **bold**, "- " bullets, line breaks, job links and emails
    const format = text => {
        const lines = escapeHtml(text.trim()).split(/\r?\n/);
        let html = '', inList = false;
        for (const raw of lines) {
            const line = raw
                .replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
                .replace(/(^|[\s(])(\/Job\/Detail\/\d+)/g, '$1<a href="$2">$2</a>')
                .replace(/([\w.+-]+@[\w-]+\.[\w.]+)/g, '<a href="mailto:$1">$1</a>');
            const bullet = /^\s*[-•]\s+(.*)$/.exec(line);
            if (bullet) {
                if (!inList) { html += '<ul>'; inList = true; }
                html += `<li>${bullet[1]}</li>`;
            } else {
                if (inList) { html += '</ul>'; inList = false; }
                html += line.trim() ? `<p>${line}</p>` : '';
            }
        }
        return html + (inList ? '</ul>' : '');
    };

    const scrollDown = () => log.scrollTo({ top: log.scrollHeight, behavior: 'smooth' });

    const addMessage = (turn, animate = true) => {
        const el = document.createElement('div');
        el.className = `msg ${turn.role === 'user' ? 'user' : 'bot'}${animate ? ' is-new' : ''}`;
        const bubble = document.createElement('div');
        bubble.className = 'bubble';
        if (turn.role === 'user') bubble.textContent = turn.text;
        else bubble.innerHTML = format(turn.text);
        el.appendChild(bubble);

        if (turn.jobs?.length) {
            const list = document.createElement('div');
            list.className = 'chat-jobs';
            turn.jobs.forEach((j, i) => {
                const a = document.createElement('a');
                a.className = 'chat-job';
                a.href = j.url;
                a.style.setProperty('--d', `${i * 60}ms`);
                a.innerHTML = `<span class="cj-title"></span><span class="cj-meta"><i class="fas fa-location-dot"></i><span class="cj-loc"></span><i class="fas fa-money-bill-wave"></i><span class="cj-sal"></span></span><span class="cj-go">${escapeHtml(txt.txtView)} <i class="fas fa-arrow-right"></i></span>`;
                a.querySelector('.cj-title').textContent = j.title;
                a.querySelector('.cj-loc').textContent = j.location;
                a.querySelector('.cj-sal').textContent = j.salary;
                list.appendChild(a);
            });
            el.appendChild(list);
        }
        log.appendChild(el);
        scrollDown();
    };

    const showTyping = () => {
        const el = document.createElement('div');
        el.className = 'msg bot is-new typing';
        el.innerHTML = '<div class="bubble"><span></span><span></span><span></span></div>';
        log.appendChild(el);
        scrollDown();
        return el;
    };

    const setSuggestions = list => {
        suggest.innerHTML = '';
        (list || []).forEach(s => {
            const b = document.createElement('button');
            b.type = 'button';
            b.className = 'chat-chip';
            b.textContent = s;
            suggest.appendChild(b);
        });
    };

    const renderAll = () => {
        log.querySelectorAll('.msg').forEach(m => m.remove());
        log.appendChild(greeting.content.cloneNode(true));
        turns.forEach(t => addMessage(t, false));
    };

    // ---------- Open / close ----------
    const open = () => {
        root.classList.add('is-open');
        panel.setAttribute('aria-hidden', 'false');
        toggle.setAttribute('aria-expanded', 'true');
        store.markSeen();
        root.classList.remove('has-ping');
        setTimeout(() => { input.focus({ preventScroll: true }); log.scrollTop = log.scrollHeight; }, 250);
    };
    const close = () => {
        root.classList.remove('is-open');
        panel.setAttribute('aria-hidden', 'true');
        toggle.setAttribute('aria-expanded', 'false');
    };
    toggle.addEventListener('click', () => root.classList.contains('is-open') ? close() : open());
    root.querySelector('[data-chat-close]').addEventListener('click', () => { close(); toggle.focus(); });
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && root.classList.contains('is-open')) { close(); toggle.focus(); } });

    root.querySelector('[data-chat-reset]').addEventListener('click', () => {
        turns = [];
        store.save();
        renderAll();
        suggest.innerHTML = starterChips;
        input.focus();
    });

    // ---------- Ask ----------
    const ask = async text => {
        text = text.trim().slice(0, 500);
        if (!text || busy) return;
        busy = true;
        sendBtn.disabled = true;
        input.value = '';

        const history = turns.slice(-10).map(t => ({ role: t.role, text: t.text }));
        const userTurn = { role: 'user', text };
        turns.push(userTurn);
        addMessage(userTurn);
        suggest.innerHTML = '';

        const typing = showTyping();
        const started = performance.now();
        let reply;
        try {
            const res = await fetch(txt.endpoint, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ message: text, history }),
            });
            if (res.status === 429) reply = { answer: txt.txtBusy };
            else if (!res.ok) throw new Error(res.status);
            else reply = await res.json();
        } catch {
            reply = { answer: txt.txtError };
        }
        // Let the typing dots show briefly even for instant answers
        const wait = 500 - (performance.now() - started);
        if (wait > 0) await new Promise(r => setTimeout(r, wait));

        typing.remove();
        const botTurn = { role: 'assistant', text: reply.answer || txt.txtError, jobs: reply.jobs || [] };
        turns.push(botTurn);
        addMessage(botTurn);
        setSuggestions(reply.suggestions);
        store.save();

        busy = false;
        sendBtn.disabled = false;
        if (root.classList.contains('is-open')) input.focus({ preventScroll: true });
    };

    form.addEventListener('submit', e => { e.preventDefault(); ask(input.value); });
    suggest.addEventListener('click', e => {
        const chip = e.target.closest('.chat-chip');
        if (chip) ask(chip.textContent);
    });

    // ---------- Init ----------
    turns = store.load();
    renderAll();
    if (turns.length) suggest.innerHTML = '';
    if (!store.seen()) root.classList.add('has-ping');
})();
