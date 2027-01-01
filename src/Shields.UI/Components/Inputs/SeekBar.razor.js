// Pointer capture for a SeekBar drag. The component owns the position and OnSeek; this module only takes the
// pointer capture so moves and the release keep arriving at the track, and hands back the track's geometry
// ([x, width] in CSS pixels) so the component can map a clientX to a time.
export function begin(track, pointerId) {
    track.setPointerCapture(pointerId);
    const box = track.getBoundingClientRect();
    return [box.x, box.width];
}

// The slider's four keys move the position; keep the page from scrolling under them. Tab still moves on.
export function listen(track) {
    track.addEventListener("keydown", event => {
        if (event.key === "ArrowRight" || event.key === "ArrowLeft" || event.key === "Home" || event.key === "End") {
            event.preventDefault();
        }
    });
}