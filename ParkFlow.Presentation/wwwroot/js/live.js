// Sayfaların ortak kısmı: canlı bağlantı, API çağrısı ve otopark çizimi.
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

// Oturum bu sekmeyle sınırlıdır. Yönetici ve müşteri sayfaları ayrı anahtar kullanır.
function createClient(tokenKey, onExpired) {
  let token = sessionStorage.getItem(tokenKey);

  function setToken(value) {
    token = value;
    if (value) sessionStorage.setItem(tokenKey, value);
    else sessionStorage.removeItem(tokenKey);
  }

  async function api(path, options = {}) {
    let response;
    try {
      response = await fetch(`api/${path}`, {
        ...options,
        headers: { "Content-Type": "application/json", ...(token && { Authorization: `Bearer ${token}` }) }
      });
    } catch {
      throw new Error("Sunucuya ulaşılamadı.");
    }
    if (response.ok) return response.json().catch(() => null);
    const message = await readError(response);
    if (response.status === 401 && token) {
      setToken(null);
      onExpired();
    }
    throw new Error(message);
  }

  return { api, setToken, isLoggedIn: () => Boolean(token) };
}

// Otomobil yerlerini yolun iki yanına dağıtır.
function renderLot(spots, createNode) {
  const nodes = spots.filter(spot => spot.vehicleType === "Car").map(createNode);
  const half = Math.ceil(nodes.length / 2);
  document.getElementById("row-top").replaceChildren(...nodes.slice(0, half));
  document.getElementById("row-bottom").replaceChildren(...nodes.slice(half));
}

const formatDay = date => date.toLocaleDateString("tr-TR", { day: "numeric", month: "short" });
const formatHour = date => date.toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" });

// Bugünse yalnızca saat, değilse gün de yazılır.
function formatSlot(slot) {
  const start = new Date(slot.startUtc);
  const end = new Date(slot.endUtc);
  const isToday = start.toDateString() === new Date().toDateString();
  const isSameDay = start.toDateString() === end.toDateString();
  const from = isToday && isSameDay ? formatHour(start) : `${formatDay(start)} ${formatHour(start)}`;
  return `${from} – ${isSameDay ? formatHour(end) : `${formatDay(end)} ${formatHour(end)}`}`;
}

// Kutuya en yakın iki rezervasyonun saatini yazar, kalanların yalnızca sayısını.
function slotsElement(slots) {
  const node = element("span", "slots");
  for (const slot of slots.slice(0, 2)) node.append(element("span", "", formatSlot(slot)));
  if (slots.length > 2) node.append(element("span", "", `+${slots.length - 2} daha`));
  return node;
}

function reservedElement(spot, slots) {
  const node = element("div", "spot reserved");
  node.append(element("span", "code", spot.code), element("span", "", "Rezerve edildi"), slotsElement(slots));
  return node;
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
