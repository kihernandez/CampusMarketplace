document.addEventListener("click", function (event) {
    const button = event.target.closest("[data-toggle-password]");

    if (!button) {
        return;
    }

    const inputId = button.getAttribute("data-toggle-password");
    const passwordInput = document.getElementById(inputId);

    if (!passwordInput) {
        return;
    }

    const isPassword = passwordInput.type === "password";

    passwordInput.type = isPassword ? "text" : "password";
    button.textContent = isPassword ? "Hide" : "Show";
    button.setAttribute("aria-pressed", String(isPassword));
});