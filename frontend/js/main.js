// Общие элементы интерфейса: мобильное меню, всплывающие сообщения,
// состояние входа в шапке и временные заглушки.

const burger = document.querySelector('.burger');
const mainNav = document.querySelector('.main-nav');

if (burger && mainNav) {
  burger.addEventListener('click', function () {
    const isOpen = mainNav.classList.toggle('is-open');
    burger.classList.toggle('is-open', isOpen);
    burger.setAttribute('aria-expanded', String(isOpen));
  });
}

let toastTimer = null;

function showToast(message) {
  let toast = document.querySelector('.toast');

  if (!toast) {
    toast = document.createElement('div');
    toast.className = 'toast';
    toast.setAttribute('role', 'status');
    document.body.appendChild(toast);
  }

  toast.textContent = message;
  toast.classList.add('is-visible');

  window.clearTimeout(toastTimer);
  toastTimer = window.setTimeout(function () {
    toast.classList.remove('is-visible');
  }, 3200);
}

// Если пользователь вошёл, заменяем ссылки «Войти» на email и кнопку «Выйти».
function renderAuthState() {
  const session = getSession();
  if (!session) {
    return;
  }

  document.querySelectorAll('.js-login').forEach(function (loginLink) {
    const wrapper = document.createElement('div');
    wrapper.className = 'auth-user';

    const chip = document.createElement('span');
    chip.className = 'user-chip';
    chip.title = session.email || '';

    const avatar = document.createElement('span');
    avatar.className = 'user-avatar';
    avatar.textContent = (session.email || '?').charAt(0).toUpperCase();

    const email = document.createElement('span');
    email.className = 'user-email';
    email.textContent = session.email || 'Аккаунт';

    chip.appendChild(avatar);
    chip.appendChild(email);

    const logoutButton = document.createElement('button');
    logoutButton.type = 'button';
    logoutButton.className = 'btn btn-dark btn-sm';
    logoutButton.textContent = 'Выйти';
    logoutButton.addEventListener('click', function () {
      clearSession();
      window.location.href = 'index.html';
    });

    wrapper.appendChild(chip);
    wrapper.appendChild(logoutButton);
    loginLink.replaceWith(wrapper);
  });
}

renderAuthState();

// На страницах с data-require-auth без сессии отправляем на вход.
if (document.body.dataset.requireAuth !== undefined && !getSession()) {
  window.location.replace('login.html');
}

// Временные заглушки для экранов, которые ещё не подключены к API.
document.querySelectorAll('form[data-stub]').forEach(function (form) {
  form.addEventListener('submit', function (event) {
    event.preventDefault();
    showToast(form.dataset.stub);
  });
});

document.querySelectorAll('[data-stub]:not(form)').forEach(function (element) {
  element.addEventListener('click', function (event) {
    if (element.tagName === 'A') {
      event.preventDefault();
    }
    showToast(element.dataset.stub);
  });
});
