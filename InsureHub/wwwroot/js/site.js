// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// InsureHub Theme Management

(function () {

    function applyTheme(theme) {

        const selectedTheme =
            theme === "dark" ? "dark" : "light";

        document.documentElement.setAttribute(
            "data-bs-theme", selectedTheme);

        try {
            localStorage.setItem(
                "insurehub-theme", selectedTheme);
        } catch {
            // Theme still works if storage is unavailable.
        }

        document.querySelectorAll(
            "[data-theme-choice]"
        ).forEach(button => {

            const selected =
                button.dataset.themeChoice === selectedTheme;

            button.classList.toggle(
                "selected", selected);

            button.setAttribute(
                "aria-pressed", String(selected));
        });
    }

    let savedTheme = "light";

    try {
        savedTheme =
            localStorage.getItem("insurehub-theme")
            || "light";
    } catch {
        savedTheme = "light";
    }

    applyTheme(savedTheme);

    document.querySelectorAll(
        "[data-theme-choice]"
    ).forEach(button => {

        button.addEventListener("click", function () {

            applyTheme(this.dataset.themeChoice);

        });
    });

    const toggle =
        document.getElementById("themeToggle");

    if (toggle) {

        toggle.addEventListener("click", function () {

            const current =
                document.documentElement.getAttribute(
                    "data-bs-theme");

            applyTheme(
                current === "dark" ? "light" : "dark");

        });
    }

})();

// Update chart colors when the theme changes

const chartThemeObserver = new MutationObserver(() => {

    if (typeof Chart === "undefined") {
        return;
    }

    const isDark =
        document.documentElement.getAttribute(
            "data-bs-theme") === "dark";

    const textColor =
        isDark ? "#cbd5e1" : "#64748b";

    const gridColor =
        isDark ? "#334155" : "#e2e8f0";

    Chart.defaults.color = textColor;

    Object.values(Chart.instances).forEach(chart => {

        chart.options.color = textColor;

        if (chart.options.plugins?.legend) {

            chart.options.plugins.legend.labels ??= {};

            chart.options.plugins.legend.labels.color =
                textColor;
        }

        Object.values(
            chart.options.scales || {}
        ).forEach(scale => {

            scale.ticks ??= {};
            scale.grid ??= {};

            scale.ticks.color = textColor;
            scale.grid.color = gridColor;
        });

        chart.update("none");

    });

});

chartThemeObserver.observe(
    document.documentElement,
    {
        attributes: true,
        attributeFilter: ["data-bs-theme"]
    }
);
