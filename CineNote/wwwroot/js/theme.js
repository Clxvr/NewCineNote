window.cineNoteGetTheme = function () {
    return document.documentElement.getAttribute("data-theme") === "dark" ? "dark" : "light";
};

window.cineNoteSetTheme = function (theme) {
    var value = theme === "dark" ? "dark" : "light";
    document.documentElement.setAttribute("data-theme", value);

    try {
        localStorage.setItem("cinenote-theme", value);
    } catch (e) {
        // localStorage может быть недоступен (приватный режим) — тема всё равно применится.
    }
};
