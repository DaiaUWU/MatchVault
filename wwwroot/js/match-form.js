(() => {
    const select = document.getElementById("EventId");
    const metadata = document.getElementById("eventMetadata");
    if (!select || !metadata) return;
    select.addEventListener("change", () => {
        const selected = Array.from(metadata.children).find(row => row.dataset.eventId === select.value);
        if (!selected) return;
        document.getElementById("Event").value = selected.dataset.eventName;
        document.getElementById("Promotion").value = selected.dataset.promotion;
        document.getElementById("MatchDate").value = selected.dataset.date;
    });
})();
