# Riesgos pendientes

1. No existe base PostgreSQL dedicada de pruebas en el entorno observado.
2. No se ejecutaron entrevistas reales ni capturas humanas finales.
3. Persisten vulnerabilidades advertidas por NuGet; requieren actualización o aceptación documentada.
4. No existe `.git` en el directorio; el respaldo externo fue creado, pero no hay control de cambios.
5. La compatibilidad CSP con todos los scripts debe verificarse con ejecución HTTP.
6. HSTS, cookies Secure y redirección HTTPS dependen del entorno de producción.
7. Cobertura real no se puede afirmar hasta ejecutar collector y revisar el informe.
