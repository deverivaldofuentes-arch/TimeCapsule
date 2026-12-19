(function () {
    'use strict';

    document.querySelectorAll('[data-email-autocomplete]').forEach(function (component) {
        var input = component.querySelector('input[type="search"]');
        var results = component.querySelector('[role="listbox"]');
        var status = component.querySelector('[data-search-status]');
        var selectedContainer = component.querySelector('[data-selected-users]');
        var idInput = component.dataset.idInput
            ? document.querySelector(component.dataset.idInput)
            : null;
        var emailInput = component.dataset.emailInput
            ? document.querySelector(component.dataset.emailInput)
            : null;
        var isMultiple = component.dataset.selectionMode === 'multiple';
        var selected = new Map();
        var timer;
        var request;
        var sequence = 0;

        if (!input || !results) return;

        var closeResults = function () {
            results.hidden = true;
            results.classList.add('d-none');
            input.setAttribute('aria-expanded', 'false');
        };

        var openResults = function () {
            results.hidden = false;
            results.classList.remove('d-none');
            input.setAttribute('aria-expanded', 'true');
        };

        var announce = function (message) {
            if (status) status.textContent = message;
        };

        var clearSingleSelection = function () {
            if (isMultiple || selected.size === 0) return;
            selected.clear();
            if (idInput) {
                idInput.value = '';
                idInput.dispatchEvent(new Event('change', { bubbles: true }));
            }
            if (emailInput) emailInput.value = '';
            if (selectedContainer) selectedContainer.replaceChildren();
        };

        var renderSelected = function () {
            if (!selectedContainer) return;
            selectedContainer.replaceChildren();
            selected.forEach(function (user, id) {
                var chip = document.createElement('span');
                chip.className = 'tc-pill tc-pill-shared';
                chip.appendChild(document.createTextNode(user.email));

                var remove = document.createElement('button');
                remove.type = 'button';
                remove.className = 'btn-close btn-close-sm ms-2';
                remove.setAttribute('aria-label', 'Quitar ' + user.email);
                remove.addEventListener('click', function () {
                    selected.delete(id);
                    if (isMultiple) {
                        var hidden = component.closest('form').querySelector(
                            'input[name="' + component.dataset.hiddenName + '"][value="' + id + '"]');
                        if (hidden) hidden.remove();
                    } else {
                        if (idInput) {
                            idInput.value = '';
                            idInput.dispatchEvent(new Event('change', { bubbles: true }));
                        }
                        if (emailInput) emailInput.value = '';
                        input.value = '';
                    }
                    renderSelected();
                });
                chip.appendChild(remove);
                selectedContainer.appendChild(chip);
            });
        };

        var choose = function (user) {
            if (!user || !user.id || !user.email) return;
            sequence += 1;
            if (request) request.abort();
            if (isMultiple) {
                if (selected.has(user.id)) return;
                selected.set(user.id, user);
                var hidden = document.createElement('input');
                hidden.type = 'hidden';
                hidden.name = component.dataset.hiddenName;
                hidden.value = user.id;
                component.closest('form').appendChild(hidden);
                input.value = '';
                announce('Cuenta seleccionada: ' + user.email);
            } else {
                selected.clear();
                selected.set(user.id, user);
                if (idInput) {
                    idInput.value = user.id;
                    idInput.dispatchEvent(new Event('change', { bubbles: true }));
                }
                if (emailInput) emailInput.value = user.email;
                input.value = user.email;
                announce('Cuenta seleccionada: ' + user.email);
            }

            renderSelected();
            closeResults();
            component.dispatchEvent(new CustomEvent('user-email-selected', {
                bubbles: true,
                detail: user
            }));
        };

        var search = async function () {
            var term = input.value.trim();
            var currentSequence = sequence;
            if (request) request.abort();

            results.replaceChildren();
            closeResults();
            if (term.length < 2) {
                announce('Escribe al menos dos caracteres del correo electrónico.');
                return;
            }

            announce('Buscando correos electrónicos...');
            request = new AbortController();
            try {
                var separator = component.dataset.searchUrl.indexOf('?') === -1 ? '?' : '&';
                var response = await fetch(
                    component.dataset.searchUrl + separator + 'q=' + encodeURIComponent(term),
                    { signal: request.signal });
                if (currentSequence !== sequence) return;
                if (!response.ok) {
                    announce('No fue posible buscar cuentas. Inténtalo nuevamente.');
                    return;
                }

                var users = await response.json();
                if (currentSequence !== sequence) return;
                var available = users.filter(function (user) {
                    return user && user.id && user.email &&
                        (!isMultiple || !selected.has(user.id));
                });
                if (available.length === 0) {
                    announce('No se encontraron correos electrónicos coincidentes.');
                    return;
                }

                available.forEach(function (user) {
                    var option = document.createElement('button');
                    option.type = 'button';
                    option.className = 'btn tc-surface-inset text-start';
                    option.setAttribute('role', 'option');
                    option.textContent = user.email;
                    option.addEventListener('click', function () { choose(user); });
                    option.addEventListener('keydown', function (event) {
                        if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return;
                        event.preventDefault();
                        var options = Array.from(results.querySelectorAll('[role="option"]'));
                        var index = options.indexOf(option);
                        var next = event.key === 'ArrowDown'
                            ? Math.min(index + 1, options.length - 1)
                            : Math.max(index - 1, 0);
                        options[next].focus();
                    });
                    results.appendChild(option);
                });
                announce(available.length + ' coincidencia' + (available.length === 1 ? '' : 's') + '.');
                openResults();
            } catch (error) {
                if (error.name === 'AbortError' || currentSequence !== sequence) return;
                announce('No fue posible buscar cuentas. Inténtalo nuevamente.');
            }
        };

        input.setAttribute('aria-expanded', 'false');
        input.addEventListener('input', function () {
            sequence += 1;
            if (!isMultiple && selected.size > 0 &&
                input.value.trim().toLowerCase() !== selected.values().next().value.email.toLowerCase()) {
                clearSingleSelection();
            }
            clearTimeout(timer);
            if (request) request.abort();
            results.replaceChildren();
            closeResults();
            if (input.value.trim().length < 2) {
                announce('Escribe al menos dos caracteres del correo electrónico.');
                return;
            }
            timer = setTimeout(search, 300);
        });
        input.addEventListener('keydown', function (event) {
            if (event.key === 'ArrowDown') {
                var firstOption = results.querySelector('[role="option"]');
                if (firstOption) {
                    event.preventDefault();
                    firstOption.focus();
                }
            } else if (event.key === 'Enter' && !results.hidden) {
                var first = results.querySelector('[role="option"]');
                if (first) {
                    event.preventDefault();
                    first.click();
                }
            } else if (event.key === 'Escape') {
                closeResults();
            }
        });
        document.addEventListener('pointerdown', function (event) {
            if (!component.contains(event.target)) closeResults();
        });
        component.addEventListener('focusout', function (event) {
            if (!component.contains(event.relatedTarget)) {
                window.setTimeout(function () {
                    if (!component.contains(document.activeElement)) closeResults();
                }, 0);
            }
        });
        component.addEventListener('clear-selection', function () {
            sequence += 1;
            if (request) request.abort();
            selected.clear();
            if (idInput) {
                idInput.value = '';
                idInput.dispatchEvent(new Event('change', { bubbles: true }));
            }
            if (emailInput) emailInput.value = '';
            input.value = '';
            results.replaceChildren();
            closeResults();
            announce('');
            renderSelected();
        });
        closeResults();
    });
})();
