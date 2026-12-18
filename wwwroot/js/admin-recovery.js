// Confirmación de acciones administrativas de recuperación.
// Confirma de forma delegada los envíos de formularios administrativos que solicitan confirmación.
document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) {
        return;
    }

    const message = form.dataset.tcConfirm;
    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});
