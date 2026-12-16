// Публичная страница другого пользователя: анкета, фото и совместимость.

const RING_LENGTH = 553;

const userName = document.getElementById('userName');
const userAvatar = document.getElementById('userAvatar');
const userSub = document.getElementById('userSub');
const userBio = document.getElementById('userBio');
const userAge = document.getElementById('userAge');
const userGender = document.getElementById('userGender');
const userLookingFor = document.getElementById('userLookingFor');
const userResidenceCity = document.getElementById('userResidenceCity');
const userBirthCity = document.getElementById('userBirthCity');
const userInterests = document.getElementById('userInterests');
const userPhotos = document.getElementById('userPhotos');
const userPhotosEmpty = document.getElementById('userPhotosEmpty');
const scoreRing = document.getElementById('scoreRing');
const scoreRingProgress = document.getElementById('scoreRingProgress');
const scoreValue = document.getElementById('scoreValue');
const scoreDescription = document.getElementById('scoreDescription');
const aspectsList = document.getElementById('aspectsList');

const params = new URLSearchParams(window.location.search);
const targetUserId = params.get('userId');

function renderProfile(profile) {
  userName.textContent = profile.age
    ? profile.name + ', ' + profile.age
    : profile.name;
  userAvatar.textContent = (profile.name || '?').charAt(0).toUpperCase();
  userSub.textContent = [profile.residenceCity, profile.birthCity]
    .filter(Boolean)
    .join(' · ');
  userBio.textContent = profile.bio || 'Пользователь пока не рассказал о себе.';
  userAge.textContent = profile.age ? String(profile.age) : '—';
  userGender.textContent = profile.gender || '—';
  userLookingFor.textContent = profile.lookingFor || '—';
  userResidenceCity.textContent = profile.residenceCity || '—';
  userBirthCity.textContent = profile.birthCity || '—';
  userInterests.textContent = profile.interests || '—';
}

async function loadPhotos(profileId) {
  try {
    const photos = await apiRequest('/api/profiles/' + profileId + '/photos') || [];
    userPhotos.innerHTML = '';
    userPhotosEmpty.hidden = photos.length > 0;

    photos.forEach(function (photo) {
      const image = document.createElement('img');
      image.src = photo.url;
      image.alt = 'Фото пользователя';
      userPhotos.appendChild(image);
    });
  } catch (error) {
    userPhotosEmpty.hidden = false;
    userPhotosEmpty.textContent = error.message || 'Не удалось загрузить фото.';
  }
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

function renderCompatibility(compatibility) {
  const safePercent = Math.min(100, Math.max(0, Number(compatibility.matchPercent) || 0));
  const dash = Math.round((safePercent / 100) * RING_LENGTH);

  scoreRingProgress.setAttribute('stroke-dasharray', dash + ' ' + RING_LENGTH);
  scoreRing.setAttribute('aria-label', safePercent + ' процентов совместимости');
  scoreValue.textContent = safePercent + '%';
  scoreDescription.textContent = compatibility.scoreDescription || '';
  renderAspects(compatibility.aspects);
}

async function loadCompatibility() {
  try {
    const compatibility = await apiRequest('/api/astrology/compatibility/' + targetUserId);
    renderCompatibility(compatibility);
  } catch (error) {
    scoreValue.textContent = '—';
    scoreDescription.textContent = error.message || 'Совместимость недоступна.';
    renderAspects([]);
  }
}

async function loadPage() {
  if (!targetUserId) {
    userName.textContent = 'Пользователь не выбран';
    userBio.textContent = 'Откройте профиль из уведомления или из вкладки «Мэтчи».';
    return;
  }

  try {
    const profile = await apiRequest('/api/profiles/users/' + targetUserId);
    renderProfile(profile);
    await loadPhotos(profile.id);
    await loadCompatibility();
  } catch (error) {
    userName.textContent = 'Профиль не найден';
    userBio.textContent = error.message || 'Не удалось загрузить профиль.';
  }
}

loadPage();
