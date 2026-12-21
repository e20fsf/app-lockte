// /admin/monitor graphs: the time and value under the mouse (or finger) — a cursor line, a dot on the line and a small box.
// Each .plot carries its points as JSON: data-x / data-y are the place of each point (0..1), data-t / data-v its time and value as written by the server.
(function () {
    function read(plot) {
        if (!plot._pts) {
            try { plot._pts = { x: JSON.parse(plot.dataset.x), y: JSON.parse(plot.dataset.y), t: JSON.parse(plot.dataset.t), v: JSON.parse(plot.dataset.v) }; }
            catch (e) { plot._pts = { x: [], y: [], t: [], v: [] }; }
        }
        return plot._pts;
    }
    function hide(plot) {
        plot.querySelectorAll('.chart-cursor,.chart-dot,.chart-tip').forEach(function (e) { e.hidden = true; });
    }
    function show(plot, clientX) {
        var pts = read(plot);
        if (pts.x.length === 0) return;
        var box = plot.getBoundingClientRect();
        if (box.width === 0) return;
        var f = Math.min(1, Math.max(0, (clientX - box.left) / box.width));
        var lo = 0, hi = pts.x.length - 1;
        while (lo < hi) { var mid = (lo + hi) >> 1; if (pts.x[mid] < f) lo = mid + 1; else hi = mid; }
        if (lo > 0 && Math.abs(pts.x[lo - 1] - f) <= Math.abs(pts.x[lo] - f)) lo--;
        var left = pts.x[lo] * box.width, top = pts.y[lo] * box.height;
        var cursor = plot.querySelector('.chart-cursor'), dot = plot.querySelector('.chart-dot'), tip = plot.querySelector('.chart-tip');
        cursor.style.left = left + 'px';
        dot.style.left = left + 'px';
        dot.style.top = top + 'px';
        tip.textContent = '';
        var time = document.createElement('span'); time.textContent = pts.t[lo];
        var value = document.createElement('strong'); value.textContent = pts.v[lo];
        tip.append(time, value);
        cursor.hidden = dot.hidden = tip.hidden = false;
        var w = tip.offsetWidth;
        tip.style.left = (left + 10 + w > box.width ? Math.max(0, left - 10 - w) : left + 10) + 'px';
        tip.style.top = '2px';
    }
    function plotOf(e) { return e.target.closest ? e.target.closest('.monitor-chart .plot') : null; }
    document.addEventListener('mousemove', function (e) { var p = plotOf(e); if (p) show(p, e.clientX); });
    document.addEventListener('mouseout', function (e) { var p = plotOf(e); if (p && !p.contains(e.relatedTarget)) hide(p); });
    document.addEventListener('touchstart', function (e) { var p = plotOf(e); if (p && e.touches[0]) show(p, e.touches[0].clientX); }, { passive: true });
    document.addEventListener('touchmove', function (e) { var p = plotOf(e); if (p && e.touches[0]) show(p, e.touches[0].clientX); }, { passive: true });
    document.addEventListener('touchend', function (e) { var p = plotOf(e); if (p) hide(p); });
})();
