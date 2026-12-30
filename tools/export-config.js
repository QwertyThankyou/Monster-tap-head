const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const config = require('../src/config.js');
require('./check')();

const categories = new Set(['scroll', 'hex', 'crystal']);
const fields = new Map([
  ['addDamage', ['amount']], ['addHealing', ['amount']],
  ...['chain','multiplyPoison','lowerAttack','raiseAttack','lowerHealth','raiseHealth','woundedDamage','criticalHeal',
    'shieldDamage','shieldHeal','poisonDamage','poisonHeal','poison','cleanse','wither','bloom',
    'burn','dew','fullDamage','freshHeal','soloDamage','frontHeal','mark','moss','rearDamage','rearHeal','strongest','injured','mute','wake','blade','reserve','echo','freeze','restore','noHeal','thorns','strip','protect','army','frontEnemies','frontAllies','bomb','seed'].map(type => [type,['amount']]),
  ['purify',[]], ['removeShield',[]],
  ['incomingDamageMultiplier', ['multiplier', 'turns']],
  ['blockAttacks', ['attacks']], ['copyUnit', []],
  ['wholeLane', []], ['singleTarget', []], ['wholeField', []],
]);
const ids = new Set();
for (const size of [config.board.standard, config.board.tutorial]) {
  for (const n of [size.height, size.length]) {
    assert(Number.isSafeInteger(n) && n > 0, 'Недопустимый размер поля');
  }
}
assert(config.camp.healFraction > 0 && config.camp.healFraction <= 1, 'Неверная доля лечения');
for (const { id, category, effects } of config.artifacts) {
  assert(typeof id === 'string' && id.trim() && !ids.has(id), 'Пустой или повторный id: ' + id);
  ids.add(id);
  assert(categories.has(category), id + ' — неизвестная категория');
  assert(Array.isArray(effects) && effects.length===1, id + ' — нужен один эффект');
  for (const effect of effects) {
    assert(fields.has(effect.type), id + ' — неизвестный эффект ' + effect.type);
    for (const key of fields.get(effect.type)) {
      assert(Number.isSafeInteger(effect[key]) && effect[key] > 0, id + ' — проверь ' + key);
    }
  }
}

const pending = [];
function findPending(value, key) {
  if (value === null) pending.push(key);
  else if (typeof value === 'object') {
    for (const [field, child] of Object.entries(value)) findPending(child, key + '.' + field);
  }
}
findPending(config, 'config');
const json = JSON.stringify(config, null, 2) + '\n';
assert.deepStrictEqual(JSON.parse(json), config);
console.log('Экипировка:', config.equipment.length, 'Магия в каталоге:', config.artifacts.filter(a=>a.school!=='test').length);
if (pending.length) console.warn('Ожидают решения:\n' + pending.join('\n'));
if (process.argv.includes('--write')) {
  const file = path.resolve(__dirname, '../Assets/Resources/GameConfig.json');
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, json);
  console.log('Записано:', file);
}
