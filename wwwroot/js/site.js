document.addEventListener('DOMContentLoaded', () => {
  const root = document.documentElement;
  const storageKey = 'tc-theme';
  const savedTheme = localStorage.getItem(storageKey);
  const preferredTheme = window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  const initialTheme = savedTheme === 'dark' || savedTheme === 'light' ? savedTheme : preferredTheme;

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

  document.querySelectorAll('[data-tc-theme-toggle]').forEach((button) => {
    button.addEventListener('click', () => {
      const nextTheme = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
      localStorage.setItem(storageKey, nextTheme);
      applyTheme(nextTheme);
    });
  });
});
