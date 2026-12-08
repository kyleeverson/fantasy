'use strict';

const $ = id => document.getElementById(id);
const esc = value => String(value).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const icons = {
  compass:'<circle cx="12" cy="12" r="9"/><path d="m16 8-2 6-6 2 2-6Z"/><path d="m12 1 1 2m-1 18 1 2M1 12l2-1m18 1 2-1"/>',
  map:'<path d="m3 5 6-2 6 3 6-2v15l-6 2-6-3-6 2Z"/><path d="M9 3v15m6-12v15"/>',
  book:'<path d="M12 5C8 2 5 3 2 4v15c4-1 7-1 10 1 3-2 6-2 10-1V4c-3-1-6-2-10 1Zm0 0v15"/><path d="m5 7 4 1m6 0 4-1M5 11l4 1m6 0 4-1"/>',
  spark:'<path d="m12 2 2.5 7.5L22 12l-7.5 2.5L12 22l-2.5-7.5L2 12l7.5-2.5Z"/><path d="m20 2 .7 2.3L23 5l-2.3.7L20 8l-.7-2.3L17 5l2.3-.7Z"/>',
  beast:'<path d="m5 9-2-6 6 3h6l6-3-2 6 2 6-5 6H8l-5-6Z"/><path d="m7 11 3 2m7-2-3 2m-4 3 2 2 2-2m-2 2v3"/>',
  sound:'<path d="m10 5-5 4H2v6h3l5 4Z"/><path d="M14 8c3 2 3 6 0 8m4-12c6 4 6 12 0 16"/>',
  settings:'<path d="m9 3-1 3-3 1-3 5 2 2v4l5 3 3-1 3 1 5-3v-4l2-2-3-5-3-1-1-3Z"/><circle cx="12" cy="12" r="3"/>',
  help:'<circle cx="12" cy="12" r="9"/><path d="M9.5 9a2.5 2.5 0 1 1 4 2c-1.5.8-1.5 1-1.5 3m0 3h.01"/>',
  tree:'<path d="m12 2-6 7h3l-5 7h6v6h4v-6h6l-5-7h3Z"/>',
  sun:'<circle cx="12" cy="12" r="4"/><path d="M12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2"/>',
  hand:'<path d="M7 12V6a1.5 1.5 0 0 1 3 0v5-8a1.5 1.5 0 0 1 3 0v8-6a1.5 1.5 0 0 1 3 0v7-3a1.5 1.5 0 0 1 3 0v6c0 5-3 7-7 7-3 0-5-3-8-7-2-3 0-5 2-2l1 1Z"/>',
  fire:'<path d="M13 2c1 6-5 6-3 11 3 0 5-3 5-6 3 4 5 6 5 9a8 8 0 0 1-16 0c0-5 6-8 9-14Z"/><path d="M12 13c-5 5-3 9 0 9s5-3 0-9Z"/>',
  quill:'<path d="M3 21 17 7m-9 9c-2-8 5-14 14-14 0 9-6 16-14 14Z"/><path d="M15 5v4h4M7 20h13"/>',
  wheat:'<path d="M12 3v19M5 3c0 5 3 6 7 6M4 10c0 5 4 6 8 6M19 3c0 5-3 6-7 6m8 1c0 5-4 6-8 6"/>',
  sword:'<path d="m16 3 5-1-1 5L8 19l-3-3ZM3 12l9 9M6 18l-4 4m0-4 4 4"/>',
  quest:'<path d="M5 3h14v18l-7-4-7 4Z"/><path d="M12 6v5m0 3h.01"/>',
  virtue:'<path d="m12 2 8 5v10l-8 5-8-5V7Z"/><path d="m12 6 2 4 4 2-4 2-2 4-2-4-4-2 4-2Z"/>',
  pack:'<path d="M8 6V4a4 4 0 0 1 8 0v2M5 6h14l2 16H3Z"/><path d="M7 6v5h10V6M8 16h8"/>',
  expand:'<path d="M8 3H3v5m13-5h5v5M3 16v5h5m8 0h5v-5"/>',
  shield:'<path d="m12 2 9 4v6c0 5-5 9-9 10-4-1-9-5-9-10V6Z"/><path d="m8 12 3 3 5-6"/>',
  flee:'<path d="M15 3h6v18h-6M3 12h12m-5-5 5 5-5 5"/>'
};
const icon = name => `<svg viewBox="0 0 24 24" aria-hidden="true">${icons[name] || icons.spark}</svg>`;
function hydrateIcons(root = document) {
  root.querySelectorAll('[data-icon]').forEach(el => { el.innerHTML = icon(el.dataset.icon); });
}
hydrateIcons();

let state = null;
let busy = false;
let currentPanel = '';
let selectedRealm = '';
let sound = false;
let audio = null;
let lastKey = 0;
let mapOrigin = { x: 0, y: 0 };
let frame = 0;
const symbols = ['♡','◇','♜','⚖','☼','♧','❖','✧'];
const modal = $('modal');
const ctx = $('world').getContext('2d');
ctx.imageSmoothingEnabled = false;

async function request(path, body) {
  const response = await fetch(path, body === undefined ? {cache:'no-store'} : {
    method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(body)
  });
  if (!response.ok) {
    let message = `The journey could not be saved (HTTP ${response.status}).`;
    const type = response.headers.get('content-type') || '';
    if (type.includes('json')) {
      const error = await response.json();
      if (error.error) message = error.error;
    }
    throw new Error(message);
  }
  return response.json();
}

function showError(error) {
  $('error-banner').hidden = false;
  $('error-text').textContent = error.message || 'The server is unreachable. Reconnect to continue your journey.';
  $('save-status').className = 'save-status failed';
  $('save-status').innerHTML = '<i></i> Journey not saved';
  $('loading').hidden = true;
}

async function load() {
  if (busy) return;
  busy = true;
  try {
    state = await request('/api/game');
    $('error-banner').hidden = true;
    render();
  } catch (error) { showError(error); }
  finally { busy = false; }
}

async function act(command, options = {}) {
  if (!state || busy || !$('error-banner').hidden) return;
  busy = true;
  $('save-status').className = 'save-status saving';
  $('save-status').innerHTML = '<i></i> Saving journey';
  try {
    const wasBattle = !!state.battle;
    const oldLevel = state.hero.level;
    state = await request('/api/action', { command, ...options });
    render();
    if (state.hero.level > oldLevel) tone('level');
    else if (!wasBattle && state.battle) tone('battle');
    else if (wasBattle && !state.battle) tone('win');
    else if (command === 'cast') tone('spell');
    else if (command === 'interact') tone('interact');
  } catch (error) { showError(error); }
  finally { busy = false; }
}

function setMeter(id, value, max) {
  const meter = $(id);
  meter.max = max; meter.value = value; meter.textContent = `${value} / ${max}`;
}

function render() {
  const h = state.hero, m = state.map;
  $('loading').hidden = true;
  $('save-status').className = 'save-status';
  $('save-status').innerHTML = '<i></i> Journey saved';
  $('hero-name').textContent = h.name;
  $('hero-class').textContent = `Level ${h.level} · ${state.won ? 'Lightkeeper' : state.attuned > 3 ? 'Pathfinder' : 'Wayfarer'}`;
  $('level-badge').textContent = h.level;
  $('health-value').innerHTML = `${h.hp} <small>/ ${h.maxHp}</small>`;
  $('mana-value').innerHTML = `${h.mana} <small>/ ${h.maxMana}</small>`;
  setMeter('health-bar', h.hp, h.maxHp);
  setMeter('mana-bar', h.mana, h.maxMana);
  $('xp-fill').style.width = `${100 * h.xp / (h.level * 35)}%`;
  $('xp-value').textContent = `${h.xp} / ${h.level * 35}`;
  $('gold-value').textContent = h.gold;
  $('food-value').textContent = h.food;
  $('attack-value').textContent = h.attack;
  $('potion-count').textContent = h.potions;
  $('ether-count').textContent = h.ether;
  $('poison-status').hidden = !h.poisoned;
  $('map-name').textContent = m.name;
  $('map-kind').textContent = m.kind === 'world' ? 'OVERWORLD' : m.kind === 'dungeon' ? `DEPTH ${['','I','II','III'][m.floor]}` : m.kind.toUpperCase();
  $('map-subtitle').textContent = m.kind === 'world' ? 'AETHERIA · THE KNOWN WORLD' : m.kind === 'city' ? 'A LIGHT ALONG THE ROAD' : 'BENEATH THE VERDANT REACH';
  $('world-time').innerHTML = `Day ${state.day} <b>·</b> ${['First light','High sun','Golden hour','Starlight'][Math.floor(state.turn % 120 / 30)]}`;
  $('region-label').textContent = m.kind === 'dungeon' ? `${m.name.toUpperCase()} · DEPTH ${m.floor}` : m.name.toUpperCase();
  $('coordinates').textContent = `${state.x}° E  ·  ${state.y}° S`;
  const nearest = state.realms.slice().sort((a,b) => Math.hypot(a.x-state.x,a.y-state.y)-Math.hypot(b.x-state.x,b.y-state.y))[0];
  $('location-text').textContent = m.kind === 'world' ? `Near ${nearest.city}` : m.kind === 'dungeon' ? `Depth ${m.floor} of 3` : m.name;
  $('map-hint').textContent = state.battle ? 'There is courage in the choosing.' : state.nearby.length ? `${state.nearby[0].name} · Press E` : m.kind === 'dungeon' ? 'A small light. A little further.' : 'Every path has a beginning.';
  $('world').setAttribute('aria-label', `${m.name}, position ${state.x}, ${state.y}. ${state.nearby.map(e => e.name + ' nearby').join('. ')}. Use WASD or arrow keys to move; E to interact.`);
  $('objective').textContent = state.objective;
  $('quest-progress').textContent = `${state.attuned} OF 8 VIRTUES AWAKENED`;
  $('seal-dots').innerHTML = state.realms.map((r,i) => `<span class="seal-dot ${r.attuned ? 'attuned' : r.seal ? 'collected' : ''}" title="${esc(state.virtues[i].name)}: ${r.attuned ? 'awakened' : r.seal ? 'seal recovered' : 'undiscovered'}"><span>${r.attuned ? '✧' : '·'}</span></span>`).join('');
  $('virtues').innerHTML = state.virtues.map((v,i) => `<div class="virtue-row"><span class="virtue-symbol" data-color="${v.color}">${symbols[i]}</span><span class="virtue-name">${v.name}</span><span class="virtue-track"><i data-color="${v.color}" data-fill="${h.virtues[v.id]}"></i></span><span class="virtue-score">${h.virtues[v.id]}</span></div>`).join('');
  applyColors($('virtues'));
  const messages = $('messages');
  const previous = messages.dataset.last;
  const last = JSON.stringify(state.messages);
  if (previous !== last) {
    messages.innerHTML = state.messages.map(m => `<p class="message ${esc(m.tone)}">${esc(m.text)}</p>`).join('');
    messages.scrollTop = messages.scrollHeight;
    messages.dataset.last = last;
  }
  renderBattle();
  const inBattle = !!state.battle;
  $('interact-button').dataset.command = inBattle ? 'attack' : 'interact';
  $('interact-button').innerHTML = `${icon(inBattle ? 'sword' : 'hand')}<span>${inBattle ? 'Strike' : 'Interact'}</span><kbd>${inBattle ? 'SPACE' : 'E'}</kbd>`;
  $('camp-button').dataset.command = inBattle ? 'guard' : 'camp';
  $('camp-button').innerHTML = `${icon(inBattle ? 'shield' : 'fire')}<span>${inBattle ? 'Guard' : 'Make camp'}</span><kbd>${inBattle ? 'G' : 'R'}</kbd>`;
  drawPortrait();
  drawMap(); drawMinimap();
  if (state.dialogue) showDialogue();
  else if (currentPanel === 'dialogue') { currentPanel = ''; modal.close(); }
}

function applyColors(root) {
  root.querySelectorAll('[data-color]').forEach(el => {
    if (el.dataset.fill !== undefined) { el.style.backgroundColor = el.dataset.color; el.style.width = `${el.dataset.fill}%`; }
    else el.style.color = el.dataset.color;
  });
}

function renderBattle() {
  const panel = $('combat-panel');
  panel.hidden = !state.battle;
  if (!state.battle) return;
  const {creature:c, state:b} = state.battle;
  panel.innerHTML = `<canvas class="enemy-art" id="enemy-art" width="48" height="48" aria-hidden="true"></canvas><p class="eyebrow">${b.boss ? 'GUARDIAN OF THE DEEP' : 'AN ENCOUNTER ON THE PATH'}</p><h3 class="enemy-name">${esc(c.name)}</h3><div class="enemy-health"><span id="enemy-hp-fill"></span></div><div class="enemy-meta"><span>${Math.max(0,b.hp)} / ${b.maxHp} VITALITY</span><span>WEAK TO ${c.weakness.toUpperCase()}${b.ward ? ' · WARDED' : ''}${b.chilled ? ' · CHILLED' : ''}</span></div><div class="combat-actions"><button data-command="attack">${icon('sword')} Strike</button><button data-panel="spells">${icon('spark')} Cast</button><button data-command="guard">${icon('shield')} Guard</button><button data-command="flee">${icon('flee')} Retreat</button></div>`;
  $('enemy-hp-fill').style.width = `${Math.max(0,b.hp) / b.maxHp * 100}%`;
  const art = $('enemy-art').getContext('2d');
  art.scale(1.5,1.5); creatureSprite(art, 0, 0, c);
}

function showModal(title, eyebrow, html, footnote = 'The journey is yours to make.') {
  $('modal-title').textContent = title;
  $('modal-eyebrow').textContent = eyebrow;
  $('modal-content').innerHTML = html;
  $('modal-footnote').textContent = footnote;
  if (!modal.open) modal.showModal();
  $('modal-content').scrollTop = 0;
  applyColors($('modal-content'));
}

function showDialogue() {
  const d = state.dialogue;
  currentPanel = 'dialogue';
  showModal(d.title, d.speaker.toUpperCase(), `<p class="dialogue-text">${esc(d.text)}</p><div class="dialogue-choices">${d.choices.map(c => `<button class="choice-button" data-choice="${esc(c.id)}">${esc(c.text)}</button>`).join('')}<button class="choice-button" data-dismiss>Continue the journey</button></div>`, 'A life is made of small choices.');
}

function closePanel() {
  const wasDialogue = currentPanel === 'dialogue';
  currentPanel = '';
  modal.close();
  if (wasDialogue) act('close');
  $('world').focus({preventScroll:true});
}

function openPanel(panel) {
  if (!state) return;
  if (state.dialogue) { showDialogue(); return; }
  currentPanel = panel;
  switch (panel) {
    case 'spells': spellbook(); break;
    case 'atlas': atlas(); break;
    case 'journal':
      showModal('The chronicle', 'INK, MEMORY & THE OPEN ROAD',
        (state.won ? '<div class="victory-banner">The Heart is restored. Aetheria remembers your light.</div>' : '') +
        '<p class="panel-intro">Some journeys are measured in miles. Yours is measured in moments.</p>' +
        state.journal.slice().reverse().map(e => `<article class="journal-entry"><small>DAY ${e.day}</small><h3>${esc(e.title)}</h3><p>${esc(e.text)}</p></article>`).join(''));
      break;
    case 'path': virtuePath(); break;
    case 'bestiary': bestiary(); break;
    case 'character':
      showModal(state.hero.name, 'KEEPER OF A SMALL LIGHT', `<p class="panel-intro">A traveler of the Verdant Reach. A little braver than yesterday.</p><div class="character-stats">${[
        [state.hero.level,'Level'],[state.hero.attack,'Attack'],[state.hero.defense,'Defense'],
        [state.hero.weapon + ' / 3','Weapon rank'],[state.hero.armor + ' / 3','Armor rank'],[state.seals + ' / 8','Seals recovered']
      ].map(([v,n]) => `<div><strong>${v}</strong><span>${n}</span></div>`).join('')}</div><div class="help-callout">Experience: ${state.hero.xp} / ${state.hero.level*35} toward your next level. Leveling restores health and aether, adds 9 maximum health and 5 maximum aether, and improves attack and defense. Town smiths can upgrade both weapon and armor three times.</div>`);
      break;
    case 'settings':
      showModal('Your journey', 'A PLACE TO BEGIN AGAIN', `<p class="panel-intro">Your progress is saved after every action.</p><p class="muted-copy">Your browser holds a private journey cookie; the .NET server keeps the save in <code>App_Data/saves</code>. Use the same browser and server address to return. Clearing cookies begins a separate journey; stopping the server does not erase your adventure.</p><div class="settings-warning"><h3>Begin a new story</h3><p class="muted-copy">This replaces this browser's saved journey, including all seals and character progress. Other browsers' journeys are not affected.</p><form id="new-game-form" class="settings-form"><label for="new-name">YOUR WANDERER'S NAME</label><input id="new-name" name="name" maxlength="24" placeholder="The Wanderer" autocomplete="off"><label class="reset-confirm"><input type="checkbox" required> I understand that my current journey will be replaced.</label><button class="danger-button" type="submit">Begin a new journey</button></form></div>`);
      break;
    case 'help':
      showModal('A traveler’s field guide', 'TAKE YOUR TIME. THE WORLD WILL WAIT.', `<div class="help-grid">
        <section><h3>Walk the Reach</h3><p class="keys"><kbd>W</kbd><kbd>A</kbd><kbd>S</kbd><kbd>D</kbd> or <kbd>↑</kbd><kbd>←</kbd><kbd>↓</kbd><kbd>→</kbd> Move<br><kbd>E</kbd> Interact with something adjacent<br><kbd>R</kbd> Camp · 3 rations<br><kbd>M</kbd> Atlas <kbd>J</kbd> Chronicle<br><kbd>C</kbd> Grimoire <kbd>B</kbd> Bestiary<br><kbd>1</kbd> Healing draught <kbd>2</kbd> Aether vial</p></section>
        <section><h3>Face the dark</h3><p class="keys"><kbd>SPACE</kbd> or <kbd>E</kbd> Strike<br><kbd>G</kbd> Guard & recover 3 aether<br><kbd>F</kbd> Attempt to retreat<br><kbd>C</kbd> Choose a spell</p><p>Every action gives your foe a turn. Using a potion also costs a turn. Nothing moves while you think.</p></section>
        <section><h3>The Eightfold Path</h3><p>Visit each elder, make a choice, and find the corresponding seal on a dungeon's third depth. With a seal and at least 60 of its virtue, meditate at the city's shrine. Eight awakened virtues open the First Light at [47, 30].</p></section>
        <section><h3>Stay a little longer</h3><p>Roads are safe from random encounters. Camp above ground to restore half your health and mana, or pay 10 gold at an inn for full recovery. Wells restore 8 aether once a day. Defeat returns you to Hearthmere with your seals and virtues intact.</p></section>
        <section><h3>Magic has a nature</h3><p>Fire stops regeneration for one turn. Frost weakens the next two enemy attacks. Radiance is especially effective against undead and spirits. Matching a weakness deals 50% more damage. Aether spark is always free.</p></section>
        <section><h3>Read the land</h3><p>Move beside city gates, cave mouths, people, coffers, and stairs, then press E. Stairs do not activate automatically. Click a nearby tile to walk toward it, or use the directional buttons on touch screens. The atlas is a guide, not a teleport.</p></section>
        </div><div class="help-callout"><strong>Your first steps:</strong> Press E to enter Hearthmere. Walk north to Sister Elowen in the square and listen to her story. Gather supplies, then visit the Hollow Root at [56, 44]. Its guardian is weak to fire.</div>`, 'An original adventure inspired by the spirit of classic role-playing games.');
      break;
  }
}

function spellbook() {
  showModal('The grimoire', 'EIGHT WAYS TO CALL THE LIGHT', `<p class="panel-intro">${state.battle ? 'Choose with care. Each spell gives your opponent a turn.' : 'Aether answers a steady hand and a clear purpose.'} Aether: ${state.hero.mana} / ${state.hero.maxMana}.</p><div class="spell-grid">${state.spells.map(p => {
    const locked = state.hero.level < p.level;
    const combatOnly = ['fire','frost','radiant','aether','protection'].includes(p.element);
    const unavailable = locked || state.hero.mana < p.cost || (!state.battle && combatOnly) || (state.battle && p.id === 'recall');
    const label = locked ? `Level ${p.level}` : state.hero.mana < p.cost ? 'Low aether' : !state.battle && combatOnly ? 'Battle only' : state.battle && p.id === 'recall' ? 'Outside battle' : 'Cast spell';
    return `<article class="spell-card ${locked ? 'locked' : ''}"><div class="spell-top"><h3>${p.name}</h3><span class="element">${p.element}</span></div><p>${p.description}</p><div class="spell-bottom"><span>${p.cost === 0 ? 'No aether cost' : p.cost + ' aether'} · Level ${p.level}</span><button data-spell="${p.id}" ${unavailable ? 'disabled' : ''}>${label}</button></div></article>`;
  }).join('')}</div>`, 'Fire kindles. Frost stills. Light remembers.');
}

function virtuePath() {
  showModal('The Eightfold Path', 'NOT PERFECTION. PRACTICE.', `<p class="panel-intro">Virtue is not a class you choose. It is the person you become.</p><div class="path-overview"><div><strong>${state.seals}<small> / 8</small></strong><span>SEALS RECOVERED</span></div><div><strong>${state.attuned}<small> / 8</small></strong><span>VIRTUES AWAKENED</span></div><div><strong>${Math.round(Object.values(state.hero.virtues).reduce((a,b)=>a+b,0)/8)}</strong><span>AVERAGE VIRTUE</span></div></div>${state.virtues.map((v,i) => {
    const r = state.realms[i];
    return `<article class="path-row"><span class="virtue-symbol" data-color="${v.color}">${symbols[i]}</span><div><h3>${v.name} <small>${state.hero.virtues[v.id]}/100</small></h3><p>${v.principle}</p><p class="path-steps">${r.quest ? '✓' : '○'} Elder's lesson in ${r.city} &nbsp; ${r.seal ? '✓' : '○'} Seal in ${r.dungeon}</p><p>${esc(r.dungeon)} [${r.dungeonX}, ${r.dungeonY}] · Shrine in ${r.city} [${r.x}, ${r.y}]</p></div><span class="path-state">${r.attuned ? state.hero.virtues[v.id] === 100 ? 'MASTERED' : 'AWAKENED' : r.seal && state.hero.virtues[v.id] >= 60 ? 'READY' : 'BECOMING'}</span></article>`;
  }).join('')}<div class="help-callout">The deeper elder choice gives +25 virtue. A recovered seal gives +20. Begin with 15; awaken a shrine at 60. If you choose a different path, a 15-gold offering at its shrine grants +5. Attunement gives +20 virtue and restores you fully. Further offerings can reach optional mastery at 100. All eight attunements unlock the final sanctuary; mastery is not required.</div>`);
}

function bestiary() {
  showModal('Creatures of the Reach', 'A FIELD GUIDE TO THE UNFAMILIAR', '<p class="panel-intro">Even the things that frighten us have a story. Learn their nature.</p><div class="bestiary-grid">' +
    state.bestiary.map(c => `<article class="creature-card"><canvas width="32" height="32" data-creature="${c.id}" aria-hidden="true"></canvas><div><div class="creature-family">${c.family} · Tier ${c.tier}</div><h3>${c.name}</h3><p>${c.description}</p><div class="creature-stats"><span>HP ${c.hp}</span><span>ATK ${c.attack}</span><span>DEF ${c.defense}</span><span class="weak">WEAK: ${c.weakness.toUpperCase()}</span>${c.ability ? `<span>${c.ability.toUpperCase()}</span>` : ''}</div></div></article>`).join('') + '</div>');
  document.querySelectorAll('[data-creature]').forEach(c => creatureSprite(c.getContext('2d'),0,0,state.bestiary.find(m => m.id === c.dataset.creature)));
}

function atlas() {
  showModal('Atlas of the Verdant Reach', 'EIGHT CITIES. ONE SHARED DAWN.', `<canvas id="atlas-map" class="atlas-map" width="768" height="608" aria-label="World map showing eight cities, their dungeons, and the First Light"></canvas><div class="atlas-legend"><span><b>▣</b> City</span><span><b>◆</b> Dungeon</span><span><b>✧</b> First Light</span><span><b>●</b> You are here</span></div><p class="atlas-note" id="atlas-note">Select a city below to trace its place in the world. Coordinates are east, south.</p><div class="location-list">${state.realms.map(r => `<button data-realm="${r.id}" class="${selectedRealm === r.id ? 'selected' : ''}"><span>${r.city}<small>${r.virtue.toUpperCase()} ${r.attuned ? '· AWAKENED' : r.seal ? '· SEAL RECOVERED' : ''}</small></span><span class="coord">${r.x}, ${r.y}</span></button>`).join('')}</div>`, 'No fast travel. Just a map, a road, and your next step.');
  drawAtlas();
  if (selectedRealm) atlasNote();
}

function atlasNote() {
  const r = state.realms.find(r => r.id === selectedRealm);
  if (!r) return;
  $('atlas-note').textContent = `${r.city} [${r.x}, ${r.y}]. ${r.dungeon} [${r.dungeonX}, ${r.dungeonY}]. ${state.map.kind === 'world' ? `From here: ${Math.abs(r.x-state.x)} steps ${r.x >= state.x ? 'east' : 'west'}, ${Math.abs(r.y-state.y)} ${r.y >= state.y ? 'south' : 'north'} (before obstacles).` : 'Leave your current location to travel the overworld.'}`;
}

document.addEventListener('click', event => {
  const button = event.target.closest('button');
  if (!button || button.disabled) return;
  if (button.dataset.panel) openPanel(button.dataset.panel);
  else if (button.dataset.command) act(button.dataset.command, {target:button.dataset.target || ''});
  else if (button.dataset.move) { const [dx,dy] = button.dataset.move.split(',').map(Number); act('move',{dx,dy}); }
  else if (button.dataset.choice) { if (!busy) act('choose',{choice:button.dataset.choice}); }
  else if (button.dataset.spell) { const target = button.dataset.spell; closePanel(); act('cast',{target}); }
  else if (button.dataset.realm) {
    selectedRealm = button.dataset.realm;
    document.querySelectorAll('[data-realm]').forEach(el => el.classList.toggle('selected',el.dataset.realm === selectedRealm));
    drawAtlas(); atlasNote();
  }
  else if (button.hasAttribute('data-dismiss') || button.id === 'close-modal') closePanel();
});
$('retry-button').addEventListener('click', load);
$('journey-nav').addEventListener('click', () => $('world').focus({preventScroll:true}));
modal.addEventListener('cancel', event => { event.preventDefault(); closePanel(); });
modal.addEventListener('click', event => {
  if (event.target !== modal) return;
  const r = modal.getBoundingClientRect();
  if (event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom) closePanel();
});
document.addEventListener('submit', async event => {
  if (event.target.id !== 'new-game-form') return;
  event.preventDefault();
  if (busy) return;
  busy = true;
  try {
    state = await request('/api/new', {name:$('new-name').value});
    currentPanel = ''; modal.close(); selectedRealm = ''; render();
  } catch (error) { showError(error); }
  finally { busy = false; }
});
document.addEventListener('keydown', event => {
  if (!state || event.ctrlKey || event.metaKey || event.altKey || /INPUT|TEXTAREA|SELECT/.test(event.target.tagName) || modal.open) return;
  const key = event.key.toLowerCase();
  const moves = {w:[0,-1],arrowup:[0,-1],s:[0,1],arrowdown:[0,1],a:[-1,0],arrowleft:[-1,0],d:[1,0],arrowright:[1,0]};
  if (moves[key]) {
    event.preventDefault();
    if (Date.now() - lastKey < 115) return;
    lastKey = Date.now();
    const [dx,dy] = moves[key]; act('move',{dx,dy});
    return;
  }
  const panels = {m:'atlas',j:'journal',c:'spells',b:'bestiary','?':'help'};
  if (panels[key]) { event.preventDefault(); openPanel(panels[key]); return; }
  if (event.repeat) return;
  if (key === 'e' || key === ' ') { event.preventDefault(); act(state.battle ? 'attack' : 'interact'); }
  else if (key === 'r') act('camp');
  else if (key === 'g') act('guard');
  else if (key === 'f') act('flee');
  else if (key === '1') act('potion',{target:'health'});
  else if (key === '2') act('potion',{target:'ether'});
});
$('world').addEventListener('click', event => {
  if (!state || state.battle || modal.open) return;
  const r = event.currentTarget.getBoundingClientRect();
  const x = Math.floor((event.clientX-r.left)/r.width*27)+mapOrigin.x;
  const y = Math.floor((event.clientY-r.top)/r.height*19)+mapOrigin.y;
  const entity = state.map.entities.find(e => e.x === x && e.y === y);
  if (entity && Math.abs(state.x-x)+Math.abs(state.y-y) <= 1) act('interact',{target:entity.id});
  else if (x === state.x && y === state.y) act('interact');
  else if (Math.abs(x-state.x) > Math.abs(y-state.y)) act('move',{dx:Math.sign(x-state.x),dy:0});
  else act('move',{dx:0,dy:Math.sign(y-state.y)});
  $('world').focus({preventScroll:true});
});
$('sound-button').addEventListener('click', () => {
  sound = !sound;
  $('sound-button').setAttribute('aria-pressed',String(sound));
  $('sound-button').title = sound ? 'Disable sound' : 'Enable sound';
  $('sound-button').setAttribute('aria-label', $('sound-button').title);
  $('sound-button').classList.toggle('active',sound);
  if (sound) tone('interact');
});
function tone(kind) {
  if (!sound) return;
  audio ??= new (window.AudioContext || window.webkitAudioContext)();
  if (audio.state === 'suspended') audio.resume();
  const notes = {interact:[392,523],spell:[440,659,880],battle:[196,185],win:[392,494,587],level:[392,494,587,784]}[kind] || [392];
  notes.forEach((f,i) => {
    const oscillator = audio.createOscillator(), gain = audio.createGain(), time = audio.currentTime+i*.1;
    oscillator.type = 'triangle'; oscillator.frequency.value = f;
    gain.gain.setValueAtTime(0,time); gain.gain.linearRampToValueAtTime(.035,time+.015); gain.gain.exponentialRampToValueAtTime(.001,time+.3);
    oscillator.connect(gain); gain.connect(audio.destination); oscillator.start(time); oscillator.stop(time+.32);
  });
}

// Pixel art uses deterministic tile coordinates so the land does not flicker as the camera moves.
function hash(x,y,n=0) { let a = Math.imul(x+137,374761393)^Math.imul(y+71,668265263)^Math.imul(n+1,1274126177); a = Math.imul(a^(a>>>13),1274126177); return ((a^(a>>>16))>>>0)/4294967295; }
function box(c,x,y,w,h,color) { c.fillStyle=color; c.fillRect(Math.floor(x),Math.floor(y),w,h); }
function poly(c,points,color) { c.fillStyle=color; c.beginPath(); points.forEach(([x,y],i) => i ? c.lineTo(x,y) : c.moveTo(x,y)); c.closePath(); c.fill(); }

function tile(c,tx,ty,t,m,px,py,animated=true) {
  const rand = hash(tx,ty);
  const dungeon = m.kind === 'dungeon' || m.kind === 'sanctum';
  const snow = m.kind === 'world' ? tx < 27 && ty > 45 : m.theme === 'snow';
  let base = snow ? '#899b8b' : rand < .3 ? '#465a36' : rand < .65 ? '#4b603b' : '#50623c';
  if (m.kind === 'city') base = snow ? '#8c9c8b' : '#51673d';
  if (t === '~') base = '#2c4b48';
  const stone = {woodland:'#515344',coast:'#555d59',highland:'#615548',meadow:'#646044',marsh:'#43564c',snow:'#535e62',astral:'#4a4e52'};
  if (t === '_') base = dungeon ? stone[m.theme] || '#515244' : '#7b7c5c';
  if (t === '#') base = dungeon ? '#303d34' : '#626a52';
  if (t === 'H') base = {woodland:'#656e4c',coast:'#627778',highland:'#8b7157',meadow:'#938254',marsh:'#647c6b',snow:'#74898a'}[m.theme] || '#656e4c';
  if (t === ':') base = '#a09c70';
  if (t === ';') base = '#6e7863';
  if (t === '*') base = '#97a797';
  box(c,px,py,32,32,base);
  if (t === '~') {
    const phase = animated ? Math.floor(frame/3) : 0;
    for (let i=0;i<3;i++) {
      const x = (Math.floor(hash(tx,ty,i+10)*22)+phase%3)%25, y = 5+Math.floor(hash(tx,ty,i+20)*23);
      box(c,px+x,py+y,5+i,1,i%2 ? '#49675a' : '#34594e');
      box(c,px+x+3,py+y+2,3,1,'#33554f');
    }
    for (const [dx,dy] of [[-1,0],[1,0],[0,-1],[0,1]]) {
      const near = m.tiles[ty+dy]?.[tx+dx];
      if (near && near !== '~' && near !== '+') {
        box(c,px+(dx===1?29:0),py+(dy===1?29:0),dx?3:32,dy?3:32,'#6f8058');
        box(c,px+(dx===1?27:dx===-1?3:0),py+(dy===1?27:dy===-1?3:0),dx?2:32,dy?2:32,'#526b50');
      }
    }
    return;
  }
  for (let i=0;i<6;i++) {
    const dx=Math.floor(hash(tx,ty,i+30)*29), dy=Math.floor(hash(tx,ty,i+40)*29);
    box(c,px+dx,py+dy,rand>.5?2:3,1,snow?'#b4bfa6':dungeon?'#5c604c':i%3===0?'#697744':'#3e532f');
  }
  if (t === 't') {
    tree(c,px+1+Math.floor(rand*5),py-4,snow,rand);
    if (rand>.65) tree(c,px+15,py+8,snow,rand);
  } else if (t === '^') {
    poly(c,[[px-2,py+31],[px+13,py+1],[px+19,py+3],[px+34,py+31]],'#303e35');
    poly(c,[[px+13,py+4],[px+18,py+6],[px+31,py+30],[px+15,py+25]],'#5b6652');
    poly(c,[[px+13,py+4],[px+4,py+24],[px+15,py+19]],'#71806a');
    poly(c,[[px+13,py+3],[px+9,py+12],[px+14,py+10],[px+17,py+14],[px+19,py+12]],'#b2b6a0');
    box(c,px+2,py+30,30,2,'#3b4c32');
  } else if (t === '=' || t === '+') {
    if (t === '+') {
      box(c,px,py,32,32,'#2c4b48'); box(c,px+3,py,26,32,'#938867');
      for (let y=2;y<32;y+=5) box(c,px+4,py+y,24,1,'#605e43');
      box(c,px+1,py,3,32,'#514f37'); box(c,px+28,py,3,32,'#514f37');
    } else if (m.kind === 'world') {
      box(c,px+7,py+7,18,18,'#999366');
      const road = (x,y) => ['=','+'].includes(m.tiles[y]?.[x]);
      if (road(tx-1,ty)) box(c,px,py+7,16,18,'#999366');
      if (road(tx+1,ty)) box(c,px+16,py+7,16,18,'#999366');
      if (road(tx,ty-1)) box(c,px+7,py,18,16,'#999366');
      if (road(tx,ty+1)) box(c,px+7,py+16,18,16,'#999366');
      for(let i=0;i<4;i++) box(c,px+8+hash(tx,ty,i+60)*15,py+8+hash(tx,ty,i+70)*15,2,1,'#b0a375');
    } else {
      box(c,px,py,32,32,'#9b9771');
      for(let y=0;y<32;y+=8) {
        box(c,px,py+y,32,1,'#888661');
        box(c,px+(y%16?5:15),py+y,1,8,'#898861');
      }
    }
  } else if (t === '#') {
    box(c,px,py,32,3,dungeon?'#58604b':'#8c9070');
    for (let y=4;y<32;y+=10) {
      box(c,px,py+y,32,1,dungeon?'#26372b':'#464f3d');
      box(c,px+(y%20?9:22),py+y,1,10,dungeon?'#26372b':'#49513e');
      box(c,px+2,py+y+2,12,1,dungeon?'#414d3d':'#788062');
    }
    box(c,px,py+30,32,2,'#253529');
  } else if (t === 'H') {
    for(let y=2;y<32;y+=7) {
      box(c,px,py+y,32,2,'#424e36');
      box(c,px+(y%14?10:22),py+y,2,7,'#525e40');
      box(c,px+2,py+y+2,9,1,'#7c8155');
    }
  } else if (t === '_') {
    box(c,px,py+31,32,1,dungeon?'#3e4638':'#686f50');
    box(c,px+31,py,1,32,dungeon?'#404739':'#687052');
    box(c,px+3,py+4,7,1,dungeon?'#63634e':'#8c8a67');
    if(rand>.65) { box(c,px+19,py+17,1,6,'#424a3c'); box(c,px+20,py+22,4,1,'#424a3c'); }
  } else if (t === ',') {
    for (let i=0;i<5;i++) {
      const x=px+hash(tx,ty,i+90)*28,y=py+hash(tx,ty,i+100)*26;
      box(c,x,y+3,1,5,'#83935a'); box(c,x+1,y+1,1,6,'#8e9b60'); box(c,x+3,y+3,1,5,'#71874b');
    }
  } else if (t === 'f') {
    for (let i=0;i<5;i++) {
      const x=px+3+hash(tx,ty,i+110)*25,y=py+5+hash(tx,ty,i+120)*22;
      box(c,x,y,1,5,'#83935a');box(c,x-1,y-1,3,2,i%2?'#b8b087':'#b8a2a3');
    }
  } else if (t === ';') {
    box(c,px+2,py+2,28,28,'#767f6b'); box(c,px+3,py+3,26,1,'#a1a48a');
    box(c,px+14,py+6,3,20,'#9b9e83'); box(c,px+6,py+14,20,3,'#9b9e83');
  }
  if (t === '<' || t === '>') {
    box(c,px+4,py+5,24,24,'#252e29');
    for(let i=0;i<5;i++) box(c,px+6,py+7+i*4,20-i*2,3,t==='<'?'#939079':'#6d7360');
    box(c,px+3,py+4,26,2,'#929379');
  }
}

function tree(c,x,y,snow=false,variation=0) {
  box(c,x+10,y+23,4,9,'#514d33'); box(c,x+14,y+26,6,3,'#35452c');
  poly(c,[[x+2,y+22],[x+5,y+13],[x+9,y+13],[x+7,y+9],[x+13,y],[x+18,y+8],[x+17,y+11],[x+23,y+17],[x+21,y+22],[x+16,y+25],[x+7,y+25]],snow?'#415d4a':'#2c492e');
  poly(c,[[x+4,y+18],[x+9,y+11],[x+10,y+6],[x+13,y+2],[x+17,y+10],[x+15,y+12],[x+19,y+18],[x+15,y+21],[x+7,y+21]],snow?'#7b927b':variation>.5?'#5d7643':'#4c693b');
  box(c,x+10,y+9,3,3,snow?'#b2bca0':'#71834b'); box(c,x+6,y+17,4,2,snow?'#9daa90':'#687e45');
  box(c,x+15,y+19,4,3,'#3c5a32');
}

function heroSprite(c,x,y,scale=1) {
  c.save(); c.translate(Math.round(x),Math.round(y)); c.scale(scale,scale);
  box(c,5,27,22,4,'#1c2a2388'); box(c,10,26,5,4,'#453f32'); box(c,19,26,4,4,'#453f32');
  poly(c,[[11,11],[22,11],[26,28],[7,28]],'#355866');
  poly(c,[[12,13],[20,12],[23,27],[11,28]],'#5c8990');
  box(c,9,14,4,9,'#698f8c'); box(c,22,14,3,7,'#a9986c');
  box(c,12,11,9,5,'#d0b38b'); box(c,12,11,2,5,'#997e61');
  poly(c,[[10,11],[11,6],[15,3],[21,4],[25,10],[23,14],[21,10],[12,10]],'#86a99c');
  box(c,14,4,6,3,'#abc0a4'); box(c,14,9,8,2,'#2b4240'); box(c,20,11,2,2,'#243b36');
  box(c,12,17,10,2,'#b9a36b'); box(c,16,17,3,3,'#ded09a');
  box(c,27,13,2,13,'#c0c6b3'); box(c,25,24,6,2,'#bb9e61'); box(c,27,26,2,3,'#665a3e');
  c.restore();
}

function creatureSprite(c,x,y,creature) {
  c.save(); c.translate(x,y);
  const color=creature.color;
  box(c,4,27,24,3,'#111a1770');
  if (['Beast','Dragonkin','Giant'].includes(creature.family)) {
    poly(c,[[3,23],[5,12],[10,14],[15,10],[23,12],[28,18],[28,25],[24,27],[9,27]],color);
    box(c,5,24,5,6,'#6c7158'); box(c,22,24,4,6,'#6c7158');
    poly(c,[[3,15],[3,5],[9,10],[14,6],[14,15]],color);
    box(c,2,14,12,9,color); box(c,1,19,6,4,color);
    box(c,4,15,3,2,'#f1d899'); box(c,4,15,1,2,'#332c24');
    box(c,2,21,3,2,'#343b2f'); box(c,16,14,5,4,'#ffffff25');
    if(creature.family==='Dragonkin') { poly(c,[[16,15],[23,2],[28,18]],color); box(c,18,15,6,2,'#657c72'); }
    if(creature.id==='rat') { box(c,8,10,5,5,'#b59a83'); box(c,27,22,5,2,'#b59a83'); }
  } else if (creature.family==='Ooze') {
    poly(c,[[2,27],[4,17],[9,12],[22,11],[28,19],[30,27]],color);
    box(c,8,15,5,2,'#c4d48e'); box(c,9,21,3,3,'#273b29'); box(c,20,21,3,3,'#273b29');
  } else {
    const spirit=['Spirit','Veilborn'].includes(creature.family);
    poly(c,[[8,14],[24,14],[28,29],[20,26],[16,30],[11,26],[4,29]],spirit?'#756786':'#5c6953');
    box(c,8,6,16,15,color); box(c,5,15,5,9,color); box(c,23,15,4,9,color);
    box(c,11,11,4,3,'#303a32'); box(c,19,11,3,3,'#303a32');
    box(c,12,12,2,1,'#e1b77a'); box(c,19,12,2,1,'#e1b77a');
    box(c,14,18,6,2,'#4c4a3e'); box(c,11,7,10,2,'#ffffff22');
    if(creature.family==='Guardian'||creature.family==='Veilborn') {
      poly(c,[[8,10],[3,2],[11,5]],color); poly(c,[[23,10],[29,2],[21,5]],color);
      box(c,10,22,12,2,'#bea469'); box(c,14,3,5,4,'#cbb77b');
    }
    if(creature.family==='Undead') { box(c,11,20,2,4,color); box(c,16,20,2,4,color); box(c,21,20,2,4,color); }
    if(creature.id==='wisp') { c.clearRect(0,0,32,32); poly(c,[[16,2],[25,14],[23,23],[16,29],[8,22],[7,14]],color); box(c,13,10,5,11,'#e0e8bb'); }
  }
  c.restore();
}

function entitySprite(c,x,y,e) {
  if (e.kind==='city') {
    box(c,x+2,y+26,29,5,'#2d402b80');
    box(c,x+5,y+11,23,18,'#9d9c7c'); box(c,x+8,y+13,17,14,'#b7b08c');
    box(c,x+2,y+6,7,23,'#8d9474'); box(c,x+24,y+6,7,23,'#8d9474');
    poly(c,[[x,y+8],[x+5,y],[x+11,y+8]],'#465e51'); poly(c,[[x+22,y+8],[x+27,y],[x+33,y+8]],'#465e51');
    box(c,x+13,y+20,7,10,'#384b36'); box(c,x+14,y+20,5,2,'#736d4b');
    box(c,x+5,y+12,2,5,'#354c3c'); box(c,x+26,y+12,2,5,'#354c3c');
    box(c,x+14,y+11,5,5,'#6e7353'); box(c,x+15,y+12,3,3,'#d0b978');
    box(c,x+28,y-4,1,6,'#a6a581'); box(c,x+29,y-4,5,3,'#c5aa6d');
  } else if(e.kind==='dungeon') {
    poly(c,[[x-3,y+29],[x+4,y+10],[x+15,y+2],[x+26,y+9],[x+35,y+29]],'#76806a');
    poly(c,[[x,y+28],[x+7,y+12],[x+15,y+7],[x+24,y+13],[x+30,y+28]],'#58694e');
    box(c,x+9,y+15,15,15,'#25372b'); box(c,x+12,y+11,9,17,'#25372b');
    box(c,x+7,y+24,2,5,'#c4a269'); box(c,x+25,y+24,2,5,'#c4a269');
  } else if(e.kind==='sanctum'||e.kind==='heart') {
    const glow=c.createRadialGradient(x+16,y+16,2,x+16,y+16,28);
    glow.addColorStop(0,'#e1d59550');glow.addColorStop(1,'#d6ce8b00');
    c.fillStyle=glow;c.fillRect(x-12,y-12,56,56);
    poly(c,[[x+16,y-3],[x+20,y+10],[x+30,y+16],[x+20,y+21],[x+16,y+34],[x+11,y+21],[x+1,y+16],[x+11,y+10]],'#c5bd87');
    poly(c,[[x+16,y+5],[x+20,y+16],[x+16,y+26],[x+12,y+16]],'#f1e4ab');
  } else if(e.kind==='chest') {
    box(c,x+5,y+15,23,13,'#6a5034'); box(c,x+5,y+12,23,8,'#a39058');
    box(c,x+5,y+19,23,2,'#d0b56d'); box(c,x+15,y+17,4,6,'#d3bf7b'); box(c,x+16,y+19,2,2,'#4d4a30');
    box(c,x+7,y+13,2,14,'#d0b56d'); box(c,x+24,y+13,2,14,'#d0b56d');
  } else if(e.kind==='shrine') {
    box(c,x+3,y+26,27,4,'#a9ad8b');box(c,x+6,y+22,21,4,'#8e9b7c');box(c,x+10,y+8,13,14,'#bdc0a1');
    box(c,x+8,y+5,17,4,'#d0ccab');box(c,x+14,y+11,5,8,'#8b9b7b');
    poly(c,[[x+16,y-2],[x+20,y+3],[x+16,y+8],[x+12,y+3]],'#e5d39a');
  } else if(e.kind==='well') {
    box(c,x+6,y+18,21,13,'#a7a184');box(c,x+9,y+19,15,5,'#355950');
    box(c,x+7,y+8,2,15,'#675d3f');box(c,x+25,y+8,2,15,'#675d3f');
    poly(c,[[x+3,y+10],[x+16,y+1],[x+31,y+10]],'#64744e');
  } else if(['monster','boss'].includes(e.kind)) {
    const creature=state.bestiary.find(c=>c.id===e.ref);
    if(creature) creatureSprite(c,x,y,creature);
  } else if(['elder','merchant','inn','sage'].includes(e.kind)) {
    const colors={elder:'#b0aa83',merchant:'#ad895c',inn:'#ac7f70',sage:'#8d9ba4'};
    box(c,x+8,y+27,17,3,'#31432b88');box(c,x+11,y+13,11,14,colors[e.kind]);box(c,x+9,y+19,15,9,colors[e.kind]);
    box(c,x+12,y+6,9,9,'#c7af84');box(c,x+11,y+4,12,5,e.kind==='elder'?'#d1c9a2':'#5f6e4a');
    box(c,x+18,y+9,2,2,'#46503a');box(c,x+14,y+16,2,9,'#d7c593');
    box(c,x+11,y+28,4,3,'#444a33');box(c,x+20,y+28,4,3,'#444a33');
    if(e.kind==='elder') { box(c,x+27,y+13,2,18,'#a79869');box(c,x+26,y+10,4,4,'#d0c28c'); }
  } else if(e.kind==='exit'||e.kind==='exitSanctum') {
    poly(c,[[x+12,y+9],[x+20,y+9],[x+20,y+19],[x+26,y+19],[x+16,y+29],[x+6,y+19],[x+12,y+19]],'#c4b68490');
  }
}

function drawMap() {
  if(!state) return;
  const m=state.map, cols=27, rows=19;
  const ox=Math.max(0,Math.min(m.width-cols,state.x-Math.floor(cols/2)));
  const oy=Math.max(0,Math.min(m.height-rows,state.y-Math.floor(rows/2)));
  mapOrigin={x:ox,y:oy};
  ctx.clearRect(0,0,864,608);
  const seen=new Set(state.explored);
  const dungeon=['dungeon','sanctum'].includes(m.kind);
  for(let y=0;y<rows;y++) for(let x=0;x<cols;x++) {
    const tx=x+ox,ty=y+oy,t=m.tiles[ty]?.[tx]||'#';
    tile(ctx,tx,ty,t,m,x*32,y*32);
    const known=seen.has(ty*m.width+tx);
    const dist=Math.hypot(tx-state.x,ty-state.y);
    if(!known) box(ctx,x*32,y*32,32,32,dungeon?'#101c18':'#14251ccc');
    else if(dungeon&&dist>6) box(ctx,x*32,y*32,32,32,'#101c18b3');
    else if(!dungeon&&dist>9&&m.kind==='world') box(ctx,x*32,y*32,32,32,'#172a1844');
  }
  for(const e of m.entities) {
    if(e.x<ox-1||e.y<oy-1||e.x>ox+cols||e.y>oy+rows) continue;
    if(dungeon&&Math.hypot(e.x-state.x,e.y-state.y)>6) continue;
    entitySprite(ctx,(e.x-ox)*32,(e.y-oy)*32,e);
  }
  const hx=(state.x-ox)*32,hy=(state.y-oy)*32;
  const ring='#d8cf9b99';
  for(const [x,y,dx,dy] of [[hx+1,hy+1,1,1],[hx+30,hy+1,-1,1],[hx+1,hy+30,1,-1],[hx+30,hy+30,-1,-1]]) {
    box(ctx,x+(dx<0?-5:0),y,6,1,ring);box(ctx,x,y+(dy<0?-5:0),1,6,ring);
  }
  heroSprite(ctx,hx,hy-3);
  for(const e of m.entities) {
    const worldPlace=m.kind==='world'&&['city','dungeon','sanctum'].includes(e.kind);
    const person=m.kind==='city'&&['elder','shrine','merchant','inn'].includes(e.kind)&&Math.abs(e.x-state.x)+Math.abs(e.y-state.y)<7;
    if(!worldPlace&&!person) continue;
    if(e.x<ox||e.y<oy||e.x>=ox+cols||e.y>=oy+rows) continue;
    const x=(e.x-ox)*32+16,y=(e.y-oy)*32-10;
    const label=person?(e.kind==='merchant'?'PROVISIONS':e.kind==='inn'?'INN':e.name):e.name;
    ctx.font=worldPlace?'12px Georgia':'9px Georgia';
    ctx.textAlign='center';ctx.textBaseline='middle';
    const width=ctx.measureText(label).width+14;
    box(ctx,x-width/2,y-8,width,17,'#18291ce8');
    box(ctx,x-width/2,y+9,width,1,e.kind==='city'?'#a6a16c80':'#63755488');
    ctx.fillStyle=e.kind==='city'?'#e1d7ad':'#c4c7a5';ctx.fillText(label,x,y+1);
  }
  const shade=ctx.createRadialGradient(hx+16,hy+16,100,432,304,580);
  shade.addColorStop(0,'#07130c00');shade.addColorStop(1,dungeon?'#07110c99':'#13221688');
  ctx.fillStyle=shade;ctx.fillRect(0,0,864,608);
}

function terrainColor(t,x,y) {
  if(t==='~')return'#294742';if(t==='^')return'#7c8769';if(t==='t')return'#354f36';if(t===':')return'#9b9b6a';
  if(t==='='||t==='+')return'#a39c6c';if(t==='*'||(x<27&&y>45))return'#91a48a';
  return'#536c44';
}
function drawMinimap() {
  const c=$('minimap').getContext('2d');
  c.clearRect(0,0,126,96);c.fillStyle='#182a22';c.fillRect(0,0,126,96);
  const sx=126/96,sy=96/76;
  for(let y=0;y<76;y++)for(let x=0;x<96;x++){c.fillStyle=terrainColor(state.worldMap[y][x],x,y);c.fillRect(x*sx,y*sy,Math.ceil(sx),Math.ceil(sy));}
  state.realms.forEach(r=>{box(c,r.x*sx-1,r.y*sy-1,3,3,r.attuned?'#efe3aa':'#b4ba8a');});
  let x=state.x,y=state.y;
  if(state.map.realm){const r=state.realms.find(r=>r.id===state.map.realm);x=state.map.kind==='city'?r.x:r.dungeonX;y=state.map.kind==='city'?r.y:r.dungeonY;}
  else if(state.map.kind==='sanctum'){x=47;y=30;}
  box(c,x*sx-2,y*sy-2,5,5,'#182c24');box(c,x*sx-1,y*sy-1,3,3,'#f4df9a');
  c.strokeStyle='#e2d59a88';c.lineWidth=1;c.strokeRect(x*sx-8,y*sy-6,16,12);
}
function drawAtlas() {
  const canvas=$('atlas-map');if(!canvas||!state)return;
  const c=canvas.getContext('2d'),s=8;
  for(let y=0;y<76;y++)for(let x=0;x<96;x++){c.fillStyle=terrainColor(state.worldMap[y][x],x,y);c.fillRect(x*s,y*s,s,s);}
  for(let y=0;y<76;y+=2)for(let x=0;x<96;x+=2)if(state.worldMap[y][x]==='t')box(c,x*s+2,y*s+2,3,3,'#24402e');
  c.textAlign='center';
  state.realms.forEach(r=>{
    const selected=selectedRealm===r.id;
    if(selected){c.strokeStyle='#e8d69c';c.lineWidth=1;c.beginPath();c.moveTo(r.x*s,r.y*s);c.lineTo(r.dungeonX*s,r.dungeonY*s);c.stroke();c.strokeRect(r.x*s-10,r.y*s-10,20,20);}
    box(c,r.x*s-4,r.y*s-4,9,9,'#263b29');box(c,r.x*s-2,r.y*s-2,5,5,r.attuned?'#eddfa4':'#c6c6a0');
    poly(c,[[r.dungeonX*s,r.dungeonY*s-4],[r.dungeonX*s+4,r.dungeonY*s],[r.dungeonX*s,r.dungeonY*s+4],[r.dungeonX*s-4,r.dungeonY*s]],r.seal?'#e1c282':'#a0ae8c');
    c.font=selected?'bold 13px Georgia':'12px Georgia';
    c.strokeStyle='#183022';c.lineWidth=4;c.strokeText(r.city,r.x*s,r.y*s-12);c.fillStyle=selected?'#fff0c0':'#d7d6b3';c.fillText(r.city,r.x*s,r.y*s-12);
    if(selected){c.font='11px Georgia';c.strokeText(r.dungeon,r.dungeonX*s,r.dungeonY*s+17);c.fillStyle='#f0d7a2';c.fillText(r.dungeon,r.dungeonX*s,r.dungeonY*s+17);}
  });
  c.font='18px Georgia';c.fillStyle='#e1d7a3';c.fillText('✧',47*s,30*s+5);
  c.font='10px Georgia';c.strokeStyle='#193325';c.lineWidth=4;c.strokeText('THE FIRST LIGHT',47*s,30*s-13);c.fillText('THE FIRST LIGHT',47*s,30*s-13);
  let x=state.x,y=state.y;
  if(state.map.realm){const r=state.realms.find(r=>r.id===state.map.realm);x=state.map.kind==='city'?r.x:r.dungeonX;y=state.map.kind==='city'?r.y:r.dungeonY;}
  if(state.map.kind==='sanctum'){x=47;y=30;}
  c.strokeStyle='#f0dfa0';c.lineWidth=1;c.beginPath();c.arc(x*s,y*s,8,0,Math.PI*2);c.stroke();box(c,x*s-2,y*s-2,5,5,'#ffecb3');
  c.font='italic 22px Georgia';c.fillStyle='#a5b79b70';c.fillText('The Luminous Sea',47*s,72*s);
}
function drawPortrait() {
  const c=$('portrait').getContext('2d');c.imageSmoothingEnabled=false;
  box(c,0,0,64,72,'#253b31');
  poly(c,[[0,72],[5,48],[17,34],[45,34],[59,51],[64,72]],'#3b626b');
  poly(c,[[16,40],[12,23],[18,10],[30,4],[44,10],[53,25],[47,43]],'#597f7f');
  poly(c,[[17,31],[20,17],[29,11],[39,13],[46,27],[44,43],[33,51],[23,44]],'#9aa994');
  poly(c,[[20,29],[25,23],[38,24],[43,31],[42,44],[33,51],[24,43]],'#c8ac83');
  box(c,22,30,20,4,'#344e49');box(c,22,34,4,8,'#a28867');box(c,37,35,3,2,'#3c4940');
  poly(c,[[15,42],[30,51],[45,42],[48,54],[34,62],[17,54]],'#668e8b');
  box(c,16,54,31,3,'#c3ab70');box(c,29,53,7,6,'#d5c28a');
  box(c,18,21,3,7,'#bbbf9d');box(c,11,47,5,23,'#7c9a8d');box(c,50,53,5,19,'#2e505a');
}

load();
const reducedMotion=window.matchMedia('(prefers-reduced-motion: reduce)').matches;
if(!reducedMotion)setInterval(()=>{if(state&&!document.hidden&&!modal.open){frame++;drawMap();}},450);
