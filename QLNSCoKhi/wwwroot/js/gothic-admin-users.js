document.addEventListener("DOMContentLoaded", function () {
    var rows = document.querySelectorAll(".g-table tbody tr");
    rows.forEach(function (row, i) {
        row.style.opacity = "0";
        row.style.transform = "translateY(6px)";
        setTimeout(function () {
            row.style.transition = "all .2s ease";
            row.style.opacity = "1";
            row.style.transform = "translateY(0)";
        }, 35 * i);
    });
});
