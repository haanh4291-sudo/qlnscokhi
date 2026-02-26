document.addEventListener("DOMContentLoaded", function () {
    var currentPath = window.location.pathname.toLowerCase();

    document.querySelectorAll(".navbar .nav-link[href]").forEach(function (link) {
        var href = link.getAttribute("href");
        if (!href) return;
        if (href !== "/" && currentPath.startsWith(href.toLowerCase())) link.classList.add("active");
        else if (href === "/" && currentPath === "/") link.classList.add("active");
    });

    var nav = document.querySelector(".navbar");
    if (nav) {
        var onScroll = function () {
            if (window.scrollY > 8) nav.classList.add("scrolled");
            else nav.classList.remove("scrolled");
        };
        onScroll();
        window.addEventListener("scroll", onScroll, { passive: true });
    }

    var btn = document.getElementById("btnSidebarToggle");
    var icon = document.getElementById("iconSidebarToggle");

    function applySidebarState(collapsed) {
        document.body.classList.toggle("sidebar-collapsed", collapsed);
        if (icon) {
            icon.classList.toggle("bi-layout-sidebar-inset", !collapsed);
            icon.classList.toggle("bi-layout-sidebar", collapsed);
        }
    }

    var saved = localStorage.getItem("sidebarCollapsed");
    applySidebarState(saved === "1");

    if (btn) {
        btn.addEventListener("click", function () {
            var collapsed = !document.body.classList.contains("sidebar-collapsed");
            applySidebarState(collapsed);
            localStorage.setItem("sidebarCollapsed", collapsed ? "1" : "0");
        });
    }
});
