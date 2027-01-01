// Keyboard movement between the rows of one MsDataGrid. Rows carry data-row (their position in the whole
// data set), because a virtualized grid reuses row elements for other rows while it scrolls.
const grids = new WeakMap();

export function attach(grid) {
    if (!grid || grids.has(grid)) return;
    const body = grid.querySelector('.ms-datagrid__body');
    const own = el => el?.closest?.('[role=grid]') === grid;
    const rows = () => [...body.querySelectorAll('[data-row]')].filter(own);
    const index = el => Number(el.dataset.row);
    let wanted = null;

    const reveal = row => {
        row.focus({ preventScroll: true });
        // Keep the row clear of the sticky header. scrollIntoView would put it underneath.
        if (body.scrollHeight <= body.clientHeight) { row.scrollIntoView({ block: 'nearest' }); return; }
        const box = body.getBoundingClientRect(), r = row.getBoundingClientRect();
        const top = box.top + (body.querySelector('.ms-datagrid__header')?.offsetHeight ?? 0);
        if (r.top < top) body.scrollTop -= top - r.top;
        else if (r.bottom > box.bottom) body.scrollTop += r.bottom - box.bottom;
    };

    const settle = () => {
        if (wanted === null) return;
        const active = document.activeElement;
        const onRow = own(active) && active.hasAttribute('data-row');
        // Focus went somewhere else on purpose: stop following.
        if (active && active !== document.body && !onRow) { wanted = null; return; }
        if (onRow && index(active) === wanted) return;
        const row = rows().find(r => index(r) === wanted);
        if (row) reveal(row);
    };

    const keydown = e => {
        const row = e.target;
        if (!own(row) || e.ctrlKey || e.altKey || e.metaKey) return;
        // Space activates these instead of scrolling the page.
        if (e.key === ' ' && row.tagName !== 'INPUT' && (row.hasAttribute('data-row') || row.hasAttribute('data-cell'))) e.preventDefault();
        if (!row.hasAttribute('data-row')) return;

        const shown = rows();
        const at = shown.indexOf(row);
        const page = Math.max(1, Math.floor(body.clientHeight / (row.offsetHeight || 1)) - 2);
        const virtual = grid.hasAttribute('data-virtual');
        const last = virtual ? Number(grid.dataset.rows) - 1 : index(shown.at(-1));
        const first = virtual ? 0 : index(shown[0]);
        const step = n => virtual ? index(row) + n : index(shown[Math.min(shown.length - 1, Math.max(0, at + n))]);
        let to;
        switch (e.key) {
            case 'ArrowDown': to = step(1); break;
            case 'ArrowUp': to = step(-1); break;
            case 'PageDown': to = step(page); break;
            case 'PageUp': to = step(-page); break;
            case 'Home': to = first; break;
            case 'End': to = last; break;
            default: wanted = null; return;
        }
        e.preventDefault();
        wanted = Math.min(last, Math.max(first, to));
        const target = shown.find(r => index(r) === wanted);
        if (target) reveal(target);
        else body.scrollTop = e.key === 'Home' ? 0 : e.key === 'End' ? body.scrollHeight
            : body.scrollTop + (wanted - index(row)) * row.offsetHeight;
    };

    const release = e => { if (!e.target.hasAttribute?.('data-row')) wanted = null; };
    const pointer = () => { wanted = null; };
    const observer = new MutationObserver(settle);
    observer.observe(body, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-row'] });
    grid.addEventListener('keydown', keydown);
    grid.addEventListener('focusin', release);
    grid.addEventListener('pointerdown', pointer);
    grids.set(grid, () => {
        observer.disconnect();
        grid.removeEventListener('keydown', keydown);
        grid.removeEventListener('focusin', release);
        grid.removeEventListener('pointerdown', pointer);
    });
}

// Puts focus on a cell ("row:field"), for example when its editor opens or closes.
export function focusCell(grid, key) {
    const cell = [...(grid?.querySelectorAll('[data-cell]') ?? [])].find(c => c.dataset.cell === key);
    cell?.focus();
    if (cell?.tagName === 'INPUT') cell.select?.();
}

export function detach(grid) {
    grids.get(grid)?.();
    grids.delete(grid);
}
