// Admin UI: sidebar, confirm dialog, password toggle, autosize, thumbnail picker, unsaved-changes guard.
(() => {
    // ---------- Sidebar (mobile) ----------
    const body = document.body;
    document.querySelector('[data-side-toggle]')?.addEventListener('click', () => body.classList.add('side-open'));
    document.querySelector('[data-side-close]')?.addEventListener('click', () => body.classList.remove('side-open'));
    document.addEventListener('keydown', e => { if (e.key === 'Escape') body.classList.remove('side-open'); });

    // ---------- Confirm dialog for <form data-confirm="..."> ----------
    let dialog;
    // okLabel: button text for non-delete actions (data-confirm-ok="Hủy lịch"); default is a delete button
    const confirmDialog = (message, okLabel) => new Promise(resolve => {
        if (!dialog) {
            dialog = document.createElement('dialog');
            dialog.className = 'confirm-dialog';
            dialog.innerHTML = `
                <div class="empty-icon ic-pink"><i class="fas fa-trash"></i></div>
                <h3>Bạn chắc chắn chứ?</h3>
                <p class="cd-msg"></p>
                <div class="d-flex justify-content-end gap-2">
                    <button type="button" class="btn-ghost btn-sm-pill" value="cancel">Hủy</button>
                    <button type="button" class="btn-danger-glow" value="ok"><i class="fas fa-trash"></i> Xóa</button>
                </div>`;
            document.body.appendChild(dialog);
        }
        dialog.querySelector('.cd-msg').textContent = message;
        const okBtn = dialog.querySelector('[value=ok]');
        okBtn.className = okLabel ? 'btn-glow btn-sm-pill' : 'btn-danger-glow';
        okBtn.innerHTML = `<i class="fas fa-${okLabel ? 'check' : 'trash'}"></i> `;
        okBtn.append(okLabel || 'Xóa');
        const icon = dialog.querySelector('.empty-icon');
        icon.className = `empty-icon ${okLabel ? 'ic-violet' : 'ic-pink'}`;
        icon.innerHTML = `<i class="fas fa-${okLabel ? 'circle-question' : 'trash'}"></i>`;
        const finish = ok => { dialog.close(); resolve(ok); };
        dialog.querySelector('[value=ok]').onclick = () => finish(true);
        dialog.querySelector('[value=cancel]').onclick = () => finish(false);
        dialog.oncancel = e => { e.preventDefault(); finish(false); };
        dialog.onclick = e => { if (e.target === dialog) finish(false); }; // click on backdrop
        dialog.showModal();
        dialog.querySelector('[value=cancel]').focus();
    });

    document.querySelectorAll('form[data-confirm]').forEach(form => {
        form.addEventListener('submit', async e => {
            e.preventDefault();
            if (await confirmDialog(form.dataset.confirm, form.dataset.confirmOk)) form.submit();
        });
    });

    // ---------- Show / hide password ----------
    document.querySelectorAll('[data-pw-toggle]').forEach(btn => {
        btn.addEventListener('click', () => {
            const input = btn.parentElement.querySelector('input');
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.innerHTML = `<i class="far fa-eye${show ? '-slash' : ''}"></i>`;
        });
    });

    // ---------- Auto-growing textareas ----------
    document.querySelectorAll('textarea[data-autosize]').forEach(ta => {
        const fit = () => { ta.style.height = 'auto'; ta.style.height = `${ta.scrollHeight + 2}px`; };
        ta.addEventListener('input', fit);
        fit();
    });

    // ---------- Saves from the applications list (no page reload) ----------
    const token = () => document.querySelector('#ajaxToken input[name="__RequestVerificationToken"]')?.value || '';
    const postForm = async (url, data) => {
        const res = await fetch(url, {
            method: 'POST',
            headers: { RequestVerificationToken: token(), 'Content-Type': 'application/x-www-form-urlencoded' },
            body: new URLSearchParams(data),
        });
        if (!res.ok) throw new Error(res.status);
        return res.json();
    };
    const flash = (message, error = false) => {
        let stack = document.querySelector('.toast-stack');
        if (!stack) { stack = document.createElement('div'); stack.className = 'toast-stack'; document.body.appendChild(stack); }
        const t = document.createElement('div');
        t.className = `toast-glass${error ? ' toast-error' : ''}`;
        t.innerHTML = `<span class="t-icon ${error ? 'ic-pink' : 'ic-green'}"><i class="fas fa-${error ? 'triangle-exclamation' : 'check'}"></i></span><span></span><span class="t-bar"></span>`;
        t.children[1].textContent = message;
        stack.appendChild(t);
        setTimeout(() => { t.classList.add('is-leaving'); t.addEventListener('animationend', () => t.remove(), { once: true }); }, 2500);
    };
    // Shared with page scripts (interviews.js)
    window.nngAdmin = { token, flash };

    // Star rating: click a star to set it, click the current star again to clear
    document.querySelectorAll('[data-rate]').forEach(group => {
        const paint = v => group.querySelectorAll('[data-star]').forEach(b => b.classList.toggle('on', +b.dataset.star <= v));
        group.addEventListener('mouseover', e => { const b = e.target.closest('[data-star]'); if (b) group.querySelectorAll('[data-star]').forEach(s => s.classList.toggle('hover', +s.dataset.star <= +b.dataset.star)); });
        group.addEventListener('mouseleave', () => group.querySelectorAll('.hover').forEach(s => s.classList.remove('hover')));
        group.addEventListener('click', async e => {
            const b = e.target.closest('[data-star]');
            if (!b) return;
            const previous = +group.dataset.value;
            const value = +b.dataset.star === previous ? 0 : +b.dataset.star;
            group.dataset.value = value;
            paint(value);
            b.classList.add('pop');
            setTimeout(() => b.classList.remove('pop'), 400);
            try {
                await postForm(group.dataset.url, { rating: value });
            } catch {
                group.dataset.value = previous;
                paint(previous);
                flash('Không lưu được đánh giá. Thử lại nhé.', true);
            }
        });
    });

    // Notes: edit in a small dialog, saved in place
    const noteDialog = document.getElementById('noteDialog');
    document.querySelectorAll('[data-note-edit]').forEach(btn => {
        btn.addEventListener('click', () => {
            const area = noteDialog.querySelector('textarea');
            noteDialog.querySelector('[data-note-for]').textContent = btn.dataset.name;
            area.value = btn.dataset.note || '';
            const close = () => noteDialog.close();
            noteDialog.querySelector('[value=cancel]').onclick = close;
            noteDialog.querySelector('[value=save]').onclick = async () => {
                try {
                    const { note } = await postForm(btn.dataset.url, { note: area.value });
                    btn.dataset.note = note;
                    btn.querySelector('span').textContent = note || 'Thêm ghi chú';
                    btn.classList.toggle('is-empty', !note);
                    close();
                    flash(note ? 'Đã lưu ghi chú.' : 'Đã xóa ghi chú.');
                } catch {
                    flash('Không lưu được ghi chú. Thử lại nhé.', true);
                }
            };
            noteDialog.showModal();
            area.focus();
        });
    });

    // ---------- Task board: drag a card to another column ----------
    const board = document.querySelector('[data-kanban]');
    if (board) {
        const isAdmin = board.dataset.admin === '1';
        const allowed = (card, to) => {
            if (card.dataset.status === to) return false;
            if (isAdmin) return true;
            return card.dataset.mine === '1' && card.dataset.status !== 'Done' && to !== 'Done';
        };
        const recount = () => board.querySelectorAll('.kanban-col').forEach(col => {
            col.querySelector('[data-col-count]').textContent = col.querySelectorAll('.task-card').length;
        });
        let dragged = null;

        board.addEventListener('dragstart', e => {
            dragged = e.target.closest('.task-card');
            if (!dragged) return;
            e.dataTransfer.effectAllowed = 'move';
            requestAnimationFrame(() => dragged.classList.add('is-dragging'));
            board.querySelectorAll('.kanban-col').forEach(col => col.classList.toggle('can-drop', allowed(dragged, col.dataset.dropStatus)));
        });
        board.addEventListener('dragend', () => {
            dragged?.classList.remove('is-dragging');
            board.querySelectorAll('.kanban-col').forEach(col => col.classList.remove('can-drop', 'is-over'));
            dragged = null;
        });
        board.querySelectorAll('.kanban-col').forEach(col => {
            col.addEventListener('dragover', e => {
                if (dragged && allowed(dragged, col.dataset.dropStatus)) { e.preventDefault(); col.classList.add('is-over'); }
            });
            col.addEventListener('dragleave', e => { if (!col.contains(e.relatedTarget)) col.classList.remove('is-over'); });
            col.addEventListener('drop', async e => {
                e.preventDefault();
                col.classList.remove('is-over');
                const card = dragged;
                if (!card || !allowed(card, col.dataset.dropStatus)) return;
                const fromList = card.parentElement, next = card.nextElementSibling;
                col.querySelector('[data-list]').prepend(card);
                card.classList.add('is-landing');
                setTimeout(() => card.classList.remove('is-landing'), 500);
                recount();
                try {
                    const res = await fetch(`${board.dataset.moveUrl}/${card.dataset.id}`, {
                        method: 'POST',
                        headers: { RequestVerificationToken: token(), 'X-Requested-With': 'fetch', 'Content-Type': 'application/x-www-form-urlencoded' },
                        body: new URLSearchParams({ status: col.dataset.dropStatus }),
                    });
                    const data = await res.json().catch(() => ({}));
                    if (!res.ok) throw new Error(data.error || 'Không đổi được trạng thái.');
                    card.dataset.status = data.status;
                    card.querySelector('.task-progress span').style.width = `${data.progress}%`;
                    card.querySelector('[data-pct]').textContent = `${data.progress}%`;
                    flash(`Đã chuyển sang "${data.label}".`);
                } catch (err) {
                    fromList.insertBefore(card, next); // put it back
                    recount();
                    flash(err.message, true);
                }
            });
        });
    }

    // ---------- Task progress slider ----------
    document.querySelectorAll('[data-progress]').forEach(range => {
        const label = document.querySelector('[data-progress-label]');
        const bar = document.querySelector('[data-progress-bar]');
        range.addEventListener('input', () => { label.textContent = `${range.value}%`; bar.style.width = `${range.value}%`; });
        range.addEventListener('change', async () => {
            try {
                const res = await fetch(range.dataset.url, {
                    method: 'POST',
                    headers: { RequestVerificationToken: token(), 'X-Requested-With': 'fetch', 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: new URLSearchParams({ progress: range.value }),
                });
                if (!res.ok) throw new Error();
                const data = await res.json();
                const chip = document.querySelector('[data-status-chip]');
                if (chip) chip.textContent = data.label;
                flash(`Đã cập nhật tiến độ ${data.progress}%.`);
            } catch {
                flash('Không lưu được tiến độ. Thử lại nhé.', true);
            }
        });
    });

    // ---------- Confirm a single submit button (e.g. delete inside an edit row) ----------
    document.querySelectorAll('[data-confirm-click]').forEach(btn => {
        btn.addEventListener('click', async e => {
            if (btn.dataset.confirmed) return;
            e.preventDefault();
            if (await confirmDialog(btn.dataset.confirmClick)) {
                btn.dataset.confirmed = '1';
                btn.form.requestSubmit(btn);
            }
        });
    });

    // ---------- Home content form: double-click an empty field to start from the default text ----------
    document.querySelectorAll('[data-copy-default]').forEach(field => {
        field.addEventListener('dblclick', () => {
            if (field.value.trim() || !field.placeholder) return;
            field.value = field.placeholder;
            field.dispatchEvent(new Event('input', { bubbles: true }));
            field.select();
        });
    });
    document.querySelectorAll('[data-reset-field]').forEach(btn => {
        btn.addEventListener('click', e => {
            e.preventDefault();
            // The label is followed by the VI field and the EN field (or a "same for both" note)
            let el = btn.closest('label').nextElementSibling;
            for (let i = 0; i < 2 && el; i++, el = el.nextElementSibling) {
                if (el.matches('input, textarea')) {
                    el.value = '';
                    el.dispatchEvent(new Event('input', { bubbles: true }));
                }
            }
            btn.closest('label').querySelector('.cg-badge')?.remove();
            btn.remove();
        });
    });

    // ---------- Thumbnail picker ----------
    document.querySelectorAll('[data-thumb-picker]').forEach(picker => {
        const file = picker.querySelector('input[type=file]');
        const preview = picker.querySelector('.thumb-preview');
        const remove = picker.querySelector('input[name=removeThumbnail]');
        let objectUrl;

        file.addEventListener('change', () => {
            const f = file.files?.[0];
            if (!f) return;
            if (objectUrl) URL.revokeObjectURL(objectUrl);
            objectUrl = URL.createObjectURL(f);
            preview.src = objectUrl;
            picker.classList.add('has-image');
            if (remove) remove.value = 'false';
        });
        // Not every picker can be cleared (e.g. a slider photo is required)
        picker.querySelector('[data-thumb-remove]')?.addEventListener('click', () => {
            file.value = '';
            preview.removeAttribute('src');
            picker.classList.remove('has-image');
            if (remove) remove.value = 'true';
            picker.closest('form')?.dispatchEvent(new Event('input'));
        });
        ['dragenter', 'dragover'].forEach(ev => picker.addEventListener(ev, () => picker.classList.add('is-drag')));
        ['dragleave', 'drop'].forEach(ev => picker.addEventListener(ev, () => picker.classList.remove('is-drag')));
    });

    // ---------- Warn before leaving a form with unsaved changes ----------
    document.querySelectorAll('form[data-dirty-guard]').forEach(form => {
        let dirty = false;
        form.addEventListener('input', () => { dirty = true; });
        form.addEventListener('change', () => { dirty = true; });
        form.addEventListener('submit', () => { dirty = false; });
        window.addEventListener('beforeunload', e => {
            if (!dirty) return;
            e.preventDefault();
            e.returnValue = '';
        });
    });
})();
