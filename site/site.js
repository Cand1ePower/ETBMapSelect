'use strict';
const byId = id => document.getElementById(id);
const english = {
  name: 'ETB Map Select',
  summary: 'Host a Story lobby for 5–16 players. Press = in game to pick your next level on the map.',
  game: 'Game build',
  download: 'Download for Windows',
  map: 'Start', walk: 'Walking route', small: 'Endings',
  start: 'Launch the tool',
  step1: 'Close the game before the first run. Double-click the tool. Its icon stays in the system tray after the welcome window closes.',
  host: 'Set the player limit',
  step2: 'Click Play, choose the player limit, then click Host Story. The game keeps your public or private setting.',
  select: 'Choose a level',
  step3: 'Solid borders mark warp points. For a dashed level, warp to the yellow starting point and walk along the highlighted route.',
  notes: 'Compatibility, saves and file verification',
  compatibility: 'For the Steam edition on 64-bit Windows. The tool uses Simplified Chinese on Chinese Windows displays and English elsewhere. An update prompt appears only for installed Steam builds newer than 27108562.',
  save: 'The tool adjusts the local lobby limit and builds the level package from your installed game. Travel can change save progress. Try a private test save first and check with your group before travelling.',
  release: 'GitHub release',
  disclaimer: 'Unofficial community tool. Not affiliated with the game developer.'
};
const translated = [...document.querySelectorAll('[data-i]')];
const chinese = Object.fromEntries(translated.map(el => [el.dataset.i, el.textContent]));
const views = [...document.querySelectorAll('[data-view]')];
const captions = {
  zh: {map:'LEVEL 0 与 LEVEL 922 分支',walk:'选择 LEVEL 8 · II，实际落点为 LEVEL 8',small:'通向不同结局的路线'},
  en: {map:'LEVEL 0 and the branch to LEVEL 922',walk:'LEVEL 8 is highlighted as the warp point for LEVEL 8 · II',small:'Branching paths to multiple endings'}
};
const requested = new URLSearchParams(location.search).get('lang');
let lang = /^zh/i.test(requested || navigator.language) ? 'zh' : 'en';
let view = 'walk';
function switchView(next) {
  view = next;
  for (const b of views) b.setAttribute('aria-pressed', String(view === b.dataset.view));
  byId('screen').alt = captions[lang][view];
  byId('screen').src = lang + '-' + view + '.png';
}
function render() {
  const zh = lang === 'zh';
  const text = zh ? chinese : english;
  document.documentElement.lang = zh ? 'zh-CN' : 'en';
  document.title = text.name + (zh ? '' : ' ') + 'v1.0.0 · Escape the Backrooms';
  for (const el of translated) el.textContent = text[el.dataset.i];
  byId('lang').querySelector('span').textContent = zh ? 'English' : '中文';
  byId('enlarge').setAttribute('aria-label', zh ? '放大路线图' : 'Enlarge route map');
  byId('close').setAttribute('aria-label', zh ? '关闭' : 'Close');
  switchView(view);
}
byId('lang').addEventListener('click', () => {
  lang = lang === 'zh' ? 'en' : 'zh';
  const url = new URL(location.href);
  url.searchParams.set('lang', lang);
  history.replaceState(null, '', url);
  render();
});
views.forEach(b => b.addEventListener('click', () => switchView(b.dataset.view)));
const zoom = byId('zoom');
byId('enlarge').addEventListener('click', () => {
  byId('large').src = byId('screen').src;
  byId('large').alt = byId('screen').alt;
  zoom.showModal();
});
byId('close').addEventListener('click', () => zoom.close());
zoom.addEventListener('click', e => { if (e.target === zoom) zoom.close(); });
render();
