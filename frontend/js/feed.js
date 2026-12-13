// Фильтры ленты: пока только визуальное переключение, без запросов к API.

document.querySelectorAll('[data-group]').forEach(function (button) {
  button.addEventListener('click', function () {
    const group = button.dataset.group;
    const isSingleChoice = button.closest('[data-single]') !== null;

    if (isSingleChoice) {
      document.querySelectorAll('[data-group="' + group + '"]').forEach(function (otherButton) {
        otherButton.classList.remove('is-active');
      });
      button.classList.add('is-active');
      return;
    }

    button.classList.toggle('is-active');
  });
});
