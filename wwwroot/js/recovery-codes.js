// Copia y descarga local de códigos de recuperación.
// Inicializa las acciones para copiar o descargar los códigos de recuperación de un solo uso.
(() => {
    const textArea = document.getElementById("recovery-codes");
    const status = document.getElementById("recovery-code-status");
    const copyButton = document.getElementById("copy-recovery-codes");
    const downloadButton = document.getElementById("download-recovery-codes");

    if (!(textArea instanceof HTMLTextAreaElement) ||
        !(status instanceof HTMLElement) ||
        !(copyButton instanceof HTMLButtonElement) ||
        !(downloadButton instanceof HTMLButtonElement)) {
        return;
    }

    copyButton.addEventListener("click", async () => {
        try {
            await navigator.clipboard.writeText(textArea.value);
            status.textContent = "Códigos copiados al portapapeles.";
        } catch {
            textArea.focus();
            textArea.select();
            status.textContent = "No se pudo acceder al portapapeles. Selecciona y copia los códigos manualmente.";
        }
    });

    downloadButton.addEventListener("click", () => {
        const file = new Blob([textArea.value], { type: "text/plain;charset=utf-8" });
        const url = URL.createObjectURL(file);
        const link = document.createElement("a");
        link.href = url;
        link.download = "timecapsule-recovery-codes.txt";
        link.click();
        window.setTimeout(() => URL.revokeObjectURL(url), 0);
        status.textContent = "Archivo de códigos descargado en este dispositivo.";
    });
})();
