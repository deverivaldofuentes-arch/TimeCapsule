// Interacciones de formularios, selectores y progreso de objetivos.
// Inicializa las interacciones de objetivos al cargar la página.
document.addEventListener('DOMContentLoaded', () => {
// Sincroniza la selección de ámbito con el selector de viaje compartido.
  const scopeRadios = document.querySelectorAll('input[name="IsShared"]');
  const journeyWrapper = document.getElementById('shared-journey-selector');
  const journeySelect = document.getElementById('SharedJourneyId');

  const syncJourneyVisibility = () => {
    if (!journeyWrapper || scopeRadios.length === 0) {
      return;
    }

    const selected = Array.from(scopeRadios).find((radio) => radio.checked);
    const isShared = selected && selected.value === 'true';
    journeyWrapper.classList.toggle('d-none', !isShared);
    if (journeySelect) {
      journeySelect.disabled = !isShared;
    }
  };

  scopeRadios.forEach((radio) => {
    radio.addEventListener('change', syncJourneyVisibility);
  });
  syncJourneyVisibility();

  const progressModeSelect = document.getElementById('ProgressMode');
  const editProgressInput = document.getElementById('edit-goal-progress-input');
  const editProgressHelp = document.getElementById('edit-goal-progress-help');

// Adapta el campo y la ayuda según el modo manual o automático del progreso.
  const syncEditProgressMode = () => {
    if (!progressModeSelect || !editProgressInput) {
      return;
    }

    const isAutomatic = progressModeSelect.value === 'Automatic';
    editProgressInput.readOnly = isAutomatic;
    editProgressInput.classList.toggle('bg-light', isAutomatic);
    if (editProgressHelp) {
      editProgressHelp.textContent = isAutomatic
        ? 'Modo Automático: el porcentaje se recalculará automáticamente a partir de los hitos completados al guardar.'
        : 'Modo Manual: puedes ajustar el porcentaje entre 0% y 100%. Si el estado es Completado, debe ser 100%.';
    }
  };

  if (progressModeSelect && editProgressInput) {
    progressModeSelect.addEventListener('change', syncEditProgressMode);
    syncEditProgressMode();
  }

// Mantiene sincronizados el control deslizante y el valor numérico del progreso.
  const progressRange = document.getElementById('goal-progress-range');
  const progressValue = document.getElementById('goal-progress-number');

  if (progressRange && progressValue) {
    progressRange.addEventListener('input', () => {
      progressValue.value = progressRange.value;
    });
    progressValue.addEventListener('input', () => {
      const clamped = Math.max(0, Math.min(100, Number(progressValue.value) || 0));
      progressRange.value = String(clamped);
    });
  }

// Valida los formularios de objetivos y bloquea reenvíos mientras se guardan.
  document.querySelectorAll('form[data-tc-goal-form]').forEach((form) => {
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
