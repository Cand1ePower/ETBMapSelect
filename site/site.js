import { createMap } from './map.js';

const english = {
  name: 'ETB Map Select',
  summary: 'Pick a level to see how to get there.\nOnly the host needs the tool to warp in game or open a Story lobby for 5–16 players.',
  game: 'Game build',
  download: 'Download for Windows',
  points: 'Warp points', direct: 'Warp', walk: 'Walk', expand: 'Expand',
  start: 'Run the tool',
  step1: 'Close the game before the first run. Open the tool. It moves to the system tray after five seconds.',
  host: 'Host a Story lobby',
  step2: 'Click Play, set the player limit and click Host Story. The lobby keeps your public or private setting.',
  select: 'Pick a level',
  step3: 'Press = in the lobby or a level. Pick a destination and confirm. For a dashed card, walk from the yellow starting point.',
  notes: 'Game version, saves and checksum',
  compatibility: 'For the Steam edition on 64-bit Windows. The tool uses Simplified Chinese on Chinese systems and English elsewhere. Only Steam builds newer than 27108562 trigger an update prompt.',
  save: 'The tool builds its level package from your installed game. Changing levels can affect your save. Try a new save in a private lobby first.',
  release: 'GitHub release',
  disclaimer: 'Unofficial fan-made tool.'
};

const elements = [...document.querySelectorAll('[data-i]')];
const chinese = Object.fromEntries(elements.map(el => [el.dataset.i,
  [...el.childNodes].map(n => n.nodeName === 'BR' ? '\n' : n.textContent).join('')]));
const toggle = document.getElementById('lang');
const requested = new URLSearchParams(location.search).get('lang');
let lang = /^zh/i.test(requested || navigator.language) ? 'zh' : 'en';
const map = createMap();
function render() {
  const zh = lang === 'zh';
  const text = zh ? chinese : english;
  document.documentElement.lang = zh ? 'zh-CN' : 'en';
  document.title = text.name + (zh ? '' : ' ') + 'v1.0.0 · Escape the Backrooms';
  for (const el of elements) el.textContent = text[el.dataset.i];
  toggle.querySelector('span').textContent = zh ? 'English' : '中文';
  map.language(lang);
}
toggle.addEventListener('click', () => {
  lang = lang === 'zh' ? 'en' : 'zh';
  const url = new URL(location.href);
  url.searchParams.set('lang', lang);
  history.replaceState(null, '', url);
  render();
});
render();
