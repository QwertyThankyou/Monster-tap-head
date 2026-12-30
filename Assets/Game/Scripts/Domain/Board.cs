using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public partial class Unit
    {
        public string Name, Role;
        public bool Hostile;
        public int Row = -1, Col = -1, Hp, Max, Damage;
        public Enemy Type;
        public int Poison, Sleep, Digest, Weak, WeakTime, CloudTime, Boost, Growth, Rally;
        public float Cloud;
        public int Inspiration, Ward, Shield, Vulnerable, Multiplier;
        public int Lifesteal, DoubleHit, Splash, Magic, Regen;
        public bool Mirror, Arc;
        public int CoverDamage, PoisonedArrow, PoisonedHit, FirstArrowPoison, FirstHitPoison, Cleanse, TurnPoison, KillPoison;
        public bool EntryShield, ShieldAhead, Fired, HitOnce, Killed;
        public int GuardMelee, GuardArrow, GuardHit, GuardSpell, GuardPoison, BreakHeal, Rescue;
        public int FirstRecovery, Dew, EntryHeal, EntryCure, EntryBoost, HealCure, FirstCure;
        public int WoundedShot, PoisonFang, Hunter, Wounded, FirstBlow, KillHeal, KillBoost, NextBoost;
        public int Reflect, ThornPoison, StaffPower, SelfCare, FirstBoost, HealBoost;
        public int Charger, Charged, EntryCharge, CastHeal, TempMax, TempHp;
        public bool OnEntryShield, FrontShield, OverhealShield, Purify, FullShield, FirstShield;
        public int SupportPower(Config c) => Attack+c.combat.supportHealing+StaffPower;
        public int InspirationPower(Config c) => (SupportPower(c)+c.combat.supportDivisor-1)/c.combat.supportDivisor;
        public int Attack => Role=="wall" ? 0 : Math.Max(0, (int)((Damage + Inspiration + Rally + Boost - Weak - Penalty) * (1 - Cloud)));
        public bool Alive => Hp > 0;
        public bool General => Row < 0;
        public Unit(string name, string role, int hp, int damage)
        {
            Name = name;
            Role = role;
            Hp = Max = hp;
            Damage = damage;
        }
    }

    // Глубина у обеих сторон отсчитывается от линии соприкосновения.
    public class Board
    {
        public readonly Size Size;
        readonly List<Unit> all = new List<Unit>();
        readonly Battle owner;
        public Board(Size size,Battle battle=null) { Size = size; owner=battle; }
        public IEnumerable<Unit> Side(bool enemy) => all.Where(u => u.Alive && u.Hostile == enemy)
            .OrderBy(u => u.Row).ThenBy(u => u.Col);
        public IEnumerable<Unit> Line(bool enemy, int row) => Side(enemy).Where(u => u.Row == row);
        public Unit First(bool enemy, int row) => Line(enemy, row).FirstOrDefault();
        public Unit At(bool enemy, int row, int col) => all.Find(u => u.Alive && u.Hostile == enemy && u.Row == row && u.Col == col);
        public bool Free(bool enemy, int row, int col, string role)
        {
            if (row < 0 || col < 0 || row >= Size.height || col >= Size.length || At(enemy, row, col) != null) return false;
            var ranks=role=="ranged"?Size.ranged:role=="melee"?Size.melee:
                role=="support"?Size.support:Size.wall;
            return ranks.Contains(col+1);
        }

        public void Add(Unit u, bool enemy, int row, int col, bool summoned = false)
        {
            if (!Free(enemy, row, col, u.Role)) throw new InvalidOperationException("Недоступная клетка");
            u.Owner=owner;
            u.Fresh=true;
            u.Hostile = enemy;
            u.Row = row;
            u.Col = col;
            all.Add(u);
        }

        public int Adjacent(Unit u)
        {
            foreach (var col in new[] { u.Col + 1, u.Col - 1 })
                if (Free(u.Hostile, u.Row, col, u.Role)) return col;
            return -1;
        }
    }
}
