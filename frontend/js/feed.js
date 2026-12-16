// Лента кандидатов из модуля Matching с фильтрами.

const candidateCard = document.querySelector('.candidate');
const candidatePhoto = document.getElementById('candidatePhoto');
const photoPrev = document.getElementById('photoPrev');
const photoNext = document.getElementById('photoNext');
const candidateSegments = document.getElementById('candidateSegments');
const candidateSettings = document.getElementById('candidateSettings');
const filtersModal = document.getElementById('filtersModal');
const filtersClose = document.getElementById('filtersClose');
const filtersApply = document.getElementById('filtersApply');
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
const ageMin = document.getElementById('ageMin');
const ageMax = document.getElementById('ageMax');
const ageMinValue = document.getElementById('ageMinValue');
const ageMaxValue = document.getElementById('ageMaxValue');
const filterGender = document.getElementById('filterGender');
const filterLookingFor = document.getElementById('filterLookingFor');
const interestsList = document.getElementById('interestsList');

const RING_LENGTH = 553;
const CANDIDATE_BATCH_SIZE = 12;
const PREFETCH_THRESHOLD = 3;

let candidates = [];
let currentIndex = 0;
let currentPhotoIndex = 0;
let isSwiping = false;
let hasMoreCandidates = true;
let isLoadingCandidates = false;
let candidatesRequestId = 0;
const selectedInterests = new Set();

function currentCandidate() {
  return candidates[currentIndex] || null;
}

function candidatePhotoUrls(candidate) {
  if (candidate && candidate.photoUrls && candidate.photoUrls.length > 0) {
    return candidate.photoUrls;
  }

  return candidate && candidate.mainPhotoUrl ? [candidate.mainPhotoUrl] : [];
}

function renderCandidatePhoto() {
  const urls = candidatePhotoUrls(currentCandidate());
  const hasPhoto = urls.length > 0;

  candidateCard.classList.toggle('candidate--no-photo', !hasPhoto);
  candidatePhoto.hidden = !hasPhoto;
  photoPrev.hidden = urls.length < 2;
  photoNext.hidden = urls.length < 2;

  if (!hasPhoto) {
    candidateSegments.innerHTML = '';
    return;
  }

  currentPhotoIndex = (currentPhotoIndex + urls.length) % urls.length;
  candidatePhoto.src = urls[currentPhotoIndex];
  candidatePhoto.alt = 'Фото: ' + currentCandidate().name;

  candidateSegments.innerHTML = '';
  urls.forEach(function (url, index) {
    const segment = document.createElement('span');
    segment.className = index <= currentPhotoIndex ? 'segment is-done' : 'segment';
    candidateSegments.appendChild(segment);
  });
}

function showPhoto(step) {
  const urls = candidatePhotoUrls(currentCandidate());
  if (urls.length < 2) {
    return;
  }

  currentPhotoIndex += step;
  renderCandidatePhoto();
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

function renderEmpty(message, title) {
  candidateName.textContent = title || 'Кандидатов пока нет';
  candidateCity.textContent = '';
  candidateCompat.textContent = '';
  candidateText.textContent = message;
  candidateCard.classList.add('candidate--no-photo');
  candidatePhoto.hidden = true;
  photoPrev.hidden = true;
  photoNext.hidden = true;
  candidateSegments.innerHTML = '';
  candidateActions.hidden = true;
  setSwipeButtonsDisabled(true);
  renderCompatibility(0, '', []);
}

function renderCurrentCandidate() {
  const candidate = currentCandidate();

  if (!candidate) {
    renderEmpty('Вы посмотрели всех доступных кандидатов или по выбранным фильтрам никого нет.');
    return;
  }

  const titleParts = [candidate.name];
  if (candidate.age) {
    titleParts.push(candidate.age);
  }
  if (candidate.zodiacSign) {
    titleParts.push(candidate.zodiacSign);
  }

  candidateName.textContent = titleParts.join(', ');
  candidateCity.textContent = candidate.city || 'Город не указан';
  candidateCompat.textContent = candidate.matchPercent + '%';
  candidateText.textContent = candidate.scoreDescription
    || 'Совместимость рассчитана по вашим натальным картам.';

  currentPhotoIndex = 0;
  renderCandidatePhoto();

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
    if (currentIndex < candidates.length) {
      renderCurrentCandidate();
      if (hasMoreCandidates && currentIndex >= candidates.length - PREFETCH_THRESHOLD) {
        loadNextCandidates(false);
      }
    } else if (hasMoreCandidates) {
      renderEmpty('Загружаем кандидатов...', 'Загрузка...');
      loadNextCandidates(false);
    } else {
      renderCurrentCandidate();
    }
  } catch (error) {
    showToast(error.message || 'Не удалось сохранить свайп.');
  } finally {
    isSwiping = false;
    if (currentCandidate()) {
      setSwipeButtonsDisabled(false);
    }
  }
}

function selectedValues(group) {
  return Array.from(document.querySelectorAll('[data-group="' + group + '"].is-active'))
    .map(function (button) {
      return button.dataset.value || button.textContent.trim();
    });
}

function renderInterests() {
  interestsList.innerHTML = '';

  INTEREST_OPTIONS.forEach(function (interest) {
    const button = document.createElement('button');
    button.className = 'chip' + (selectedInterests.has(interest) ? ' is-active' : '');
    button.type = 'button';
    button.textContent = interest;
    button.setAttribute('aria-pressed', selectedInterests.has(interest) ? 'true' : 'false');

    button.addEventListener('click', function () {
      if (selectedInterests.has(interest)) {
        selectedInterests.delete(interest);
      } else {
        selectedInterests.add(interest);
      }

      const isSelected = selectedInterests.has(interest);
      button.classList.toggle('is-active', isSelected);
      button.setAttribute('aria-pressed', isSelected ? 'true' : 'false');
    });

    interestsList.appendChild(button);
  });
}

function buildFilterQuery() {
  const params = new URLSearchParams();
  params.set('minAge', ageMin.value);
  params.set('maxAge', ageMax.value);

  if (filterGender.value) {
    params.set('gender', filterGender.value);
  }

  if (filterLookingFor.value) {
    params.set('lookingFor', filterLookingFor.value);
  }

  selectedValues('zodiac').forEach(function (zodiacSign) {
    params.append('zodiacSigns', zodiacSign);
  });

  selectedInterests.forEach(function (interest) {
    params.append('interests', interest);
  });

  return params.toString();
}

async function loadNextCandidates(isReload) {
  if (isLoadingCandidates || (!isReload && !hasMoreCandidates)) {
    return;
  }

  const requestId = candidatesRequestId;
  const offset = isReload ? 0 : candidates.length - currentIndex;
  isLoadingCandidates = true;

  try {
    const query = buildFilterQuery();
    const batch = await apiRequest(
      '/api/matching/candidates?' + query
        + '&offset=' + offset
        + '&limit=' + CANDIDATE_BATCH_SIZE) || [];

    if (requestId !== candidatesRequestId) {
      return;
    }

    hasMoreCandidates = batch.length === CANDIDATE_BATCH_SIZE;
    if (isReload) {
      candidates = batch;
      currentIndex = 0;
      renderCurrentCandidate();
      return;
    }

    const wasAtEnd = currentIndex >= candidates.length;
    candidates = candidates.concat(batch);
    if (wasAtEnd) {
      renderCurrentCandidate();
    }
  } catch (error) {
    if (requestId !== candidatesRequestId) {
      return;
    }

    hasMoreCandidates = false;
    const message = error.message || 'Не удалось загрузить кандидатов.';
    if (isReload) {
      renderEmpty(message);
    } else {
      renderCurrentCandidate();
    }
    showToast(message);
  } finally {
    if (requestId === candidatesRequestId) {
      isLoadingCandidates = false;
      if (currentCandidate() && !isSwiping) {
        setSwipeButtonsDisabled(false);
      }
    }
  }
}

function loadCandidates() {
  candidatesRequestId += 1;
  candidates = [];
  currentIndex = 0;
  currentPhotoIndex = 0;
  hasMoreCandidates = true;
  isLoadingCandidates = false;
  renderEmpty('Загружаем кандидатов...', 'Загрузка...');
  loadNextCandidates(true);
}

function syncAgeControls(changedInput) {
  let min = Number(ageMin.value);
  let max = Number(ageMax.value);

  if (min > max) {
    if (changedInput === ageMin) {
      max = min;
      ageMax.value = String(max);
    } else {
      min = max;
      ageMin.value = String(min);
    }
  }

  ageMinValue.textContent = String(min);
  ageMaxValue.textContent = String(max);
}

passButton.addEventListener('click', function () {
  swipe('pass');
});

likeButton.addEventListener('click', function () {
  swipe('like');
});

photoPrev.addEventListener('click', function () {
  showPhoto(-1);
});

photoNext.addEventListener('click', function () {
  showPhoto(1);
});

candidatePhoto.addEventListener('click', function () {
  const candidate = currentCandidate();
  const urls = candidatePhotoUrls(candidate);
  if (urls.length === 0 || typeof openLightbox !== 'function') {
    return;
  }

  openLightbox(urls[currentPhotoIndex], 'Фото: ' + candidate.name);
});



ageMin.addEventListener('input', function () {
  syncAgeControls(ageMin);
});

ageMax.addEventListener('input', function () {
  syncAgeControls(ageMax);
});

function openFilters() {
  filtersModal.hidden = false;
  filtersClose.focus();
}

function closeFilters() {
  filtersModal.hidden = true;
  candidateSettings.focus();
}

candidateSettings.addEventListener('click', openFilters);
filtersClose.addEventListener('click', closeFilters);
filtersApply.addEventListener('click', function () {
  closeFilters();
  loadCandidates();
});
filtersModal.querySelector('[data-close-filters]').addEventListener('click', closeFilters);

document.addEventListener('keydown', function (event) {
  if (event.key === 'Escape' && !filtersModal.hidden) {
    closeFilters();
  }
});

document.querySelectorAll('[data-group]').forEach(function (button) {
  button.addEventListener('click', function () {
    button.classList.toggle('is-active');
  });
});

syncAgeControls(null);
renderInterests();
loadCandidates();
