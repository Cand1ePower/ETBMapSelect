import { createMap } from './map.js?v=5';

const english = {
  name: 'ETB Map Select',
  brand: 'Escape the Backrooms',
  brandEnd: ' · Player Limit & Level Selector',
  host: 'Set the player limit to 5–16.',
  beforeKey: 'Press ',
  afterKey: ' in game to pick a level and warp.',
  onlyHost: 'Only the host needs the tool.',
  download: 'Download for Windows',
  policy: 'Code signing policy',
  points: 'Warp points'
};
const elements = [...document.querySelectorAll('[data-i]')];
const chinese = Object.fromEntries(elements.map(el => [el.dataset.i, el.textContent]));
const toggle = document.getElementById('lang');
const requested = new URLSearchParams(location.search).get('lang');
let lang = /^zh/i.test(requested || navigator.language) ? 'zh' : 'en';

const map = createMap();
function render() {
  const zh = lang === 'zh';
  const text = zh ? chinese : english;
  document.documentElement.lang = zh ? 'zh-CN' : 'en';
  document.title = text.name + (zh ? '' : ' ') + document.querySelector('.download small').textContent + ' · Escape the Backrooms';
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
