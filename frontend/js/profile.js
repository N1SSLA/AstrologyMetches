// Страница профиля: данные рождения, натальная карта и фото.
// Работает только с существующими модулями API: Profiles и Astrology.

// AstroService отдаёт как полные названия, так и трёхбуквенные коды знаков.
const SIGN_NAMES = {
  Aries: 'Овен',
  Taurus: 'Телец',
  Gemini: 'Близнецы',
  Cancer: 'Рак',
  Leo: 'Лев',
  Virgo: 'Дева',
  Libra: 'Весы',
  Scorpio: 'Скорпион',
  Sagittarius: 'Стрелец',
  Capricorn: 'Козерог',
  Aquarius: 'Водолей',
  Pisces: 'Рыбы',
  Ari: 'Овен',
  Tau: 'Телец',
  Gem: 'Близнецы',
  Can: 'Рак',
  Vir: 'Дева',
  Lib: 'Весы',
  Sco: 'Скорпион',
  Sag: 'Стрелец',
  Cap: 'Козерог',
  Aqu: 'Водолей',
  Pis: 'Рыбы'
};

const ELEMENT_NAMES = {
  Fire: 'Огонь',
  Earth: 'Земля',
  Air: 'Воздух',
  Water: 'Вода'
};

const ELEMENT_CLASSES = {
  Fire: 'fire',
  Earth: 'earth',
  Air: 'air',
  Water: 'water'
};

const MAX_PHOTOS = 6;
const MAX_PHOTO_BYTES = 5 * 1024 * 1024;

const profileName = document.getElementById('profileName');
const profileAvatar = document.getElementById('profileAvatar');
const profileSub = document.getElementById('profileSub');
const profileBio = document.getElementById('profileBio');
const profileGender = document.getElementById('profileGender');
const profileLookingFor = document.getElementById('profileLookingFor');
const profileResidenceCity = document.getElementById('profileResidenceCity');
const profileInterests = document.getElementById('profileInterests');
const photoCount = document.getElementById('photoCount');
const dominantElement = document.getElementById('dominantElement');

const birthDate = document.getElementById('birthDate');
const birthTime = document.getElementById('birthTime');
const birthCity = document.getElementById('birthCity');
const birthZone = document.getElementById('birthZone');

const chartImage = document.getElementById('chartImage');
const chartCaption = document.getElementById('chartCaption');

const photoGrid = document.getElementById('photoGrid');
const photoInput = document.getElementById('photoInput');
const addPhotoButton = document.getElementById('addPhotoButton');

const profileFormPanel = document.getElementById('profileFormPanel');
const profileForm = document.getElementById('profileForm');
const profileFormError = document.getElementById('profileFormError');
const profileFormSuccess = document.getElementById('profileFormSuccess');
const nameInput = document.getElementById('name');
const bioInput = document.getElementById('bio');
const genderInput = document.getElementById('gender');
const lookingForInput = document.getElementById('lookingFor');
const residenceCityInput = document.getElementById('residenceCity');
const interestsChoices = document.getElementById('interestsChoices');
const dateInput = document.getElementById('dateOfBirth');
const timeInput = document.getElementById('timeOfBirth');
const cityInput = document.getElementById('city');
const timeZoneInput = document.getElementById('timeZone');
const hideBirthTimeInput = document.getElementById('hideBirthTime');
const editProfileButton = document.getElementById('editProfileButton');
const editBirthButton = document.getElementById('editBirthButton');
const cancelProfileForm = document.getElementById('cancelProfileForm');

let currentProfile = null;
let chartObjectUrl = null;
let timeZoneManuallyEdited = false;
let timeZoneLookupTimer = null;
const selectedProfileInterests = new Set();

chartImage.addEventListener('click', function () {
  if (chartObjectUrl && typeof openLightbox === 'function') {
    openLightbox(chartObjectUrl, 'Натальная карта');
  }
});

function setMessage(element, message) {
  element.textContent = message;
  element.hidden = !message;
}

function formatDate(value) {
  if (!value) {
    return '—';
  }

  const parts = value.split('-');
  if (parts.length !== 3) {
    return value;
  }

  return parts[2] + '.' + parts[1] + '.' + parts[0];
}

function formatTime(value) {
  if (!value) {
    return '—';
  }

  return value.slice(0, 5);
}

function showProfileForm(show) {
  profileFormPanel.hidden = !show;
  if (show) {
    setMessage(profileFormError, '');
    setMessage(profileFormSuccess, '');
    profileFormPanel.scrollIntoView({ block: 'start', behavior: 'smooth' });
  }
}

function renderProfileInterests() {
  interestsChoices.innerHTML = '';
  const options = INTEREST_OPTIONS.slice();

  selectedProfileInterests.forEach(function (interest) {
    if (!options.includes(interest)) {
      options.push(interest);
    }
  });

  options.forEach(function (interest) {
    const button = document.createElement('button');
    const isSelected = selectedProfileInterests.has(interest);
    button.type = 'button';
    button.className = 'chip' + (isSelected ? ' is-active' : '');
    button.textContent = interest;
    button.setAttribute('aria-pressed', isSelected ? 'true' : 'false');

    button.addEventListener('click', function () {
      if (selectedProfileInterests.has(interest)) {
        selectedProfileInterests.delete(interest);
      } else {
        selectedProfileInterests.add(interest);
      }

      const selected = selectedProfileInterests.has(interest);
      button.classList.toggle('is-active', selected);
      button.setAttribute('aria-pressed', selected ? 'true' : 'false');
    });

    interestsChoices.appendChild(button);
  });
}

function fillSelectedInterests(value) {
  selectedProfileInterests.clear();
  (value || '').split(',').forEach(function (part) {
    const interest = part.trim();
    if (!interest) {
      return;
    }

    const known = INTEREST_OPTIONS.find(function (option) {
      return option.toLowerCase() === interest.toLowerCase();
    });
    selectedProfileInterests.add(known || interest);
  });

  renderProfileInterests();
}

function fillProfileForm(profile) {
  nameInput.value = profile ? profile.name : '';
  bioInput.value = profile ? profile.bio || '' : '';
  genderInput.value = profile ? profile.gender || '' : '';
  lookingForInput.value = profile ? profile.lookingFor || '' : '';
  residenceCityInput.value = profile ? profile.residenceCity || '' : '';
  fillSelectedInterests(profile ? profile.interests || '' : '');
  dateInput.value = profile && profile.birthData ? profile.birthData.dateOfBirth : '';
  timeInput.value = profile && profile.birthData && profile.birthData.timeOfBirth
    ? profile.birthData.timeOfBirth.slice(0, 5)
    : '';
  cityInput.value = profile && profile.birthData ? profile.birthData.city : '';
  timeZoneInput.value = profile && profile.birthData ? profile.birthData.timeZone : '';
  hideBirthTimeInput.checked = Boolean(profile && profile.birthData && profile.birthData.hideBirthTime);
  timeZoneManuallyEdited = false;
}

function renderAvatar(photoUrl) {
  profileAvatar.classList.toggle('avatar--photo', Boolean(photoUrl));
  profileAvatar.textContent = photoUrl
    ? ''
    : ((currentProfile && currentProfile.name) || '?').trim().charAt(0).toUpperCase();
  profileAvatar.style.backgroundImage = photoUrl ? 'url("' + photoUrl + '")' : '';
}

function renderProfile(profile) {
  currentProfile = profile;

  profileName.textContent = profile.name || 'Мой профиль';
  renderAvatar('');
  profileBio.textContent = profile.bio || 'Расскажите о себе, чтобы анкета была интереснее.';
  profileGender.textContent = profile.gender || '—';
  profileLookingFor.textContent = profile.lookingFor || '—';
  profileResidenceCity.textContent = profile.residenceCity || '—';
  profileInterests.textContent = profile.interests || '—';

  if (profile.birthData) {
    profileSub.textContent = profile.birthData.city + ' · ' + profile.birthData.timeZone;
  } else {
    profileSub.textContent = 'Данные рождения не заполнены';
  }

  birthDate.textContent = profile.birthData ? formatDate(profile.birthData.dateOfBirth) : '—';
  birthTime.textContent = profile.birthData ? formatTime(profile.birthData.timeOfBirth) : '—';
  birthCity.textContent = profile.birthData ? profile.birthData.city : '—';
  birthZone.textContent = profile.birthData ? profile.birthData.timeZone : '—';

  fillProfileForm(profile);
}

function renderPlanet(planetKey, planet) {
  const element = document.querySelector('[data-planet="' + planetKey + '"]');
  if (!element) {
    return;
  }

  if (!planet) {
    element.textContent = '—';
    element.className = '';
    return;
  }

  element.textContent = SIGN_NAMES[planet.sign] || planet.sign;
  element.className = 'planet--' + (ELEMENT_CLASSES[planet.element] || 'earth');
}

function renderElements(natal) {
  const values = {
    fire: natal.firePercent,
    water: natal.waterPercent,
    air: natal.airPercent,
    earth: natal.earthPercent
  };

  Object.keys(values).forEach(function (key) {
    const percent = values[key] || 0;
    const fill = document.querySelector('[data-element="' + key + '"]');
    const label = document.getElementById(key + 'Percent');

    if (fill) {
      fill.style.width = percent + '%';
    }
    if (label) {
      label.textContent = percent + '%';
    }
  });

  let bestKey = 'fire';
  let bestValue = -1;
  Object.keys(values).forEach(function (key) {
    if (values[key] > bestValue) {
      bestKey = key;
      bestValue = values[key];
    }
  });

  dominantElement.textContent = ELEMENT_NAMES[capitalize(bestKey)] || '—';
}

function capitalize(value) {
  return value.charAt(0).toUpperCase() + value.slice(1);
}

async function loadNatalProfile() {
  try {
    const natal = await apiRequest('/api/astrology/me/natal-profile');

    renderPlanet('sun', natal.sun);
    renderPlanet('moon', natal.moon);
    renderPlanet('ascendant', natal.ascendant);
    renderPlanet('venus', natal.venus);
    renderPlanet('mars', natal.mars);
    renderElements(natal);

    chartCaption.textContent = natal.city + (natal.hasBirthTime ? ' · время рождения учтено' : ' · время рождения не указано');

    const chartBlob = await apiRequest('/api/astrology/me/chart', { responseType: 'blob' });

    if (chartObjectUrl) {
      URL.revokeObjectURL(chartObjectUrl);
    }

    chartObjectUrl = URL.createObjectURL(chartBlob);
    chartImage.src = chartObjectUrl;
    chartImage.hidden = false;
  } catch (error) {
    chartCaption.textContent = error.message;
    chartImage.hidden = true;
  }
}

async function loadPhotos() {
  try {
    const photos = await apiRequest('/api/profiles/me/photos');
    const mainPhoto = photos.find(function (photo) { return photo.isMain; }) || photos[0];
    renderAvatar(mainPhoto ? mainPhoto.url : '');
    photoGrid.innerHTML = '';

    photos.forEach(function (photo) {
      const item = document.createElement('div');
      item.className = 'photo-item';

      const image = document.createElement('img');
      image.src = photo.url;
      image.alt = 'Фото профиля';
      image.className = 'photo-zoom';
      image.addEventListener('click', function () {
        if (typeof openLightbox === 'function') {
          openLightbox(photo.url, 'Фото профиля');
        }
      });
      item.appendChild(image);

      const actions = document.createElement('div');
      actions.className = 'photo-item-actions';

      if (!photo.isMain) {
        const mainButton = document.createElement('button');
        mainButton.type = 'button';
        mainButton.textContent = 'Главное';
        mainButton.addEventListener('click', async function () {
          try {
            await apiRequest('/api/profiles/me/photos/' + photo.id + '/main', { method: 'PUT' });
            await loadPhotos();
            showToast('Главное фото обновлено');
          } catch (error) {
            showToast(error.message);
          }
        });
        actions.appendChild(mainButton);
      }

      const deleteButton = document.createElement('button');
      deleteButton.type = 'button';
      deleteButton.textContent = 'Удалить';
      deleteButton.addEventListener('click', async function () {
        if (!window.confirm('Удалить это фото?')) {
          return;
        }

        try {
          await apiRequest('/api/profiles/me/photos/' + photo.id, { method: 'DELETE' });
          await loadPhotos();
          showToast('Фото удалено');
        } catch (error) {
          showToast(error.message);
        }
      });
      actions.appendChild(deleteButton);

      item.appendChild(actions);
      photoGrid.appendChild(item);
    });

    photoCount.textContent = String(photos.length);
    addPhotoButton.disabled = photos.length >= MAX_PHOTOS;
  } catch (error) {
    showToast(error.message);
  }
}

async function uploadPhoto(file) {
  if (file.size > MAX_PHOTO_BYTES) {
    showToast('Файл больше 5 МБ.');
    return;
  }

  const formData = new FormData();
  formData.append('file', file);

  try {
    await apiRequest('/api/profiles/me/photos', { method: 'POST', body: formData });
    await loadPhotos();
    showToast('Фото загружено');
  } catch (error) {
    showToast(error.message);
  }
}

async function loadProfile() {
  try {
    const profile = await apiRequest('/api/profiles/me');
    renderProfile(profile);
    await loadPhotos();

    if (profile.birthData) {
      showProfileForm(false);
      await loadNatalProfile();
    } else {
      showProfileForm(true);
    }
  } catch (error) {
    if (error.status === 404) {
      renderProfile({ name: '', birthData: null });
      currentProfile = null;
      addPhotoButton.disabled = true;
      showProfileForm(true);
      return;
    }

    showToast(error.message);
  }
}

async function fillTimeZoneByCity(force) {
  const city = cityInput.value.trim();
  if (!city || (!force && timeZoneManuallyEdited)) {
    return;
  }

  try {
    const info = await apiRequest('/api/astrology/city-info?city=' + encodeURIComponent(city));
    if (info.timeZone && cityInput.value.trim() === city) {
      timeZoneInput.value = info.timeZone;
      timeZoneManuallyEdited = false;
    }
  } catch (error) {
    // Если город не найден, оставляем ручной ввод часового пояса как запасной вариант.
  }
}

cityInput.addEventListener('input', function () {
  window.clearTimeout(timeZoneLookupTimer);
  timeZoneLookupTimer = window.setTimeout(function () {
    fillTimeZoneByCity(false);
  }, 600);
});

cityInput.addEventListener('change', function () {
  fillTimeZoneByCity(true);
});

timeZoneInput.addEventListener('input', function () {
  timeZoneManuallyEdited = true;
});

profileForm.addEventListener('submit', async function (event) {
  event.preventDefault();
  setMessage(profileFormError, '');
  setMessage(profileFormSuccess, '');

  if (!timeZoneInput.value.trim()) {
    await fillTimeZoneByCity(true);
  } else {
    await fillTimeZoneByCity(false);
  }

  const payload = {
    name: nameInput.value.trim(),
    bio: bioInput.value.trim(),
    gender: genderInput.value,
    interests: Array.from(selectedProfileInterests).join(', '),
    lookingFor: lookingForInput.value,
    residenceCity: residenceCityInput.value.trim(),
    dateOfBirth: dateInput.value,
    timeOfBirth: timeInput.value ? timeInput.value + ':00' : null,
    city: cityInput.value.trim(),
    timeZone: timeZoneInput.value.trim(),
    hideBirthTime: hideBirthTimeInput.checked
  };

  const submitButton = profileForm.querySelector('button[type="submit"]');
  submitButton.disabled = true;

  try {
    const savedProfile = await apiRequest('/api/profiles/me', {
      method: 'PUT',
      body: payload
    });

    renderProfile(savedProfile);
    showProfileForm(false);
    setMessage(profileFormSuccess, 'Данные сохранены.');
    showToast('Профиль сохранён');
    await loadPhotos();
    await loadNatalProfile();
  } catch (error) {
    setMessage(profileFormError, error.message);
  } finally {
    submitButton.disabled = false;
  }
});

addPhotoButton.addEventListener('click', function () {
  photoInput.click();
});

photoInput.addEventListener('change', async function () {
  const file = photoInput.files[0];
  if (!file) {
    return;
  }

  await uploadPhoto(file);
  photoInput.value = '';
});

editProfileButton.addEventListener('click', function () {
  fillProfileForm(currentProfile);
  showProfileForm(true);
});

editBirthButton.addEventListener('click', function () {
  fillProfileForm(currentProfile);
  showProfileForm(true);
});

cancelProfileForm.addEventListener('click', function () {
  if (!currentProfile) {
    showToast('Сначала заполните данные рождения.');
    return;
  }

  showProfileForm(false);
});

if (getSession()) {
  loadProfile();
}
