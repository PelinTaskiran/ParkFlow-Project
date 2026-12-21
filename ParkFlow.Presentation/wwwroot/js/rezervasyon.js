const byId = id => document.getElementById(id);
const start = byId("start");
const end = byId("end");
const plate = byId("plate");
const { api, setToken, isLoggedIn } = createClient("parkflow-customer-token", () => showLogin(true));

let snapshot = null;
let available = null; // seçilen saatlerde boş olan yerler (kimlik -> yer); saatler geçersizse null
let selectedId = null;
let searchId = 0;
let busy = false;

const formatPrice = price => `${price.toLocaleString("tr-TR")} TL`;
const formatTime = utc => new Date(utc).toLocaleString("tr-TR", { dateStyle: "medium", timeStyle: "short" });

function say(text, failed = false) {
  byId("message").textContent = text;
  byId("message").classList.toggle("failed", failed);
}

function showLogin(needed) {
  byId("login").hidden = !needed;
  byId("booking").hidden = needed;
}

// datetime-local alanı yerel saati saat dilimi olmadan ister.
function toInputValue(date) {
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function setDefaultTimes() {
  const next = new Date();
  next.setHours(next.getHours() + 1, 0, 0, 0);
  start.value = toInputValue(next);
  next.setHours(next.getHours() + 2);
  end.value = toInputValue(next);
}

function renderSpots() {
  if (!snapshot) return;
  if (!available?.has(selectedId)) selectedId = null;
  const selected = available?.get(selectedId);

  renderLot(snapshot.spots, spot => {
    const isFree = Boolean(available?.has(spot.id));
    const overlapping = spot.reservations.filter(slot =>
      Date.parse(slot.startUtc) < Date.parse(end.value) && Date.parse(start.value) < Date.parse(slot.endUtc));
    if (available && !isFree && overlapping.length > 0) return reservedElement(spot, overlapping);

    const node = element(isFree ? "button" : "div", available && !isFree ? "spot taken" : "spot");
    node.append(element("span", "code", spot.code));
    if (isFree) {
      node.type = "button";
      node.classList.toggle("selected", spot.id === selectedId);
      node.setAttribute("aria-pressed", spot.id === selectedId);
      node.addEventListener("click", () => {
        selectedId = spot.id;
        renderSpots();
      });
      node.append(element("span", "", spot.id === selectedId ? "Seçildi" : "Boş"));
      if (spot.reservations.length > 0) {
        node.append(element("span", "slots-title", "Diğer rezervasyon:"), slotsElement(spot.reservations));
      }
    } else if (available) {
      node.append(element("span", "", "Dolu"));
    }
    return node;
  });

  byId("reserve").disabled = !selected || busy;
  byId("summary").textContent = selected
    ? `${selected.code} seçildi. Park ${formatPrice(selected.parkingPrice)} + rezervasyon ${formatPrice(selected.reservationFee)} = ${formatPrice(selected.totalPrice)}`
    : !available ? "Başlangıç ve bitiş saatini düzeltin"
    : available.size > 0 ? `Bu saatlerde ${available.size} yer boş, birini seçin` : "Bu saatlerde boş yer yok";
}

async function search() {
  if (!isLoggedIn()) return;
  const id = ++searchId;
  let found = null;
  let failure = null;
  try {
    if (!start.value || !end.value) throw new Error("Başlangıç ve bitiş zamanını seçin.");
    const range = new URLSearchParams({
      vehicleType: "Car",
      start: new Date(start.value).toISOString(),
      end: new Date(end.value).toISOString()
    });
    found = await api(`spots/available?${range}`);
  } catch (error) {
    failure = error;
  }
  if (id !== searchId) return; // bu arada saatler yeniden değişti
  available = found && new Map(found.map(spot => [spot.id, spot]));
  if (failure) say(failure.message, true);
  renderSpots();
}

function reservationElement(reservation) {
  const item = element("li");
  const isCancelled = reservation.status === "Cancelled";
  const isOver = Date.parse(reservation.endUtc) <= Date.now() + serverOffsetMs;
  item.append(
    element("b", "", reservation.spotCode),
    element("span", "", reservation.plateNumber),
    element("span", "times", `${formatTime(reservation.startUtc)} – ${formatTime(reservation.endUtc)}`),
    element("span", "", formatPrice(reservation.totalPrice)));
  if (isCancelled || isOver) {
    item.append(element("span", "ended", isCancelled ? "İptal edildi" : "Süresi doldu"));
  } else {
    const button = element("button", "secondary", "İptal et");
    button.type = "button";
    button.addEventListener("click", () => run(async () => {
      await api(`reservations/${reservation.id}/cancel`, { method: "POST" });
      say(`${reservation.spotCode} rezervasyonu iptal edildi.`);
    }));
    item.append(button);
  }
  return item;
}

async function loadReservations() {
  if (!isLoggedIn()) return;
  const mine = await api("reservations");
  byId("no-reservations").hidden = mine.length > 0;
  byId("reservations").replaceChildren(...mine.map(reservationElement));
}

async function run(action) {
  if (busy) return;
  busy = true;
  renderSpots();
  try {
    await action();
  } catch (error) {
    say(error.message, true);
  }
  busy = false;
  // Hata da olsa tazele: ör. 409 alındıysa yeri az önce başkası almıştır.
  await search();
  await loadReservations().catch(error => say(error.message, true));
}

byId("details").addEventListener("submit", event => {
  event.preventDefault();
  if (!available?.has(selectedId)) return;
  run(async () => {
    const reservation = await api("reservations", {
      method: "POST",
      body: JSON.stringify({
        spotId: selectedId,
        plateNumber: plate.value,
        vehicleType: "Car",
        startTime: new Date(start.value).toISOString(),
        endTime: new Date(end.value).toISOString()
      })
    });
    selectedId = null;
    say(`${reservation.spotCode} ${reservation.plateNumber} için ayrıldı. Rezervasyon ücreti dahil toplam: ${formatPrice(reservation.totalPrice)}.`);
  });
});

for (const input of [start, end]) {
  input.addEventListener("change", () => {
    say("");
    search();
  });
}

async function enter() {
  showLogin(false);
  say("Saatleri ve plakayı girin, boş bir yere tıklayın.");
  setDefaultTimes();
  await search();
  await loadReservations();
}

byId("login").addEventListener("submit", async event => {
  event.preventDefault();
  const error = byId("login-error");
  const password = byId("password");
  const credentials = { method: "POST", body: JSON.stringify({ userName: byId("user-name").value, password: password.value }) };
  error.textContent = "";
  try {
    if (event.submitter?.value === "register") await api("auth/register", credentials);
    setToken((await api("auth/login", credentials)).token);
    password.value = "";
    await enter();
  } catch (failure) {
    error.textContent = failure.message;
  }
});

byId("logout").addEventListener("click", () => {
  setToken(null);
  byId("reservations").replaceChildren();
  showLogin(true);
});

startLive(latest => {
  snapshot = latest;
  search(); // başka biri yer ayırdıysa seçenekler de değişmiş olabilir
});
if (isLoggedIn()) enter().catch(error => say(error.message, true));
else showLogin(true);
