using System;

namespace Garden
{
    // Только данные из src/config.js. Поля сериализуются Unity JsonUtility.
    [Serializable] public class Config
    {
        public PowerSpec power;
        public PrisonSpec prison;
        public PrestigeSpec[] prestige;
        public Progression progression;
        public BoardSpec board;
        public HandSpec hand, enemyHand;
        public StartSpec spell;
        public GrowthSpec foundations;
        public SchoolSpec[] schools;
        public RunSpec run;
        public CombatSpec combat;
        public DustSpec dust;
        public CampSpec camp;
        public GridSpec inventory;
        public ShopSpec shop;
        public ChestSpec chest, secondChest;
        public EventSpec sanctuary;
        public EventSpec[] events;
        public BastionSpec bastion;
        public EquipmentSpec[] equipment;
        public Preset[] presets;
        public DemoSpell demoSpell;
        public Shape[] shapes;
        public Rarity[] rarities;
        public Weights dungeon1;
        public Modifier[] modifiers;
        public Skill[] skills;
        public Basis[] bases;
        public Artifact[] artifacts;
        public Enemy[] enemyCards;
        public Stats[] enemyStats;
        public General[] generals;
        public Strategy[] strategies;
        public Encounter[] encounters;
        public Poison poison;
    }

    [Serializable] public class EventSpec
    {
        public string id, title, story;
        public EventAnswer[] answers;
    }
    [Serializable] public class EventAnswer
    {
        public int dust, hp, count, chance;
        public string sacrifice;
        public EventOutcome success, failure;
    }
    [Serializable] public class EventOutcome
    {
        public int dust, hp, refresh, drafts;
        public bool restore;
        public bool expand;
        public string prize;
    }

    [Serializable] public class BastionSpec
    {
        public string grade;
        public int targetHealth, trialRow;
        public Placement[] items;
    }
    [Serializable] public class Placement { public string id; public int x, y, rotation; }
    [Serializable] public class Preset { public string name; public bool doll, expanded; public Placement[] items; }
    [Serializable] public class DemoSpell { public string[] shared; public string keeper, druid; }
    [Serializable] public class Perk { public string type, text; public int amount; }
    [Serializable] public class EquipmentSpec
    {
        public int level; public string school;
        public string path, id, name, basis, stat, wall, neighbor, grade;
        public Perk[] perks;
    }

    [Serializable] public class PrestigeSpec
    {
        public string name;
        public int health, damage, xp, firstShield;
        public int Experience(Encounter room) => (room.xp*xp+50)/100;
        public int Shield(string room) => room=="elite" || room=="boss" ? firstShield : 0;
    }

    [Serializable] public class PrisonSpec { public string[] inmates; public int backlash; }
    [Serializable] public class PowerSpec { public int start, finish, secondBoss, secondGear;
        public float unitDamageShare;
        public double At(int depth,int length,bool second=false) => (second?finish:start)+
            (length<=1?0:(finish-start)*Math.Min(depth,length-1)/(double)(length-1)); }
    [Serializable] public class Size { public int height, length; public int[] melee, ranged, support, wall; }
    [Serializable] public class BoardSpec { public Size standard, tutorial; }
    [Serializable] public class HandSpec { public int drawPerTurn, limit; public bool discardAtEnd, reshuffleOnDemand; }
    [Serializable] public class StartSpec { public string targeting; }
    [Serializable] public class GrowthSpec
    {
        public int xpPerBattle, soulInterval, soulPower, soulGain;
        public int[] bodyThresholds;
    }
    [Serializable] public class SchoolSpec
    {
        public string id, name, body, soul, scroll, starterItem;
        public bool healing;
        public int attack, health, attackGain, healthGain;
        public string[] weapons, spellKit;
    }
    [Serializable] public class Stage { public string[] rooms; }
    [Serializable] public class RunSpec
    {
        public int health, creatures, spells, rewardCount;
        public string tutorialEnemy;
        public string[] starter;
        public Stage[] route, secondRoute;
        public RoadSpec road;
    }
    [Serializable] public class CombatSpec
    {
        public int chainTargets, poisonSeed, minHit, supportHealing, supportDivisor, weaken, weakenTurns, bardBonus, guardHealth, poisonStacks,
            cloudTurns, lowDamage, mediumDamage;
        public float swordArc, actionSeconds, abilitySeconds;
    }
    [Serializable] public class DustSpec { public int creatureCost, spellCost, salvageYield; }
    [Serializable] public class GridSpec { public int size, upgraded, spellSize, spellUpgraded; }
    [Serializable] public class Shape { public string id; public int w, h, icon; }
    [Serializable] public class ShopSpec { public int[] prices; public int freeRefresh, refresh, slots, top; }
    [Serializable] public class CampSpec { public float healFraction; }
    [Serializable] public class Rarity { public string id, m, n; public int health, damage, count; public bool special; }
    [Serializable] public class Weights
    {
        public int[] normal, late, elite, eliteMagic, boss;
        public int[] For(string room) => room == "boss" ? boss : room == "elite" ? elite : normal;
    }
    [Serializable] public class Modifier { public string id, name; public int[] percent; public int minHeal; }
    [Serializable] public class Skill { public string id, name; }
    [Serializable] public class Basis { public string id, name, gender, category, attack; public string[] stats; }
    [Serializable] public class Artifact { public int level; public string path, id, name, category, grade, school, wall; public Effect[] effects; }
    [Serializable] public class Effect { public string type, text; public int amount, multiplier, turns, attacks; }
    [Serializable] public class Stats { public string id; public int health, damage; }
    [Serializable] public class Enemy
    {
        public string id, name, kind, target, effect, summon, damage;
        public bool fixedStats, magicImmune, consumesAllPoison;
        public int healthBonus, damageBonus, freezeTurns, stunTurns, digestTurns, weakenTurns, spellDamagePerLivingTurn;
        public float attackReduction, damagePerConsumedStack;
    }
    [Serializable] public class Entry { public string card; public int copies; }
    [Serializable] public class General { public bool second; public string id, name, room, strategy; public int tier; public Entry[] deck; }
    [Serializable] public class Strategy { public string id, name; public int belowHpPercent; public string[] priorities, defensive; }
    [Serializable] public class Encounter { public int tier, health, dust, xp; public string room; }
    [Serializable] public class Poison { public int damagePerStack; public float remainingFraction; }
}
