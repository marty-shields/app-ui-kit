// Pointer pan for ListRow swipe actions. The component owns the open state through SetOpenAsync; this module owns
// the row's translateX while a pan runs and snaps it to rest when the pan settles.
const entries = new WeakMap();

// A horizontal pan ends in a click the browser fires after pointerup; swallow it so the row's own tap handler
// (close) does not run straight after the gesture that opened or moved it. The removal stays in state so a
// pointercancel or a detach takes the listener down even when no click ever fires.
const swallowClick = (row, state) => {
    const remove = () => {
        state.clickSwallow = null;
        row.removeEventListener("click", click, true);
    };
    const click = (event) => {
        event.preventDefault();
        event.stopPropagation();
        remove();
    };
    state.clickSwallow = remove;
    row.addEventListener("click", click, true);
};

const closeSiblings = (host) => {
    const list = host.parentElement;
    if (!list) {
        return;
    }

    for (const other of list.querySelectorAll("[data-listrow]")) {
        if (other === host) {
            continue;
        }

        const entry = entries.get(other);
        entry?.dotNet.invokeMethodAsync("SetOpenAsync", false).catch(() => entries.delete(other));
    }
};

export function attach(host, row, actions, dotNet) {
    detach(host);

    const state = { pointerId: null, startX: 0, startY: 0, dx: 0, dragging: false, clickSwallow: null };
    const isOpen = () => host.classList.contains("open");
    const width = () => actions.offsetWidth;
    const column = () => {
        const value = parseFloat(getComputedStyle(actions).getPropertyValue("--list-row-swipe-column"));
        return Number.isFinite(value) ? value : width();
    };
    const resting = () => (isOpen() ? -width() : 0);
    const settle = () => {
        row.style.transform = resting() === 0 ? "" : `translateX(${resting()}px)`;
    };

    const down = (event) => {
        if (event.pointerType === "mouse" && event.button !== 0) {
            return;
        }

        state.pointerId = event.pointerId;
        state.startX = event.clientX;
        state.startY = event.clientY;
        state.dx = 0;
        state.dragging = false;
        row.setPointerCapture(event.pointerId);
    };

    const move = (event) => {
        if (state.pointerId !== event.pointerId) {
            return;
        }

        const dx = event.clientX - state.startX;
        const dy = event.clientY - state.startY;

        if (!state.dragging) {
            // Slop first, then horizontal dominance, so a vertical scroll gesture never turns into a swipe.
            if (Math.abs(dx) < 8 && Math.abs(dy) < 8) {
                return;
            }

            if (Math.abs(dy) >= Math.abs(dx)) {
                state.pointerId = null;
                return;
            }

            state.dragging = true;
            host.classList.add("dragging");
            swallowClick(row, state);
        }

        state.dx = dx;
        const offset = Math.min(0, Math.max(resting() + dx, -width()));
        row.style.transform = `translateX(${offset}px)`;
    };

    const up = (event) => {
        if (state.pointerId !== event.pointerId) {
            return;
        }

        state.pointerId = null;
        if (!state.dragging) {
            return;
        }

        const threshold = column() / 2;
        if (!isOpen() && -state.dx >= threshold) {
            host.classList.remove("dragging");
            host.classList.add("open");
            row.style.transform = `translateX(${-width()}px)`;
            dotNet.invokeMethodAsync("SetOpenAsync", true);
            closeSiblings(host);
        } else if (isOpen() && state.dx >= threshold) {
            // The component clears the open state and calls reset, which slides the row back.
            dotNet.invokeMethodAsync("SetOpenAsync", false);
        } else {
            host.classList.remove("dragging");
            settle();
        }
    };

    const cancel = (event) => {
        if (state.pointerId !== event.pointerId) {
            return;
        }

        state.pointerId = null;
        state.clickSwallow?.();
        if (!state.dragging) {
            return;
        }

        host.classList.remove("dragging");
        settle();
    };

    entries.set(host, { row, state, dotNet, down, move, up, cancel });
    row.addEventListener("pointerdown", down);
    row.addEventListener("pointermove", move);
    row.addEventListener("pointerup", up);
    row.addEventListener("pointercancel", cancel);
}

export function detach(host) {
    const entry = entries.get(host);
    if (!entry) {
        return;
    }

    entries.delete(host);
    entry.state.clickSwallow?.();
    entry.row.removeEventListener("pointerdown", entry.down);
    entry.row.removeEventListener("pointermove", entry.move);
    entry.row.removeEventListener("pointerup", entry.up);
    entry.row.removeEventListener("pointercancel", entry.cancel);
}

// Clears the row's inline translateX after the component closed it, so the CSS transition slides it back.
export function reset(host) {
    const entry = entries.get(host);
    if (!entry) {
        return;
    }

    entry.row.style.removeProperty("transform");
}
