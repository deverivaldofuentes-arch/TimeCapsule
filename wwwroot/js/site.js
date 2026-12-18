// Preferencia y control del tema visual del sitio.
// Carga la preferencia del tema y prepara los controles al iniciar la página.
document.addEventListener('DOMContentLoaded', () => {
  const root = document.documentElement;
  const storageKey = 'tc-theme';
  const savedTheme = localStorage.getItem(storageKey);
  const preferredTheme = window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  const initialTheme = savedTheme === 'dark' || savedTheme === 'light' ? savedTheme : preferredTheme;

  // Aplica el tema activo y sincroniza las etiquetas e iconos accesibles.
  const applyTheme = (theme) => {
    root.setAttribute('data-bs-theme', theme);
    document.querySelectorAll('[data-tc-theme-toggle]').forEach((button) => {
      const label = button.querySelector('[data-tc-theme-label]');
      const icon = button.querySelector('[data-tc-theme-icon]');
      const nextTheme = theme === 'dark' ? 'light' : 'dark';
      button.setAttribute('aria-label', `Cambiar a tema ${nextTheme === 'dark' ? 'oscuro' : 'claro'}`);
      if (label) {
        label.textContent = `Tema ${theme === 'dark' ? 'oscuro' : 'claro'}`;
      }
      if (icon) {
        icon.textContent = theme === 'dark' ? '☾' : '◐';
      }
    });
  };

  applyTheme(initialTheme);

  // Registra el cambio de tema al activar cualquiera de los controles.
  document.querySelectorAll('[data-tc-theme-toggle]').forEach((button) => {
    button.addEventListener('click', () => {
      const nextTheme = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
      localStorage.setItem(storageKey, nextTheme);
      applyTheme(nextTheme);
    });
  });
});
