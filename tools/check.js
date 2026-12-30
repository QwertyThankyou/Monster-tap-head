const assert = require('node:assert/strict');
const c = require('../src/config');
const { generate, rarityFor, encounter, poisonTick } = require('./preview');

function validateEvents(events) {
  assert.deepEqual(events.map(e => e.id), [
    'bell','mill','garden','binder','pharmacy','scrolls','graft','glass','nest','clock','tailor','market','springwell','observatory','roots',
  ]);
  const sacrifices = new Set(['','commonNecklace','commonWeapon','uncommonWeapon','commonScroll',
    'uncommonArmor','commonArmor','rareGear','rareMagic']);
  const prizes = new Set(['','rareNecklace','epicNecklace','rareSameWeapon','epicArmor','uncommonArmor',
    'rareScroll','epicScroll','rareArmor','crystal','rareCrystal','commonScroll','uncommonRanged',
    'rareBow','rareMagic','epicMagic','epicWeapon','rareWeapon']);
  const int = n => Number.isInteger(n) && n >= -2147483648 && n <= 2147483647;
  for (const { id, title, story, answers } of events) {
    assert(typeof title === 'string' && title.trim(), id);
    assert(typeof story === 'string' && /^[^.!?]+[.!?]\s+[^.!?]+[.!?]$/u.test(story), id);
    assert(Array.isArray(answers) && answers.length === 2, id);
    for (const a of answers) {
      assert([a.dust, a.hp, a.count].every(n => int(n) && n >= 0), id);
      assert(sacrifices.has(a.sacrifice) && (a.count > 0) === Boolean(a.sacrifice), id);
      assert(int(a.chance) && a.chance > 0 && a.chance <= 100, id);
      for (const result of [a.success, a.failure]) {
        assert(result && [result.dust, result.hp, result.refresh].every(int), id);
        assert(result.refresh >= -1 && typeof result.expand === 'boolean' && prizes.has(result.prize), id);
      }
    }
  }
}

function validate() {
  const positive = n => Number.isSafeInteger(n) && n > 0;
  validateEvents(c.events);
  assert(positive(c.shop.freeRefresh) && c.dungeon1.normal[3]===1);
  for(const rarity of c.rarities)
    assert.equal(c.artifacts.filter(a=>a.grade===rarity.id && a.effects.some(e=>e.type==='addDamage')).length,1,rarity.id);
  assert(positive(c.power.secondBoss) && positive(c.power.secondGear) && positive(c.combat.supportDivisor));
  assert.equal(new Set(c.prison.inmates).size,3);
  assert(positive(c.prison.backlash) && c.prison.inmates.every(id=>c.enemyCards.some(e=>e.id===id && e.fixedStats)));
  assert(c.run.secondRoute.every(s=>s.rooms.length===1));
  assert(c.secondChest.options.every(o=>o.grade==='legendary' && o.chance===100));
  assert.equal(c.prestige.length, 3);
  for (const [i, p] of c.prestige.entries()) {
    assert(p.name && [p.health,p.damage,p.xp].every(positive) && [0,1].includes(p.firstShield));
    if (i === 0) assert.deepEqual([p.health,p.damage,p.xp,p.firstShield], [100,100,100,0]);
    else assert(p.health > c.prestige[i-1].health &&
      p.xp > c.prestige[i-1].xp && p.damage >= c.prestige[i-1].damage);
  }
  assert(c.turn.actions === 2 && c.turn.playerStarts, 'Для первого прототипа доступен только план Б');
  assert(c.board.creaturesPerCell === 1 && c.spell.crystalSlots === 1, 'Поддерживается одна фигура на клетку и один кристалл на заклинание');
  assert(c.generalRules.attacks === false && c.generalRules.hasLane === false);
  assert(c.poison.rounding === 'floor' && c.poison.remainingFraction >= 0 && c.poison.remainingFraction < 1);
  assert(c.combat.actionSeconds > 0 && c.combat.swordArc > 0);
  assert([c.run.health, c.run.creatures, c.run.spells, c.run.rewardCount, c.inventory.size, c.inventory.upgraded, c.shop.refresh, ...c.shop.prices,
    c.power.start, c.power.finish, c.foundations.xpPerBattle, c.foundations.soulInterval,
    c.foundations.soulPower, c.foundations.soulGain, ...Object.values(c.dust)].every(positive), 'Неверные стартовые параметры');
  assert(c.foundations.bodyThresholds.every((n,i,a) => positive(n) && (!i || a[i-1]<n)));
  assert(c.schools.length === 2 && c.schools[0].id === 'keeper' && c.schools[1].id === 'druid');
  for (const school of c.schools) {
    assert(school.name && school.body && school.soul && positive(school.health) && positive(school.healthGain));
    assert([school.attack, school.attackGain].every(n => Number.isInteger(n) && n >= 0));
    const scroll = c.artifacts.find(a => a.id === school.scroll);
    assert(scroll && scroll.category === 'scroll' &&
      scroll.effects[0].type === (school.healing ? 'addHealing' : 'addDamage'));
    assert(school.spellKit.length===c.run.spells && new Set(school.spellKit).size===c.run.spells);
    assert(school.spellKit.every(id=>c.artifacts.some(a=>a.id===id && (!a.school || a.school===school.id))));
    assert(school.weapons.length === c.run.creatures && new Set(school.weapons).size===c.run.creatures &&
      school.weapons.every(id => c.run.starter.includes(id) && c.bases.some(b => b.id===id && b.category==='weapon')));
    assert(school.attack || school.weapons.some(id => c.bases.find(b => b.id===id).stats.every(stat=>stat==='damage')));
  }
  const trial = c.bastion;
  assert(c.inventory.upgraded > c.inventory.size && trial.grade === 'rare');
  for (const id of ['sword','armor','crystal_target','R01','R07','R09']) {
    assert(c.shapes.some(s => s.id === id), 'Нет миниатюры для обучения ' + id);
  }
  assert(c.rarities.findIndex(r => r.id === trial.grade) > 0 && positive(trial.targetHealth));
  assert(c.board.standard.length >= 2 && c.run.creatures > 0, 'Для тренировки нужны защитник и лучница');
  assert.equal(c.equipment.length,75);
  for(const list of [c.artifacts,c.equipment]) {
    const paths=new Set(list.map(a=>a.path).filter(Boolean));
    assert.equal(paths.size,5);
    for(const path of paths) assert.equal(list.filter(a=>a.path===path).length,3);
  }
  assert.equal(c.presets.length, 10);
  for (const id of [...c.demoSpell.shared,c.demoSpell.keeper,c.demoSpell.druid]) {
    assert(c.artifacts.some(a=>a.category==='hex' && a.id===id),id);
  }
  for (const piece of c.equipment) {
    assert(c.bases.some(b => b.id === piece.basis && b.stats.includes(piece.stat)));
    assert(c.rarities.some(r => r.id === piece.grade));
    if(piece.path) {
      assert(piece.perks.length===1 && positive(piece.perks[0].amount) && piece.perks[0].text && !piece.wall && !piece.neighbor);
      continue;
    }
    assert.equal(piece.perks.length, ['rare','epic','legendary'].includes(piece.grade) ? (piece.neighbor ? 4 : 3) : 1);
    assert(piece.perks.every(p => positive(p.amount) && p.type && p.text));
    assert(['rare','epic','legendary'].includes(piece.grade) ? ['top','left','bottom','right','any'].includes(piece.wall) : !piece.wall);
    assert(['','weapon','meleeArc','ranged','armor','necklace','support'].includes(piece.neighbor));
  }
  for (const preset of c.presets) {
    const side=preset.expanded?c.inventory.upgraded:c.inventory.size;
    const occupied = new Set();
    for (const {id,x,y,rotation} of preset.items) {
      const shape = c.shapes.find(s => s.id === id);
      assert(shape && c.equipment.some(g => g.id === id));
      const [w,h] = rotation%2 ? [shape.h,shape.w] : [shape.w,shape.h];
      assert([x,y,rotation].every(n => Number.isInteger(n) && n>=0) &&
        x+w<=side && y+h<=side, id);
      for (let i=x;i<x+w;i++) for (let j=y;j<y+h;j++) {
        const cell = j*side+i;
        assert(!occupied.has(cell), 'Перекрытие в сборке '+preset.name);
        occupied.add(cell);
      }
    }
  }
  assert(positive(c.progression.step) && positive(c.progression.maxLevel));
  assert(c.encounters.every(room=>positive(room.xp)));
  for (const school of c.schools) {
    for(let n=1;n<=c.progression.maxLevel;n++) {
      const names=new Set([...c.equipment,...c.artifacts].filter(x=>x.school===school.id && x.level===n).map(x=>x.name));
      assert.equal(names.size,1,school.id+' '+n);
    }
  }
  assert.equal(c.artifacts.length,115);
  for (const [type,n] of Object.entries({scroll:81,hex:25,crystal:9}))
    assert.equal(c.artifacts.filter(a=>a.category===type).length,n);
  for (const item of [...c.equipment,...c.artifacts]) {
    assert(!item.school || c.schools.some(s=>s.id===item.school),item.id);
    assert(Number.isInteger(item.level) && item.level>=0 && (!item.level || item.school),item.id);
  }
  for (const r of c.rarities) {
    assert.equal(c.artifacts.filter(a=>!a.path && a.grade===r.id).length,({epic:19,legendary:21})[r.id] || 20);
    assert.equal(c.equipment.filter(a=>!a.path && a.grade===r.id).length,12);
  }
  for (const school of c.schools) for (const rarity of c.rarities) {
    if (!Object.values(c.dungeon1).some(weights => weights[c.rarities.indexOf(rarity)])) continue;
    const pool = c.artifacts.filter(a => a.grade===rarity.id && !a.level && (!a.school || a.school===school.id));
    assert(pool.length>=c.run.rewardCount, school.id+' / '+rarity.id);
  }
  const ids = [...c.bases, ...c.artifacts, ...c.equipment].map(item => item.id);
  assert.equal(new Set(c.shapes.map(s=>s.id)).size,ids.length);
  assert(c.inventory.spellUpgraded>c.inventory.spellSize && c.artifacts.every(a=>c.shapes.some(s=>s.id===a.id && Math.max(s.w,s.h)<=c.inventory.spellSize)));
  assert(c.inventory.upgraded > c.inventory.size && c.shop.prices.length === c.rarities.length);
  assert(c.shop.prices.every(n => n > c.dust.salvageYield));
  assert(c.encounters.every(e => positive(e.dust)));
  assert(ids.every(id => c.shapes.some(s => s.id === id && positive(s.w) && positive(s.h)
    && Math.max(s.w, s.h) <= c.inventory.size && Number.isInteger(s.icon))));
  assert(new Set(ids).size === ids.length && c.run.starter.every(id => [...c.bases, ...c.artifacts].some(b => b.id === id)), 'Проверь стартовые предметы');
  assert(c.run.route.length && c.run.route[0].rooms[0] === 'normal' && c.run.route.at(-1).rooms.every(key => key === 'boss'));
  assert(c.generals.some(g => g.room === 'normal' && g.id === c.run.tutorialEnemy), 'Генерал для обучения не найден');
  assert(c.power.finish>=c.power.start);
  const chest=c.chest;
  assert(positive(chest.compensation));
  assert.deepEqual(chest.options.map(o=>o.grade),['uncommon','rare','epic']);
  for (const {grade,chance} of chest.options) {
    assert(Number.isInteger(chance) && chance>0 && chance<=100);
    for(const school of c.schools) for(const pool of [c.artifacts,c.equipment])
      assert(pool.some(a=>a.grade===grade && !a.level && (!a.school || a.school===school.id)));
  }
  const road=c.run.road;
  const length=road.stretches.reduce((n,len)=>n+len+1,1);
  assert.equal(length,19);
  assert.equal(road.maxNormals,2);
  assert(c.artifacts.some(a=>a.id==='hex_vulnerability' && a.grade==='legendary' && a.wall==='any'));
  for (const b of c.bases.filter(b=>b.category!=='necklace'))
    assert.deepEqual(b.stats,[b.category==='armor'?'health':'damage']);
  assert(road.stretches.every(n=>n===3 || n===4) && road.widths.join()==='2,3');
  assert(road.firstElite>=10 && road.minElites===3 && road.maxElites===4);
  assert(road.chests<=road.stretches.length && road.sharedCamps<road.stretches.length);
  assert(road.events+road.chests+road.maxElites+1<=length-road.stretches.length-1);
  assert(road.changePercent>=0 && road.changePercent<=100);
  for (const stage of c.run.route) {
    assert(stage.rooms.length && stage.rooms.every(key => key === 'camp' ||
      c.encounters.some(e => e.room === key && positive(e.health) &&
        c.generals.some(g => g.room === key && g.tier === e.tier))), 'Для комнаты нет противника');
  }
  assert(Number.isInteger(c.hand.drawPerTurn) && c.hand.drawPerTurn > 0);
  assert(Number.isInteger(c.hand.limit) && c.hand.limit >= c.hand.drawPerTurn);
  for (const rows of [c.rarities, c.modifiers, c.skills, c.bases, c.enemyCards, c.enemyStats, c.strategies, c.generals]) {
    assert(rows.length && rows.every(r => r.id));
    assert.equal(new Set(rows.map(r => r.id)).size, rows.length);
  }
  for (const g of c.generals) {
    assert(c.dungeon1[g.room] && g.deck.length, g.id);
    assert(c.strategies.some(s => s.id === g.strategy && s.priorities.length), g.strategy);
    for (const entry of g.deck) {
      assert(c.enemyCards.some(e => e.id === entry.card), entry.card);
      assert(Number.isSafeInteger(entry.copies) && entry.copies > 0);
    }
  }
  for (const card of c.enemyCards) {
    if (card.kind !== 'spell')
      assert(c.enemyStats.some(e => e.id === card.id && positive(e.health) && (card.kind==="wall" ? e.damage===0 : positive(e.damage))), card.id + ' — нет характеристик');
    if (card.summon) assert(c.enemyCards.some(e => e.id === card.summon));
    assert(!('inventory' in card || 'artifacts' in card));
  }
  for (const weights of Object.values(c.dungeon1)) {
    assert.equal(weights.length, c.rarities.length);
    assert(weights.every(w => Number.isInteger(w) && w >= 0));
    assert.equal(weights.reduce((a, b) => a + b, 0), weights===c.dungeon1.elite?c.shop.slots:weights===c.dungeon1.eliteMagic?c.run.rewardCount:100);
  }
  for (const m of c.modifiers) {
    if (m.id === 'lifesteal') assert(positive(m.minHeal));
    assert(m.name && m.percent.length === c.rarities.length - 1);
    assert(m.percent.every(p => Number.isFinite(p) && p > 0 && p <= 100));
  }
  for (const [i, r] of c.rarities.entries()) {
    assert(Number.isInteger(r.count) && r.count >= 0 && r.count <= c.modifiers.length);
    assert(i || !r.count);
    for (const b of c.bases) {
      assert(r[b.gender] && b.stats.length && b.stats.every(s => Number.isFinite(r[s]) && r[s] > 0));
    }
  }
}

module.exports = validate;
if (require.main === module) {
  validate();
  for (const g of c.generals) {
    const next = encounter(g.room, g.tier, g.id, Math.random, !!g.second);
    assert(next.room === g.room && next.tier === g.tier);
    if (c.generals.some(x => x.room === g.room && x.tier === g.tier && !!x.second === !!g.second && x.id !== g.id)) assert.notEqual(next.id, g.id);
  }
  for (const [stacks, remaining] of [[8, 6], [2, 1], [1, 0], [0, 0]]) {
    assert.deepEqual(poisonTick(stacks), { damage: stacks, remaining });
  }
  for (const weights of Object.values(c.dungeon1)) {
    const results = Array.from({ length: weights.reduce((sum,n)=>sum+n,0) }, (_, i) => rarityFor(weights, i));
    assert.deepEqual(c.rarities.map(r => results.filter(x => x === r).length), weights);
  }
  for (const r of c.rarities) for (const b of c.bases) for (const roll of [0, 0.5, 0.99999]) {
    const item = generate(r, () => roll, b);
    assert.equal(new Set(item.effects.map(e => e.id)).size, r.count);
    assert.equal(Boolean(item.skill), r.special);
    assert(!item.name.includes('undefined'));
    assert(item.effects.every(e => Number.isFinite(e.percent)));
  }
  console.log('Проверки пройдены');
}
