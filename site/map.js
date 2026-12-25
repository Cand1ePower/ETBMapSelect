import graph from './route-data.js';
import { levels, nodes, trace, layout, connector, focusTop } from './route-model.js';

const get = id => document.getElementById(id);
const svg = 'http://www.w3.org/2000/svg';
const words = {
  zh: { map: '层级路线图', expand: '放大', close: '收起', start: '落点', revisit: '回访', jump: '定位到',
    reset: '取消选择', direct: '可传送', walk: '需步行', chapters: '章节', directory: '传送点' },
  en: { map: 'Level map', expand: 'Expand', close: 'Close', start: 'Start', revisit: 'Revisit', jump: 'Locate',
    reset: 'Clear selection', direct: 'Warp', walk: 'Walk', chapters: 'Chapters', directory: 'Warp points' }
};

function el(tag, name, parent, content) {
  const item = document.createElement(tag);
  item.className = name;
  if (content) item.textContent = content;
  if (tag === 'button') item.type = 'button';
  parent.append(item);
  return item;
}

function place(element, x, y, width, height) {
  element.style.left = x + 'px';
  element.style.top = y + 'px';
  if (width !== undefined) element.style.width = width + 'px';
  if (height !== undefined) element.style.height = height + 'px';
}

function card(container, level, key, directory) {
  const button = el('button', 'level', container);
  button.classList.toggle('indirect', !level.direct);
  if (directory) button.dataset.warp = key;
  else button.dataset.node = key;
  const art = el('span', 'art', button);
  art.style.backgroundPositionY = 100 * level.art / (levels.size - 1) + '%';
  const flag = el('span', 'flag', button);
  flag.setAttribute('aria-hidden', 'true');
  if (key === '1:back' || key === '6:back') el('span', 'revisit', button);
  el('span', 'level-title', button, level.title);
  button.setAttribute('aria-pressed', 'false');
  return button;
}

export function createMap() {
  const atlas = get('atlas'), home = get('map-home'), modal = get('zoom');
  const pane = get('route-scroll'), list = get('warp-list'), picker = get('warp-select');
  const sheet = get('route-sheet'), roads = get('roads'), expand = get('expand');
  const cards = new Map(), warps = new Map();
  let lang = 'zh', t = words.zh, selected = null, grid, activeChapter = -1, oldHeight = 0;
  function revealMap() {
    if (!modal.open && atlas.offsetHeight < window.innerHeight)
      atlas.scrollIntoView({block:'nearest'});
  }
  const chapters = graph.chapters.map((chapter, i) => {
    const scene = el('div', 'scene', get('scenes'));
    scene.style.setProperty('--scene-y', (i * 100 / (graph.chapters.length-1)) + '%');
    const stripe = el('div', 'spine', scene);
    const head = el('div', 'chapter-label', scene);
    el('b', '', head, String(i + 1).padStart(2, '0'));
    el('span', '', head, chapter.title);
    const button = el('button', '', get('chapters'));
    button.setAttribute('aria-label', chapter.title);
    if (chapter.title.startsWith('LEVEL ')) el('span', 'prefix', button, 'LEVEL ');
    button.append(chapter.title.replace('LEVEL ', ''));
    button.addEventListener('click', () => {
      pane.scrollTop = grid.chapters[i].top;
      markChapter();
      revealMap();
    });
    return { scene, stripe, head, button };
  });

  for (const level of graph.levels) {
    if (!level.direct) continue;
    const button = card(list, level, level.id, true);
    button.addEventListener('click', () => choose(level.id, true));
    warps.set(level.id, button);
    picker.add(new Option(level.title, level.id));
  }
  picker.addEventListener('change', () => {
    if (picker.value) choose(picker.value, true);
    picker.value = '';
  });
  const lines = graph.edges.map(edge => {
    const line = document.createElementNS(svg, 'path');
    line.classList.add('road');
    line.dataset.from = edge.from;
    line.dataset.to = edge.to;
    roads.append(line);
    const label = edge.zh ? el('span', 'condition', get('hints')) : null;
    return { edge, line, label };
  });
  for (const node of graph.nodes) {
    const button = card(get('nodes'), levels.get(node.id), node.key, false);
    button.addEventListener('click', () => choose(node.key));
    cards.set(node.key, button);
  }

  function markChapter() {
    if (!grid) return;
    const bottom = pane.scrollTop + pane.clientHeight >= pane.scrollHeight - 2;
    const watch = pane.scrollTop + Math.min(pane.clientHeight / 3, 125);
    const current = bottom ? chapters.length - 1 :
      grid.chapters.reduce((index, chapter, i) => chapter.top <= watch ? i : index, 0);
    if (current === activeChapter) return;
    activeChapter = current;
    chapters.forEach(({button}, i) => button.setAttribute('aria-current', i === current ? 'location' : 'false'));
  }
  pane.addEventListener('scroll', markChapter, { passive: true });

  // Keep one native scrolling surface. CSS, cards, illustrations and paths share
  // its coordinate system; the scroll handler only marks the active chapter.
  function resize(anchor) {
    const width = pane.clientWidth;
    if (width < 1) return;
    const top = anchor ?? position();
    const old = grid;
    const prior = old?.boxes.get(selected);
    const follow = prior && prior.cy >= pane.scrollTop && prior.cy <= pane.scrollTop + oldHeight;
    if (!old || old.width !== width) {
      grid = layout(width);
      sheet.style.height = grid.height + 'px';
      sheet.style.setProperty('--pitch', grid.pitch + 'px');
      sheet.classList.toggle('narrow', grid.narrow);
      roads.setAttribute('viewBox', '0 0 ' + grid.width + ' ' + grid.height);
      chapters.forEach(({ scene, stripe, head }, i) => {
        const chapter = grid.chapters[i];
        place(scene, 0, chapter.top, width, chapter.height);
        scene.style.setProperty('--art-height', Math.round(Math.min(width * .72, chapter.height / (grid.narrow ? 2 : 1))) + 'px');
        place(stripe, chapter.spine[0]-5, 0, chapter.spine[1]+10, chapter.height);
        // The branch to ENDING D crosses this chapter boundary. Put the
        // chapter title between the two arrows, away from either shaft.
        if (grid.narrow && chapter.title === 'LEVEL 7') place(head, width*.32, 0, width*.36, 38);
        else if (grid.narrow) place(head, width*.54, 0, width*.44, 38);
        else place(head, chapter.left[0], 0, chapter.left[1], grid.pitch);
      });
      for (const [key, button] of cards) {
        const b = grid.boxes.get(key);
        place(button, b.x, b.y, b.w, b.h);
        const length = levels.get(nodes.get(key).id).title.length;
        button.classList.toggle('tight', b.w < 128 || (length > 13 && b.w < 185));
        button.classList.toggle('tiny', b.w < 110);
      }
      for (const { edge, line, label } of lines) {
        line.setAttribute('d', connector(edge, grid));
        if (!label) continue;
        const a = grid.boxes.get(edge.from), b = grid.boxes.get(edge.to);
        if (grid.narrow) place(label, b.cx, b.y - 10);
        else place(label, (a.x + a.w + b.x) / 2 - 4, b.cy);
      }
    }
    if (old && (old.width !== width || anchor !== undefined)) {
      const section = grid.chapters[top.index];
      pane.scrollTop = section.top + section.height * top.fraction;
    }
    if (follow && anchor === undefined) showNode(selected, false);
    oldHeight = pane.clientHeight;
    if (selected) syncDirectory(nodes.get(nodes.get(selected).landing).id);
    markChapter();
  }

  function position() {
    if (!grid) return { index: 0, fraction: 0 };
    const index = grid.chapters.reduce((n, c, i) => c.top <= pane.scrollTop ? i : n, 0);
    const cur = grid.chapters[index];
    return { index, fraction: (pane.scrollTop - cur.top) / cur.height };
  }

  function showNode(key, center) {
    pane.scrollTop = focusTop(grid, key, pane.clientHeight, pane.scrollTop, center);
    markChapter();
  }

  function syncDirectory(key) {
    for (const [id, button] of warps) button.setAttribute('aria-pressed', String(id === key));
    const button = warps.get(key);
    if (!button || !list.clientHeight) return;
    const y = button.offsetTop;
    if (y < list.scrollTop || y + button.offsetHeight > list.scrollTop + list.clientHeight)
      list.scrollTop = y - (list.clientHeight - button.offsetHeight) / 2;
  }

  function paint() {
    const { path, walk, landing } = trace(selected);
    const ancestors = new Set(path), onFoot = new Set(walk);
    if (landing) ancestors.add(landing);
    for (const [key, button] of cards) {
      button.setAttribute('aria-pressed', String(key === selected));
      button.classList.toggle('on-path', ancestors.has(key));
      button.classList.toggle('stepping', onFoot.has(key));
      button.classList.toggle('landing', key === landing);
    }
    for (const { edge, line, label } of lines) {
      const active = ancestors.has(edge.from) && ancestors.has(edge.to) && nodes.get(edge.to).parent === edge.from;
      line.classList.toggle('active', active);
      line.classList.toggle('stepping', active && onFoot.has(edge.to));
      if (label) label.classList.toggle('active', active);
    }
    const destination = nodes.get(landing)?.id;
    syncDirectory(destination);
    get('legend').hidden = !!landing;
    get('selection').hidden = !landing;
    if (landing) {
      const title = levels.get(destination).title;
      get('locate').textContent = t.start + '  ' + title;
      get('locate').setAttribute('aria-label', t.jump + ' ' + title);
      get('announcement').textContent = [landing, ...walk].map(k => levels.get(nodes.get(k).id).title).join(' → ');
    } else get('announcement').textContent = '';
  }

  function choose(key, center = false, updateHash = true) {
    selected = nodes.has(key) ? key : null;
    paint();
    if (selected) {
      showNode(selected, center);
      revealMap();
    }
    if (updateHash) {
      const url = new URL(location.href);
      url.hash = selected ? 'level=' + encodeURIComponent(selected) : '';
      history.replaceState(null, '', url);
    }
  }
  get('locate').addEventListener('click', () => {
    if (selected) showNode(nodes.get(selected).landing, true);
  });
  get('reset').addEventListener('click', () => {
    choose(null);
    pane.focus({preventScroll:true});
  });

  function updateExpand() {
    expand.querySelector('span').textContent = modal.open ? t.close : t.expand;
    expand.setAttribute('aria-label', modal.open ? t.close : t.expand);
    expand.setAttribute('aria-expanded', String(modal.open));
  }

  function moveMap(open) {
    const anchor = position(), listTop = list.scrollTop;
    const selectedBox = grid.boxes.get(selected);
    const inView = selectedBox && selectedBox.cy > pane.scrollTop && selectedBox.cy < pane.scrollTop + pane.clientHeight;
    if (open) {
      home.style.height = home.offsetHeight + 'px';
      modal.append(atlas);
      modal.showModal();
    } else {
      // A closed dialog reports zero scroll offsets. Measure the route and
      // the directory above before hiding it, including on Escape.
      modal.close();
      home.append(atlas);
      home.style.height = '';
    }
    updateExpand();
    resize(anchor);
    list.scrollTop = listTop;
    syncDirectory(nodes.get(nodes.get(selected)?.landing)?.id);
    if (inView) showNode(selected, false);
    expand.focus({preventScroll:true});
  }
  expand.addEventListener('click', () => moveMap(!modal.open));
  modal.addEventListener('cancel', e => {
    e.preventDefault();
    moveMap(false);
  });
  modal.addEventListener('click', e => { if (e.target === modal) moveMap(false); });
  new ResizeObserver(() => resize()).observe(pane);

  function language(locale) {
    lang = locale;
    t = words[lang];
    for (const el of [atlas, modal, pane]) el.setAttribute('aria-label', t.map);
    for (const el of [list, picker]) el.setAttribute('aria-label', t.directory);
    get('chapters').setAttribute('aria-label', t.chapters);
    get('reset').setAttribute('aria-label', t.reset);
    for (const { edge, label } of lines) if (label) label.textContent = edge[lang];
    for (const [key, button] of cards) {
      button.querySelector('.flag').textContent = t.start;
      const back = button.querySelector('.revisit');
      if (back) back.textContent = t.revisit;
      const n = nodes.get(key), level = levels.get(n.id);
      const warp = levels.get(nodes.get(n.landing).id);
      const hint = lines.find(({edge}) => edge.to === key)?.edge[lang];
      button.setAttribute('aria-label', [back?.textContent, level.title, hint,
        level.direct ? t.direct : t.walk + ' · ' + t.start + ' ' + warp.title].filter(Boolean).join(' · '));
    }
    updateExpand();
    paint();
  }

  function restore() {
    const key = new URLSearchParams(location.hash.slice(1)).get('level')?.toLowerCase();
    choose(key, true, false);
    if (nodes.has(key)) atlas.scrollIntoView({block:'center'});
  }
  resize();
  restore();
  window.addEventListener('hashchange', restore);
  return { language };
}
