function toggleMenu() {
    var navLinks = document.getElementById("navLinks");
    var menuBtn = document.getElementById("menuBtn");

    navLinks.classList.toggle("active");
    menuBtn.classList.toggle("active");
}


/* Close menu when link clicked (mobile) */
document.addEventListener("DOMContentLoaded", function () {
    var links = document.querySelectorAll(".nav-links a");

    links.forEach(function (link) {
        link.addEventListener("click", function () {
            document.getElementById("navLinks").classList.remove("active");
        });
    });
});
