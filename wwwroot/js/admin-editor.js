// Rich-text editors for news content (Vietnamese + English). Each enhances its plain <textarea>;
// if Quill can't load (e.g. no internet), the textareas stay usable and accept HTML.
(() => {
    if (!window.Quill) return;

    document.querySelectorAll('[data-editor]').forEach(host => {
        const source = document.querySelector(host.dataset.editor);
        if (!source) return;
        const token = source.form.querySelector('input[name="__RequestVerificationToken"]')?.value;
        let quill;

        const uploadImage = () => {
            const input = document.createElement('input');
            input.type = 'file';
            input.accept = 'image/jpeg,image/png,image/webp,image/gif';
            input.onchange = async () => {
                const file = input.files?.[0];
                if (!file) return;
                const range = quill.getSelection(true);
                const body = new FormData();
                body.append('file', file);
                try {
                    const res = await fetch(host.dataset.uploadUrl, {
                        method: 'POST',
                        body,
                        headers: token ? { RequestVerificationToken: token } : {},
                    });
                    const data = await res.json().catch(() => ({}));
                    if (!res.ok || !data.url) throw new Error(data.error || 'Không tải được ảnh lên.');
                    quill.insertEmbed(range.index, 'image', data.url, 'user');
                    quill.setSelection(range.index + 1, 0);
                } catch (err) {
                    alert(err.message);
                }
            };
            input.click();
        };

        quill = new Quill(host, {
            theme: 'snow',
            placeholder: host.dataset.placeholder || 'Viết nội dung bài viết...',
            modules: {
                toolbar: {
                    container: [
                        [{ header: [2, 3, false] }],
                        ['bold', 'italic', 'underline', 'strike'],
                        [{ list: 'ordered' }, { list: 'bullet' }],
                        ['blockquote', 'link', 'image'],
                        [{ align: [] }],
                        ['clean'],
                    ],
                    handlers: { image: uploadImage },
                },
            },
        });

        if (source.value.trim()) quill.clipboard.dangerouslyPasteHTML(source.value, 'silent');
        source.classList.add('is-enhanced');

        const sync = () => { source.value = quill.getText().trim() || quill.root.querySelector('img') ? quill.root.innerHTML : ''; };
        quill.on('text-change', (_delta, _old, origin) => {
            sync();
            if (origin === 'user') source.dispatchEvent(new Event('input', { bubbles: true }));
        });
        source.form.addEventListener('submit', sync);
    });
})();
