using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public partial class Battle
    {
        public int Power(Card spell, Unit target=null)
        {
            int amount=spell.Power(c)+Field.Side(false).Sum(u=>u.Charged+u.EntryCharge);
            return Empower(amount);
        }

        int Empower(int value)
        {
            var allies=Field.Side(false).ToArray();
            return (value+allies.Sum(u=>u.Bonus("focus")))*(100+allies.Sum(u=>u.Magic))/100;
        }

        // Для подсказок и розыгрыша используем одинаковую силу до расходования зарядов.
        public Effect[] SpellEffects(Card card)
        {
            return card.Effects.Select(e=>{
                switch(e.type)
                {
                    case "lowerAttack": case "raiseAttack": case "lowerHealth": case "raiseHealth":
                    case "bloom": case "wither": case "mark": case "moss":
                    case "burn": case "dew": case "thorns": case "chain": case "bomb":
                        return new Effect{type=e.type,amount=Empower(e.amount)};
                    default: return e;
                }
            }).ToArray();
        }

        IEnumerable<Unit> Chain(Unit start,Unit[] direct)
        {
            var pool=Field.Side(true).Where(u=>u.Type?.magicImmune!=true && !direct.Contains(u)).ToList();
            var last=start;
            for(int i=0;i<c.combat.chainTargets && pool.Count>0;i++)
            {
                last=pool.OrderBy(u=>System.Math.Abs(u.Row-last.Row)+System.Math.Abs(u.Col-last.Col)).First();
                pool.Remove(last);
                yield return last;
            }
        }
        IEnumerable<Unit> Recipients(Card spell, Unit target)
        {
            switch (spell.Targeting(c))
            {
                case "army": return Field.Side(target.Hostile);
                case "strongest": return Field.Line(true,target.Row).OrderByDescending(a=>a.Attack).Take(1);
                case "injured": return Field.Line(false,target.Row).OrderByDescending(a=>a.Max-a.Hp).Take(1);
                case "frontEnemies": return Field.Side(true).GroupBy(a=>a.Row).Select(g=>g.First());
                case "frontAllies": return Field.Side(false).GroupBy(a=>a.Row).Select(g=>g.First());
                case "wholeField": return Army(false).Concat(Army(true));
                case "wholeLane": return Field.Line(target.Hostile,target.Row);
                default: return new[] { target };
            }
        }

        bool Applies(Card card, Unit target)
        {
            if (target.Type?.magicImmune==true) return false;
            if (!card.Healing) return true;
            return target.Hp<target.Max && !target.NoHeal && !target.Deny ||
                !target.General && card.Effects.Any(e=>e.type=="blockAttacks" || e.type=="copyUnit" ||
                    !target.Hostile && (e.type=="raiseAttack" || e.type=="raiseHealth" || e.type=="bloom" || e.type=="thorns" || e.type=="moss"));
        }

        IEnumerable<Unit> Army(bool enemy) => Field.Side(enemy).Concat(new[] { enemy ? Boss : Hero });

        public bool Legal(Card card, bool enemy, int row, int col) =>
            !Busy && IsTarget(card, enemy, row, col);

        bool IsTarget(Card card, bool enemy, int row, int col)
        {
            if (Finished || card == null || !card.Assembled || Used(card)) return false;
            if (!card.Spell) return !enemy && Field.Free(false, row, col, card.Role);
            var target = row < 0 ? (enemy ? Boss : Hero) : Field.At(enemy, row, col);
            if (target == null || target.Type?.magicImmune == true) return false;
            var mode = card.Targeting(c);
            if (mode!="singleTarget" && mode!="wholeField")
            {
                if (row<0) return false;
                if (mode=="firstInLane" || mode=="wholeLane" || mode=="army")
                {
                    if (mode=="firstInLane" && target!=Field.First(enemy,row)) return false;
                }
                else if (!Recipients(card,target).Contains(target)) return false;
            }
            return Recipients(card,target).Any(unit=>Applies(card,unit));
        }

        public bool Playable(Card card) => !Busy && HasTarget(card);

        bool HasTarget(Card card)
        {
            if (IsTarget(card, true, -1, -1) || IsTarget(card, false, -1, -1)) return true;
            for (int row = 0; row < Field.Size.height; row++)
                for (int col = 0; col < Field.Size.length; col++)
                    if (IsTarget(card, false, row, col) || IsTarget(card, true, row, col)) return true;
            return false;
        }

        internal bool Copy(Unit u)
        {
            if (u.General || !u.Alive) return false;
            int col = Field.Adjacent(u);
            if (col < 0) return false;
            Field.Add(u.Duplicate(), u.Hostile, u.Row, col, true);
            return true;
        }

        internal Beat Cast(Card spell, Unit target)
        {
            if (spell.Core == null) throw new System.InvalidOperationException("Для розыгрыша нужна душа");
            var targets=Recipients(spell,target).Where(u=>u.Type?.magicImmune!=true).Select(u=>new {unit=u,power=Power(spell,u)}).ToArray();
            bool healing = spell.Healing;
            int total = 0;
            foreach(var owner in Field.Side(false))
            {
                owner.Charged=owner.EntryCharge=0;
            }
            var effects=SpellEffects(spell);
            int arcs=effects.Where(e=>e.type=="chain").Sum(e=>e.amount);
            if(arcs>0 && target.Hostile && !target.General)
                foreach(var other in Chain(target,targets.Select(t=>t.unit).ToArray())) total+=Hurt(other,arcs);
            foreach (var hit in targets)
            {
                var u=hit.unit;
                if (healing) total+=Heal(u,hit.power);
                else total+=Hurt(u,hit.power);
            }
            foreach (var hit in targets)
            {
                var u=hit.unit;
                if (!u.Alive || u.General) continue;
                int health=0;
                foreach (var effect in effects)
                {
                    bool pair=effect.type==(u.Hostile?"wither":"bloom");
                    if (pair || effect.type==(u.Hostile?"lowerAttack":"raiseAttack"))
                    {
                        if (u.Hostile) u.Penalty+=effect.amount;
                        else u.Boost+=effect.amount;
                    }
                    if (pair || effect.type==(u.Hostile?"lowerHealth":"raiseHealth")) health+=u.Hostile?-effect.amount:effect.amount;
                }
                u.Temporary(health);
                if (!u.Alive) { Damaged(u,false,false); continue; }
                if (spell.Targeting(c)=="frontEnemies") u.Penalty+=spell.Crystal.Spell.effects[0].amount;
                if (spell.Targeting(c)=="frontAllies") u.Boost+=spell.Crystal.Spell.effects[0].amount;
                if (!u.Alive) continue;
                foreach (var effect in effects)
                {
                    if (u.Hostile)
                    {
                        switch(effect.type)
                        {
                            case "burn": u.Delayed.Add(-effect.amount); break;
                            case "mark": u.Mark+=effect.amount; break;
                            case "freeze": u.Frozen=true; u.Sleep=System.Math.Max(u.Sleep,effect.amount); break;
                            case "noHeal": u.NoHeal=true; break;
                            case "bomb": u.Bomb=effect.amount; break;
                        }
                    }
                    else
                    {
                        switch(effect.type)
                        {
                            case "dew": u.Delayed.Add(effect.amount); break;
                            case "moss": u.Moss+=effect.amount; break;
                            case "thorns": u.Thorns=System.Math.Max(u.Thorns,effect.amount); break;
                            case "protect": u.Protect=true; break;
                            case "seed": u.Seed=effect.amount; break;
                        }
                    }
                    if (effect.type == "blockAttacks") u.Shield = effect.attacks;
                    if (effect.type=="poison" && u.Hostile) u.Poison+=effect.amount;
                    if (effect.type == "incomingDamageMultiplier" && u.Hostile)
                    {
                        u.Multiplier = effect.multiplier;
                        u.Vulnerable = effect.turns;
                    }
                }
                if(u.Hostile)
                    foreach(var amp in effects.Where(e=>e.type=="multiplyPoison"))
                        u.Poison=u.Poison>0 ? u.Poison*amp.amount : c.combat.poisonSeed;
            }
            foreach(var owner in Field.Side(false).ToArray())
            {
                Heal(owner,owner.CastHeal);
                owner.CastHeal=0;
                if (owner.Prayer>0)
                {
                    foreach(var ally in Allies(owner)) Heal(ally,owner.Prayer);
                    owner.Prayer=0;
                }
            }
            foreach(var hit in targets)
                foreach(var effect in effects.Where(e=>e.type=="copyUnit")) Copy(hit.unit);
            return new Beat((healing ? "Исцеление   +" : "Заклинание   −") + total, Hero, target);
        }
    }
}
