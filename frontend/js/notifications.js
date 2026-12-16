// Список уведомлений и обновление в реальном времени через /hubs/notifications.

const notificationList = document.getElementById('notificationList');
const unreadCount = document.getElementById('unreadCount');
const readAllButton = document.getElementById('readAllButton');

const TYPE_NAMES = {
  NewMatch: 'Новый мэтч',
  NewLike: 'Новая симпатия',
  NewMessage: 'Новое сообщение',
  DateRecommendation: 'Рекомендация'
};

let notifications = [];
let unreadTotal = 0;

function formatDate(value) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return date.toLocaleString('ru-RU', {
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit'
  });
}

function renderUnreadCount() {
  unreadCount.textContent = 'Непрочитанных: ' + unreadTotal;
  readAllButton.disabled = unreadTotal === 0;

  if (typeof updateNotificationsBadge === 'function') {
    updateNotificationsBadge(unreadTotal);
  }
}

function renderNotifications() {
  notificationList.innerHTML = '';

  if (notifications.length === 0) {
    const empty = document.createElement('p');
    empty.className = 'message-list-empty';
    empty.textContent = 'Уведомлений пока нет.';
    notificationList.appendChild(empty);
    return;
  }

  notifications.forEach(function (notification) {
    const item = document.createElement('article');
    item.className = 'notification-item' + (notification.isRead ? '' : ' is-unread');

    const head = document.createElement('div');
    head.className = 'notification-head';

    const type = document.createElement('span');
    type.className = 'notification-type';
    type.textContent = TYPE_NAMES[notification.type] || notification.type;

    const time = document.createElement('span');
    time.className = 'notification-time';
    time.textContent = formatDate(notification.createdAt);

    head.appendChild(type);
    head.appendChild(time);

    const title = document.createElement('h2');
    title.className = 'notification-title';
    title.textContent = notification.title;

    const body = document.createElement('p');
    body.className = 'notification-body';
    body.textContent = notification.body;

    item.appendChild(head);
    item.appendChild(title);
    item.appendChild(body);

    const actions = document.createElement('div');
    actions.className = 'notification-actions';

    if (notification.actorId) {
      const profileLink = document.createElement('a');
      profileLink.className = 'btn btn-primary btn-sm';
      profileLink.href = 'user.html?userId=' + encodeURIComponent(notification.actorId);
      profileLink.textContent = 'Открыть профиль';
      actions.appendChild(profileLink);
    }

    if (notification.matchId) {
      const matchesLink = document.createElement('a');
      matchesLink.className = 'btn btn-dark btn-sm';
      matchesLink.href = 'matches.html';
      matchesLink.textContent = 'К мэтчам';
      actions.appendChild(matchesLink);
    }

    if (!notification.isRead) {
      const readButton = document.createElement('button');
      readButton.className = 'btn btn-primary btn-sm';
      readButton.type = 'button';
      readButton.textContent = 'Прочитать';
      readButton.addEventListener('click', function () {
        markAsRead(notification.id);
      });
      actions.appendChild(readButton);
    }

    item.appendChild(actions);
    notificationList.appendChild(item);
  });
}

async function loadNotifications() {
  try {
    const page = await apiRequest('/api/notifications?page=1&pageSize=50');
    notifications = page ? page.items : [];
    unreadTotal = notifications.filter(function (item) {
      return !item.isRead;
    }).length;

    renderUnreadCount();
    renderNotifications();
  } catch (error) {
    notificationList.innerHTML = '';
    const empty = document.createElement('p');
    empty.className = 'message-list-empty';
    empty.textContent = error.message || 'Не удалось загрузить уведомления.';
    notificationList.appendChild(empty);
    showToast(error.message || 'Не удалось загрузить уведомления.');
  }
}

async function markAsRead(notificationId) {
  try {
    await apiRequest('/api/notifications/' + notificationId + '/read', { method: 'POST' });
    await loadNotifications();
  } catch (error) {
    showToast(error.message || 'Не удалось отметить уведомление.');
  }
}

readAllButton.addEventListener('click', async function () {
  try {
    await apiRequest('/api/notifications/read-all', { method: 'POST' });
    await loadNotifications();
  } catch (error) {
    showToast(error.message || 'Не удалось отметить уведомления.');
  }
});

async function connectNotificationsHub() {
  try {
    const connection = await getNotificationsHubConnection();
    connection.on('NotificationReceived', function () {
      loadNotifications();
    });
  } catch (error) {
    // Список уже загружен через REST, поэтому без live-обновлений страница остаётся рабочей.
  }
}

loadNotifications();
connectNotificationsHub();
