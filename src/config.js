// Единственный источник числового баланса. null — значение ещё обсуждается.
const slot = (id, x, y, rotation = 0) => ({ id, x, y, rotation });
const ranks = { height: 4, length: 3, melee: [1,2], ranged: [2,3], support: [2,3], wall: [1] };
const weapons = ['sword','bow','staff'];
const bastion = [slot('R01',0,1),slot('R07',2,0),slot('R09',0,5)];
// Цена списывается до броска. Оба исхода содержат только изменения после оплаты.
const outcome = changes => ({ dust: 0, hp: 0, refresh: 0, expand: false, prize: '', ...changes });
function answer(cost, success, failure) {
  return { dust: 0, hp: 0, sacrifice: '', count: cost.sacrifice ? 1 : 0, chance: 100,
    ...cost, success: outcome(success), failure: outcome(failure) };
}
module.exports = {
  board: {
    standard: ranks, tutorial: ranks,
    creaturesPerCell: 1,
  },
  turn: { actions: 2, playerStarts: true },
  // Пробные параметры руки игрока для плана Б.
  hand: { drawPerTurn: 2, limit: 4, discardAtEnd: false, reshuffleOnDemand: true },
  enemyHand: { drawPerTurn: 5, limit: 10, discardAtEnd: true, reshuffleOnDemand: true },
  foundations: {
    xpPerBattle: 1, bodyThresholds: [5, 15], soulInterval: 5, soulPower: 1, soulGain: 1,
  },
  schools: [
    { id: 'keeper', name: 'Хранительница', body: 'Сердце', soul: 'Душа огня', healing: false,
      attack: 1, health: 3, attackGain: 1, healthGain: 1, scroll: 'scroll_damage', weapons, spellKit: ['scroll_damage','splinter','blunt'] },
    { id: 'druid', name: 'Друид', body: 'Источник живицы', soul: 'Душа исцеления', healing: true, starterItem: 'C09',
      attack: 0, health: 2, attackGain: 0, healthGain: 2, scroll: 'scroll_heal', weapons, spellKit: ['scroll_heal','hex_shield','edge'] },
  ],
  // Рабочие величины для первого плейтеста. route — развилки по порядку.
  run: {
    health: 42, creatures: 3, spells: 3, rewardCount: 3,
    starter: [...weapons, 'armor', 'crystal_target'],
    tutorialEnemy: 'raven',
    // Один старт, четыре перемешанных отрезка и по одному общему узлу после каждого.
    road: {
      stretches: [3,3,4,4], widths: [2,3], changePercent: 55,
      firstElite: 10, minElites: 3, maxElites: 4,
      chests: 2, events: 5, maxNormals: 2, sharedCamps: 2,
    },
    secondRoute: ['normal','chest','event','elite','event','camp','boss'].map(room=>({ rooms:[room] })),
    route: [
      { rooms: ['normal'] }, { rooms: ['normal', 'elite'] },
      { rooms: ['camp', 'normal'] }, { rooms: ['normal', 'elite'] },
      { rooms: ['camp', 'elite'] }, { rooms: ['boss'] },
    ],
  },
  // Мощность в процентах. Отсчёт глубины начинается с нуля.
  power: { start: 100, finish: 200, unitDamageShare: 0.7, secondBoss: 500, secondGear: 2 },
  prestige: [
    { name: 'Обычная', health: 100, damage: 100, xp: 100, firstShield: 0 },
    { name: 'Престиж I', health: 110, damage: 100, xp: 110, firstShield: 0 },
    { name: 'Престиж II', health: 120, damage: 110, xp: 120, firstShield: 1 },
  ],
  combat: {
    chainTargets: 2, poisonSeed: 1, minHit: 1, supportHealing: 2, supportDivisor: 2, weaken: 1, weakenTurns: 1, bardBonus: 2,
    guardHealth: 4, poisonStacks: 3, cloudTurns: 1, lowDamage: 2, mediumDamage: 5,
    swordArc: 0.51, actionSeconds: 0.39, abilitySeconds: 0.95,
  },
  spell: {
    targeting: 'firstInLane',
    crystalSlots: 1,
  },
  camp: { healFraction: 0.3 },
  inventory: { size: 7, upgraded: 9, spellSize: 4, spellUpgraded: 5 },
  // Эффекты по порядку: всегда, два у стенки, связь с соседом.
  bastion: { grade: 'rare', targetHealth: 20, trialRow: 1, items: bastion },
  presets: [
    { name: 'Стрелок бастиона', items: bastion },
    { name: 'Дуэлянт', items: [slot('R02',6,0),slot('E11',4,0),slot('R08',3,5,1)] },
    { name: 'Лекарь линии', items: [slot('R04',0,0),slot('R11',1,0),slot('U11',1,1)] },
    { name: 'Живая изгородь', items: [slot('R05',0,0),slot('R12',0,3),slot('U04',3,0)] },
    { name: 'Пустые латы', doll: true, items: [slot('R06',0,5),slot('R12',0,3)] },
    { name:'Ядовитый залп', items:[slot('E02',0,0),slot('E12',0,4,1),slot('U07',3,1)] },
    { name:'Сумеречный косарь', items:[slot('E01',2,0,1),slot('E05',4,2),slot('E09',0,0,1)] },
    { name:'Два ручья', items:[slot('E03',0,0),slot('E08',2,0),slot('U11',2,4,1)] },
    { name:'Рой безмолвия', expanded:true, items:[slot('L01',0,1),slot('L06',0,5),slot('L09',2,0)] },
    { name:'Весенний хор', expanded:true, items:[slot('L02',4,0),slot('L07',0,0),slot('L12',6,0)] },
  ],
  equipment: [],
  demoSpell: { shared: ['hex_shield','hex_shield'], keeper: 'splinter', druid: 'spring' },
  chest: {
    compensation: 2,
    options: [
      { grade: 'uncommon', chance: 90 },
      { grade: 'rare', chance: 50 },
      { grade: 'epic', chance: 10 },
    ],
  },
  shop: { prices: [4, 6, 8, 10, 15], freeRefresh: 1, refresh: 2, slots: 5, top: 3 },
  secondChest: { options: Array.from({length:3},()=>({grade:'legendary',chance:100})) },
  sanctuary: { id:'sanctuary', title:'Дар глубин',
    story:'Три источника бьют из камня. Выбери один дар.',
    answers:[answer({}, {dust:50}), answer({}, {drafts:3}), answer({}, {restore:true})] },
  events: [
    { id: 'bell', title: 'Колокол без языка',
      story: 'В колоколе на ветке вместо языка качается тонкая цепочка. Старуха у корней шепчет, что за звон придётся отдать что-то дорогое.',
      answers: [
        answer({ sacrifice: 'commonNecklace' }, { prize: 'rareNecklace' }),
        answer({ hp: 4, chance: 35 }, { prize: 'epicNecklace' }),
      ] },
    { id: 'mill', title: 'Мельница пыльцы',
      story: 'Крылья мельницы со скрежетом перемалывают старое железо. Из жёлтой пыльцы под жерновами торчит рукоять нового клинка.',
      answers: [
        answer({ sacrifice: 'commonWeapon' }, { dust: 4 }),
        answer({ sacrifice: 'uncommonWeapon', chance: 60 }, { prize: 'rareSameWeapon' }, { dust: 1 }),
      ] },
    { id: 'garden', title: 'Оранжерея в долг',
      story: 'Под запотевшим стеклом зреют стручки в стальной чешуе. Садовник протягивает иглу и просит несколько капель крови для полива.',
      answers: [
        answer({ hp: 3 }, { dust: 4 }),
        answer({ hp: 6, chance: 40 }, { prize: 'epicArmor' }, { prize: 'uncommonArmor' }),
      ] },
    { id: 'binder', title: 'Стол переплётчика',
      story: 'На столе лежит книга с корешком шире обложки. Переплётчик распарывает шов, и между страницами открывается ещё один сад.',
      answers: [
        answer({ dust: 6 }, { expand: true }),
        answer({ dust: 2, chance: 35 }, { expand: true }),
      ] },
    { id: 'pharmacy', title: 'Аптека лунника',
      story: 'На всех склянках стоит вчерашняя дата. Аптекарь встряхивает самую дешёвую, и на дне просыпается что-то зубастое.',
      answers: [
        answer({ dust: 4 }, { hp: 8 }),
        answer({ dust: 1, chance: 70 }, { hp: 10 }, { hp: -3 }),
      ] },
    { id: 'scrolls', title: 'Сушильня свитков',
      story: 'На бельевых верёвках сохнут заклинания погибшего каравана. С каждым порывом ветра буквы перелетают с листа на лист.',
      answers: [
        answer({ sacrifice: 'commonScroll', count: 2 }, { prize: 'rareScroll' }),
        answer({ sacrifice: 'commonScroll', chance: 30 }, { prize: 'epicScroll' }, { dust: 1 }),
      ] },
    { id: 'graft', title: 'Прививка',
      story: 'Два молодых дерева срослись у самых корней. В щель между стволами медленно уходит ржавая кольчуга.',
      answers: [
        answer({ dust: 3, hp: 4 }, { prize: 'rareArmor' }),
        answer({ sacrifice: 'uncommonArmor', chance: 50 }, { prize: 'epicArmor' }),
      ] },
    { id: 'glass', title: 'Витраж смотрителя',
      story: 'Куда бы вы ни шагнули, глаза смотрителя на витраже следят за вами. Один хрустальный зрачок едва держится в свинцовой оправе.',
      answers: [
        answer({ dust: 6 }, { prize: 'crystal' }),
        answer({ hp: 4, chance: 50 }, { prize: 'rareCrystal' }, { prize: 'commonScroll' }),
      ] },
    { id: 'nest', title: 'Гнездо разведчика',
      story: 'Из брошенного колчана высоко в терновнике торчат пёстрые перья. В глубине гнезда тихо поёт натянутая тетива.',
      answers: [
        answer({ hp: 2 }, { prize: 'uncommonRanged' }),
        answer({ dust: 3, chance: 45 }, { prize: 'rareBow' }, { dust: 1 }),
      ] },
    { id: 'clock', title: 'Часовщик улья',
      story: 'Латунные пчёлы зовут переждать бурю под сводами улья. Часовщик уже переводит стрелки на вывеске следующей лавки.',
      answers: [
        answer({}, { hp: 6, refresh: -1 }),
        answer({ hp: 4 }, { refresh: 2 }),
      ] },
    { id: 'tailor', title: 'Каменный портной',
      story: 'На груди манекена остался шов в форме ладони. Каменный портной прикладывает к нему мерку и предлагает выпустить запас ткани.',
      answers: [
        answer({ sacrifice: 'commonArmor' }, { expand: true }),
        answer({ hp: 5, chance: 50 }, { expand: true }, { hp: 2 }),
      ] },
    { id: 'market', title: 'Рынок теней',
      story: 'Под чёрным навесом торговец меняет сталь на чернила. Его тень за спиной ведёт обратную торговлю.',
      answers: [
        answer({ sacrifice: 'rareGear' }, { prize: 'rareMagic' }),
        answer({ sacrifice: 'rareMagic', chance: 30 }, { prize: 'epicWeapon' }, { prize: 'rareWeapon' }),
      ] },
    { id: 'springwell', title: 'Чернильный источник',
      story: 'На воде проступают руны. Набери чернила в ладонь или отдай немного здоровья за целый флакон.',
      answers: [
        answer({}, { prize: 'rareMagic' }),
        answer({ hp: 4 }, { prize: 'epicScroll' }),
      ] },
    { id: 'observatory', title: 'Обсерватория мотыльков',
      story: 'Мотыльки кружат над линзой. Возьми кристалл или вложи в линзу пыль и прочти проявившиеся знаки.',
      answers: [
        answer({}, { prize: 'rareCrystal' }),
        answer({ dust: 3 }, { prize: 'epicMagic' }),
      ] },
    { id: 'roots', title: 'Развилка корней',
      story: 'В развилке корней блестит капля росы, а рядом золотится горстка пыли. При первом прикосновении корни начнут смыкаться.',
      answers: [
        answer({}, { dust: 1 }),
        answer({}, { hp: 2 }),
      ] },
  ],
  shapes: [
    { id: 'armor', w: 3, h: 3, icon: 0 }, { id: 'sword', w: 2, h: 4, icon: 1 },
    { id: 'bow', w: 2, h: 4, icon: 2 }, { id: 'staff', w: 2, h: 4, icon: 3 },
    { id: 'necklace', w: 2, h: 2, icon: 4 },
  ],
  dust: { creatureCost: 2, spellCost: 2, salvageYield: 2 },

  // Порядок редкостей задаёт столбцы таблицы шансов, значения в процентах.
  rarities: [
    { id: 'common', m: 'Обычный', n: 'Обычное', health: 3, damage: 1, count: 0, special: false },
    { id: 'uncommon', m: 'Необычный', n: 'Необычное', health: 4, damage: 2, count: 1, special: false },
    { id: 'rare', m: 'Редкий', n: 'Редкое', health: 6, damage: 3, count: 2, special: false },
    { id: 'epic', m: 'Эпический', n: 'Эпическое', health: 8, damage: 4, count: 3, special: false },
    { id: 'legendary', m: 'Легендарный', n: 'Легендарное', health: 11, damage: 5, count: 3, special: true },
  ],
  dungeon1: {
    // Обычная комната — веса в начале и конце этажа. Элита — число вещей каждого ранга.
    normal: [63, 32, 4, 1, 0],
    late: [9, 32, 40, 19, 0],
    elite: [0, 0, 3, 2, 0],
    eliteMagic: [0, 0, 2, 1, 0],
    boss: [0, 0, 0, 0, 100],
  },
  // От необычной до легендарной. Промежуточные значения doubleHit и magic пробные.
  modifiers: [
    { id: 'lifesteal', name: 'вампиризма', percent: [6, 12, 18, 25], minHeal: 1 },
    { id: 'doubleHit', name: 'двойного удара', percent: [6, 12, 18, 25] },
    { id: 'splash', name: 'рассекающего удара', percent: [15, 25, 40, 60] },
    { id: 'magic', name: 'колдовства', percent: [15, 25, 40, 60] },
    { id: 'regen', name: 'регенерации', percent: [5, 8, 12, 18] },
  ],
  skills: [
    { id: 'mirror', name: 'Двойник', trigger: 'onDeploy', target: 'adjacentFreeInLane', recursive: false },
  ],
  // Один бонус из stats. Два доспеха из старых примеров объединены в одну основу.
  bases: [
    { id: 'armor', name: 'доспех', gender: 'm', category: 'armor', stats: ['health'] },
    { id: 'sword', name: 'меч', gender: 'm', category: 'weapon', stats: ['damage'], attack: 'meleeArc' },
    { id: 'bow', name: 'лук', gender: 'm', category: 'weapon', stats: ['damage'], attack: 'ranged' },
    { id: 'staff', name: 'посох', gender: 'm', category: 'weapon', stats: ['damage'], attack: 'support' },
    { id: 'necklace', name: 'ожерелье', gender: 'n', category: 'necklace', stats: ['health', 'damage'] },
  ],
  // Приоритеты идут от главного к запасному. Числа копий и новые карты — пробные.
  strategies: [
    { id: 'adaptive', name: 'Адекватный', priorities: ['hitGeneral', 'openLane', 'buffAttack'], belowHpPercent: 50, defensive: ['blockLane', 'disableThreat', 'protect'] },
    { id: 'reckless', name: 'Безрассудный', priorities: ['hitGeneral', 'openLane', 'breakThrough'] },
    { id: 'defender', name: 'Обороняющийся', priorities: ['blockLane', 'disableThreat', 'protect'] },
    { id: 'legion', name: 'Командир строя', priorities: ['screenArchers', 'deployPair', 'weakenStrongest', 'openLane'] },
    { id: 'channeler', name: 'Заклинатель', priorities: ['protectMage', 'growMagic', 'freezeThreat', 'hitCrowdedLane'] },
    { id: 'trapper', name: 'Ловчая', priorities: ['devourStrongest', 'stunThreat', 'poisonHealthy', 'weakenLane'] },
    { id: 'harvester', name: 'Сборщик яда', priorities: ['lethalPoisonBurst', 'guardWithRose', 'stackPoison', 'burstMostPoisoned'] },
  ],
  generalRules: {
    attacks: false, hasLane: false,
    excluded: ['copy', 'lane', 'attackBuff', 'grantAttackAbility', 'spellStatus'],
  },
  poison: { damagePerStack: 1, remainingFraction: 0.75, rounding: 'floor' },
  // Числа для карт существ. Имена совпадают с id из enemyCards.
  prison: { inmates:['prisoner','death','six'], backlash:25 },
  enemyStats: [
    { id:'cage', damage:0, health:6 },
    { id:'prisoner', damage:12, health:12 },
    { id:'death', damage:20, health:5 },
    { id:'six', damage:6, health:20 },
    { id:'rabbit', damage:1, health:1 }, { id:'sheep', damage:5, health:5 },
    { id:'lion', damage:2, health:8 }, { id:'camel', damage:3, health:3 }, { id:'boar', damage:4, health:4 },
    { id: 'scout', health: 2, damage: 1 }, { id: 'archer', health: 2, damage: 1 },
    { id: 'turtle', health: 7, damage: 1 }, { id: 'mage', health: 2, damage: 2 },
    { id: 'golem', health: 5, damage: 2 }, { id: 'knight', health: 13, damage: 2 },
    { id: 'bard', health: 3, damage: 1 }, { id: 'maw', health: 8, damage: 3 },
    { id: 'thorn', health: 5, damage: 3 }, { id: 'rose', health: 14, damage: 4 },
    { id: 'spear', health: 7, damage: 5 }, { id: 'collector', health: 9, damage: 3 },
  ],
  progression: { step: 100, maxLevel: 10 },
  encounters: [
    { room: 'normal', tier: 1, health: 16, dust: 7, xp: 20 },
    { room: 'elite', tier: 2, health: 22, dust: 11, xp: 40 },
    { room: 'boss', tier: 3, health: 50, dust: 16, xp: 60 },
  ],
  enemyCards: [
    { id:'feed', name:'Кормление', kind:'spell', target:'animal', damageBonus:1, healthBonus:1 },
    { id:'chains', name:'Цепи', kind:'spell', target:'enemyLane', stunTurns:1 },
    { id:'cage', name:'Клетка с заключённым', kind:'wall', fixedStats:true },
    { id:'prisoner', name:'Узник Баната', kind:'melee', fixedStats:true },
    { id:'death', name:'Смерть Баната', kind:'melee', fixedStats:true },
    { id:'six', name:'Шестёрка Баната', kind:'melee', fixedStats:true },
    { id:'rabbit', name:'Кролик', kind:'melee', fixedStats:true },
    { id:'sheep', name:'Овца', kind:'melee', fixedStats:true },
    { id:'lion', name:'Лев', kind:'melee' },
    { id:'camel', name:'Верблюд', kind:'ranged' },
    { id:'boar', name:'Кабан', kind:'melee' },
    { id: 'rally', name: 'Боевой клич', kind: 'spell', target: 'alliedUnits', damageBonus: 1 },
    { id: 'scout', name: 'Ворон-разведчик', kind: 'ranged', effect: 'basic' },
    { id: 'weaken', name: 'Упадок сил', kind: 'spell', target: 'enemyLane', effect: 'weaken' },
    { id: 'archer', name: 'Лучник легиона', kind: 'ranged', hp: 'low', summon: 'archer', adjacent: true, recursive: false },
    { id: 'turtle', name: 'Черепаха легиона', kind: 'melee', hp: 'high', attack: 'low' },
    { id: 'wave', name: 'Волна огня', kind: 'spell', target: 'enemyLane', damage: 'low' },
    { id: 'ice', name: 'Ледяной шип', kind: 'spell', target: 'singleEnemy', damage: 'medium', freezeTurns: 1 },
    { id: 'mage', name: 'Маг-накопитель', kind: 'ranged', spellDamagePerLivingTurn: 1 },
    { id: 'golem', name: 'Голем', kind: 'melee', magicImmune: true },
    { id: 'knight', name: 'Рыцарь в броне', kind: 'melee', hp: 'high', attack: 'low', weakenTurns: 1 },
    { id: 'bard', name: 'Бард-отступник', kind: 'support', hp: 'low', attack: 'low', weakenTurns: 1, effects: ['weakenEnemyFront', 'buffAlliedFront'] },
    { id: 'guard', name: 'Стойкость', kind: 'spell', target: 'alliedLane', effect: 'survivalBuff' },
    { id: 'maw', name: 'Зубастый цветок', kind: 'melee', effect: 'devour', digestTurns: 1 },
    { id: 'thorn', name: 'Шипомёт', kind: 'ranged', effect: 'applyPoison' },
    { id: 'vine', name: 'Сковывающая лоза', kind: 'spell', target: 'singleEnemy', stunTurns: 1 },
    { id: 'cloud', name: 'Усыпляющее облако', kind: 'spell', target: 'enemyLane', attackReduction: 0.25 },
    { id: 'rose', name: 'Рыцарь роз', kind: 'melee', effect: 'poisonAttacker' },
    { id: 'spear', name: 'Копьеметатель', kind: 'ranged', effect: 'applyPoison' },
    { id: 'collector', name: 'Маг-ядособиратель', kind: 'ranged', consumesAllPoison: true, damagePerConsumedStack: 1.5 },
  ],
  generals: [
    { id: 'raven', name: 'Ворон-отступник', tier: 1, room: 'normal', strategy: 'adaptive',
      deck: [{ card: 'rally', copies: 2 }, { card: 'scout', copies: 4 }] },
    { id: 'legionnaire', name: 'Падший легионер', tier: 1, room: 'normal', strategy: 'legion',
      deck: [{ card: 'weaken', copies: 2 }, { card: 'archer', copies: 2 }, { card: 'turtle', copies: 2 }] },
    { id: 'madMage', name: 'Безумный маг', tier: 1, room: 'normal', strategy: 'channeler',
      deck: [{ card: 'wave', copies: 2 }, { card: 'ice', copies: 2 }, { card: 'mage', copies: 2 }, { card: 'golem', copies: 2 }] },
    { id: 'chad', name: 'Рыцарь Чад', tier: 2, room: 'elite', strategy: 'defender',
      deck: [{ card: 'knight', copies: 3 }, { card: 'bard', copies: 2 }, { card: 'guard', copies: 2 }] },
    { id: 'vineLady', name: 'Лозовая дама', tier: 2, room: 'elite', strategy: 'trapper',
      deck: [{ card: 'maw', copies: 2 }, { card: 'thorn', copies: 2 }, { card: 'vine', copies: 2 }, { card: 'cloud', copies: 2 }] },
    { id: 'gardener', name: 'Рыцарь — смотритель сада', tier: 3, room: 'boss', strategy: 'harvester',
      deck: [{ card: 'rose', copies: 3 }, { card: 'spear', copies: 3 }, { card: 'collector', copies: 2 }] },
    { id:'abraham', name:'Авраам, мастер телепортов', tier:1, room:'normal', strategy:'defender', second:true,
      deck:[{ card:'rabbit', copies:4 },{ card:'sheep', copies:2 }] },
    { id:'erik', name:'Эрик, последний сафари-охотник', tier:2, room:'elite', strategy:'defender', second:true,
      deck:[{ card:'lion', copies:2 },{ card:'camel', copies:2 },{ card:'boar', copies:2 },{ card:'feed', copies:2 }] },
    { id:'banatu', name:'Банату Аэль, первый страж темницы', tier:3, room:'boss', strategy:'defender', second:true,
      deck:[{ card:'cage', copies:9 },{ card:'chains', copies:1 }] },
  ],

  artifacts: [],
};

const c = module.exports;
// Число свойства и его подпись хранятся вместе. Проценты берутся из общей шкалы.
const perk = (type, amount, text) => ({ type, amount, text: text.replace('#', amount) });
function gear(id, name, basis, w, h, stat, first, wall = '', second, third, neighbor = '', fourth) {
  const grade = { C: 'common', U: 'uncommon', R: 'rare', E: 'epic', L: 'legendary' }[id[0]];
  const rank = c.rarities.findIndex(r => r.id === grade);
  const perks = [first, second, third, fourth].filter(Boolean).map(p => {
    if (typeof p !== 'string') return p;
    const mod = c.modifiers.find(m => m.id === p);
    return perk(p, mod.percent[rank - 1], ({lifesteal:'Вампиризм',regen:'Регенерация',magic:'Колдовство',splash:'Рассекающий удар',doubleHit:'Двойной удар'})[p]+'  #%');
  });
  c.shapes.push({ id, w, h, icon: c.shapes.find(s => s.id === basis).icon });
  const [school, level] = ({"C01":["keeper",1],"C02":["druid",1],"U05":["keeper",3],"U06":["druid",3],"U09":["keeper",4],"U10":["druid",4],"E05":["keeper",7],"E06":["druid",7],"L01":["keeper",9],"L02":["druid",9]})[id] || ['',0];
  c.equipment.push({ school, level, id, name, basis, grade, stat, wall, neighbor, perks });
}
const A = 'damage', Z = 'health';
gear('C03','Охотничий лук','bow',2,4,A,perk('firstBlow',1,'Первый удар наносит ещё # урона'));
gear('C04','Посох побелки','staff',1,4,A,perk('staffPower',1,'+# к силе лечения'));
gear('C05','Куртка садовника','armor',3,2,Z,perk('guardMelee',1,'Первый удар вблизи слабее на #'));
gear('C06','Медная сетка','armor',2,3,Z,perk('guardArrow',1,'Первый выстрел слабее на #'));
gear('C07','Плетёный жилет','armor',3,3,Z,perk('firstRecovery',1,'Первое полученное лечение восстанавливает ещё # здоровья'));
gear('C08','Фартук стеклодува','armor',2,2,Z,perk('guardSpell',1,'Первый прямой урон магией врага снижен на #'));
gear('C09','Клык землеройки','necklace',2,1,A,perk('firstBlow',1,'Первый удар наносит ещё # урона'));
gear('C10','Узелок росы','necklace',1,2,Z,perk('dew',1,'В конце первого хода восстановить # здоровья'));
gear('C11','Жестяной звонок','necklace',2,2,A,perk('entryBoost',1,'При выходе дать +# к атаке союзнику впереди на ход'));
gear('C12','Льняная нить','necklace',3,1,Z,perk('entryBoost',1,'При выходе союзник впереди получает +# к атаке на ход'));
gear('U01','Клинок охотника','sword',2,4,A,perk('strikePower',2,'+# урона основной цели'));
gear('U02','Лук пасечника','bow',2,3,A,perk('turnPoison',1,'Первое попадание за ход накладывает # яда'));
gear('U03','Посох переплётчика','staff',2,4,A,perk('healBoost',1,'При лечении дать цели +# к атаке на ход'));
gear('U04','Садовый серп','sword',3,2,A,'splash');
gear('U07','Доспех шипов','armor',3,2,Z,perk('reflect',1,'Вернуть # урона ударившему вблизи бойцу'));
gear('U08','Моховой плащ','armor',2,3,Z,'regen');
gear('U11','Ожерелье проводника','necklace',3,1,Z,perk('charger',1,'После лечения союзника следующее заклинание получает +# силы. Хранит один заряд'));
gear('U12','Янтарная капля','necklace',1,3,A,'lifesteal');
gear('R01','Лук бастиона','bow',2,4,A,perk('coverDamage',1,'Союзник впереди даёт +# урона'),
  'left',perk('firstArrowPoison',1,'Первый выстрел даёт # яда'),'doubleHit',
  'armor',perk('shieldAhead',1,'Первый выстрел даёт щит союзнику впереди'));
gear('R02','Игла кровососа','sword',1,5,A,'lifesteal',
  'right',perk('strikePower',1,'+# урона основной цели'),perk('killHeal',2,'Первое убийство лечит на #'),
  'necklace',perk('entryShield',1,'При выходе получить щит'));
gear('R03','Тесак прореживания','sword',3,3,A,'splash',
  'bottom',perk('firstBlow',1,'+# урона при первом ударе'),perk('killBoost',2,'Первое убийство даёт +# к атаке на следующий ход'));
gear('R04','Ивовый жезл','staff',1,5,A,perk('staffPower',1,'+# к лечению раненого'),
  'top',perk('healBoost',1,'При лечении дать цели +# к атаке на ход'),perk('firstShield',1,'Первое лечение даёт цели щит'),
  'necklace',perk('selfCare',1,'При лечении союзника лечить себя на #'));
gear('R05','Панцирь ежа','armor',3,3,Z,perk('guardHit',2,'Первый удар по носителю слабее на #'),
  'top',perk('reflect',1,'Вернуть # урона за ближнее попадание'),'regen',
  'necklace',perk('thornPoison',2,'Первое отражение накладывает # яда'));
gear('R06','Кирпичная кираса','armor',4,2,Z,perk('entryShield',1,'При выходе получить щит'),
  'bottom',perk('guardSpell',2,'Первый прямой урон магией снижен на #'),perk('rescue',2,'Первое падение ниже половины здоровья лечит на #'));
gear('R07','Плащ стрелка','armor',3,2,Z,perk('firstBlow',1,'Первый удар наносит ещё # урона'),
  'top',perk('guardHit',1,'Первый удар слабее на #'),perk('behindShield',1,'Щит при выходе за союзником'),
  'ranged',perk('turnPoison',1,'Первое попадание за ход даёт # яда'));
gear('R08','Латы ручья','armor',2,4,Z,'regen',
  'right',perk('entryHeal',2,'При выходе лечить бойца впереди на #'),perk('guardDamage',1,'Первый входящий урон снижен на #'));
gear('R09','Кольцо пасеки','necklace',2,2,A,perk('turnStrike',1,'Первая атака за ход наносит ещё # урона'),
  'bottom',perk('firstHitPoison',1,'Первый удар даёт # яда'),'doubleHit',
  'weapon',perk('killPoison',2,'Первое убийство даёт # яда следующему врагу на линии'));
gear('R10','Хрустальный шип','necklace',1,3,Z,'magic',
  'any',perk('entryCharge',1,'При выходе усилить следующее заклинание на #'),perk('castHeal',1,'Первое заклинание владельца лечит носителя на #'));
gear('R11','Шнур полевого врача','necklace',3,1,Z,perk('firstBoost',1,'Первое лечение союзника даёт ему +# к атаке'),
  'top',perk('staffPower',1,'+# к лечению посохом'),perk('healBoost',1,'При лечении дать цели +# к атаке на ход'),
  'support',perk('firstShield',1,'Первая помощь даёт союзнику щит'));
gear('R12','Каменный желудь','necklace',2,2,Z,perk('guardHit',1,'Первый удар слабее на #'),
  'left','regen',perk('frontShield',1,'Щит при выходе перед союзником'),
  'armor',perk('dew',1,'В конце первого хода восстановить # здоровья'));

// Версии одного семейства имеют фиксированные размеры и силу. Старый id остаётся у стартовой версии.
function magic(id, name, category, school, grade, w, h, icon, effect, level=0, wall='') {
  if (effect.text) effect.text=effect.text.replace('#',effect.amount);
  c.artifacts.push({ wall, level, id, name, category, grade, school, effects: [effect.text ? {...effect,text:effect.text.replace('#',effect.amount)} : effect] });
  // Маленькая сетка должна вмещать несколько свитков.
  c.shapes.push({ id, w: w>2?w-1:w, h: h>2?h-1:h, icon });
}
function family(id, name, school, type, amounts, sizes, level=0) {
  amounts.forEach((amount, i) => {
    const grade = c.rarities[i].id;
    const [w,h] = sizes[i];
    magic(i ? id+'_'+grade : id, name, 'scroll', school, grade, w, h, school==='keeper'?5:6, {type, amount}, level);
  });
}
const fire = 'keeper', life = 'druid';
const scale = [1,2,3,4,5], narrow = [[1,3],[2,2],[2,3],[2,4],[3,3]], wide = narrow.map(([w,h]) => [h,w]);
family('scroll_damage','Уголь',fire,'addDamage',scale,narrow);
family('scroll_heal','Капля',life,'addHealing',scale,wide);
family('blunt','Тупая кромка',fire,'lowerAttack',scale,narrow);
family('edge','Острие',life,'raiseAttack',scale,wide);
family('wound','Рана',fire,'lowerHealth',scale,wide);
family('bark','Кора',life,'raiseHealth',scale,narrow);
const injured = [2,3,4,5,6], protectedPower = [3,4,5,6,7];
family('flame','Раздувание пламени',fire,'burn',injured,[[2,2],[2,3],[3,3],[3,4],[4,4]]);
family('aid','Первая помощь',life,'dew',injured,[[2,2],[3,2],[3,3],[4,3],[4,4]]);
family('siege','Осада',fire,'mark',protectedPower,[[1,2],[1,3],[1,4],[2,3],[2,4]]);
family('shelter','Укрытие',life,'addHealing',protectedPower,[[2,1],[3,1],[4,1],[3,2],[4,2]]);
magic('splinter','Заноза','hex',fire,'common',2,2,7,{type:'poison',amount:1});
magic('spring','Родник','hex',life,'common',1,3,8,{type:'raiseHealth',amount:2});
magic('extinguish','Раскалённая метка','hex',fire,'uncommon',2,2,7,{type:'mark',amount:3});
magic('wormwood','Полынь','hex',life,'uncommon',2,2,8,{type:'moss',amount:3});
magic('salt','Соль','scroll',fire,'uncommon',1,4,5,{type:'lowerAttack',amount:3});
magic('antidote','Медовая настойка','scroll',life,'uncommon',4,1,6,{type:'addHealing',amount:3});
magic('hex_shield','Барьер','hex','','rare',2,3,8,{type:'blockAttacks',attacks:1});
magic('crystal_target','Кристалл цели','crystal','','rare',1,1,11,{type:'singleTarget'});
family('wither','Увядание',fire,'wither',scale,[[2,2],[2,3],[3,3],[3,4],[4,4]],5);
family('bloom','Расцвет',life,'bloom',scale,[[2,2],[3,2],[3,3],[4,3],[4,4]],5);
magic('burn','След угля','hex','keeper','common',1,2,7,{type:'burn',amount:1,text:'Каждый выживший вражеский боец в области получает # урон в конце своего хода'},2);
magic('dew','Капля росы','hex','druid','common',2,1,8,{type:'dew',amount:1,text:'Каждый союзный боец в области восстанавливает # здоровье в конце своего хода'},2);
magic('fullDamage','Первая искра','scroll','keeper','common',2,1,5,{type:'mark',amount:2},0);
magic('freshHeal','Молодой лист','scroll','druid','common',1,2,6,{type:'addHealing',amount:2},0);
magic('soloDamage','Пепельный мел','scroll','keeper','common',1,3,5,{type:'burn',amount:2},0);
magic('frontHeal','Перевязь','scroll','druid','common',3,1,6,{type:'dew',amount:2},0);
magic('mark','Чёрная метка','hex','keeper','uncommon',2,3,7,{type:'mark',amount:2,text:'Ближайшая атака по отмеченному бойцу наносит на # урона больше, затем метка исчезает'},0);
magic('moss','Слой мха','hex','druid','uncommon',3,2,8,{type:'moss',amount:2,text:'Ближайшая атака по бойцу наносит на # урона меньше, вплоть до нуля'},0);
magic('rearDamage','Раскол строя','scroll','keeper','uncommon',3,1,5,{type:'mark',amount:3},0);
magic('rearHeal','Надёжный тыл','scroll','druid','uncommon',1,3,6,{type:'moss',amount:3},0);
magic('strongest','Осколок охотника','crystal','keeper','rare',1,1,10,{type:'strongest',amount:1,text:'Выбрать врага с наибольшей атакой в указанной линии. При равенстве выбрать ближайшего'},6);
magic('injured','Сердцевина рощи','crystal','druid','rare',1,1,10,{type:'injured',amount:1,text:'Выбрать союзника с наибольшей потерей здоровья в линии. При равенстве выбрать ближайшего'},6);
magic('mute','Безмолвие','hex','keeper','rare',3,2,7,{type:'lowerAttack',amount:3},0);
magic('wake','Пробуждение','hex','druid','rare',2,2,8,{type:'raiseAttack',amount:3},0);
magic('blade','Клин пламени','scroll','keeper','rare',2,4,5,{type:'poison',amount:5},0);
magic('reserve','Запас сил','hex','druid','rare',3,3,8,{type:'raiseHealth',amount:3},0);
magic('hex_vulnerability','Сглаз уязвимости','hex','keeper','legendary',3,4,5,{type:'incomingDamageMultiplier',amount:1,text:'Каждый выживший вражеский боец в области получает вдвое больше урона до конца своего ближайшего хода',multiplier:2,turns:1},8,'any');
magic('echo','Второе цветение','scroll','druid','epic',4,3,6,{type:'addHealing',amount:5},8);
magic('freeze','Стужа','hex','keeper','epic',3,3,7,{type:'freeze',amount:1,text:'Вражеский боец пропускает ближайшую атаку или действие поддержки'},0);
magic('restore','Круговорот','hex','druid','epic',2,4,8,{type:'bloom',amount:3},0);
magic('noHeal','Пепельные оковы','hex','keeper','epic',4,2,7,{type:'noHeal',amount:1,text:'Вражеский боец не может восстановить здоровье до конца своего ближайшего хода'},0);
magic('thorns','Терновая кожа','hex','druid','epic',3,3,8,{type:'thorns',amount:2,text:'До конца ближайшего хода врага возвращает атакующему бойцу # урона за каждое попадание. Отражение не вызывает ответное отражение'},0);
magic('strip','Лишение','hex','keeper','epic',2,4,7,{type:'wither',amount:3},0);
magic('protect','Перехват','hex','druid','epic',4,2,8,{type:'protect',amount:1,text:'Союзник примет следующий удар за бойца перед собой'},0);
magic('crystal_lane','Кристалл линии','crystal','','legendary',1,1,10,{type:'wholeLane',amount:1,text:'Все бойцы одной стороны в выбранной линии'},0);
magic('crystal_field','Кристалл поля','crystal','','legendary',1,1,10,{type:'wholeField',amount:1,text:'Обе армии и оба генерала. У генералов срабатывает только прямое действие'},0);
magic('army','Кристалл войска','crystal','','legendary',1,1,10,{type:'army',amount:1,text:'Все бойцы выбранной стороны во всех линиях, без генерала'},0);
magic('frontEnemies','Багровая призма','crystal','keeper','legendary',1,1,10,{type:'frontEnemies',amount:1,text:'Передний враг каждой занятой линии получает полное заклинание и −# к атаке на ход'},10);
magic('frontAllies','Солнце кроны','crystal','druid','legendary',1,1,10,{type:'frontAllies',amount:1,text:'Передний союзник каждой занятой линии получает полное заклинание и +# к атаке на ход'},10);
magic('hex_copy','Зеркало двойника','hex','','legendary',2,2,9,{type:'copyUnit',amount:1,text:'Создаёт копию каждого затронутого бойца на свободной соседней клетке его стороны'},0);
magic('bomb','Обугленная кукла','hex','keeper','legendary',4,3,7,{type:'bomb',amount:3,text:'Следующая гибель отмеченного врага до конца его хода наносит # урона соседним бойцам его стороны в линии. Не вызывает цепного взрыва'},0);
magic('seed','Семя бессмертия','hex','druid','legendary',4,4,8,{type:'seed',amount:1,text:'Союзный боец один раз переживает смертельный удар с # здоровьем. Не защищает генерала или от потери максимального здоровья'},0);
gear('C01','Меч надлома','sword',2,4,'damage',perk('weakenHit',1,'Первый удар снижает атаку цели на #'));
gear('C02','Копьё побега','sword',1,5,'damage',perk('behindHit',1,'Первый удар даёт +# к атаке союзнику позади'));
gear('U05','Пепельный панцирь','armor',3,3,'health',perk('retaliate',2,'При первом попадании в носителя атакующий теряет # атаки на следующий ход'));
gear('U06','Берёзовая кора','armor',3,3,'health',perk('rearLife',2,'При первом попадании в носителя союзник позади получает +# здоровья до конца следующего хода владельца'));
gear('U09','Печать тишины','necklace',2,2,'damage',perk('denyHeal',1,'Первый раненый носителем враг пропускает ближайшее лечение до конца своего хода'));
gear('U10','Тёплая почка','necklace',2,2,'health',perk('bud',1,'Первое полученное за ход лечение даёт носителю +# к атаке'));
gear('E01','Косарь сумерек','sword',2,5,'damage','splash','right','lifesteal',perk('strikePower',2,'+# урона основной цели'),'armor',perk('killWeaken',1,'первое убийство снижает атаку оставшихся врагов в линии на #'));
gear('E02','Лук змееловов','bow',3,4,'damage',perk('turnPoison',2,'Первый удар за ход даёт # яда'),'left','doubleHit',perk('strikePower',2,'+# урона основной цели'),'necklace',perk('killPoison',2,'После убийства отравить следующего врага на #'));
gear('E03','Посох двух ручьёв','staff',2,5,A,perk('staffPower',2,'+# к лечению'),'top',perk('firstShield',1,'Первая помощь даёт союзнику щит'),'magic','necklace',perk('share',1,'раз за ход ещё один раненый союзник той же линии получает половину фактического лечения'));
gear('E04','Молот надлома','sword',4,3,'damage',perk('firstBlow',2,'Первый удар наносит ещё # урона'),'bottom','splash',perk('weakenHit',2,'Первый удар снижает атаку на #'),'armor',perk('entryShield',1,'При выходе получить щит'));
gear('E05','Латы затмения','armor',3,3,'health',perk('lineDebuff',2,'Первый полученный урон снижает атаку всех врагов своей линии на #'),'right','regen',perk('turnGuard',1,'Первый удар за ход слабее на #'),'meleeArc',perk('killWeaken',1,'При первом убийстве снизить атаку врагов линии на #'));
gear('E06','Бастион корней','armor',3,3,'health',perk('shieldLine',1,'После первого полученного удара выжившие союзные бойцы этой линии получают щит'),'left','regen',perk('rearBoost',1,'При выходе +# к атаке союзнику позади'),'necklace',perk('frontShield',1,'При выходе на переднюю клетку получить щит'));
gear('E07','Доспех привратника','armor',4,3,'health',perk('intercept',1,'Первый раз принять удар вместо союзника позади'),'bottom',perk('entryShield',1,'При выходе получить щит'),perk('guardDamage',2,'Первый урон снижен на #'),'necklace',perk('guardAlly',1,'после перехвата дать щит защищённому бойцу'));
gear('E08','Мантия старого сада','armor',3,4,'health','magic','top',perk('entryHeal',2,'При выходе лечить бойца впереди на #'),'regen','support',perk('charger',2,'раз за ход лечение посохом усиливает следующее заклинание на #'));
gear('E09','Амулет раскола','necklace',3,2,'damage',perk('turnStrike',1,'Первая атака за ход наносит ещё # урона'),'any','doubleHit',perk('firstHitPoison',2,'Первое попадание накладывает # яда'),'meleeArc',perk('killShield',1,'первое убийство даёт щит'));
gear('E10','Песочные часы','necklace',2,3,'health',perk('guardHit',1,'Первый удар слабее на #'),'right','magic',perk('entryBoost',2,'При выходе дать союзнику впереди +# к атаке на ход'),'armor',perk('entryCharge',2,'При выходе следующее заклинание получает +# силы'));
gear('E11','Красный янтарь','necklace',2,2,'damage','lifesteal','top',perk('strikePower',1,'+# урона основной цели'),perk('killHeal',3,'Первое убийство лечит на #'),'meleeArc',perk('spill',1,'один раз за ход излишек вампиризма лечит союзника позади'));
gear('E12','Гнездо цикад','necklace',3,2,'health',perk('sting',2,'Первый удар по носителю даёт атакующему # яда'),'bottom','regen',perk('entryBoost',1,'При выходе союзник впереди получает +# к атаке на ход'),'ranged',perk('turnPoison',2,'Первое попадание за ход накладывает # яда'));
gear('L01','Лук безмолвия','bow',2,4,'damage',perk('silence',1,'Первая стрела за ход лишает выжившую цель атаки. Одну цель нельзя лишить атаки два хода подряд'),'left','doubleHit',perk('strikePower',2,'+# урона основной цели'),'armor',perk('shieldLine',1,'Первое попадание по носителю даёт щит его линии'));
gear('L02','Посох весны','staff',2,4,A,perk('encore',1,'Раз за ход фактическое лечение бойца впереди даёт ему дополнительную атаку без цепочки'),'top','magic',perk('healBoost',2,'При лечении дать цели +# к атаке на ход'),'necklace',perk('shieldLine',1,'Первое попадание по носителю даёт щит его линии'));
gear('L03','Зеркальная сабля','sword',2,5,'damage','lifesteal','right','splash',perk('firstBlow',2,'Первый удар наносит +# урона'),'necklace',perk('mirror',1,'при выходе создать рядом одну копию без повторного призыва'));
gear('L04','Тетива грозы','bow',3,4,'damage','doubleHit','bottom',perk('firstBlow',3,'Первый удар наносит ещё # урона'),'magic','armor',perk('lightning',1,'раз за ход при добивании ударить на половину атаки по переднему бойцу соседней линии'));
gear('L05','Последний рубеж','armor',4,4,'health',perk('entryShield',1,'При выходе получить щит'),'bottom','regen',perk('guardDamage',3,'Первый полученный урон снижен на #'),'necklace',perk('generalGuard',1,'раз за бой перехватить удар по своему генералу с открытой линии'));
gear('L06','Плащ спор','armor',3,4,'health',perk('sting',3,'Первое попадание в носителя даёт атакующему # яда'),'left','regen',perk('turnGuard',2,'Первый удар за ход слабее на #'),'ranged',perk('entryShield',1,'При выходе получить щит'));
gear('L07','Риза зарницы','armor',4,3,'health','magic','top',perk('castHeal',3,'Первое заклинание владельца лечит носителя на #'),'regen','support',perk('prayer',3,'после первого лечения посохом следующее заклинание восстанавливает ещё # здоровья всем союзным бойцам в линии носителя'));
gear('L08','Неподвижная гора','armor',3,5,'health',perk('turnGuard',1,'Урон от первого удара за ход снижен на #'),'right',perk('entryShield',1,'При выходе получить щит'),'regen','meleeArc',perk('survive',1,'один раз вместо гибели от атаки остаться с # здоровьем и потерять следующую атаку'));
gear('L09','Глаз роя','necklace',3,3,'damage',perk('turnPoison',2,'Первый удар за ход даёт # яда'),'top','doubleHit',perk('strikePower',2,'+# урона основной цели'),'ranged',perk('turnStrike',2,'Первая атака за ход наносит ещё # урона'));
gear('L10','Медальон жатвы','necklace',3,2,'damage','lifesteal','right','splash',perk('healKill',2,'Убийство лечит на #'),'meleeArc',perk('harvest',1,'при первом убийстве провести одну дополнительную атаку по новой передней цели, если она есть'));
gear('L11','Око корней','necklace',2,3,'health',perk('receiveShield',1,'При первом лечении получить щит'),'left','magic','regen','armor',perk('shieldLine',1,'Первое попадание по носителю даёт щит его линии'));
gear('L12','Ветка времени','necklace',1,5,'health',perk('entryBoost',2,'При выходе дать союзнику впереди +# к атаке на ход'),'any','regen','magic','support',perk('revive',1,'один раз вернуть смертельно раненого союзника впереди с # здоровьем до удаления с поля. Призыв не повторять'));

// Одно свойство на предмет. Название направления связывает вещи с разными картами.
function charms(path,type,names,values,text,stat) {
  names.forEach((name,i)=>{
    const id=['C','U','R'][i]+'_'+type;
    gear(id,name,'necklace',2,2+i,stat,perk(type,values[i],text));
    c.equipment.at(-1).path=path;
  });
}
charms('Яд','venom',['Ядовитый шип','Зуб гадюки','Жало мантикоры'],[1,2,4],'Каждое попадание по бойцу накладывает яд +#',A);
charms('Двойной удар','doubleHit',['Два лезвия','Парные клыки','Танец клинков'],[15,30,50],'Шанс повторить атаку +#%',A);
charms('Вампиризм','lifesteal',['Капля крови','Кровавый рубин','Сердце ночи'],[15,30,50],'Восстанавливает #% нанесённого урона',Z);
charms('Маг','focus',['Искра маны','Лунный самоцвет','Звезда мага'],[1,2,3],'На поле даёт +# к силе заклинаний, усилений и ослаблений',Z);
charms('Рассечение','splash',['Серп','Лезвие бури','Секира жатвы'],[20,40,65],'Остальные враги линии получают #% атаки',A);

function rune(path,id,name,school,rarity,type,amount,category='scroll') {
  magic(id,name,category,school,rarity,2,2,school===life?6:5,{type,amount});
  c.artifacts.at(-1).path=path;
}
rune('Отравление','toxin','Ядовитый сок',fire,'common','poison',2);
rune('Отравление','venomDrop','Змеиный яд',fire,'uncommon','poison',4);
rune('Отравление','toxicBomb','Ядовитая бомба',fire,'rare','multiplyPoison',2,'hex');
rune('Ледяная линия','sleet','Изморозь',fire,'common','lowerAttack',2);
rune('Ледяная линия','frost','Ледяной плен',fire,'rare','freeze',1,'hex');
rune('Ледяная линия','iceLane','Русло льда','','epic','wholeLane',1,'crystal');
rune('Молния','arcSpark','Разряд',fire,'common','chain',2);
rune('Молния','arcBolt','Цепная молния',fire,'uncommon','chain',4);
rune('Молния','arcStorm','Гроза',fire,'rare','chain',7);
rune('Цветение','budSong','Песнь бутона',life,'common','raiseHealth',3);
rune('Цветение','sunleaf','Лист солнца',life,'uncommon','raiseAttack',3);
rune('Цветение','summer','Вечное лето',life,'rare','bloom',4);
rune('Терновая стена','thornbud','Колючка',life,'common','thorns',2);
rune('Терновая стена','thornbark','Колючая кора',life,'uncommon','moss',4);
rune('Терновая стена','thorncrown','Терновый венец',life,'rare','thorns',6,'hex');
