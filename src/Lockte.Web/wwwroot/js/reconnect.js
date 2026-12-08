// The Thai "connection lost" box: Blazor reports each state of the circuit to #components-reconnect-modal (App.razor)
// and sets the matching class on it (app.css shows the lines of that state). Same flow as the .NET ReconnectModal template.
(() => {
    const modal = document.getElementById("components-reconnect-modal");
    if (!modal) return;

    modal.addEventListener("components-reconnect-state-changed", event => {
        const state = event.detail.state;
        if (state === "show") { if (!modal.open) modal.showModal(); }
        else if (state === "hide") modal.close();
        else if (state === "failed") document.addEventListener("visibilitychange", retryWhenVisible);
        else if (state === "rejected") location.reload(); // the server no longer knows this page: load it again
    });

    async function retry() {
        document.removeEventListener("visibilitychange", retryWhenVisible);
        try {
            if (await Blazor.reconnect()) return;
            if (await Blazor.resumeCircuit()) modal.close();
            else location.reload();
        } catch {
            document.addEventListener("visibilitychange", retryWhenVisible); // server still unreachable
        }
    }

    async function retryWhenVisible() {
        if (document.visibilityState === "visible") await retry();
    }

    document.getElementById("components-reconnect-button").addEventListener("click", retry);
    document.getElementById("components-reload-button").addEventListener("click", () => location.reload());
})();
