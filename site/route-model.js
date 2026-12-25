import graph from './route-data.js';

export const levels = new Map(graph.levels.map(level => [level.id, level]));
export const nodes = new Map(graph.nodes.map(node => [node.key, node]));

// Backtracking uses the selector's own parent and landing, not a shortest path
// through the merge arrows. "LEVEL 1" on a revisit still starts at LEVEL 0.
export function trace(key) {
  if (!nodes.has(key)) return { path: [], walk: [], landing: null };
  const node = nodes.get(key);
  const landing = node.landing;
  // A revisit with an external landing (LEVEL 1 after ENDING A) uses the
  // original entrance. Do not light up every preceding chapter as a walk.
  if (node.key !== node.id && landing === nodes.get(node.id).landing) {
    const original = trace(node.id);
    return { path: [...original.path, key], walk: original.walk, landing };
  }
  const chain = [];
  for (let n = nodes.get(key); n; n = nodes.get(n.parent)) {
    if (chain.includes(n.key)) throw new Error('Invalid route parent');
    chain.unshift(n.key);
  }
  const start = chain.indexOf(landing);
  if (start < 0) return { path: [key], walk: [key], landing };
  return { path: chain, walk: chain.slice(start + 1), landing };
}

// The same rows and exits work from a narrow phone to the expanded desktop map.
// Small screens move the chapter titles above the rows and reserve three lanes
// only for the parallel endings.
export function layout(width) {
  const narrow = width < 500;
  const pad = narrow ? 6 : 10;
  const pitch = narrow ? 62 : Math.min(70, Math.max(48, Math.round(width * .053)));
  const h = narrow ? 41 : pitch - Math.round(pitch * .265);
  const banner = narrow ? 38 : 0;
  const last = graph.chapters.length - 1;
  const usable = width - pad * 2;
  const main = Math.round(usable * .326);
  const gapL = Math.round(usable * .047);
  const gapR = Math.round(Math.max(74, usable * .115));
  const side = Math.floor((usable - main - gapL - gapR) / 2);
  const chapterAt = row => graph.chapters.reduce((active, c, i) => c.row <= row ? i : active, 0);
  function lanes(section) {
    if (!narrow) return [[pad, side], [pad + side + gapL, main], [width - pad - side, side]];
    if (section < last) {
      const left = Math.floor(usable * .46);
      const right = Math.floor(usable * .44);
      return [null, [pad, left], [width - pad - right, right]];
    }
    const gap = Math.max(13, Math.round(usable * .047));
    const edge = Math.floor((usable - 2 * gap) * .314);
    return [[pad, edge], [pad + edge + gap, usable - 2 * (gap + edge)], [width - pad - edge, edge]];
  }
  const chapters = graph.chapters.map((chapter, i) => {
    const [left, spine, right] = lanes(i);
    return { ...chapter, top: chapter.row * pitch + i * banner,
      height: ((graph.chapters[i + 1]?.row ?? graph.rows) - chapter.row) * pitch + banner,
      left, right, spine };
  });
  const boxes = new Map();
  for (const n of graph.nodes) {
    const section = chapterAt(n.row);
    const [x, w] = lanes(section)[n.col];
    const y = n.row * pitch + banner * (section + 1) + Math.floor((pitch - h) / 2);
    boxes.set(n.key, { x, y, w, h, cx: x + w / 2, cy: y + h / 2, section });
  }
  return { width, height: graph.rows * pitch + chapters.length * banner, pitch, h, narrow, chapters, boxes };
}

// Keep the whole walk on screen when following a shared link. On a revisit
// the landing can be several chapters away; keep the requested card in view.
export function focusTop(grid, key, viewport, scroll, center) {
  const box = grid.boxes.get(key);
  const landing = grid.boxes.get(nodes.get(key).landing);
  const padding = grid.pitch / 3;
  const end = box.y + box.h;
  const top = end - landing.y + 2 * padding <= viewport ? landing.y : box.y;
  if (center) return Math.max(0, Math.min((top + end - viewport) / 2, grid.height - viewport));
  if (top < scroll + padding) return Math.max(0, top - padding);
  if (end > scroll + viewport - padding) return Math.min(end - viewport + padding, grid.height - viewport);
  return scroll;
}

export function connector(edge, grid) {
  const { from, to } = edge;
  const a = grid.boxes.get(from);
  const b = grid.boxes.get(to);
  if (nodes.get(from).col === nodes.get(to).col) {
    const bend = a.cx === b.cx ? '' : 'V' + (a.y + a.h + 9) + 'H' + b.cx;
    return 'M' + a.cx + ' ' + (a.y + a.h) + bend + 'V' + (b.y - 1);
  }
  const left = b.x < a.x;
  const end = left ? b.x + b.w + 1 : b.x - 1;
  // The end branches join the main route below the cards, as in the game.
  if (to === '3999:back' || (from === 'party' && to === '37'))
    return 'M' + a.cx + ' ' + (a.y + a.h) + 'V' + b.cy + 'H' + end;
  const start = left ? a.x : a.x + a.w;
  const turn = a.cy === b.cy ? '' : 'H' + (start + end) / 2 + 'V' + b.cy;
  return 'M' + start + ' ' + a.cy + turn + 'H' + end;
}
