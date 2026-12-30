(function () {
    "use strict";

    let chartInstance = null;

    function buildQueryString(controls) {
        const type = encodeURIComponent(controls.typeEl.value);
        const period = encodeURIComponent(controls.periodEl.value);
        const anchorDate = encodeURIComponent(controls.dateEl.value);
        return `type=${type}&period=${period}&anchorDate=${anchorDate}`;
    }

    function syncExportLinks(controls) {
        const qs = buildQueryString(controls);
        if (controls.pdfBtn) {
            controls.pdfBtn.href = `/Owner/DownloadReportPdf?${qs}`;
        }
        if (controls.csvBtn) {
            controls.csvBtn.href = `/Owner/DownloadReportCsv?${qs}`;
        }
    }

    function showMessage(controls, text, showFallback) {
        if (controls.msgEl) {
            controls.msgEl.textContent = text;
            controls.msgEl.classList.remove("d-none");
        }
        if (controls.fallbackEl) {
            controls.fallbackEl.classList.toggle("d-none", !showFallback);
        }
    }

    function clearMessages(controls) {
        if (controls.msgEl) {
            controls.msgEl.textContent = "";
            controls.msgEl.classList.add("d-none");
        }
        if (controls.fallbackEl) {
            controls.fallbackEl.classList.add("d-none");
        }
    }

    function renderChart(controls, report) {
        if (!window.Chart || !controls.chartCanvas) return;

        if (chartInstance) {
            chartInstance.destroy();
            chartInstance = null;
        }

        const label = controls.typeEl.options[controls.typeEl.selectedIndex]?.text || "Rapport";
        const points = report.chartPoints || [];

        chartInstance = new window.Chart(controls.chartCanvas, {
            type: "bar",
            data: {
                labels: points.map((p) => p.label),
                datasets: [
                    {
                        label,
                        data: points.map((p) => p.primaryValue)
                    }
                ]
            }
        });
    }

    function renderReport(controls, report) {
        clearMessages(controls);

        if (!report || !report.hasData) {
            if (controls.kpiWrap) controls.kpiWrap.innerHTML = "";
            if (controls.tbody) {
                const msg = (report && report.emptyMessage) || "Geen data beschikbaar voor de geselecteerde periode.";
                controls.tbody.innerHTML = `<tr><td colspan="5" class="text-center panel-placeholder">${msg}</td></tr>`;
                showMessage(controls, msg, false);
            }
            if (chartInstance) {
                chartInstance.destroy();
                chartInstance = null;
            }
            return;
        }

        if (controls.kpiWrap) {
            controls.kpiWrap.innerHTML = Object.entries(report.kpis || {})
                .map(([key, val]) => `<article class="kpi-card"><span class="kpi-label">${key}</span><strong class="kpi-value">${val}</strong></article>`)
                .join("");
        }

        if (controls.tbody) {
            const rows = report.rows || [];
            controls.tbody.innerHTML = rows
                .map(
                    (r) =>
                        `<tr><td>${r.periodLabel}</td><td>${r.category}</td><td>${r.count}</td><td>${Number(r.amount).toFixed(2)}</td><td>${r.notes || "-"}</td></tr>`
                )
                .join("");
        }

        renderChart(controls, report);
    }

    async function pollReportJob(controls, jobId) {
        if (controls.progressWrap) controls.progressWrap.classList.remove("d-none");

        while (true) {
            const res = await fetch(`/Owner/ReportJobStatus?jobId=${encodeURIComponent(jobId)}`);
            if (!res.ok) {
                if (controls.progressWrap) controls.progressWrap.classList.add("d-none");
                showMessage(controls, "Kon de status van het rapport niet ophalen.", true);
                return;
            }

            const job = await res.json();
            const pct = job.progressPercent || 0;

            if (controls.progressBar) controls.progressBar.value = pct;
            if (controls.progressText) controls.progressText.textContent = `${pct}%`;

            if (job.status === "Completed") {
                if (controls.progressWrap) controls.progressWrap.classList.add("d-none");
                renderReport(controls, job.report);
                return;
            }

            if (job.status === "Failed") {
                if (controls.progressWrap) controls.progressWrap.classList.add("d-none");
                showMessage(controls, job.message || "Verwerking van grote dataset mislukt.", true);
                return;
            }

            await new Promise((resolve) => setTimeout(resolve, 600));
        }
    }

    async function loadReport(controls) {
        syncExportLinks(controls);
        clearMessages(controls);

        try {
            const res = await fetch(`/Owner/ReportData?${buildQueryString(controls)}`);

            if (res.status === 202) {
                const data = await res.json();
                await pollReportJob(controls, data.jobId);
                return;
            }

            if (!res.ok) {
                showMessage(controls, "Rapport kon niet worden geladen. Gebruik CSV als alternatief.", true);
                return;
            }

            const data = await res.json();
            renderReport(controls, data.report);
        } catch {
            showMessage(controls, "Netwerkfout bij het laden van het rapport. Gebruik CSV als alternatief.", true);
        }
    }

    document.addEventListener("DOMContentLoaded", () => {
        const genBtn = document.getElementById("btn-generate-report");
        const typeEl = document.getElementById("report-type");
        const periodEl = document.getElementById("report-period");
        const dateEl = document.getElementById("report-anchor-date");

        if (!genBtn || !typeEl || !periodEl || !dateEl) return;

        const controls = {
            typeEl,
            periodEl,
            dateEl,
            genBtn,
            pdfBtn: document.getElementById("btn-download-pdf"),
            csvBtn: document.getElementById("btn-download-csv"),
            msgEl: document.getElementById("report-message"),
            fallbackEl: document.getElementById("report-fallback-exports"),
            progressWrap: document.getElementById("report-progress-wrap"),
            progressBar: document.getElementById("report-progress-bar"),
            progressText: document.getElementById("report-progress-text"),
            kpiWrap: document.getElementById("report-kpis"),
            tbody: document.querySelector("#report-table tbody"),
            chartCanvas: document.getElementById("report-chart")
        };

        genBtn.addEventListener("click", () => loadReport(controls));
        [typeEl, periodEl, dateEl].forEach((el) => {
            el.addEventListener("change", () => syncExportLinks(controls));
        });

        syncExportLinks(controls);
    });
})();
