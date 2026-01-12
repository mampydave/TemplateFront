document.addEventListener('DOMContentLoaded', function () {
    const loginContainer = document.querySelector('.login-container');
    const loginForm = document.querySelector('.login-form') || document.querySelector('form');
    const loginButton = document.querySelector('.btn-login');


    if (loginContainer) {
        loginContainer.classList.add('animate-in');
    }

    window.togglePassword = function () {
        const passwordInput = document.querySelector('input[name="Input.MotDePasse"]');
        const toggleIcon = document.getElementById('toggleIcon');
        if (passwordInput && toggleIcon) {
            if (passwordInput.type === 'password') {
                passwordInput.type = 'text';
                toggleIcon.className = 'fas fa-eye-slash';
            } else {
                passwordInput.type = 'password';
                toggleIcon.className = 'fas fa-eye';
            }
        }
    };

    if (loginForm && loginButton) {
        function setLoadingState(isLoading) {
            if (isLoading) {
                loginButton.classList.add('loading');
                loginButton.disabled = true;

                const btnText = loginButton.querySelector('.btn-text');
                const btnIcon = loginButton.querySelector('.btn-icon');

                if (btnText) {
                    btnText.textContent = 'Connexion en cours...';
                }

                if (btnIcon) {
                    btnIcon.className = 'fas fa-spinner fa-spin btn-icon';
                }

                loginButton.setAttribute('aria-busy', 'true');
                loginButton.setAttribute('aria-label', 'Connexion en cours, veuillez patienter');
            } else {
                loginButton.classList.remove('loading');
                loginButton.disabled = false;

                const btnText = loginButton.querySelector('.btn-text');
                const btnIcon = loginButton.querySelector('.btn-icon');

                if (btnText) {
                    btnText.textContent = 'Se connecter';
                }

                if (btnIcon) {
                    btnIcon.className = 'fas fa-arrow-right btn-icon';
                }

                loginButton.removeAttribute('aria-busy');
                loginButton.setAttribute('aria-label', 'Se connecter à votre compte');
            }
        }

        $(loginForm).on('submit', function (e) {
            if ($(this).valid()) {
                setLoadingState(true);
            }
        });

        $(document).ajaxComplete(function (event, xhr, settings) {
            if (settings.url === loginForm.action || settings.url.includes('/Login')) {
                
                setTimeout(() => {
                    setLoadingState(false);
                }, 300); 
            }
        });

        $(document).ajaxError(function (event, xhr, settings) {
            if (settings.url === loginForm.action || settings.url.includes('/Login')) {
                setTimeout(() => {
                    setLoadingState(false);
                }, 300);
            }
        });
    }
});