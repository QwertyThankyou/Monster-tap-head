const c = require('../src/config');
const pick = (items, random) => items[Math.floor(random() * items.length)];
const list = new Intl.ListFormat('ru');

function rarityFor(weights, roll) {
  let total = 0;
  for (const [i, weight] of weights.entries()) {
    total += weight;
    if (roll < total) return c.rarities[i];
  }
  throw Error('Проверь сумму шансов и бросок');
}

function generate(rarity, random = Math.random, base = pick(c.bases, random)) {
  const stat = pick(base.stats, random);
  const pool = [...c.modifiers];
  const effects = [];
  const level = c.rarities.indexOf(rarity) - 1;
  while (effects.length < rarity.count) {
    const chosen = pick(pool, random);
    pool.splice(pool.indexOf(chosen), 1);
    effects.push({ id: chosen.id, name: chosen.name, percent: chosen.percent[level] });
  }
  const skill = rarity.special ? pick(c.skills, random) : undefined;
  let name = rarity[base.gender] + ' ' + base.name;
  if (effects.length) name += ' ' + list.format(effects.map(e => e.name));
  if (skill) name += ' «' + skill.name + '»';
  return { name, base: base.id, rarity: rarity.id, stat, amount: rarity[stat], effects, skill: skill?.id };
}

function encounter(room, tier, previousId, random = Math.random, second=false) {
  const pool = c.generals.filter(g => g.room === room && g.tier === tier && !!g.second===second);
  if (!pool.length) throw Error('Нет генерала для выбранной встречи');
  const fresh = pool.filter(g => g.id !== previousId);
  return pick(fresh.length ? fresh : pool, random);
}

function poisonTick(stacks) {
  return { damage: stacks * c.poison.damagePerStack, remaining: Math[c.poison.rounding](stacks * c.poison.remainingFraction) };
}

module.exports = { generate, rarityFor, encounter, poisonTick };
if (require.main === module) {
  for (const room of c.encounters.map(e=>e.room)) {
    const tier = c.generals.find(g => g.room === room).tier;
    console.log(room, encounter(room, tier).name);
  }
  for (const [room, weights] of Object.entries(c.dungeon1)) {
    if (room.startsWith('elite')) console.log(room, Array.from({length:weights.reduce((sum,n)=>sum+n,0)},(_,i)=>generate(rarityFor(weights,i))));
    else console.log(room, generate(rarityFor(weights, Math.random() * 100)));
  }
}
