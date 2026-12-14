// Общие элементы интерфейса: мобильное меню и временные заглушки.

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
  }, 2400);
}

// Пока API нет, формы и кнопки просто показывают сообщение.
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
