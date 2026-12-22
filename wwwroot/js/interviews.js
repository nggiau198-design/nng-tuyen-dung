// Interview calendar (Admin/Interviews). Uses FullCalendar 6 loaded from the CDN.
(() => {
    const el = document.getElementById('calendar');
    if (!el) return;
    if (!window.FullCalendar) {
        el.innerHTML = '<div class="empty-state py-5"><h5>Không tải được lịch</h5><p class="mb-0">Thư viện lịch chưa tải xong. Thử tải lại trang.</p></div>';
        return;
    }

    const isAdmin = el.dataset.admin === 'true';
    const filter = document.querySelector('[data-cal-filter]');
    const showCancelled = document.querySelector('[data-cal-cancelled]');
    const { token, flash } = window.nngAdmin || { token: () => '', flash: m => alert(m) };
    const store = {
        get: k => { try { return localStorage.getItem(k); } catch { return null; } },
        set: (k, v) => { try { localStorage.setItem(k, v); } catch { /* private mode */ } },
    };

    const pad = n => String(n).padStart(2, '0');
    const ymd = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    const isoLocal = d => `${ymd(d)}T${pad(d.getHours())}:${pad(d.getMinutes())}:00`;
    const hm = d => `${pad(d.getHours())}:${pad(d.getMinutes())}`;
    const minutesBetween = (a, b) => Math.round((b - a) / 60000);
    const longDate = new Intl.DateTimeFormat('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' });

    if (showCancelled) showCancelled.checked = store.get('nng.cal.cancelled') === '1';

    const small = window.matchMedia('(max-width: 767.98px)').matches;
    const views = ['dayGridMonth', 'timeGridWeek', 'timeGridDay', 'listWeek'];
    let initialView = store.get('nng.cal.view');
    if (!views.includes(initialView)) initialView = small ? 'listWeek' : 'timeGridWeek';

    // ---------- Event look ----------
    const renderEvent = arg => {
        const p = arg.event.extendedProps;
        const wrap = document.createElement('div');
        wrap.className = 'ev-inner';
        const name = document.createElement('span');
        name.className = 'ev-name';
        name.textContent = arg.event.title;
        const meta = document.createElement('span');
        meta.className = 'ev-meta';

        if (arg.view.type.startsWith('list')) {
            meta.textContent = [`Vòng ${p.round}`, p.mode, p.job, p.interviewer && `PV: ${p.interviewer}`].filter(Boolean).join(' · ');
            wrap.append(name, meta);
            return { domNodes: [wrap] };
        }
        const time = document.createElement('span');
        time.className = 'ev-time';
        const icon = document.createElement('i');
        icon.className = `fas ${p.modeIcon}`;
        time.append(icon, ' ' + arg.timeText);
        meta.textContent = [`Vòng ${p.round}`, p.job].filter(Boolean).join(' · ');
        wrap.append(time, name, meta);
        return { domNodes: [wrap] };
    };

    // ---------- Quick view dialog ----------
    const dlg = document.getElementById('ivDialog');
    const field = name => dlg.querySelector(`[data-f="${name}"]`);
    const chipClass = {
        'ev-scheduled': 'chip-violet', 'ev-due': 'chip-amber', 'ev-done': 'chip-green', 'ev-pass': 'chip-green',
        'ev-hold': 'chip-amber', 'ev-fail': 'chip-pink', 'ev-noshow': 'chip-pink', 'ev-cancelled': '',
    };
    const link = (href, text, external) => {
        const a = document.createElement('a');
        a.href = href;
        a.textContent = text;
        if (external) { a.target = '_blank'; a.rel = 'noopener'; }
        return a;
    };
    const openQuick = ev => {
        const p = ev.extendedProps;
        field('initial').textContent = (ev.title || '?').charAt(0).toUpperCase();
        field('title').textContent = ev.title;
        field('job').textContent = [p.job, `Vòng ${p.round}`].filter(Boolean).join(' · ');

        const chips = field('chips');
        chips.replaceChildren();
        const addChip = (text, cls) => {
            const s = document.createElement('span');
            s.className = `chip ${cls || ''}`;
            s.textContent = text;
            chips.append(s);
        };
        const kind = ev.classNames[0];
        addChip(p.result ? `${p.status}: ${p.result}` : p.status, chipClass[kind]);
        if (p.needsResult) addChip('Chưa ghi kết quả', 'chip-amber');

        field('when').textContent = `${hm(ev.start)}–${hm(ev.end)} · ${longDate.format(ev.start)}`;
        field('mode').textContent = p.mode;
        const loc = field('location');
        loc.replaceChildren(/^https?:\/\//i.test(p.location) ? link(p.location, p.location, true) : (p.location || '—'));
        field('interviewer').textContent = p.interviewer || 'Chưa phân công';
        const contact = field('contact');
        contact.replaceChildren();
        if (p.email) contact.append(link(`mailto:${p.email}`, p.email));
        if (p.phone) contact.append(p.email ? ' · ' : '', link(`tel:${p.phone}`, p.phone));
        if (!p.email && !p.phone) contact.textContent = '—';

        field('detail').href = p.url;
        const edit = field('edit');
        edit.hidden = !p.editUrl;
        if (p.editUrl) edit.href = p.editUrl;
        dlg.showModal();
    };
    dlg?.addEventListener('click', e => {
        if (e.target === dlg || e.target.closest('[data-close]')) dlg.close();
    });

    // ---------- Drag & drop / resize ----------
    const reschedule = async info => {
        const ev = info.event;
        try {
            const res = await fetch(`${el.dataset.rescheduleUrl}/${ev.id}`, {
                method: 'POST',
                headers: { RequestVerificationToken: token(), 'Content-Type': 'application/x-www-form-urlencoded', 'X-Requested-With': 'fetch' },
                body: new URLSearchParams({ start: isoLocal(ev.start), duration: minutesBetween(ev.start, ev.end) }),
            });
            const data = await res.json().catch(() => ({}));
            if (!res.ok) throw new Error(data.error || 'Không dời được lịch. Thử lại nhé.');
            flash(`Đã dời lịch ${ev.title} sang ${data.start}.`);
            if (data.warning) setTimeout(() => flash(`Lưu ý trùng lịch: ${data.warning}`, true), 500);
        } catch (err) {
            info.revert();
            flash(err.message, true);
        }
    };

    const calendar = new FullCalendar.Calendar(el, {
        locale: 'vi',
        initialView,
        initialDate: el.dataset.date || undefined,
        headerToolbar: small
            ? { left: 'prev,next', center: 'title', right: 'today' }
            : { left: 'prev,next today', center: 'title', right: 'dayGridMonth,timeGridWeek,timeGridDay,listWeek' },
        footerToolbar: small ? { center: 'dayGridMonth,timeGridWeek,timeGridDay,listWeek' } : false,
        buttonText: { today: 'Hôm nay', month: 'Tháng', week: 'Tuần', day: 'Ngày', list: 'Danh sách' },
        firstDay: 1,
        height: 'auto',
        slotMinTime: '07:00:00',
        slotMaxTime: '20:00:00',
        slotDuration: '00:30:00',
        snapDuration: '00:15:00',
        slotLabelFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
        eventTimeFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
        allDaySlot: false,
        nowIndicator: true,
        businessHours: { daysOfWeek: [1, 2, 3, 4, 5, 6], startTime: '08:00', endTime: '17:30' },
        dayMaxEvents: 3,
        eventDisplay: 'block',
        noEventsContent: 'Không có lịch phỏng vấn trong khoảng này',
        editable: isAdmin,
        selectable: isAdmin,
        selectMirror: true,
        // No new or moved interviews in the past
        selectAllow: span => span.end > new Date(),
        eventAllow: span => span.start > new Date(),
        events: {
            url: el.dataset.eventsUrl,
            extraParams: () => ({ interviewerId: filter?.value ?? '', cancelled: showCancelled?.checked ? 'true' : 'false' }),
            failure: () => flash('Không tải được lịch phỏng vấn.', true),
        },
        eventContent: renderEvent,
        eventDidMount: info => {
            const p = info.event.extendedProps;
            info.el.title = `${info.event.title} · ${p.status}${p.result ? ': ' + p.result : ''}`;
        },
        eventClick: info => {
            info.jsEvent.preventDefault();
            openQuick(info.event);
        },
        select: info => {
            calendar.unselect();
            const params = new URLSearchParams();
            if (info.allDay) {
                params.set('start', info.startStr.slice(0, 10));
            } else {
                params.set('start', isoLocal(info.start));
                const length = minutesBetween(info.start, info.end);
                if (length > 30) params.set('duration', length); // a single click keeps the 60-minute default
            }
            location.href = `${el.dataset.createUrl}?${params}`;
        },
        eventDrop: reschedule,
        eventResize: reschedule,
        datesSet: info => store.set('nng.cal.view', info.view.type),
        loading: busy => el.classList.toggle('is-loading', busy),
    });
    calendar.render();

    // The side counters follow the interviewer filter, so reload the page (keeping the date shown)
    filter?.addEventListener('change', () => {
        const params = new URLSearchParams({ date: ymd(calendar.getDate()) });
        if (filter.value !== '') params.set('interviewerId', filter.value);
        location.href = `${location.pathname}?${params}`;
    });
    showCancelled?.addEventListener('change', () => {
        store.set('nng.cal.cancelled', showCancelled.checked ? '1' : '0');
        calendar.refetchEvents();
    });
})();
