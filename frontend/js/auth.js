// Формы входа и регистрации: отправляют email и пароль в API и сохраняют JWT.

function setFormMessage(element, message) {
  if (!element) {
    return;
  }

  element.textContent = message;
  element.hidden = !message;
}

function setButtonLoading(button, isLoading, loadingText) {
  if (isLoading) {
    button.dataset.label = button.textContent;
    button.textContent = loadingText;
  } else if (button.dataset.label) {
    button.textContent = button.dataset.label;
  }

  button.disabled = isLoading;
}

// Регистрация на главной странице.
const registerForm = document.querySelector('[data-register-form]');

if (registerForm) {
  const errorBox = registerForm.querySelector('.form-error');
  const successBox = registerForm.querySelector('.form-success');
  const submitButton = registerForm.querySelector('button[type="submit"]');

  registerForm.addEventListener('submit', async function (event) {
    event.preventDefault();
    setFormMessage(errorBox, '');
    setFormMessage(successBox, '');

    const email = registerForm.elements.email.value.trim();
    const password = registerForm.elements.password.value;

    setButtonLoading(submitButton, true, 'Создаём аккаунт...');

    try {
      const auth = await apiRequest('/api/users/register', {
        method: 'POST',
        auth: false,
        body: { email: email, password: password }
      });

      saveSession(auth, email);
      registerForm.reset();
      renderAuthState();
      setFormMessage(successBox, 'Аккаунт создан. Переходим к профилю...');
      showToast('Добро пожаловать в AstroMatch ✦');

      // После регистрации сразу заполняем данные рождения — без них не построить карту.
      window.setTimeout(function () {
        window.location.href = 'profile.html';
      }, 600);
    } catch (error) {
      setFormMessage(errorBox, error.message);
    } finally {
      setButtonLoading(submitButton, false);
    }
  });
}

// Вход на отдельной странице login.html.
const loginForm = document.querySelector('[data-login-form]');

if (loginForm) {
  const errorBox = loginForm.querySelector('.form-error');
  const submitButton = loginForm.querySelector('button[type="submit"]');

  loginForm.addEventListener('submit', async function (event) {
    event.preventDefault();
    setFormMessage(errorBox, '');

    const email = loginForm.elements.email.value.trim();
    const password = loginForm.elements.password.value;

    setButtonLoading(submitButton, true, 'Входим...');

    try {
      const auth = await apiRequest('/api/users/login', {
        method: 'POST',
        auth: false,
        body: { email: email, password: password }
      });

      saveSession(auth, email);
      window.location.href = 'index.html';
    } catch (error) {
      setFormMessage(errorBox, error.message);
      setButtonLoading(submitButton, false);
    }
  });
}
