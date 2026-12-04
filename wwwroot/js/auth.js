document.addEventListener('DOMContentLoaded', () => {
  document.querySelectorAll('[data-tc-toggle-password]').forEach((button) => {
    button.addEventListener('click', () => {
      const targetId = button.getAttribute('data-tc-toggle-password');
      const input = targetId ? document.getElementById(targetId) : null;
      if (!input) {
        return;
      }

      const isPassword = input.getAttribute('type') === 'password';
      input.setAttribute('type', isPassword ? 'text' : 'password');
      button.setAttribute('aria-pressed', isPassword ? 'true' : 'false');
      button.textContent = isPassword ? 'Ocultar' : 'Mostrar';
    });
  });

  document.querySelectorAll('form[data-tc-auth-form]').forEach((form) => {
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

      const loadingLabel = submitBtn.getAttribute('data-tc-loading-text') || 'Procesando...';
      submitBtn.style.minWidth = `${submitBtn.offsetWidth}px`;
      submitBtn.disabled = true;
      submitBtn.textContent = loadingLabel;
    });
  });
});
