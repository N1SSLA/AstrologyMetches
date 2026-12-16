// Мэтчи и чат: список диалогов, история сообщений и обмен через SignalR.

const chatList = document.getElementById('chatList');
const newMatchesStrip = document.getElementById('newMatchesStrip');
const chatListPanel = document.getElementById('chatListPanel');
const chatWindow = document.getElementById('chatWindow');
const chatAvatar = document.getElementById('chatAvatar');
const chatName = document.getElementById('chatName');
const chatStatus = document.getElementById('chatStatus');
const messageList = document.getElementById('messageList');
const chatBack = document.getElementById('chatBack');
const unmatchButton = document.getElementById('unmatchButton');
const composer = document.getElementById('composer');
const messageInput = document.getElementById('messageInput');
const sendButton = document.getElementById('sendButton');
const mobileQuery = window.matchMedia('(max-width: 900px)');

let chats = [];
let activeMatchId = null;
let chatConnection = null;
let hubHandlersAttached = false;
let isSending = false;
let chatOpenedOnMobile = false;
let activePartnerUserId = null;

function applyLayout() {
  const isMobile = mobileQuery.matches;
  const showChat = !isMobile || chatOpenedOnMobile;

  chatListPanel.classList.toggle('is-hidden', isMobile && chatOpenedOnMobile);
  chatWindow.hidden = !showChat;
}

function partnerName(chat) {
  return chat.partnerName || 'Пользователь';
}

function formatListTime(value) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const today = new Date();
  const sameDay = date.toDateString() === today.toDateString();
  return sameDay
    ? date.toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' })
    : date.toLocaleDateString('ru-RU', { day: 'numeric', month: 'short' });
}

function formatMessageTime(value) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return date.toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' });
}

function openPartnerProfile(chat) {
  if (chat && chat.partnerUserId) {
    window.location.href = 'user.html?userId=' + encodeURIComponent(chat.partnerUserId);
  }
}

function createAvatar(chat) {
  let avatar;

  if (chat.partnerMainPhotoUrl) {
    avatar = document.createElement('img');
    avatar.className = 'avatar avatar--photo';
    avatar.src = chat.partnerMainPhotoUrl;
    avatar.alt = partnerName(chat);
  } else {
    avatar = document.createElement('span');
    avatar.className = 'avatar';
    avatar.textContent = partnerName(chat).trim().charAt(0).toUpperCase();
  }

  avatar.classList.add('avatar--link');
  avatar.title = 'Открыть профиль';
  avatar.addEventListener('click', function (event) {
    event.stopPropagation();
    openPartnerProfile(chat);
  });

  return avatar;
}

function updateChatAvatar(chat) {
  chatAvatar.classList.toggle('avatar--photo', Boolean(chat.partnerMainPhotoUrl));
  chatAvatar.textContent = chat.partnerMainPhotoUrl
    ? ''
    : partnerName(chat).trim().charAt(0).toUpperCase();
  chatAvatar.style.backgroundImage = chat.partnerMainPhotoUrl
    ? 'url("' + chat.partnerMainPhotoUrl + '")'
    : '';
}

function renderChatList() {
  chatList.innerHTML = '';

  if (chats.length === 0) {
    const empty = document.createElement('p');
    empty.className = 'message-list-empty';
    empty.textContent = 'У вас пока нет мэтчей. Поставьте лайк в ленте — при взаимной симпатии он появится здесь.';
    chatList.appendChild(empty);
    return;
  }

  chats.forEach(function (chat) {
    const row = document.createElement('button');
    row.type = 'button';
    row.className = 'chat-row';
    row.dataset.matchId = chat.matchId;

    row.appendChild(createAvatar(chat));

    const main = document.createElement('span');
    main.className = 'chat-main';

    const name = document.createElement('span');
    name.className = 'chat-name';
    name.textContent = partnerName(chat);

    const message = document.createElement('span');
    message.className = 'chat-msg';
    message.textContent = chat.lastMessage
      ? chat.lastMessage.body
      : 'Взаимная симпатия — начните диалог';

    main.appendChild(name);
    main.appendChild(message);

    const side = document.createElement('span');
    side.className = 'chat-side';

    const time = document.createElement('span');
    time.className = 'chat-time';
    time.textContent = formatListTime(chat.lastActivityAt);

    side.appendChild(time);

    if (chat.unreadCount > 0) {
      const unread = document.createElement('span');
      unread.className = 'score-pill';
      unread.textContent = String(chat.unreadCount);
      side.appendChild(unread);
    } else if (chat.compatibilityPercent != null) {
      const score = document.createElement('span');
      score.className = 'score-pill';
      score.textContent = chat.compatibilityPercent + '%';
      side.appendChild(score);
    }

    row.appendChild(main);
    row.appendChild(side);

    row.addEventListener('click', function () {
      openMatch(chat.matchId, true);
    });

    chatList.appendChild(row);
  });

  highlightActiveRow();
}

function renderNewMatches() {
  newMatchesStrip.innerHTML = '';

  chats.forEach(function (chat) {
    const item = document.createElement('button');
    item.type = 'button';
    item.className = 'strip-item';

    item.appendChild(createAvatar(chat));

    const name = document.createElement('span');
    name.textContent = partnerName(chat);
    item.appendChild(name);

    item.addEventListener('click', function () {
      openMatch(chat.matchId, true);
      chatWindow.scrollIntoView({ block: 'start' });
    });

    newMatchesStrip.appendChild(item);
  });
}

function highlightActiveRow() {
  document.querySelectorAll('.chat-row[data-match-id]').forEach(function (row) {
    row.classList.toggle('is-active', row.dataset.matchId === activeMatchId);
  });
}

function setComposerEnabled(enabled) {
  messageInput.disabled = !enabled;
  sendButton.disabled = !enabled || messageInput.value.trim().length === 0 || isSending;
}

function showMessagePlaceholder(text) {
  messageList.innerHTML = '';
  const placeholder = document.createElement('p');
  placeholder.className = 'message-list-empty';
  placeholder.textContent = text;
  messageList.appendChild(placeholder);
}

function appendMessage(message) {
  const session = getSession();
  const isMine = session && message.senderId === session.userId;

  const item = document.createElement('div');
  item.className = 'message ' + (isMine ? 'message--me' : 'message--them');

  const body = document.createElement('span');
  body.textContent = message.body;

  const time = document.createElement('span');
  time.className = 'message-time';
  time.textContent = formatMessageTime(message.sentAt);

  item.appendChild(body);
  item.appendChild(time);
  messageList.appendChild(item);
}

function scrollMessagesToBottom() {
  messageList.scrollTop = messageList.scrollHeight;
}

function renderMessages(messages) {
  messageList.innerHTML = '';

  if (!messages || messages.length === 0) {
    showMessagePlaceholder('Сообщений пока нет. Напишите первым.');
    return;
  }

  messages.forEach(appendMessage);
  scrollMessagesToBottom();
}

function attachHubHandlers(connection) {
  if (hubHandlersAttached) {
    return;
  }

  connection.on('MessageReceived', function (message) {
    if (!activeMatchId) {
      return;
    }

    appendMessage(message);
    scrollMessagesToBottom();
    apiRequest('/api/chat/chats/' + activeMatchId + '/read', { method: 'POST' }).catch(function () {
      // Не мешаем переписке, если отметка о прочтении не сохранилась.
    });
  });

  connection.on('ChatClosed', function (closed) {
    if (closed && closed.matchId === activeMatchId) {
      handleChatClosed(closed.matchId, 'Чат закрыт после размэтча.');
    }
  });

  hubHandlersAttached = true;
}

async function openMatch(matchId, showOnMobile) {
  const chat = chats.find(function (item) {
    return item.matchId === matchId;
  });
  if (!chat) {
    return;
  }

  if (activeMatchId && activeMatchId !== matchId && chatConnection) {
    chatConnection.invoke('LeaveChatAsync', activeMatchId).catch(function () {
      // Старую группу можно покинуть и позже: на новую переписку это не влияет.
    });
  }

  activeMatchId = matchId;
  activePartnerUserId = chat.partnerUserId;
  chatOpenedOnMobile = Boolean(showOnMobile);

  updateChatAvatar(chat);
  chatName.textContent = partnerName(chat);
  chatStatus.textContent = chat.compatibilityPercent != null
    ? chat.compatibilityPercent + '% совместимость'
    : 'Новый мэтч';

  unmatchButton.hidden = false;
  setComposerEnabled(false);
  showMessagePlaceholder('Загрузка сообщений…');
  highlightActiveRow();
  applyLayout();

  if (mobileQuery.matches && chatOpenedOnMobile) {
    chatWindow.scrollIntoView({ block: 'start' });
  }

  try {
    const messages = await apiRequest('/api/chat/chats/' + matchId + '/messages') || [];
    if (activeMatchId !== matchId) {
      return;
    }

    renderMessages(messages);
    await apiRequest('/api/chat/chats/' + matchId + '/read', { method: 'POST' });
    chat.unreadCount = 0;
    renderChatList();

    chatConnection = await getChatHubConnection();
    attachHubHandlers(chatConnection);
    await chatConnection.invoke('JoinChatAsync', matchId);

    if (activeMatchId === matchId) {
      setComposerEnabled(true);
    }
  } catch (error) {
    if (activeMatchId === matchId) {
      showMessagePlaceholder(error.message || 'Не удалось открыть чат.');
      showToast(error.message || 'Не удалось открыть чат.');
    }
  }
}

function handleChatClosed(matchId, message) {
  chats = chats.filter(function (chat) {
    return chat.matchId !== matchId;
  });

  if (activeMatchId === matchId) {
    activeMatchId = null;
    activePartnerUserId = null;
    unmatchButton.hidden = true;
    setComposerEnabled(false);
    showMessagePlaceholder(message);
    chatName.textContent = 'Выберите мэтч';
    chatStatus.textContent = 'Диалог закрыт';
  }

  renderChatList();
  renderNewMatches();
  applyLayout();
}

async function sendMessage(event) {
  event.preventDefault();

  const body = messageInput.value.trim();
  if (!body || !activeMatchId || isSending) {
    return;
  }

  isSending = true;
  setComposerEnabled(true);

  try {
    chatConnection = await getChatHubConnection();
    attachHubHandlers(chatConnection);
    await chatConnection.invoke('SendMessageAsync', activeMatchId, body);
    messageInput.value = '';
  } catch (error) {
    showToast(error.message || 'Не удалось отправить сообщение.');
  } finally {
    isSending = false;
    setComposerEnabled(Boolean(activeMatchId));
  }
}

async function unmatch() {
  if (!activeMatchId) {
    return;
  }

  if (!window.confirm('Разорвать мэтч? Чат закроется у обоих.')) {
    return;
  }

  const matchId = activeMatchId;

  try {
    await apiRequest('/api/matching/matches/' + matchId + '/unmatch', { method: 'POST' });

    if (chatConnection) {
      await chatConnection.invoke('CloseChatAsync', matchId).catch(function () {
        // Собеседник узнает о размэтче из следующего открытия списка, даже если событие не ушло.
      });
    }

    handleChatClosed(matchId, 'Мэтч разорван.');
    showToast('Мэтч разорван');
  } catch (error) {
    showToast(error.message || 'Не удалось разорвать мэтч.');
  }
}

chatBack.addEventListener('click', function () {
  chatOpenedOnMobile = false;
  applyLayout();

  if (mobileQuery.matches) {
    chatListPanel.scrollIntoView({ block: 'start' });
  }
});

mobileQuery.addEventListener('change', applyLayout);
chatAvatar.addEventListener('click', function () {
  const chat = chats.find(function (item) {
    return item.partnerUserId === activePartnerUserId;
  });
  openPartnerProfile(chat);
});
composer.addEventListener('submit', sendMessage);
messageInput.addEventListener('input', function () {
  setComposerEnabled(Boolean(activeMatchId));
});
unmatchButton.addEventListener('click', unmatch);

async function loadChats() {
  try {
    chats = await apiRequest('/api/chat/chats') || [];
    renderChatList();
    renderNewMatches();

    if (chats.length > 0) {
      openMatch(chats[0].matchId, false);
    } else {
      setComposerEnabled(false);
      showMessagePlaceholder('У вас пока нет мэтчей.');
      applyLayout();
    }
  } catch (error) {
    chatList.innerHTML = '';
    const empty = document.createElement('p');
    empty.className = 'message-list-empty';
    empty.textContent = error.message || 'Не удалось загрузить мэтчи.';
    chatList.appendChild(empty);
    showToast(error.message || 'Не удалось загрузить мэтчи.');
  }
}

loadChats();
