(function () {
    "use strict";

    function activateDashboardTab(targetId) {
        if (!targetId) return;

        document.querySelectorAll(".dash-nav-item").forEach((btn) => {
            btn.classList.toggle("is-active", btn.getAttribute("data-target") === targetId);
        });

        document.querySelectorAll(".dash-panel").forEach((panel) => {
            panel.classList.toggle("is-visible", panel.id === targetId);
        });
    }

    function openParameterModal(modalEl, config) {
        if (!modalEl) return;

        const idInput = modalEl.querySelector("#param-form-id");
        const nameInput = modalEl.querySelector("#param-form-naam");
        const valueInput = modalEl.querySelector("#param-form-waarde");
        const confirmCheckbox = modalEl.querySelector("#param-form-bevestigd");
        const titleEl = modalEl.querySelector("#param-modal-title");
        const descEl = modalEl.querySelector("#param-modal-description");
        const formatEl = modalEl.querySelector("#param-modal-format");
        const submitBtn = modalEl.querySelector("#param-modal-submit");

        const isEdit = Boolean(config && config.isEdit);
        const isCore = Boolean(config && config.isCore);
        const name = (config && config.name) || "";
        const value = (config && config.value) || "";
        const description = (config && config.description) || "Aangepaste systeemparameter.";
        const format = (config && config.format) || "Tekst of getal (max. 500 tekens)";

        if (idInput) idInput.value = isEdit && config.id ? config.id : "";
        if (nameInput) {
            nameInput.value = name;
            nameInput.readOnly = isEdit && isCore;
        }
        if (valueInput) valueInput.value = value;
        if (confirmCheckbox) confirmCheckbox.checked = false;

        if (titleEl) {
            titleEl.textContent = isEdit ? `Edit Parameter: ${name}` : "Add New Parameter";
        }
        if (descEl) descEl.textContent = description;
        if (formatEl) formatEl.textContent = format;
        if (submitBtn) submitBtn.textContent = isEdit ? "Save Parameter" : "Create Parameter";

        modalEl.classList.add("is-open");
        modalEl.setAttribute("aria-hidden", "false");
        document.body.classList.add("modal-open");

        if (valueInput && isEdit) {
            valueInput.focus();
        } else if (nameInput) {
            nameInput.focus();
        }
    }

    function closeParameterModal(modalEl) {
        if (!modalEl) return;

        modalEl.classList.remove("is-open");
        modalEl.setAttribute("aria-hidden", "true");
        document.body.classList.remove("modal-open");
    }

    document.addEventListener("DOMContentLoaded", () => {
        // Sync active tab on initial / server-rendered load
        const activeBtn = document.querySelector(".dash-nav-item.is-active");
        if (activeBtn) {
            activateDashboardTab(activeBtn.getAttribute("data-target"));
        }

        // Tab click handlers
        document.querySelectorAll(".dash-nav-item").forEach((btn) => {
            btn.addEventListener("click", () => {
                activateDashboardTab(btn.getAttribute("data-target"));
            });
        });

        const modalEl = document.getElementById("parameter-modal");
        if (!modalEl) return;

        // If server rendered the modal open (e.g. validation errors), lock background scroll
        if (modalEl.classList.contains("is-open")) {
            document.body.classList.add("modal-open");
        }

        // "+ New Parameter" button
        const openCreateBtn = document.getElementById("btn-open-create-parameter");
        if (openCreateBtn) {
            openCreateBtn.addEventListener("click", () => {
                openParameterModal(modalEl, { isEdit: false });
            });
        }

        // "Edit" buttons on parameter rows
        document.querySelectorAll(".js-edit-parameter").forEach((btn) => {
            btn.addEventListener("click", () => {
                openParameterModal(modalEl, {
                    isEdit: true,
                    id: btn.getAttribute("data-id") || "",
                    name: btn.getAttribute("data-naam") || "",
                    value: btn.getAttribute("data-waarde") || "",
                    description: btn.getAttribute("data-beschrijving") || "",
                    format: btn.getAttribute("data-formaat") || "",
                    isCore: btn.getAttribute("data-is-kern") === "true"
                });
            });
        });

        // Close buttons & backdrop click
        modalEl.querySelectorAll("[data-close-modal]").forEach((el) => {
            el.addEventListener("click", () => closeParameterModal(modalEl));
        });

        modalEl.addEventListener("click", (e) => {
            if (e.target === modalEl) {
                closeParameterModal(modalEl);
            }
        });

        document.addEventListener("keydown", (e) => {
            if (e.key === "Escape" && modalEl.classList.contains("is-open")) {
                closeParameterModal(modalEl);
            }
        });
    });
})();