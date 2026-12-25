// Run with Node.js 22.7+ from the repository root: node tests/map.mjs
import assert from 'node:assert/strict';
import graph from '../site/route-data.js';
import { layout, connector, trace, nodes, levels, focusTop } from '../site/route-model.js';

assert.equal(levels.size, 49);
assert.equal(graph.levels.filter(level => level.direct).length, 32);
assert.equal(nodes.size, 57);
assert.equal(graph.edges.length, 60);
assert.equal(graph.edges.filter(e => e.zh && e.en).length, 5);
assert.equal(graph.chapters.length, 5);
assert.deepEqual(trace('8b').walk, ['manila', 'water', 'court', '8b']);
assert.deepEqual(trace('winter').walk, ['winter']);
assert.equal(trace('winter').landing, 'plus');
assert.equal(trace('final:back').landing, '3999:back');
assert.equal(trace('1:back').landing, '0');
assert.deepEqual(trace('1:back').walk, ['1']);
assert(!trace('1:back').path.includes('a'));
assert.equal(trace('c:back').landing, 'stairs:back');
assert.equal(trace('d:back').landing, 'kitty:back');
assert.deepEqual(trace('unknown').path, []);
assert.deepEqual(trace('b25').path.slice(-3), ['plus', 'winter', 'b25']);

const links = new Set(graph.edges.map(e => e.from + '/' + e.to));
for (const edge of ['party/37', 'b25/52', 'c:back/3999:back', 'd:back/3999:back'])
  assert(links.has(edge), 'Missing rejoin ' + edge);

for (const node of graph.nodes) {
  const route = trace(node.key);
  assert(levels.get(nodes.get(route.landing).id).direct, 'Invalid landing for ' + node.key);
  assert.equal(route.path.at(-1), node.key);
  if (node.parent) assert(links.has(node.parent + '/' + node.key));
  for (const k of route.walk) assert(!levels.get(nodes.get(k).id).direct);
}

for (const width of [264, 270, 303, 333, 360, 420, 499, 500, 521, 604, 742, 880, 1084, 1250]) {
  const grid = layout(width);
  for (const [key, rect] of grid.boxes) {
    assert(rect.x >= 0 && rect.x + rect.w <= width, key + ' outside map');
    assert(rect.y >= 0 && rect.y + rect.h <= grid.height);
    for (const [other, b] of grid.boxes) {
      if (other === key) continue;
      assert(rect.x + rect.w < b.x || b.x + b.w < rect.x || rect.y + rect.h < b.y || b.y + b.h < rect.y,
        key + ' overlaps ' + other);
    }
    for (const viewport of [310, 370, 400, 486, 700, 1050]) {
      const y = focusTop(grid, key, viewport, 0, true);
      assert(rect.y >= y && rect.y + rect.h <= y + viewport, key + ' is clipped');
      const start = grid.boxes.get(nodes.get(key).landing);
      if (rect.y + rect.h - start.y + 2 * grid.pitch/3 <= viewport)
        assert(start.y >= y, 'Clipped starting point for ' + key);
    }
  }
  for (const e of graph.edges) {
    const d = connector(e, grid);
    assert(!d.includes('NaN') && !d.includes('undefined'));
    assert(d.startsWith('M') && /[VH]/.test(d));
  }
}
console.log('All 57 cards, 60 edges, 14 widths and 6 viewport heights passed.');
