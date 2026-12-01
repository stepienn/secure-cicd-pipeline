const el = (id) => document.getElementById(id);
const api = async (url, options = {}) => {
  const response = await fetch(url, { headers: { "Content-Type": "application/json" }, ...options });
  if (!response.ok) throw new Error(`${response.status} ${await response.text()}`);
  return response.status === 204 ? null : response.json();
};

let currentId = null;
let saveTimer = null;

// Nagłówek: wersja i środowisko z /api/info
async function loadInfo() {
  const info = await api("/api/info");
  el("env").textContent = `środowisko: ${info.environment}`;
  el("env").classList.add(`env-${info.environment}`);
  el("version").textContent = `wersja: ${info.version}`;
}

// Prawy panel: treść z panel.html (statyczny plik z repozytorium)
async function loadPanel() {
  const response = await fetch("panel.html");
  el("panel").innerHTML = await response.text();
}

async function loadList(selectId) {
  const docs = await api("/api/documents");
  const select = el("documents");
  select.replaceChildren();
  for (const doc of docs) {
    const option = document.createElement("option");
    option.value = doc.id;
    option.textContent = doc.title;
    select.append(option);
  }
  if (docs.length === 0) {
    await createDocument();
    return;
  }
  const id = selectId ?? docs[0].id;
  select.value = id;
  await openDocument(id);
}

async function openDocument(id) {
  const doc = await api(`/api/documents/${id}`);
  currentId = doc.id;
  el("title").value = doc.title;
  el("content").value = doc.content;
  setStatus("");
}

async function createDocument() {
  const doc = await api("/api/documents", {
    method: "POST",
    body: JSON.stringify({ title: "Nowy dokument", content: "" }),
  });
  await loadList(doc.id);
}

async function saveDocument() {
  if (currentId === null) return;
  const title = el("title").value.trim() || "Bez tytułu";
  try {
    await api(`/api/documents/${currentId}`, {
      method: "PUT",
      body: JSON.stringify({ title, content: el("content").value }),
    });
    const option = el("documents").querySelector(`option[value="${currentId}"]`);
    if (option) option.textContent = title;
    setStatus("Zapisano");
  } catch (error) {
    setStatus(`Błąd zapisu: ${error.message}`);
  }
}

async function deleteDocument() {
  if (currentId === null || !confirm("Usunąć ten dokument?")) return;
  await api(`/api/documents/${currentId}`, { method: "DELETE" });
  currentId = null;
  await loadList();
}

function setStatus(text) {
  el("status").textContent = text;
}

// Autozapis 700 ms po ostatnim naciśnięciu klawisza
function scheduleSave() {
  setStatus("Zapisywanie…");
  clearTimeout(saveTimer);
  saveTimer = setTimeout(() => {
    saveTimer = null;
    saveDocument();
  }, 700);
}

// Przed zmianą dokumentu zapisz oczekujące zmiany, żeby ich nie zgubić
async function flushPendingSave() {
  if (saveTimer === null) return;
  clearTimeout(saveTimer);
  saveTimer = null;
  await saveDocument();
}

el("documents").addEventListener("change", async (e) => {
  const id = e.target.value;
  await flushPendingSave();
  await openDocument(id);
});
el("new").addEventListener("click", async () => {
  await flushPendingSave();
  await createDocument();
});
el("delete").addEventListener("click", deleteDocument);
el("title").addEventListener("input", scheduleSave);
el("content").addEventListener("input", scheduleSave);

loadInfo();
loadPanel();
loadList();
