// Мэтчи загружаются из API Matching. Чат пока не подключён: окно переписки показывает заглушку.

const chatList = document.getElementById('chatList');
const newMatchesStrip = document.getElementById('newMatchesStrip');
const chatListPanel = document.getElementById('chatListPanel');
const chatWindow = document.getElementById('chatWindow');
const chatAvatar = document.getElementById('chatAvatar');
const chatName = document.getElementById('chatName');
const chatStatus = document.getElementById('chatStatus');
const messageList = document.getElementById('messageList');
const chatBack = document.getElementById('chatBack');
const mobileQuery = window.matchMedia('(max-width: 900px)');

let matches = [];
let chatOpenedOnMobile = false;

function applyLayout() {
  const isMobile = mobileQuery.matches;
  const showChat = !isMobile || chatOpenedOnMobile;

  chatListPanel.classList.toggle('is-hidden', isMobile && chatOpenedOnMobile);
  chatWindow.hidden = !showChat;
}

function matchName(match) {
  return match.age ? match.name + ', ' + match.age : match.name;
}

function matchInitial(name) {
  return (name || '?').trim().charAt(0).toUpperCase();
}

function formatMatchTime(value) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return date.toLocaleDateString('ru-RU', { day: 'numeric', month: 'short' });
}

function renderChatList() {
  chatList.innerHTML = '';

  if (matches.length === 0) {
    const empty = document.createElement('p');
    empty.className = 'message-list-empty';
    empty.textContent = 'У вас пока нет мэтчей. Поставьте лайк в ленте — при взаимной симпатии он появится здесь.';
    chatList.appendChild(empty);
    return;
  }

  matches.forEach(function (match) {
    const row = document.createElement('button');
    row.type = 'button';
    row.className = 'chat-row';
    row.dataset.matchId = match.matchId;

    const avatar = document.createElement('span');
    avatar.className = 'avatar';
    avatar.textContent = matchInitial(match.name);

    const main = document.createElement('span');
    main.className = 'chat-main';

    const name = document.createElement('span');
    name.className = 'chat-name';
    name.textContent = matchName(match);

    const message = document.createElement('span');
    message.className = 'chat-msg';
    message.textContent = 'Взаимная симпатия — чат пока не подключён';

    main.appendChild(name);
    main.appendChild(message);

    const side = document.createElement('span');
    side.className = 'chat-side';

    const time = document.createElement('span');
    time.className = 'chat-time';
    time.textContent = formatMatchTime(match.matchedAt);

    const score = document.createElement('span');
    score.className = 'score-pill';
    score.textContent = match.matchPercent + '%';

    side.appendChild(time);
    side.appendChild(score);

    row.appendChild(avatar);
    row.appendChild(main);
    row.appendChild(side);

    row.addEventListener('click', function () {
      openMatch(match.matchId, true);
    });

    chatList.appendChild(row);
  });
}

function renderNewMatches() {
  newMatchesStrip.innerHTML = '';

  matches.forEach(function (match) {
    const item = document.createElement('button');
    item.type = 'button';
    item.className = 'strip-item';

    const avatar = document.createElement('div');
    avatar.className = 'avatar';
    avatar.textContent = matchInitial(match.name);

    const name = document.createElement('span');
    name.textContent = match.name;

    item.appendChild(avatar);
    item.appendChild(name);

    item.addEventListener('click', function () {
      openMatch(match.matchId, true);
      chatWindow.scrollIntoView({ block: 'start' });
    });

    newMatchesStrip.appendChild(item);
  });
}

function openMatch(matchId, showOnMobile) {
  const match = matches.find(function (item) {
    return item.matchId === matchId;
  });
  if (!match) {
    return;
  }

  chatOpenedOnMobile = Boolean(showOnMobile);

  document.querySelectorAll('.chat-row[data-match-id]').forEach(function (row) {
    row.classList.toggle('is-active', row.dataset.matchId === matchId);
  });

  chatAvatar.textContent = matchInitial(match.name);
  chatName.textContent = matchName(match);
  chatStatus.textContent = match.matchPercent + '% совместимость'
    + (match.city ? ' · ' + match.city : '');

  messageList.innerHTML = '';
  const placeholder = document.createElement('p');
  placeholder.className = 'message-list-empty';
  placeholder.textContent = 'Чат пока не подключён. Совместимость: ' + match.matchPercent + '% — '
    + (match.scoreDescription || 'рассчитана по натальным картам') + '.';
  messageList.appendChild(placeholder);

  applyLayout();

  if (mobileQuery.matches && chatOpenedOnMobile) {
    chatWindow.scrollIntoView({ block: 'start' });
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

async function loadMatches() {
  try {
    matches = await apiRequest('/api/matching/matches') || [];
    renderChatList();
    renderNewMatches();

    if (matches.length > 0) {
      openMatch(matches[0].matchId, false);
    } else {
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

loadMatches();
