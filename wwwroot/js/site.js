/**
 * AutoCare shared browser behavior.
 *
 * This file enhances server-rendered pages with progressive UI behavior such as
 * navigation, validation assistance, confirmation dialogs, notification updates,
 * formatting, and accessibility support. Server-side authorization and validation
 * remain authoritative; JavaScript must never be treated as a security boundary.
 */

(() => {
    "use strict";

    /**
     * Performs the initialise flash messages browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseFlashMessages() {
        // Step: Locate the required DOM element before applying behavior.
        document.querySelectorAll(".alert").forEach((alert) => {
            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            if (alert.classList.contains("alert-danger")) {
                alert.setAttribute("role", "alert");
                alert.setAttribute("aria-live", "assertive");
                return;
            }

            if (
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                alert.classList.contains("alert-success") ||
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                alert.classList.contains("alert-info") ||
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                alert.classList.contains("alert-warning")
            ) {
                alert.setAttribute("role", "status");
                alert.setAttribute("aria-live", "polite");
            }
        });
    }

    /**
     * Performs the initialise responsive tables browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseResponsiveTables() {
        const wrappers = Array.from(
            // Step: Locate the required DOM element before applying behavior.
            document.querySelectorAll(".table-responsive")
        );

        /**
         * Performs the update wrapper browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const updateWrapper = (wrapper) => {
            // Step: Locate the required DOM element before applying behavior.
            const table = wrapper.querySelector("table");

            if (!table) {
                return;
            }

            // Step: Locate the required DOM element before applying behavior.
            table.querySelectorAll("thead th").forEach((header) => {
                if (!header.hasAttribute("scope")) {
                    header.setAttribute("scope", "col");
                }
            });

            const isScrollable = table.scrollWidth > wrapper.clientWidth + 1;

            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            wrapper.classList.toggle("is-scrollable", isScrollable);

            if (isScrollable) {
                wrapper.setAttribute("tabindex", "0");

                if (!wrapper.hasAttribute("aria-label")) {
                    // Step: Locate the required DOM element before applying behavior.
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

        /**
         * Performs the update all browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const updateAll = () => wrappers.forEach(updateWrapper);

        updateAll();
        // Step: Register the UI event handler after locating the relevant element.
        window.addEventListener("resize", updateAll, { passive: true });
    }

    /**
     * Performs the initialise service selection summary browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseServiceSelectionSummary() {
        // Step: Locate the required DOM element before applying behavior.
        const summary = document.querySelector(
            "[data-service-selection-summary]"
        );

        if (!summary) {
            return;
        }

        // Step: Locate the required DOM element before applying behavior.
        const countTarget = summary.querySelector(
            "[data-service-selection-count]"
        );

        // Step: Locate the required DOM element before applying behavior.
        const durationTarget = summary.querySelector(
            "[data-service-selection-duration]"
        );

        // Step: Locate the required DOM element before applying behavior.
        const totalTarget = summary.querySelector(
            "[data-service-selection-total]"
        );

        const serviceInputs = Array.from(
            // Step: Locate the required DOM element before applying behavior.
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

        /**
         * Performs the format money browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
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

        /**
         * Performs the update summary browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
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
            // Step: Register the UI event handler after locating the relevant element.
            input.addEventListener("change", updateSummary);
        });

        updateSummary();
    }

    /**
     * Performs the initialise otp code fields browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseOtpCodeFields() {
        // Step: Locate the required DOM element before applying behavior.
        document.querySelectorAll("[data-otp-code]").forEach((input) => {
            /**
             * Performs the normalise code browser-side operation.
             * It reads the current DOM state, applies a focused presentation update, and
             * leaves all authorization, persistence, and final validation to the server.
             */
            const normaliseCode = () => {
                const normalised = input.value.replace(/\D/g, "").slice(0, 6);

                if (input.value !== normalised) {
                    input.value = normalised;
                }
            };

            // Step: Register the UI event handler after locating the relevant element.
            input.addEventListener("input", normaliseCode);

            // Step: Register the UI event handler after locating the relevant element.
            input.addEventListener("paste", () => {
                window.setTimeout(normaliseCode, 0);
            });
        });
    }

    /**
     * Performs the initialise submit once forms browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseSubmitOnceForms() {
        const forms = Array.from(
            // Step: Locate the required DOM element before applying behavior.
            document.querySelectorAll("form[data-submit-once]")
        );

        forms.forEach((form) => {
            if (form.dataset.submitOnceReady === "true") {
                return;
            }

            form.dataset.submitOnceReady = "true";

            // Step: Register the UI event handler after locating the relevant element.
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
                    // Step: Locate the required DOM element before applying behavior.
                    : form.querySelector("button[type='submit'], input[type='submit']");

                if (!submitter || submitter.hasAttribute("disabled")) {
                    return;
                }

                form.dataset.submitting = "true";
                form.setAttribute("aria-busy", "true");

                const submittingLabel =
                    submitter.dataset.submittingLabel || "Saving…";

                submitter.setAttribute("disabled", "disabled");
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                submitter.classList.add("is-submitting");

                if (submitter instanceof HTMLInputElement) {
                    submitter.value = submittingLabel;
                } else {
                    submitter.textContent = submittingLabel;
                }
            });
        });
    }


    /**
     * Performs the initialise sidebar drawer browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseSidebarDrawer() {
        // Step: Locate the required DOM element before applying behavior.
        const sidebar = document.querySelector("#appSidebar");
        // Step: Locate the required DOM element before applying behavior.
        const toggle = document.querySelector("[data-sidebar-toggle]");
        // Step: Locate the required DOM element before applying behavior.
        const closeButton = document.querySelector("[data-sidebar-close]");
        // Step: Locate the required DOM element before applying behavior.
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

        /**
         * Performs the is open browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
        const isOpen = () => sidebar.classList.contains("is-open");

        /**
         * Performs the set toggle state browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const setToggleState = (open) => {
            toggle.setAttribute("aria-expanded", open ? "true" : "false");
            toggle.setAttribute(
                "aria-label",
                open ? "Close application menu" : "Open application menu"
            );
        };

        /**
         * Performs the hide backdrop browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const hideBackdrop = () => {
            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            backdrop.classList.remove("is-visible");

            window.clearTimeout(backdropTimer);
            backdropTimer = window.setTimeout(() => {
                if (!isOpen()) {
                    backdrop.hidden = true;
                }
            }, 180);
        };

        /**
         * Performs the close drawer browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const closeDrawer = ({ restoreFocus = true } = {}) => {
            if (!mobileQuery.matches || !isOpen()) {
                return;
            }

            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            sidebar.classList.remove("is-open");
            sidebar.setAttribute("aria-hidden", "true");
            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            document.body.classList.remove("sidebar-drawer-open");
            setToggleState(false);
            hideBackdrop();

            if (restoreFocus && opener && document.contains(opener)) {
                opener.focus();
            }
        };

        /**
         * Performs the open drawer browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const openDrawer = () => {
            if (!mobileQuery.matches || isOpen()) {
                return;
            }

            opener = document.activeElement instanceof HTMLElement
                ? document.activeElement
                : toggle;

            window.clearTimeout(backdropTimer);
            backdrop.hidden = false;
            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            sidebar.classList.add("is-open");
            sidebar.setAttribute("aria-hidden", "false");
            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            document.body.classList.add("sidebar-drawer-open");
            setToggleState(true);

            window.requestAnimationFrame(() => {
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                backdrop.classList.add("is-visible");
                closeButton.focus();
            });
        };

        /**
         * Performs the apply responsive state browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const applyResponsiveState = () => {
            if (!mobileQuery.matches) {
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                sidebar.classList.remove("is-open");
                sidebar.removeAttribute("aria-hidden");
                sidebar.removeAttribute("role");
                sidebar.removeAttribute("aria-modal");
                backdrop.hidden = true;
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                backdrop.classList.remove("is-visible");
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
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

        // Step: Register the UI event handler after locating the relevant element.
        toggle.addEventListener("click", () => {
            if (isOpen()) {
                closeDrawer();
            } else {
                openDrawer();
            }
        });

        // Step: Register the UI event handler after locating the relevant element.
        closeButton.addEventListener("click", () => closeDrawer());
        // Step: Register the UI event handler after locating the relevant element.
        backdrop.addEventListener("click", () => closeDrawer());

        // Step: Locate the required DOM element before applying behavior.
        sidebar.querySelectorAll("a").forEach((link) => {
            // Step: Register the UI event handler after locating the relevant element.
            link.addEventListener("click", () => {
                closeDrawer({ restoreFocus: false });
            });
        });

        // Step: Register the UI event handler after locating the relevant element.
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
                // Step: Locate the required DOM element before applying behavior.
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
            // Step: Register the UI event handler after locating the relevant element.
            mobileQuery.addEventListener("change", applyResponsiveState);
        } else if (typeof mobileQuery.addListener === "function") {
            mobileQuery.addListener(applyResponsiveState);
        }

        applyResponsiveState();
    }



    /**
     * Performs the get control label browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function getControlLabel(form, control) {
        if (control.id) {
            // Step: Locate the required DOM element before applying behavior.
            const matchingLabel = Array.from(form.querySelectorAll("label")).find(
                (label) => label.htmlFor === control.id
            );

            if (matchingLabel) {
                return matchingLabel.textContent.trim();
            }
        }

        return control.getAttribute("aria-label") || control.name || "Filter";
    }

    /**
     * Performs the get control value browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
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

    /**
     * Performs the initialise filter summaries browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseFilterSummaries() {
        // Step: Locate the required DOM element before applying behavior.
        document.querySelectorAll("form[data-filter-summary]").forEach((form) => {
            // Step: Locate the required DOM element before applying behavior.
            const existingSummary = form.parentElement?.querySelector(
                ".active-filter-summary[data-generated-filter-summary]"
            );

            existingSummary?.remove();

            const activeFilters = Array.from(
                // Step: Locate the required DOM element before applying behavior.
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

    /**
     * Performs the get table title browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function getTableTitle(table) {
        const explicitTitle = table.dataset.tableTitle?.trim();

        if (explicitTitle) {
            return explicitTitle;
        }

        const contentSection = table.closest(
            ".content-card, .dashboard-card, .vehicle-panel, .report-section"
        );

        // Step: Locate the required DOM element before applying behavior.
        const heading = contentSection?.querySelector(
            ".content-card-header h2, .content-card-header h3, .panel-heading h2, h2, h3"
        );

        return heading?.textContent?.trim() || "Data table";
    }

    /**
     * Performs the initialise data table semantics browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseDataTableSemantics() {
        // Step: Locate the required DOM element before applying behavior.
        document.querySelectorAll("table").forEach((table) => {
            const title = getTableTitle(table);

            // Step: Locate the required DOM element before applying behavior.
            if (!table.querySelector("caption")) {
                const caption = document.createElement("caption");
                caption.className = "visually-hidden";
                caption.textContent = title;
                table.insertBefore(caption, table.firstChild);
            }

            if (!table.hasAttribute("aria-label")) {
                table.setAttribute("aria-label", title);
            }

            // Step: Locate the required DOM element before applying behavior.
            table.querySelectorAll("thead th").forEach((header) => {
                if (!header.hasAttribute("scope")) {
                    header.setAttribute("scope", "col");
                }

                if (!header.textContent.trim()) {
                    // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                    header.classList.add("table-action-heading");
                    const visuallyHiddenText = document.createElement("span");
                    visuallyHiddenText.className = "visually-hidden";
                    visuallyHiddenText.textContent = "Actions";
                    header.appendChild(visuallyHiddenText);
                }
            });
        });
    }

    /**
     * Performs the initialise current page indicators browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseCurrentPageIndicators() {
        document
            // Step: Locate the required DOM element before applying behavior.
            .querySelectorAll(".pagination .page-item.active .page-link")
            .forEach((link) => link.setAttribute("aria-current", "page"));

        // Step: Locate the required DOM element before applying behavior.
        document.querySelectorAll(".status-filter a.btn").forEach((link) => {
            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            if (link.classList.contains("btn-primary")) {
                link.setAttribute("aria-current", "page");
            } else {
                link.removeAttribute("aria-current");
            }
        });
    }


    /**
     * Performs the initialise context back links browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseContextBackLinks() {
        // Step: Locate the required DOM element before applying behavior.
        document.querySelectorAll("a.btn-outline-secondary").forEach((link) => {
            const label = link.textContent.replace(/\s+/g, " ").trim();

            if (!/^back(?:\s|$)/i.test(label)) {
                return;
            }

            // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
            link.classList.add("context-back-link");

            if (!link.hasAttribute("aria-label")) {
                link.setAttribute("aria-label", label);
            }
        });
    }

    /**
     * Performs the initialise compact page spacing browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseCompactPageSpacing() {
        document
            // Step: Locate the required DOM element before applying behavior.
            .querySelectorAll("body.app-authenticated .app-main > .container.py-5")
            .forEach((container) => {
                // Step: Update CSS state classes instead of embedding presentation rules in JavaScript.
                container.classList.add("app-content-container");
            });
    }

    /**
     * Performs the initialise recommendation estimate browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
    function initialiseRecommendationEstimate() {
        // Step: Locate the required DOM element before applying behavior.
        const panel = document.querySelector("[data-recommendation-estimate]");
        // Step: Locate the required DOM element before applying behavior.
        const itemsContainer = document.querySelector("#recommendation-items");

        if (!panel || !itemsContainer) {
            return;
        }

        // Step: Locate the required DOM element before applying behavior.
        const totalTarget = panel.querySelector(
            "[data-recommendation-estimate-total]"
        );
        // Step: Locate the required DOM element before applying behavior.
        const countTarget = panel.querySelector(
            "[data-recommendation-estimate-count]"
        );

        if (!totalTarget || !countTarget) {
            return;
        }

        /**
         * Performs the format money browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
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

        /**
         * Performs the update estimate browser-side operation.
         * It reads the current DOM state, applies a focused presentation update, and
         * leaves all authorization, persistence, and final validation to the server.
         */
        const updateEstimate = () => {
            const rows = Array.from(
                // Step: Locate the required DOM element before applying behavior.
                itemsContainer.querySelectorAll(".recommendation-item")
            );

            const total = rows.reduce((sum, row) => {
                const quantity = Number.parseFloat(
                    // Step: Locate the required DOM element before applying behavior.
                    row.querySelector(".item-quantity")?.value || "0"
                );
                const price = Number.parseFloat(
                    // Step: Locate the required DOM element before applying behavior.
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

        // Step: Register the UI event handler after locating the relevant element.
        itemsContainer.addEventListener("input", (event) => {
            if (
                event.target instanceof HTMLElement &&
                event.target.matches(".item-quantity, .item-price")
            ) {
                updateEstimate();
            }
        });

        // Step: Register the UI event handler after locating the relevant element.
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

    /**
     * Performs the initialise browser-side operation.
     * It reads the current DOM state, applies a focused presentation update, and
     * leaves all authorization, persistence, and final validation to the server.
     */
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
        // Step: Register the UI event handler after locating the relevant element.
        document.addEventListener("DOMContentLoaded", initialise, {
            once: true
        });
    } else {
        initialise();
    }
})();
