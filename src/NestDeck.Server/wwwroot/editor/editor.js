let currentDeck = null;
let selectedItem = null;
let allDecks = [];

// Initialize
document.addEventListener('DOMContentLoaded', async () => {
  await loadDecks();
  await loadCastDevices();
  setupEventListeners();
  setInterval(loadCastDevices, 5000);
});

async function loadDecks() {
  try {
    const res = await fetch('/api/decks');
    allDecks = await res.json();
    const selector = document.getElementById('deckSelector');
    selector.innerHTML = '';

    allDecks.forEach(d => {
      const opt = document.createElement('option');
      opt.value = d.metadata.id;
      opt.textContent = d.metadata.name;
      selector.appendChild(opt);
    });

    if (allDecks.length > 0) {
      currentDeck = allDecks[0];
      renderDeck();
    }
  } catch (err) {
    console.error('Failed to load decks:', err);
  }
}

async function loadCastDevices() {
  try {
    const res = await fetch('/api/devices');
    const data = await res.json();
    const selector = document.getElementById('castDeviceSelector');
    selector.innerHTML = '';

    if (data.devices.length === 0) {
      selector.innerHTML = '<option value="">Searching for Nest Hub...</option>';
    } else {
      data.devices.forEach(dev => {
        const opt = document.createElement('option');
        opt.value = dev.ipAddress;
        opt.textContent = `${dev.name} (${dev.ipAddress})`;
        selector.appendChild(opt);
      });
    }

    const btn = document.getElementById('btnConnectCast');
    if (data.isConnected && data.activeDevice) {
      btn.textContent = 'Disconnect';
      btn.className = 'text-xs bg-rose-600 hover:bg-rose-500 text-white px-2.5 py-1 rounded font-medium transition';
    } else {
      btn.textContent = 'Cast';
      btn.className = 'text-xs bg-indigo-600 hover:bg-indigo-500 text-white px-2.5 py-1 rounded font-medium transition';
    }
  } catch (err) {
    console.error('Device scan error:', err);
  }
}

function renderDeck() {
  if (!currentDeck || !currentDeck.pages || currentDeck.pages.length === 0) return;
  const page = currentDeck.pages[0];
  const grid = document.getElementById('deckGrid');
  grid.innerHTML = '';

  document.getElementById('currentDeckTitle').textContent = currentDeck.metadata.name;

  // Build 5x3 map
  const itemMap = {};
  page.items.forEach(item => {
    itemMap[`${item.position.col}_${item.position.row}`] = item;
  });

  for (let r = 0; r < 3; r++) {
    for (let c = 0; c < 5; c++) {
      const key = `${c}_${r}`;
      const item = itemMap[key];

      const btn = document.createElement('div');
      btn.className = `grid-cell rounded-xl p-3 flex flex-col items-center justify-center cursor-pointer border transition transform hover:scale-[1.02] active:scale-[0.98] shadow ${
        selectedItem === item && item ? 'border-indigo-500 ring-2 ring-indigo-500/50' : 'border-darkBorder hover:border-gray-500'
      }`;
      btn.style.backgroundColor = item?.display?.backgroundColor || '#181920';

      if (item) {
        const iconName = item.display?.icon?.name || 'square';
        const iconColor = item.display?.icon?.color || '#ffffff';

        btn.innerHTML = `
          <div class="mb-1.5 text-2xl flex items-center justify-center" style="color: ${iconColor};">
            <i data-lucide="${iconName}" class="w-6 h-6"></i>
          </div>
          <span class="text-xs font-semibold text-white truncate max-w-full">${item.display?.title || ''}</span>
          <span class="text-[10px] text-gray-400 truncate max-w-full">${item.display?.subtitle || ''}</span>
        `;

        btn.onclick = () => selectItem(item, c, r);
      } else {
        btn.innerHTML = `<span class="text-xs text-gray-600 font-mono">+</span>`;
        btn.onclick = () => createItemAt(c, r);
      }

      grid.appendChild(btn);
    }
  }

  if (window.lucide) {
    window.lucide.createIcons();
  }
}

function selectItem(item, col, row) {
  selectedItem = item;
  document.getElementById('inspectorPosition').textContent = `Col ${col}, Row ${row}`;
  const container = document.getElementById('inspectorContent');

  const action = item.triggers?.onTap?.[0] || { type: 'hotkey', keys: [] };

  container.innerHTML = `
    <div class="space-y-3">
      <div>
        <label class="text-[11px] font-semibold text-gray-400 block mb-1">Title</label>
        <input type="text" id="inpTitle" value="${item.display?.title || ''}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500">
      </div>

      <div>
        <label class="text-[11px] font-semibold text-gray-400 block mb-1">Subtitle</label>
        <input type="text" id="inpSubtitle" value="${item.display?.subtitle || ''}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500">
      </div>

      <div>
        <label class="text-[11px] font-semibold text-gray-400 block mb-1">Lucide Icon Name</label>
        <input type="text" id="inpIcon" value="${item.display?.icon?.name || 'square'}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500" placeholder="radio, mic, volume-2, globe, etc.">
      </div>

      <div>
        <label class="text-[11px] font-semibold text-gray-400 block mb-1">Icon Color</label>
        <input type="color" id="inpColor" value="${item.display?.icon?.color || '#ffffff'}" class="w-full h-8 bg-darkBg border border-darkBorder rounded cursor-pointer">
      </div>

      <div class="pt-2 border-t border-darkBorder">
        <label class="text-[11px] font-semibold text-gray-400 block mb-1">Action Type</label>
        <select id="selActionType" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500">
          <option value="hotkey" ${action.type === 'hotkey' ? 'selected' : ''}>Simulate Hotkey</option>
          <option value="launch" ${action.type === 'launch' ? 'selected' : ''}>Launch App or URL</option>
          <option value="delay" ${action.type === 'delay' ? 'selected' : ''}>Wait / Delay</option>
          <option value="sound" ${action.type === 'sound' ? 'selected' : ''}>Play Audio Sound</option>
        </select>
      </div>

      <div id="actionConfig">
        <!-- Rendered based on action type -->
      </div>

      <div class="pt-4 border-t border-darkBorder flex gap-2">
        <button id="btnTestAction" class="flex-1 bg-indigo-600 hover:bg-indigo-500 text-white font-medium py-1.5 rounded text-xs transition shadow flex items-center justify-center gap-1">
          ▶️ Test on PC
        </button>
        <button id="btnDeleteItem" class="bg-rose-600/20 hover:bg-rose-600/30 text-rose-400 border border-rose-500/30 px-3 py-1.5 rounded text-xs transition">
          🗑️
        </button>
      </div>
    </div>
  `;

  renderActionConfig(action);

  // Inspector bindings
  document.getElementById('inpTitle').oninput = (e) => {
    item.display.title = e.target.value;
    renderDeck();
  };
  document.getElementById('inpSubtitle').oninput = (e) => {
    item.display.subtitle = e.target.value;
    renderDeck();
  };
  document.getElementById('inpIcon').onchange = (e) => {
    if (!item.display.icon) item.display.icon = { type: 'lucide' };
    item.display.icon.name = e.target.value.trim();
    renderDeck();
  };
  document.getElementById('inpColor').onchange = (e) => {
    if (!item.display.icon) item.display.icon = { type: 'lucide' };
    item.display.icon.color = e.target.value;
    renderDeck();
  };

  document.getElementById('selActionType').onchange = (e) => {
    action.type = e.target.value;
    renderActionConfig(action);
  };

  document.getElementById('btnTestAction').onclick = async () => {
    await testAction(action);
  };

  document.getElementById('btnDeleteItem').onclick = () => {
    const page = currentDeck.pages[0];
    page.items = page.items.filter(i => i !== item);
    selectedItem = null;
    document.getElementById('inspectorContent').innerHTML = '<p class="text-xs text-gray-500 italic">Select a button.</p>';
    renderDeck();
  };

  renderDeck();
}

function renderActionConfig(action) {
  const container = document.getElementById('actionConfig');
  if (!container) return;

  if (action.type === 'hotkey') {
    const keysStr = (action.keys || []).join(', ');
    container.innerHTML = `
      <label class="text-[11px] font-semibold text-gray-400 block mb-1">Keys (comma-separated)</label>
      <input type="text" id="inpKeys" value="${keysStr}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500" placeholder="e.g. Ctrl, Shift, M or Win, L">
      <p class="text-[10px] text-gray-500 mt-1">Supports: Ctrl, Shift, Alt, Win, F1-F12, MediaPlayPause, VolumeUp/Down, etc.</p>
    `;
    document.getElementById('inpKeys').onchange = (e) => {
      action.keys = e.target.value.split(',').map(s => s.trim()).filter(Boolean);
    };
  } else if (action.type === 'launch') {
    container.innerHTML = `
      <label class="text-[11px] font-semibold text-gray-400 block mb-1">Application Path or URL</label>
      <input type="text" id="inpLaunch" value="${action.data || ''}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500" placeholder="e.g. https://youtube.com or code.exe">
    `;
    document.getElementById('inpLaunch').onchange = (e) => {
      action.data = e.target.value.trim();
    };
  } else if (action.type === 'delay') {
    container.innerHTML = `
      <label class="text-[11px] font-semibold text-gray-400 block mb-1">Delay Duration (milliseconds)</label>
      <input type="number" id="inpDelay" value="${action.durationMs || 200}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500">
    `;
    document.getElementById('inpDelay').onchange = (e) => {
      action.durationMs = parseInt(e.target.value, 10);
    };
  } else {
    container.innerHTML = `
      <label class="text-[11px] font-semibold text-gray-400 block mb-1">Payload / Target</label>
      <input type="text" id="inpData" value="${action.data || ''}" class="w-full bg-darkBg border border-darkBorder rounded px-2.5 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500">
    `;
    document.getElementById('inpData').onchange = (e) => {
      action.data = e.target.value.trim();
    };
  }
}

function createItemAt(col, row) {
  const page = currentDeck.pages[0];
  const newItem = {
    id: 'item_' + Date.now(),
    type: 'button',
    position: { col, row, colSpan: 1, rowSpan: 1 },
    display: {
      title: 'New Button',
      subtitle: '',
      icon: { type: 'lucide', name: 'square', color: '#ffffff' },
      backgroundColor: '#1e1e24'
    },
    triggers: {
      onTap: [
        { type: 'hotkey', keys: ['Ctrl', 'Shift', 'T'] }
      ]
    }
  };
  page.items.push(newItem);
  selectItem(newItem, col, row);
}

async function testAction(action) {
  try {
    await fetch('/api/actions/execute', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(action)
    });
  } catch (err) {
    console.error('Test action error:', err);
  }
}

function setupEventListeners() {
  document.getElementById('deckSelector').onchange = (e) => {
    currentDeck = allDecks.find(d => d.metadata.id === e.target.value);
    selectedItem = null;
    renderDeck();
  };

  document.getElementById('btnSaveDeck').onclick = async () => {
    if (!currentDeck) return;
    try {
      const res = await fetch('/api/decks', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(currentDeck)
      });
      const saved = await res.json();
      alert(`Deck '${saved.metadata.name}' saved locally!`);
      await loadDecks();
    } catch (err) {
      alert('Save failed: ' + err.message);
    }
  };

  document.getElementById('btnNewDeck').onclick = async () => {
    const name = prompt('Enter new Deck name:');
    if (!name) return;
    const newDeck = {
      schemaVersion: '3.0.0',
      metadata: { id: 'deck_' + Date.now(), name: name, author: 'LocalUser' },
      settings: { grid: { columns: 5, rows: 3, gap: 12 } },
      pages: [{ id: 'p1', title: 'Main', items: [] }]
    };
    currentDeck = newDeck;
    allDecks.push(newDeck);
    renderDeck();
  };

  document.getElementById('btnImportV2').onclick = () => {
    document.getElementById('modalImportV2').classList.remove('hidden');
  };

  document.getElementById('btnCloseImport').onclick = () => {
    document.getElementById('modalImportV2').classList.add('hidden');
  };

  document.getElementById('btnDoImport').onclick = async () => {
    const txt = document.getElementById('txtV2Json').value.trim();
    if (!txt) return;
    try {
      const v2Obj = JSON.parse(txt);
      const res = await fetch('/api/decks/import/v2', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(v2Obj)
      });
      const importedDeck = await res.json();
      allDecks.push(importedDeck);
      currentDeck = importedDeck;
      document.getElementById('modalImportV2').classList.add('hidden');
      renderDeck();
      alert(`Imported V2 deck '${importedDeck.metadata.name}' with ${importedDeck.pages[0].items.length} buttons!`);
    } catch (err) {
      alert('V2 Import error: ' + err.message);
    }
  };
}
