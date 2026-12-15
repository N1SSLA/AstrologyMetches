// Реальная лента кандидатов из модуля Matching.
// Фильтры слева пока только переключают внешний вид: API не поддерживает фильтрацию.

const candidatePhoto = document.getElementById('candidatePhoto');
const candidateName = document.getElementById('candidateName');
const candidateCity = document.getElementById('candidateCity');
const candidateCompat = document.getElementById('candidateCompat');
const candidateText = document.getElementById('candidateText');
const candidateActions = document.getElementById('candidateActions');
const passButton = document.getElementById('passButton');
const likeButton = document.getElementById('likeButton');
const scoreRing = document.getElementById('scoreRing');
const scoreRingProgress = document.getElementById('scoreRingProgress');
const scoreValue = document.getElementById('scoreValue');
const scoreDescription = document.getElementById('scoreDescription');
const aspectsList = document.getElementById('aspectsList');

const RING_LENGTH = 553;

let candidates = [];
let currentIndex = 0;
let isSwiping = false;

function currentCandidate() {
  return candidates[currentIndex] || null;
}

function setSwipeButtonsDisabled(disabled) {
  passButton.disabled = disabled;
  likeButton.disabled = disabled;
}

function renderAspects(aspects) {
  aspectsList.innerHTML = '';

  if (!aspects || aspects.length === 0) {
    const empty = document.createElement('p');
    empty.className = 'aspect-description';
    empty.textContent = 'Значимых аспектов не найдено.';
    aspectsList.appendChild(empty);
    return;
  }

  aspects.forEach(function (aspect) {
    const item = document.createElement('div');
    item.className = 'trait';

    const label = document.createElement('div');
    label.className = 'trait-label';

    const title = document.createElement('span');
    title.textContent = aspect.title;
    label.appendChild(title);

    const orb = document.createElement('span');
    orb.textContent = 'орб ' + Number(aspect.orb).toFixed(1) + '°';
    label.appendChild(orb);

    const description = document.createElement('p');
    description.className = 'aspect-description';
    description.textContent = aspect.description;

    item.appendChild(label);
    item.appendChild(description);
    aspectsList.appendChild(item);
  });
}

function renderCompatibility(percent, description, aspects) {
  const safePercent = Math.min(100, Math.max(0, Number(percent) || 0));
  const dash = Math.round((safePercent / 100) * RING_LENGTH);

  scoreRingProgress.setAttribute('stroke-dasharray', dash + ' ' + RING_LENGTH);
  scoreRing.setAttribute('aria-label', safePercent + ' процентов совместимости');
  scoreValue.textContent = safePercent + '%';
  scoreDescription.textContent = description || '';
  renderAspects(aspects);
}

function renderEmpty(message) {
  candidateName.textContent = 'Кандидатов пока нет';
  candidateCity.textContent = '';
  candidateCompat.textContent = '';
  candidateText.textContent = message;
  candidatePhoto.hidden = true;
  candidateActions.hidden = true;
  setSwipeButtonsDisabled(true);
  renderCompatibility(0, '', []);
}

function renderCurrentCandidate() {
  const candidate = currentCandidate();

  if (!candidate) {
    renderEmpty('Вы посмотрели всех доступных кандидатов. Загляните позже или обновите страницу.');
    return;
  }

  const name = candidate.age
    ? candidate.name + ', ' + candidate.age
    : candidate.name;

  candidateName.textContent = name;
  candidateCity.textContent = candidate.city || 'Город не указан';
  candidateCompat.textContent = candidate.matchPercent + '%';
  candidateText.textContent = candidate.scoreDescription
    || 'Совместимость рассчитана по вашим натальным картам.';

  if (candidate.mainPhotoUrl) {
    candidatePhoto.src = candidate.mainPhotoUrl;
    candidatePhoto.alt = 'Фото: ' + candidate.name;
    candidatePhoto.hidden = false;
  } else {
    candidatePhoto.hidden = true;
  }

  candidateActions.hidden = false;
  setSwipeButtonsDisabled(isSwiping);

  renderCompatibility(candidate.matchPercent, candidate.scoreDescription, candidate.aspects);
}

async function swipe(decision) {
  const candidate = currentCandidate();
  if (!candidate || isSwiping) {
    return;
  }

  isSwiping = true;
  setSwipeButtonsDisabled(true);

  try {
    const result = await apiRequest('/api/matching/swipes', {
      method: 'POST',
      body: {
        targetUserId: candidate.userId,
        decision: decision
      }
    });

    if (result && result.isMatch) {
      showToast('Взаимная симпатия! Мэтч сохранён.');
    }

    currentIndex += 1;
    renderCurrentCandidate();
  } catch (error) {
    showToast(error.message || 'Не удалось сохранить свайп.');
  } finally {
    isSwiping = false;
    if (currentCandidate()) {
      setSwipeButtonsDisabled(false);
    }
  }
}

async function loadCandidates() {
  try {
    candidates = await apiRequest('/api/matching/candidates') || [];
    currentIndex = 0;
    renderCurrentCandidate();
  } catch (error) {
    renderEmpty(error.message || 'Не удалось загрузить кандидатов.');
    showToast(error.message || 'Не удалось загрузить кандидатов.');
  }
}

passButton.addEventListener('click', function () {
  swipe('pass');
});

likeButton.addEventListener('click', function () {
  swipe('like');
});

loadCandidates();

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
