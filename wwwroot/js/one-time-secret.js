// Copia asistida de secretos de entrega única.
// Copia el secreto de entrega única y ofrece una selección manual si el portapapeles no está disponible.
document.querySelectorAll("[data-copy-target]").forEach((button) => {
    button.addEventListener("click", async () => {
        const targetId = button.getAttribute("data-copy-target");
        const target = targetId ? document.getElementById(targetId) : null;
        const status = document.getElementById("one-time-secret-status");
        if (!(target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement)) {
            return;
        }

        try {
            await navigator.clipboard.writeText(target.value);
            if (status) {
                status.textContent = "Secreto copiado al portapapeles.";
            }
        } catch {
            target.focus();
            target.select();
            if (status) {
                status.textContent = "No se pudo acceder al portapapeles. El valor quedó seleccionado para copiarlo manualmente.";
            }
        }
    });
});
