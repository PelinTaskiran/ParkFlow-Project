const REFRESH_MS = 10000; // ücret süre ilerledikçe değişir
const form = document.getElementById("lookup");
const error = document.getElementById("lookup-error");
let vehicle = null; // sorgulanan ve hâlâ içeride olan araç
let requestId = 0;

function formatDuration(sinceUtc) {
  const seconds = Math.max(0, Math.floor((Date.now() + serverOffsetMs - Date.parse(sinceUtc)) / 1000));
  return [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60]
    .map(part => String(part).padStart(2, "0")).join(":");
}

function showVehicle() {
  document.getElementById("result").hidden = !vehicle;
  if (!vehicle) return;
  document.getElementById("result-plate").textContent = vehicle.plateNumber;
  document.getElementById("result-duration").textContent = formatDuration(vehicle.sinceUtc);
  document.getElementById("result-price").textContent = `${vehicle.currentPrice.toLocaleString("tr-TR")} TL`;
}

async function lookUp(plate) {
  const id = ++requestId;
  let found = null;
  let message = "";
  try {
    const response = await fetch(`api/sessions/by-plate?plate=${encodeURIComponent(plate)}`);
    if (response.ok) found = await response.json();
    else message = await readError(response);
  } catch {
    message = "Sunucuya ulaşılamadı.";
  }
  if (id !== requestId) return; // bu arada başka bir plaka sorgulandı
  vehicle = found;
  error.textContent = message;
  showVehicle();
}

const refreshVehicle = () => { if (vehicle) lookUp(vehicle.plateNumber); };

form.addEventListener("submit", event => {
  event.preventDefault();
  lookUp(document.getElementById("plate").value);
});
setInterval(showVehicle, 1000);
setInterval(refreshVehicle, REFRESH_MS);

startLive(snapshot => {
  const cars = snapshot.spots.filter(spot => spot.vehicleType === "Car");
  const reserved = cars.filter(spot => spot.reservations.length > 0).length;
  const taken = cars.filter(spot => spot.isOccupied && spot.reservations.length === 0).length;
  document.getElementById("summary").textContent =
    `${taken} dolu, ${reserved} rezerve, ${cars.length - taken - reserved} boş`;
  renderLot(snapshot.spots, spot => {
    if (spot.reservations.length > 0) return reservedElement(spot, spot.reservations);
    const node = element("div", spot.isOccupied ? "spot taken" : "spot");
    node.append(element("span", "code", spot.code), element("span", "", spot.isOccupied ? "Dolu" : "Boş"));
    return node;
  });
  refreshVehicle();
});
