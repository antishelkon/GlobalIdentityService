const reveal = document.getElementById("reveal");
const password = document.getElementById("password");

if (reveal && password) {
    reveal.hidden = false;
    reveal.addEventListener("click", () => {
        const show = password.type === "password";
        password.type = show ? "text" : "password";
        reveal.setAttribute("aria-label", show ? "Скрыть пароль" : "Показать пароль");
    });
}
