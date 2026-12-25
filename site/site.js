import { createMap } from './map.js';

const english = {
  name: 'ETB Map Select',
  limit: 'Player limit preview',
  unit: 'players',
  download: 'Download for Windows',
  points: 'Warp points', direct: 'Warp', walk: 'Walk', expand: 'Expand'
};
const elements = [...document.querySelectorAll('[data-i]')];
const chinese = Object.fromEntries(elements.map(el => [el.dataset.i, el.textContent]));
const toggle = document.getElementById('lang');
const requested = new URLSearchParams(location.search).get('lang');
let lang = /^zh/i.test(requested || navigator.language) ? 'zh' : 'en';

const slider = document.getElementById('capacity');
const output = document.getElementById('player-count');
const fewer = document.getElementById('fewer');
const more = document.getElementById('more');
const min = Number(slider.min);
const max = Number(slider.max);
const marks = document.querySelector('.marks');
for (let n = min; n <= max; n++) {
  const tick = document.createElement('span');
  if (n === min || n === max) tick.textContent = n;
  marks.append(tick);
}

// The shared link stores a preview. The game and the EXE download are untouched.
function renderCount() {
  const n = slider.valueAsNumber;
  output.textContent = n;
  slider.parentElement.style.setProperty('--pos', 100 * (n - min) / (max - min) + '%');
  slider.setAttribute('aria-valuetext', n + (lang === 'zh' ? ' 人' : ' players'));
  fewer.disabled = n === min;
  more.disabled = n === max;
}
function readCount() {
  const n = Number(new URLSearchParams(location.search).get('players'));
  slider.value = Number.isInteger(n) && n >= min && n <= max ? n : slider.defaultValue;
  renderCount();
}
function setCount(n) {
  slider.value = n;
  renderCount();
  const url = new URL(location.href);
  url.searchParams.set('players', slider.value);
  history.replaceState(null, '', url);
}
slider.addEventListener('input', () => setCount(slider.value));
fewer.addEventListener('click', () => setCount(slider.valueAsNumber - 1));
more.addEventListener('click', () => setCount(slider.valueAsNumber + 1));
window.addEventListener('popstate', readCount);

const map = createMap();
function render() {
  const zh = lang === 'zh';
  const text = zh ? chinese : english;
  document.documentElement.lang = zh ? 'zh-CN' : 'en';
  document.title = text.name + (zh ? '' : ' ') + 'v1.0.0 · Escape the Backrooms';
  for (const el of elements) el.textContent = text[el.dataset.i];
  document.querySelector('.brand').setAttribute('aria-label', text.name);
  toggle.querySelector('span').textContent = zh ? 'English' : '中文';
  fewer.setAttribute('aria-label', zh ? '减少一人' : 'One fewer player');
  more.setAttribute('aria-label', zh ? '增加一人' : 'One more player');
  renderCount();
  map.language(lang);
}
toggle.addEventListener('click', () => {
  lang = lang === 'zh' ? 'en' : 'zh';
  const url = new URL(location.href);
  url.searchParams.set('lang', lang);
  history.replaceState(null, '', url);
  render();
});
readCount();
render();
