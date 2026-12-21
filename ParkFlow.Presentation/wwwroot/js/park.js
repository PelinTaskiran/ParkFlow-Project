const TOKEN_KEY = "parkflow-token";
const CAR = `<svg viewBox="0 0 130 64"><g fill="#11181f"><rect x="20" y="0" width="22" height="8" rx="3"/>
<rect x="88" y="0" width="22" height="8" rx="3"/><rect x="20" y="56" width="22" height="8" rx="3"/>
<rect x="88" y="56" width="22" height="8" rx="3"/></g><rect x="2" y="4" width="126" height="56" rx="18" fill="#2f7de1"/>
<path d="M84 11 L98 15 Q102 32 98 49 L84 53 Q88 32 84 11Z" fill="#cfe3f7"/>
<path d="M34 13 L24 17 Q21 32 24 47 L34 51 Q31 32 34 13Z" fill="#cfe3f7"/>
<rect x="38" y="11" width="44" height="42" rx="6" fill="#256bc4"/>
<rect x="121" y="12" width="6" height="10" rx="3" fill="#ffe9a3"/><rect x="121" y="42" width="6" height="10" rx="3" fill="#ffe9a3"/></svg>`;

const car = document.getElementById("car");
const plate = document.getElementById("plate");
let token = sessionStorage.getItem(TOKEN_KEY);
let snapshot = null;
let busy = false;

function samplePlate() {
  const letters = Array.from({ length: 3 }, () => "ABCDEFGHJKLMNPRSTUVYZ"[Math.floor(Math.random() * 21)]).join("");
  return `34 ${letters} ${Math.floor(100 + Math.random() * 900)}`;
}

function say(text, failed = false) {
  const message = document.getElementById("message");
  message.textContent = text;
  message.classList.toggle("failed", failed);
}

function showLogin(needed) {
  document.getElementById("login").hidden = !needed;
  document.getElementById("parking").hidden = needed;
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
  if (response.ok) return response.json();
  if (response.status === 401 && token) {
    token = null;
    sessionStorage.removeItem(TOKEN_KEY);
    showLogin(true);
  }
  throw new Error(await readError(response));
}

async function run(action) {
  if (busy) return;
  busy = true;
  try {
    await action();
  } catch (error) {
    say(error.message, true);
  } finally {
    busy = false;
  }
}

const park = spot => run(async () => {
  const session = await api("sessions", {
    method: "POST", body: JSON.stringify({ spotId: spot.id, plateNumber: plate.value })
  });
  say(`${session.plateNumber}, ${session.spotCode} numaralı yere park etti. Süre başladı.`);
  plate.value = samplePlate();
});

const exit = session => run(async () => {
  const receipt = await api(`sessions/${session.id}/exit`, { method: "POST" });
  say(`${receipt.plateNumber} çıkış yaptı. ${receipt.spotCode} boşaldı.`);
});

function spotElement(spot, session) {
  if (!spot.isOccupied) {
    const button = element("button", "spot");
    button.type = "button";
    button.dataset.spotId = spot.id;
    button.append(element("span", "code", spot.code), element("span", "", "Boş"));
    button.addEventListener("click", () => park(spot));
    return button;
  }

  const node = element("div", "spot");
  node.append(element("span", "code", spot.code));
  if (session) {
    const image = element("div", "car-image");
    image.innerHTML = CAR;
    node.append(image, element("span", "", session.plateNumber));
  } else {
    node.append(element("span", "", "Rezervasyonlu"));
  }
  if (session) {
    const button = element("button", "exit", "Çıkış yap");
    button.type = "button";
    button.addEventListener("click", () => exit(session));
    node.append(button);
  }
  return node;
}

async function render() {
  if (!token || !snapshot) return;
  const current = snapshot;
  let sessions;
  try {
    sessions = await api("sessions");
  } catch (error) {
    say(error.message, true);
    document.getElementById("login-error").textContent = error.message;
    return;
  }
  if (current !== snapshot) return; // beklerken daha yeni bir görüntü geldi

  renderLot(current.spots, spot => spotElement(spot, sessions.find(session => session.spotId === spot.id)));
}

// Fare ve dokunmatik için sürükle bırak
const spotAt = event => document.elementFromPoint(event.clientX, event.clientY)?.closest("button.spot") ?? null;
let origin = null;

car.addEventListener("pointerdown", event => {
  if (busy || event.button !== 0) return;
  event.preventDefault();
  origin = { x: event.clientX, y: event.clientY };
  car.classList.add("dragging");
});
addEventListener("pointermove", event => {
  if (!origin) return;
  car.style.transform = `translate(${event.clientX - origin.x}px, ${event.clientY - origin.y}px)`;
  const target = spotAt(event);
  for (const node of document.querySelectorAll(".spot")) node.classList.toggle("target", node === target);
});
function endDrag(event, dropped) {
  if (!origin) return;
  const target = dropped ? spotAt(event) : null;
  origin = null;
  car.style.transform = "";
  car.classList.remove("dragging");
  document.querySelector(".spot.target")?.classList.remove("target");
  if (target) park(snapshot.spots.find(spot => spot.id === Number(target.dataset.spotId)));
}
addEventListener("pointerup", event => endDrag(event, true));
addEventListener("pointercancel", event => endDrag(event, false));

document.getElementById("login").addEventListener("submit", async event => {
  event.preventDefault();
  const error = document.getElementById("login-error");
  const password = document.getElementById("password");
  error.textContent = "";
  try {
    const result = await api("auth/login", {
      method: "POST",
      body: JSON.stringify({ userName: document.getElementById("user-name").value, password: password.value })
    });
    token = result.token;
    await api("sessions"); // yönetici değilse burada 403 döner
    sessionStorage.setItem(TOKEN_KEY, token);
    password.value = "";
    showLogin(false);
    await render();
  } catch (failure) {
    token = null;
    error.textContent = failure.message;
  }
});

car.innerHTML = CAR;
plate.value = samplePlate();
showLogin(!token);
startLive(latest => {
  snapshot = latest;
  render();
});
