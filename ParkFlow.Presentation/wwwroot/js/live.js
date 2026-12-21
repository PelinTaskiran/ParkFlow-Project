// İki sayfanın ortak kısmı: canlı bağlantı ve otopark çizimi.
const RETRY_MS = 3000;
let lastGeneratedAt = 0;
let serverOffsetMs = 0; // bilgisayarın saati yanlışsa süre yine doğru görünsün

function element(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined) node.textContent = text;
  return node;
}

async function readError(response) {
  const body = await response.json().catch(() => null);
  return body?.detail ?? `İşlem yapılamadı (${response.status}).`;
}

// Otomobil yerlerini yolun iki yanına dağıtır.
function renderLot(spots, createNode) {
  const nodes = spots.filter(spot => spot.vehicleType === "Car").map(createNode);
  const half = Math.ceil(nodes.length / 2);
  document.getElementById("row-top").replaceChildren(...nodes.slice(0, half));
  document.getElementById("row-bottom").replaceChildren(...nodes.slice(half));
}

function startLive(render) {
  function accept(snapshot) {
    // Eşzamanlı istekler görüntüleri sırasız ulaştırabilir; eskisi yenisini ezmesin.
    const generatedAt = Date.parse(snapshot.generatedAtUtc);
    if (generatedAt < lastGeneratedAt) return;
    lastGeneratedAt = generatedAt;
    serverOffsetMs = generatedAt - Date.now();
    render(snapshot);
  }

  function setConnected(connected) {
    const status = document.getElementById("connection");
    status.textContent = connected ? "Canlı" : "Bağlantı yok, yeniden deneniyor";
    status.classList.toggle("offline", !connected);
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("hubs/occupancy")
    .withAutomaticReconnect({ nextRetryDelayInMilliseconds: () => RETRY_MS })
    .build();

  // Önce bağlan, sonra güncel durumu çek: arada kalan değişiklik kaçmaz.
  async function start() {
    try {
      if (connection.state === signalR.HubConnectionState.Disconnected) await connection.start();
      const response = await fetch("api/spots/occupancy");
      if (!response.ok) throw new Error(`HTTP ${response.status}`);
      accept(await response.json());
      setConnected(true);
    } catch (error) {
      console.error(error);
      setConnected(false);
      setTimeout(start, RETRY_MS);
    }
  }

  connection.on("occupancyChanged", accept);
  connection.onreconnecting(() => setConnected(false));
  connection.onreconnected(start);
  start();
}
