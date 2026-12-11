// Shared behaviour, switched on by data- attributes in the views. No framework needed.

// Ask before a risky action, then show a loading state and block a second click.
document.addEventListener('submit', event => {
    const form = event.target;
    if (event.defaultPrevented) return; // client-side validation already stopped it
    if (form.dataset.confirm && !confirm(form.dataset.confirm)) {
        event.preventDefault();
        return;
    }
    const button = event.submitter;
    if (button && form.method === 'post') {
        button.disabled = true;
        button.classList.add('is-loading');
    }
});

// Coming back with the browser's Back button must not leave buttons disabled.
window.addEventListener('pageshow', () => {
    document.querySelectorAll('.is-loading').forEach(button => {
        button.disabled = false;
        button.classList.remove('is-loading');
    });
});

document.addEventListener('click', event => {
    const copy = event.target.closest('[data-copy]');
    if (copy) {
        navigator.clipboard.writeText(document.querySelector(copy.dataset.copy).value)
            .then(() => { copy.textContent = 'Copied'; });
    }
    if (event.target.closest('[data-print]')) window.print();
});

// A required checkbox group needs at least one tick; HTML has no attribute for that.
document.querySelectorAll('[data-require-one]').forEach(group => {
    const boxes = [...group.querySelectorAll('input[type=checkbox]')];
    const check = () => boxes[0]?.setCustomValidity(boxes.some(b => b.checked) ? '' : 'Choose at least one option.');
    group.addEventListener('change', check);
    check();
});

// Form builder: show only the settings that apply to the chosen field type.
document.querySelectorAll('[data-field-form]').forEach(form => {
    const type = form.querySelector('[data-field-type]');
    const update = () => form.querySelectorAll('[data-for]').forEach(part => {
        part.hidden = !part.dataset.for.split(' ').includes(type.value);
    });
    type.addEventListener('change', update);
    update();
});

// Drag-and-drop ordering. The arrow buttons do the same job without a mouse.
document.querySelectorAll('[data-sortable]').forEach(list => {
    let dragged = null;
    list.addEventListener('dragstart', event => {
        const handle = event.target.closest?.('.drag-handle');
        if (!handle) return;
        dragged = handle.closest('[data-id]');
        dragged.classList.add('dragging');
        event.dataTransfer.effectAllowed = 'move';
    });
    list.addEventListener('dragover', event => {
        if (!dragged) return;
        event.preventDefault();
        const next = [...list.querySelectorAll('[data-id]:not(.dragging)')].find(item => {
            const box = item.getBoundingClientRect();
            return event.clientY < box.top + box.height / 2;
        });
        list.insertBefore(dragged, next ?? null);
    });
    list.addEventListener('drop', event => event.preventDefault());
    list.addEventListener('dragend', async () => {
        if (!dragged) return;
        dragged.classList.remove('dragging');
        dragged = null;
        const ids = [...list.querySelectorAll('[data-id]')].map(item => Number(item.dataset.id));
        const response = await fetch(list.dataset.sortable, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': document.querySelector('input[name=__RequestVerificationToken]').value
            },
            body: JSON.stringify(ids)
        }).catch(() => null);
        if (!response?.ok) {
            alert('The new order could not be saved. Please reload the page and try again.');
            return;
        }
        document.getElementById('preview')?.contentWindow.location.reload();
    });
});

// Page builder: return to the section that was just edited.
const openSection = new URLSearchParams(location.search).get('section');
if (openSection) document.getElementById(`section-${openSection}`)?.scrollIntoView({ block: 'center' });
