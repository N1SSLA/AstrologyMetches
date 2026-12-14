// Страница «Мэтчи» пока работает в демо-режиме: модуля Chat в API ещё нет,
// поэтому диалоги и новые сообщения хранятся только в памяти вкладки.

const demoChats = {
  alice: {
    name: 'Алиса, 24',
    avatar: 'А',
    score: 92,
    time: '21:14',
    messages: [
      { from: 'them', text: 'Привет! У нас Луна в одном знаке ✦', time: '21:14' },
      { from: 'me', text: 'Правда? Тогда нам точно стоит познакомиться)', time: '21:16' },
      { from: 'them', text: 'Согласна. Расскажешь, что тебя вдохновляет?', time: '21:20' }
    ]
  },
  dmitry: {
    name: 'Дмитрий, 27',
    avatar: 'Д',
    score: 89,
    time: 'вчера',
    messages: []
  },
  masha: {
    name: 'Маша, 26',
    avatar: 'М',
    score: 78,
    time: 'пн',
    messages: [
      { from: 'them', text: 'Обсудим наши натальные карты?', time: '18:40' }
    ]
  }
};

const chatListPanel = document.getElementById('chatListPanel');
const chatWindow = document.getElementById('chatWindow');
const chatRows = document.querySelectorAll('.chat-row[data-chat-id]');
const chatAvatar = document.getElementById('chatAvatar');
const chatName = document.getElementById('chatName');
const chatStatus = document.getElementById('chatStatus');
const messageList = document.getElementById('messageList');
const composer = document.getElementById('composer');
const messageInput = document.getElementById('messageInput');
const chatBack = document.getElementById('chatBack');
const mobileQuery = window.matchMedia('(max-width: 900px)');

let selectedChatId = null;
let chatOpenedOnMobile = false;

// На узком экране показываем либо список диалогов, либо открытый чат.
function applyLayout() {
  const isMobile = mobileQuery.matches;
  const showChat = !isMobile || chatOpenedOnMobile;

  chatListPanel.classList.toggle('is-hidden', isMobile && chatOpenedOnMobile);
  chatWindow.hidden = !showChat;
}

function createMessageElement(message) {
  const bubble = document.createElement('div');
  bubble.className = 'message ' + (message.from === 'me' ? 'message--me' : 'message--them');

  const text = document.createElement('span');
  text.textContent = message.text;
  bubble.appendChild(text);

  const time = document.createElement('span');
  time.className = 'message-time';
  time.textContent = message.time;
  bubble.appendChild(time);

  return bubble;
}

function renderMessages(chat) {
  messageList.innerHTML = '';

  if (chat.messages.length === 0) {
    const empty = document.createElement('p');
    empty.className = 'message-list-empty';
    empty.textContent = 'Сообщений пока нет. Начните диалог первым ✦';
    messageList.appendChild(empty);
    return;
  }

  chat.messages.forEach(function (message) {
    messageList.appendChild(createMessageElement(message));
  });

  messageList.scrollTop = messageList.scrollHeight;
}

function openChat(chatId, showOnMobile) {
  const chat = demoChats[chatId];
  if (!chat) {
    return;
  }

  selectedChatId = chatId;
  chatOpenedOnMobile = Boolean(showOnMobile);

  chatRows.forEach(function (row) {
    row.classList.toggle('is-active', row.dataset.chatId === chatId);
  });

  chatAvatar.textContent = chat.avatar;
  chatName.textContent = chat.name;
  chatStatus.textContent = chat.score + '% совместимость · демо-режим';

  renderMessages(chat);
  applyLayout();

  // На телефоне после выбора диалога прокручиваем страницу к окну чата,
  // чтобы переписка и поле ввода были видны без ручной прокрутки.
  if (mobileQuery.matches && chatOpenedOnMobile) {
    chatWindow.scrollIntoView({ block: 'start' });
  }
}

chatRows.forEach(function (row) {
  row.addEventListener('click', function () {
    openChat(row.dataset.chatId, true);
  });
});

chatBack.addEventListener('click', function () {
  chatOpenedOnMobile = false;
  applyLayout();

  if (mobileQuery.matches) {
    chatListPanel.scrollIntoView({ block: 'start' });
  }
});

mobileQuery.addEventListener('change', applyLayout);

composer.addEventListener('submit', function (event) {
  event.preventDefault();

  const text = messageInput.value.trim();
  if (!text || !selectedChatId) {
    return;
  }

  const chat = demoChats[selectedChatId];
  const now = new Date();
  const time = String(now.getHours()).padStart(2, '0') + ':' + String(now.getMinutes()).padStart(2, '0');

  chat.messages.push({ from: 'me', text: text, time: time });
  chat.time = time;

  const row = document.querySelector('.chat-row[data-chat-id="' + selectedChatId + '"]');
  if (row) {
    row.querySelector('.chat-msg').textContent = text;
    row.querySelector('.chat-time').textContent = time;
  }

  messageInput.value = '';
  renderMessages(chat);
  showToast('Демо-режим: сообщение осталось только в этой вкладке');
});

// На компьютере сразу открываем первый диалог, на телефоне — список диалогов.
openChat(Object.keys(demoChats)[0], false);
