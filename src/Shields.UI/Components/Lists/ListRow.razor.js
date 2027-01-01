// Pointer pan for ListRow swipe actions. The component owns the open state through SetOpenAsync; this module owns
// the reveal width while a pan runs, through the --list-row-swipe-progress custom property, and settles it when the pan ends.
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
    const column = () => {
        const value = parseFloat(getComputedStyle(actions).getPropertyValue("--list-row-swipe-column"));
        return Number.isFinite(value) ? value : actions.firstElementChild?.offsetWidth ?? 0;
    };
    const full = () => column() * actions.childElementCount;
    const setReveal = (px) => {
        if (px <= 0) {
            host.style.removeProperty("--list-row-swipe-progress");
        } else {
            host.style.setProperty("--list-row-swipe-progress", `${px}px`);
        }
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

        // A left pan reveals the strip; dragging an open row right gives the reveal back.
        state.dx = dx;
        const revealed = Math.min(full(), Math.max(0, (isOpen() ? full() : 0) - dx));
        setReveal(revealed);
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
            // Past half a column: the open state takes the reveal from the pan and the component syncs its state.
            host.classList.remove("dragging");
            setReveal(0);
            host.classList.add("open");
            dotNet.invokeMethodAsync("SetOpenAsync", true);
            closeSiblings(host);
        } else if (isOpen() && state.dx >= threshold) {
            // Past half a column the other way: drop the open class now so the strip holds the pan's reveal, then
            // let the component close and call reset, which takes the drag down and animates the strip away.
            host.classList.remove("open");
            dotNet.invokeMethodAsync("SetOpenAsync", false);
        } else {
            // Below threshold: snap back to rest; the CSS transition animates to the class-driven width.
            host.classList.remove("dragging");
            setReveal(0);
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
        setReveal(0);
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

// Takes the pan's drag class and inline reveal down after the component closed the row, so the strip and the row's
// padding animate back from where the pan left them.
export function reset(host) {
    const entry = entries.get(host);
    if (!entry) {
        return;
    }

    host.classList.remove("dragging");
    host.style.removeProperty("--list-row-swipe-progress");
}