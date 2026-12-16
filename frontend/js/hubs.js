// Подключения к SignalR-хабам. Создаём их лениво и переиспользуем на странице.

let chatHubConnection = null;
let notificationsHubConnection = null;

function createHubConnection(url) {
  return new signalR.HubConnectionBuilder()
    .withUrl(url, {
      accessTokenFactory: function () {
        const session = getSession();
        return session ? session.token : '';
      },
      withCredentials: false
    })
    .withAutomaticReconnect()
    .build();
}

async function startHub(connection) {
  if (connection.state === signalR.HubConnectionState.Disconnected) {
    await connection.start();
  }

  return connection;
}

async function getChatHubConnection() {
  if (!chatHubConnection) {
    chatHubConnection = createHubConnection('/hubs/chat');
  }

  return startHub(chatHubConnection);
}

async function getNotificationsHubConnection() {
  if (!notificationsHubConnection) {
    notificationsHubConnection = createHubConnection('/hubs/notifications');
  }

  return startHub(notificationsHubConnection);
}
