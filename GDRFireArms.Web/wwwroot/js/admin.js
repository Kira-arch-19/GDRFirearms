document.addEventListener("DOMContentLoaded", () => {

    const sidebar = document.getElementById("adminSidebar");
    const toggle = document.getElementById("sidebarToggle");

    toggle?.addEventListener("click", () => {
        const open = sidebar.classList.toggle("open");
        toggle.setAttribute("aria-expanded", String(open));
    });

    document.addEventListener("keydown", event => {
        if (event.key === "Escape") {
            sidebar?.classList.remove("open");
            toggle?.setAttribute("aria-expanded", "false");
        }
    });

    const current = window.location.pathname
        .toLowerCase()
        .replace(/\/index\/?$/, "")
        .replace(/\/$/, "");

    document.querySelectorAll(".sidebar-navigation a")
        .forEach(link => {

            const path = new URL(link.href).pathname
                .toLowerCase()
                .replace(/\/index\/?$/, "")
                .replace(/\/$/, "");

            if (
                current === path ||
                (path !== "/admin" &&
                 current.startsWith(path + "/"))
            ) {
                link.classList.add("active");
            }
        });
});
