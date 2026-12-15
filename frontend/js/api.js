// Небольшая обёртка над fetch для API AstroMatch:
// адрес сервера, хранение JWT в localStorage и разбор ошибок ProblemDetails.

// В Docker фронтенд и API открываются через один nginx, поэтому по умолчанию
// запросы идут на тот же origin. Для отдельного dev-сервера можно задать
// window.ASTROMATCH_API_BASE = 'http://localhost:5198' до подключения api.js.
const API_BASE = window.ASTROMATCH_API_BASE || '';

const SESSION_KEY = 'astromatch.session';

class ApiError extends Error {
  constructor(message, status) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

// Возвращает данные вошедшего пользователя или null, если входа нет либо срок токена истёк.
function getSession() {
  const raw = localStorage.getItem(SESSION_KEY);
  if (!raw) {
    return null;
  }

  try {
    const session = JSON.parse(raw);
    const isExpired = !session.expiresAt || new Date(session.expiresAt) <= new Date();

    if (!session.token || isExpired) {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }

    return session;
  } catch (error) {
    localStorage.removeItem(SESSION_KEY);
    return null;
  }
}

function saveSession(auth, email) {
  const session = {
    token: auth.accessToken,
    expiresAt: auth.expiresAt,
    userId: auth.userId,
    email: email
  };

  localStorage.setItem(SESSION_KEY, JSON.stringify(session));
}

function clearSession() {
  localStorage.removeItem(SESSION_KEY);
}

function isFormData(value) {
  return typeof FormData !== 'undefined' && value instanceof FormData;
}

// options: { method, body, auth: false, responseType: 'json' | 'text' | 'blob' }
// auth: false нужен для register и login, чтобы не слать старый токен.
async function apiRequest(path, options = {}) {
  const headers = { Accept: 'application/json' };

  if (options.body !== undefined && !isFormData(options.body)) {
    headers['Content-Type'] = 'application/json';
  }

  if (options.auth !== false) {
    const session = getSession();
    if (session) {
      headers.Authorization = 'Bearer ' + session.token;
    }
  }

  let response;
  try {
    response = await fetch(API_BASE + path, {
      method: options.method || 'GET',
      headers: headers,
      body: options.body === undefined
        ? undefined
        : isFormData(options.body)
          ? options.body
          : JSON.stringify(options.body)
    });
  } catch (error) {
    throw new ApiError(
      'Не удалось связаться с сервером. Проверьте, что API запущен и доступен по адресу ' +
        (API_BASE || window.location.origin) + '.',
      0
    );
  }

  if (!response.ok) {
    if (response.status === 401 && options.auth !== false) {
      clearSession();
      window.location.replace('login.html');
    }

    let data = null;
    const errorText = await response.text();
    if (errorText) {
      try {
        data = JSON.parse(errorText);
      } catch (error) {
        data = null;
      }
    }

    throw new ApiError(readErrorMessage(data, response.status), response.status);
  }

  if (response.status === 204) {
    return null;
  }

  if (options.responseType === 'blob') {
    return response.blob();
  }

  if (options.responseType === 'text') {
    return response.text();
  }

  const text = await response.text();
  if (!text) {
    return null;
  }

  try {
    return JSON.parse(text);
  } catch (error) {
    return null;
  }
}

// Достаёт человекочитаемый текст из ProblemDetails или ValidationProblemDetails.
function readErrorMessage(data, status) {
  if (data) {
    if (data.errors && typeof data.errors === 'object') {
      const firstField = Object.keys(data.errors)[0];
      const messages = firstField ? data.errors[firstField] : null;
      if (Array.isArray(messages) && messages.length > 0) {
        return messages[0];
      }
    }

    if (data.detail) {
      return data.detail;
    }

    if (data.title) {
      return data.title;
    }
  }

  if (status === 400) {
    return 'Проверьте введённые данные.';
  }
  if (status === 401) {
    return 'Нужно войти заново.';
  }
  if (status === 404) {
    return 'Данные не найдены.';
  }
  if (status === 409) {
    return 'Такие данные уже используются.';
  }
  if (status === 503) {
    return 'Сервис расчётов временно недоступен. Попробуйте позже.';
  }
  if (status >= 500) {
    return 'Ошибка сервера. Попробуйте позже.';
  }

  return 'Не удалось выполнить запрос (код ' + status + ').';
}
