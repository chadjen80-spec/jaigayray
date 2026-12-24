// Converts src.psv into the game's string table and inserts zero-width spaces between Thai words,
// because Thai is written without spaces and TextMeshPro has no Thai dictionary for line breaking.
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
const here = dirname(fileURLToPath(import.meta.url));
const seg = new Intl.Segmenter('th', { granularity: 'word' });
const thai = /[\u0E00-\u0E7F]/;
function breakThai(s) {
  if (!thai.test(s)) return s;
  const parts = [...seg.segment(s)].map(x => x.segment);
  let out = '';
  for (const p of parts) {
    // Never separate the repetition mark (U+0E46) or a combining sign from its word.
    if (out && thai.test(out.at(-1)) && thai.test(p[0]) && !/[\u0E46\u0E30-\u0E3A\u0E45\u0E47-\u0E4E]/.test(p[0])) out += '\u200B';
    out += p;
  }
  return out;
}
const seen = new Set(), out = [];
for (const [i, raw] of readFileSync(join(here, 'src.psv'), 'utf8').split(/\r?\n/).entries()) {
  if (!raw.trim() || raw.startsWith('#')) continue;
  const c = raw.split('|');
  if (c.length < 3 || c.length > 4) throw new Error(`line ${i + 1}: expected 3 or 4 columns: ${raw}`);
  if (seen.has(c[0])) throw new Error(`line ${i + 1}: duplicate key ${c[0]}`);
  seen.add(c[0]);
  // Names compared or typed as handles stay unbroken.
  const plain = /^(handle|alias|color)\./.test(c[0]);
  for (const k of [1, 3]) if (c[k] && !plain) c[k] = breakThai(c[k]);
  const ph = s => [...s.matchAll(/\{\d\}/g)].map(m => m[0]).sort().join();
  for (const k of [2, 3]) if (c[k] && ph(c[k]) !== ph(c[1])) throw new Error(`placeholder mismatch in ${c[0]}`);
  out.push(c.join('\t'));
}
writeFileSync(join(here, '../../Assets/_Mercurialz/Localization/strings.txt'), out.join('\n') + '\n');
console.log(`${out.length} strings written`);
