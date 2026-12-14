
document.addEventListener("DOMContentLoaded", function () {
    console.log("Tuan Bao Palace website is ready.");

    const navLinks = document.querySelectorAll(".nav-link-custom");

    navLinks.forEach(function (link) {
        link.addEventListener("click", function () {
            console.log("Navigating:", link.textContent.trim());
        });
    });
});
