// Небольшая обёртка над fetch для API AstroMatch:
// адрес сервера, хранение JWT в localStorage и разбор ошибок ProblemDetails.

// Локальный запуск API: dotnet run --project backend/dotnet/Host/AstrologyMatches.Api --launch-profile http
// Когда фронтенд поедет в Docker за nginx, адрес нужно будет поменять на '/api' и настроить прокси в nginx.
const API_BASE = 'http://localhost:5198';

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

// options: { method, body, auth: false } — auth: false нужен для register и login, чтобы не слать старый токен.
async function apiRequest(path, options = {}) {
  const headers = { Accept: 'application/json' };

  if (options.body !== undefined) {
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
      body: options.body !== undefined ? JSON.stringify(options.body) : undefined
    });
  } catch (error) {
    throw new ApiError(
      'Не удалось связаться с сервером. Проверьте, что API запущен по адресу ' + API_BASE + '.',
      0
    );
  }

  let data = null;
  const text = await response.text();
  if (text) {
    try {
      data = JSON.parse(text);
    } catch (error) {
      data = null;
    }
  }

  if (!response.ok) {
    throw new ApiError(readErrorMessage(data, response.status), response.status);
  }

  return data;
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
  if (status === 409) {
    return 'Такие данные уже используются.';
  }
  if (status >= 500) {
    return 'Ошибка сервера. Попробуйте позже.';
  }

  return 'Не удалось выполнить запрос (код ' + status + ').';
}
