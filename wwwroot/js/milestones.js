// Interacciones de formularios y progreso de hitos.
// Inicializa el envío de formularios de hitos y la presentación del progreso.
document.addEventListener('DOMContentLoaded', () => {
// Valida los formularios de hitos y evita envíos duplicados durante el guardado.
  document.querySelectorAll('form[data-tc-milestone-form]').forEach((form) => {
    form.addEventListener('submit', () => {
      if (typeof window.jQuery !== 'undefined' && window.jQuery(form).data('validator')) {
        if (!window.jQuery(form).valid()) {
          return;
        }
      }

      const submitBtn = form.querySelector('button[type="submit"]');
      if (!submitBtn || submitBtn.disabled) {
        return;
      }

      const loadingLabel = submitBtn.getAttribute('data-tc-loading-text') || 'Guardando...';
      submitBtn.style.minWidth = `${submitBtn.offsetWidth}px`;
      submitBtn.disabled = true;
      submitBtn.textContent = loadingLabel;
    });
  });

// Ajusta visualmente las barras al porcentaje de progreso proporcionado.
  document.querySelectorAll('[data-tc-progress-bar]').forEach((bar) => {
    const raw = Number(bar.getAttribute('data-tc-progress-bar'));
    const width = Number.isFinite(raw) ? Math.max(0, Math.min(100, raw)) : 0;
    bar.style.width = `${width}%`;
  });
});
