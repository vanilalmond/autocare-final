(() => {
    "use strict";

    function initialiseFlashMessages() {
        document.querySelectorAll(".alert").forEach((alert) => {
            if (alert.classList.contains("alert-danger")) {
                alert.setAttribute("role", "alert");
                alert.setAttribute("aria-live", "assertive");
                return;
            }

            if (
                alert.classList.contains("alert-success") ||
                alert.classList.contains("alert-info") ||
                alert.classList.contains("alert-warning")
            ) {
                alert.setAttribute("role", "status");
                alert.setAttribute("aria-live", "polite");
            }
        });
    }

    function initialiseResponsiveTables() {
        const wrappers = Array.from(
            document.querySelectorAll(".table-responsive")
        );

        const updateWrapper = (wrapper) => {
            const table = wrapper.querySelector("table");

            if (!table) {
                return;
            }

            table.querySelectorAll("thead th").forEach((header) => {
                if (!header.hasAttribute("scope")) {
                    header.setAttribute("scope", "col");
                }
            });

            const isScrollable = table.scrollWidth > wrapper.clientWidth + 1;

            wrapper.classList.toggle("is-scrollable", isScrollable);

            if (isScrollable) {
                wrapper.setAttribute("tabindex", "0");

                if (!wrapper.hasAttribute("aria-label")) {
                    const caption = table.querySelector("caption");
                    const label = caption?.textContent?.trim();

                    wrapper.setAttribute(
                        "aria-label",
                        label || "Scrollable data table"
                    );
                }
            } else {
                wrapper.removeAttribute("tabindex");

                if (wrapper.getAttribute("aria-label") === "Scrollable data table") {
                    wrapper.removeAttribute("aria-label");
                }
            }
        };

        const updateAll = () => wrappers.forEach(updateWrapper);

        updateAll();
        window.addEventListener("resize", updateAll, { passive: true });
    }

    function initialiseServiceSelectionSummary() {
        const summary = document.querySelector(
            "[data-service-selection-summary]"
        );

        if (!summary) {
            return;
        }

        const countTarget = summary.querySelector(
            "[data-service-selection-count]"
        );

        const durationTarget = summary.querySelector(
            "[data-service-selection-duration]"
        );

        const totalTarget = summary.querySelector(
            "[data-service-selection-total]"
        );

        const serviceInputs = Array.from(
            document.querySelectorAll("[data-service-checkbox]")
        );

        if (
            !countTarget ||
            !durationTarget ||
            !totalTarget ||
            serviceInputs.length === 0
        ) {
            return;
        }

        const formatMoney = (amount) => {
            try {
                return new Intl.NumberFormat("en-MY", {
                    style: "currency",
                    currency: "MYR",
                    minimumFractionDigits: 2
                }).format(amount);
            } catch {
                return `RM ${amount.toFixed(2)}`;
            }
        };

        const updateSummary = () => {
            const selectedInputs = serviceInputs.filter(
                (input) => input.checked
            );

            const total = selectedInputs.reduce(
                (sum, input) => sum + (Number.parseFloat(input.dataset.price) || 0),
                0
            );

            const duration = selectedInputs.reduce(
                (sum, input) =>
                    sum + (Number.parseInt(input.dataset.duration, 10) || 0),
                0
            );

            const count = selectedInputs.length;

            countTarget.textContent =
                `${count} service${count === 1 ? "" : "s"}`;

            durationTarget.textContent =
                `${duration} min`;

            totalTarget.textContent = formatMoney(total);
        };

        serviceInputs.forEach((input) => {
            input.addEventListener("change", updateSummary);
        });

        updateSummary();
    }

    function initialiseOtpCodeFields() {
        document.querySelectorAll("[data-otp-code]").forEach((input) => {
            const normaliseCode = () => {
                const normalised = input.value.replace(/\D/g, "").slice(0, 6);

                if (input.value !== normalised) {
                    input.value = normalised;
                }
            };

            input.addEventListener("input", normaliseCode);

            input.addEventListener("paste", () => {
                window.setTimeout(normaliseCode, 0);
            });
        });
    }

    function initialiseSubmitOnceForms() {
        const forms = Array.from(
            document.querySelectorAll("form[data-submit-once]")
        );

        forms.forEach((form) => {
            if (form.dataset.submitOnceReady === "true") {
                return;
            }

            form.dataset.submitOnceReady = "true";

            form.addEventListener("submit", (event) => {
                if (event.defaultPrevented) {
                    return;
                }

                if (form.dataset.submitting === "true") {
                    event.preventDefault();
                    return;
                }

                if (typeof form.checkValidity === "function" && !form.checkValidity()) {
                    return;
                }

                const submitter = event.submitter instanceof HTMLElement
                    ? event.submitter
                    : form.querySelector("button[type='submit'], input[type='submit']");

                if (!submitter || submitter.hasAttribute("disabled")) {
                    return;
                }

                form.dataset.submitting = "true";
                form.setAttribute("aria-busy", "true");

                const submittingLabel =
                    submitter.dataset.submittingLabel || "Saving…";

                submitter.setAttribute("disabled", "disabled");
                submitter.classList.add("is-submitting");

                if (submitter instanceof HTMLInputElement) {
                    submitter.value = submittingLabel;
                } else {
                    submitter.textContent = submittingLabel;
                }
            });
        });
    }


    function initialiseSidebarDrawer() {
        const sidebar = document.querySelector("#appSidebar");
        const toggle = document.querySelector("[data-sidebar-toggle]");
        const closeButton = document.querySelector("[data-sidebar-close]");
        const backdrop = document.querySelector("[data-sidebar-backdrop]");

        if (!sidebar || !toggle || !closeButton || !backdrop) {
            return;
        }

        const mobileQuery = window.matchMedia("(max-width: 1199px)");
        const focusableSelector = [
            "a[href]",
            "button:not([disabled])",
            "input:not([disabled])",
            "select:not([disabled])",
            "textarea:not([disabled])",
            "[tabindex]:not([tabindex='-1'])"
        ].join(",");

        let opener = null;
        let backdropTimer = null;

        const isOpen = () => sidebar.classList.contains("is-open");

        const setToggleState = (open) => {
            toggle.setAttribute("aria-expanded", open ? "true" : "false");
            toggle.setAttribute(
                "aria-label",
                open ? "Close application menu" : "Open application menu"
            );
        };

        const hideBackdrop = () => {
            backdrop.classList.remove("is-visible");

            window.clearTimeout(backdropTimer);
            backdropTimer = window.setTimeout(() => {
                if (!isOpen()) {
                    backdrop.hidden = true;
                }
            }, 180);
        };

        const closeDrawer = ({ restoreFocus = true } = {}) => {
            if (!mobileQuery.matches || !isOpen()) {
                return;
            }

            sidebar.classList.remove("is-open");
            sidebar.setAttribute("aria-hidden", "true");
            document.body.classList.remove("sidebar-drawer-open");
            setToggleState(false);
            hideBackdrop();

            if (restoreFocus && opener && document.contains(opener)) {
                opener.focus();
            }
        };

        const openDrawer = () => {
            if (!mobileQuery.matches || isOpen()) {
                return;
            }

            opener = document.activeElement instanceof HTMLElement
                ? document.activeElement
                : toggle;

            window.clearTimeout(backdropTimer);
            backdrop.hidden = false;
            sidebar.classList.add("is-open");
            sidebar.setAttribute("aria-hidden", "false");
            document.body.classList.add("sidebar-drawer-open");
            setToggleState(true);

            window.requestAnimationFrame(() => {
                backdrop.classList.add("is-visible");
                closeButton.focus();
            });
        };

        const applyResponsiveState = () => {
            if (!mobileQuery.matches) {
                sidebar.classList.remove("is-open");
                sidebar.removeAttribute("aria-hidden");
                sidebar.removeAttribute("role");
                sidebar.removeAttribute("aria-modal");
                backdrop.hidden = true;
                backdrop.classList.remove("is-visible");
                document.body.classList.remove("sidebar-drawer-open");
                setToggleState(false);
                return;
            }

            sidebar.setAttribute("role", "dialog");
            sidebar.setAttribute("aria-modal", "true");

            if (!isOpen()) {
                sidebar.setAttribute("aria-hidden", "true");
            }

            setToggleState(isOpen());
        };

        toggle.addEventListener("click", () => {
            if (isOpen()) {
                closeDrawer();
            } else {
                openDrawer();
            }
        });

        closeButton.addEventListener("click", () => closeDrawer());
        backdrop.addEventListener("click", () => closeDrawer());

        sidebar.querySelectorAll("a").forEach((link) => {
            link.addEventListener("click", () => {
                closeDrawer({ restoreFocus: false });
            });
        });

        document.addEventListener("keydown", (event) => {
            if (!mobileQuery.matches || !isOpen()) {
                return;
            }

            if (event.key === "Escape") {
                event.preventDefault();
                closeDrawer();
                return;
            }

            if (event.key !== "Tab") {
                return;
            }

            const focusable = Array.from(
                sidebar.querySelectorAll(focusableSelector)
            ).filter((element) => !element.hasAttribute("disabled"));

            if (focusable.length === 0) {
                event.preventDefault();
                closeButton.focus();
                return;
            }

            const first = focusable[0];
            const last = focusable[focusable.length - 1];

            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                first.focus();
            }
        });

        if (typeof mobileQuery.addEventListener === "function") {
            mobileQuery.addEventListener("change", applyResponsiveState);
        } else if (typeof mobileQuery.addListener === "function") {
            mobileQuery.addListener(applyResponsiveState);
        }

        applyResponsiveState();
    }



    function getControlLabel(form, control) {
        if (control.id) {
            const matchingLabel = Array.from(form.querySelectorAll("label")).find(
                (label) => label.htmlFor === control.id
            );

            if (matchingLabel) {
                return matchingLabel.textContent.trim();
            }
        }

        return control.getAttribute("aria-label") || control.name || "Filter";
    }

    function getControlValue(control) {
        if (control instanceof HTMLSelectElement) {
            const selectedOption = control.selectedOptions?.[0];
            return selectedOption?.textContent?.trim() || control.value.trim();
        }

        if (control instanceof HTMLInputElement && control.type === "checkbox") {
            return control.checked ? "Enabled" : "";
        }

        if (control instanceof HTMLInputElement && control.type === "radio") {
            return control.checked ? control.value.trim() : "";
        }

        return typeof control.value === "string" ? control.value.trim() : "";
    }

    function initialiseFilterSummaries() {
        document.querySelectorAll("form[data-filter-summary]").forEach((form) => {
            const existingSummary = form.parentElement?.querySelector(
                ".active-filter-summary[data-generated-filter-summary]"
            );

            existingSummary?.remove();

            const activeFilters = Array.from(
                form.querySelectorAll("input, select, textarea")
            )
                .filter((control) => {
                    if (control instanceof HTMLInputElement) {
                        return ![
                            "hidden",
                            "submit",
                            "button",
                            "reset",
                            "file"
                        ].includes(control.type);
                    }

                    return control instanceof HTMLSelectElement ||
                        control instanceof HTMLTextAreaElement;
                })
                .map((control) => ({
                    label: getControlLabel(form, control),
                    value: getControlValue(control)
                }))
                .filter((filter) => filter.value.length > 0);

            if (activeFilters.length === 0) {
                return;
            }

            const summary = document.createElement("div");
            summary.className = "active-filter-summary";
            summary.dataset.generatedFilterSummary = "true";
            summary.setAttribute("role", "status");
            summary.setAttribute("aria-live", "polite");

            const summaryLabel = document.createElement("span");
            summaryLabel.className = "active-filter-summary-label";
            summaryLabel.textContent = "Active filters:";

            const filterList = document.createElement("ul");
            filterList.className = "active-filter-summary-list";

            activeFilters.forEach((filter) => {
                const item = document.createElement("li");
                item.className = "active-filter-summary-chip";
                item.textContent = `${filter.label}: ${filter.value}`;
                filterList.appendChild(item);
            });

            summary.append(summaryLabel, filterList);
            form.insertAdjacentElement("afterend", summary);
        });
    }

    function getTableTitle(table) {
        const explicitTitle = table.dataset.tableTitle?.trim();

        if (explicitTitle) {
            return explicitTitle;
        }

        const contentSection = table.closest(
            ".content-card, .dashboard-card, .vehicle-panel, .report-section"
        );

        const heading = contentSection?.querySelector(
            ".content-card-header h2, .content-card-header h3, .panel-heading h2, h2, h3"
        );

        return heading?.textContent?.trim() || "Data table";
    }

    function initialiseDataTableSemantics() {
        document.querySelectorAll("table").forEach((table) => {
            const title = getTableTitle(table);

            if (!table.querySelector("caption")) {
                const caption = document.createElement("caption");
                caption.className = "visually-hidden";
                caption.textContent = title;
                table.insertBefore(caption, table.firstChild);
            }

            if (!table.hasAttribute("aria-label")) {
                table.setAttribute("aria-label", title);
            }

            table.querySelectorAll("thead th").forEach((header) => {
                if (!header.hasAttribute("scope")) {
                    header.setAttribute("scope", "col");
                }

                if (!header.textContent.trim()) {
                    header.classList.add("table-action-heading");
                    const visuallyHiddenText = document.createElement("span");
                    visuallyHiddenText.className = "visually-hidden";
                    visuallyHiddenText.textContent = "Actions";
                    header.appendChild(visuallyHiddenText);
                }
            });
        });
    }

    function initialiseCurrentPageIndicators() {
        document
            .querySelectorAll(".pagination .page-item.active .page-link")
            .forEach((link) => link.setAttribute("aria-current", "page"));

        document.querySelectorAll(".status-filter a.btn").forEach((link) => {
            if (link.classList.contains("btn-primary")) {
                link.setAttribute("aria-current", "page");
            } else {
                link.removeAttribute("aria-current");
            }
        });
    }


    function initialiseContextBackLinks() {
        document.querySelectorAll("a.btn-outline-secondary").forEach((link) => {
            const label = link.textContent.replace(/\s+/g, " ").trim();

            if (!/^back(?:\s|$)/i.test(label)) {
                return;
            }

            link.classList.add("context-back-link");

            if (!link.hasAttribute("aria-label")) {
                link.setAttribute("aria-label", label);
            }
        });
    }

    function initialiseCompactPageSpacing() {
        document
            .querySelectorAll("body.app-authenticated .app-main > .container.py-5")
            .forEach((container) => {
                container.classList.add("app-content-container");
            });
    }

    function initialiseRecommendationEstimate() {
        const panel = document.querySelector("[data-recommendation-estimate]");
        const itemsContainer = document.querySelector("#recommendation-items");

        if (!panel || !itemsContainer) {
            return;
        }

        const totalTarget = panel.querySelector(
            "[data-recommendation-estimate-total]"
        );
        const countTarget = panel.querySelector(
            "[data-recommendation-estimate-count]"
        );

        if (!totalTarget || !countTarget) {
            return;
        }

        const formatMoney = (amount) => {
            try {
                return new Intl.NumberFormat("en-MY", {
                    style: "currency",
                    currency: "MYR",
                    minimumFractionDigits: 2
                }).format(amount);
            } catch {
                return `RM ${amount.toFixed(2)}`;
            }
        };

        const updateEstimate = () => {
            const rows = Array.from(
                itemsContainer.querySelectorAll(".recommendation-item")
            );

            const total = rows.reduce((sum, row) => {
                const quantity = Number.parseFloat(
                    row.querySelector(".item-quantity")?.value || "0"
                );
                const price = Number.parseFloat(
                    row.querySelector(".item-price")?.value || "0"
                );

                return sum +
                    (Number.isFinite(quantity) ? quantity : 0) *
                    (Number.isFinite(price) ? price : 0);
            }, 0);

            totalTarget.textContent = formatMoney(total);
            countTarget.textContent =
                `${rows.length} item${rows.length === 1 ? "" : "s"}`;
        };

        itemsContainer.addEventListener("input", (event) => {
            if (
                event.target instanceof HTMLElement &&
                event.target.matches(".item-quantity, .item-price")
            ) {
                updateEstimate();
            }
        });

        itemsContainer.addEventListener("change", () => {
            window.setTimeout(updateEstimate, 0);
        });

        const observer = new MutationObserver(() => {
            window.setTimeout(updateEstimate, 0);
        });

        observer.observe(itemsContainer, {
            childList: true,
            subtree: true
        });

        updateEstimate();
    }

    function initialise() {
        initialiseFlashMessages();
        initialiseResponsiveTables();
        initialiseServiceSelectionSummary();
        initialiseOtpCodeFields();
        initialiseSidebarDrawer();
        initialiseFilterSummaries();
        initialiseDataTableSemantics();
        initialiseCurrentPageIndicators();
        initialiseContextBackLinks();
        initialiseCompactPageSpacing();
        initialiseRecommendationEstimate();

        // Run after page-specific unobtrusive validation has attached its submit handler.
        window.setTimeout(initialiseSubmitOnceForms, 0);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialise, {
            once: true
        });
    } else {
        initialise();
    }
})();
