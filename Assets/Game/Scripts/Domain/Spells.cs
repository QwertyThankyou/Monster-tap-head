using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public partial class Battle
    {
        public int Power(Card spell, Unit target=null)
        {
            int amount=spell.Power(c)+Field.Side(false).Sum(u=>u.Charged+u.EntryCharge);
            if (target!=null && !target.General)
            {
                foreach (var e in spell.Effects)
                {
                    if (e.type=="fullDamage" && !spell.Healing && target.Hp==target.Max ||
                        e.type=="soloDamage" && !spell.Healing && !Allies(target).Any(a=>a!=target) ||
                        e.type=="rearDamage" && !spell.Healing && Behind(target)!=null ||
                        e.type=="blade" && !spell.Healing && target.Attack>target.Hp ||
                        e.type=="freshHeal" && spell.Healing && target.Fresh ||
                        e.type=="rearHeal" && spell.Healing && Ahead(target)!=null ||
                        e.type=="frontHeal" && spell.Healing && Ahead(target)==null ||
                        e.type=="woundedDamage" && !spell.Healing && target.Hp<target.Max ||
                        e.type=="criticalHeal" && spell.Healing && target.Hp*2<target.Max ||
                        e.type==(spell.Healing?"shieldHeal":"shieldDamage") && target.Shield>0 ||
                        e.type==(spell.Healing?"poisonHeal":"poisonDamage") && target.Poison>0)
                        amount+=e.amount;
                }
            }
            return amount*(100+Field.Side(false).Sum(u=>u.Magic))/100;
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
            if (!card.Healing || target.Hp<target.Max && !target.NoHeal && !target.Deny) return true;
            if (!target.General && !target.Hostile && (card.Targeting(c)=="frontAllies" ||
                card.Effects.Any(e=>e.type=="bloom" || e.type=="dew" || e.type=="moss" ||
                    e.type=="thorns" || e.type=="seed" || e.type=="protect" || e.type=="reserve" ||
                    e.type=="wake" && (target.Sleep>0 || target.Silencer!=null) ||
                    e.type=="restore" && (target.Penalty+target.Weak>0 || target.Boost<0 || target.TempMax<0 || target.Cloud>0) ||
                    e.type=="echo" && Behind(target)!=null && Behind(target).Hp<Behind(target).Max))) return true;
            return !target.General && card.Effects.Any(e=>e.type=="blockAttacks" ||
                e.type=="incomingDamageMultiplier" && target.Hostile || e.type=="copyUnit" && Field.Adjacent(target)>=0 ||
                !target.Hostile && (e.type=="raiseAttack" || e.type=="raiseHealth" ||
                    target.Poison>0 && (e.type=="cleanse" || e.type=="purify")));
        }

        IEnumerable<Unit> Army(bool enemy) => Field.Side(enemy).Concat(new[] { enemy ? Boss : Hero });

        public bool Legal(Card card, bool enemy, int row, int col, bool aimEnemy) =>
            !Busy && IsTarget(card, enemy, row, col, aimEnemy);

        bool IsTarget(Card card, bool enemy, int row, int col, bool aimEnemy)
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
                    if (enemy!=aimEnemy || mode=="firstInLane" && target!=Field.First(enemy,row)) return false;
                }
                else if (!Recipients(card,target).Contains(target)) return false;
            }
            return Recipients(card,target).Any(unit=>Applies(card,unit));
        }

        public bool Playable(Card card) => !Busy && HasTarget(card);

        bool HasTarget(Card card)
        {
            if (IsTarget(card, true, -1, -1, true) || IsTarget(card, false, -1, -1, false)) return true;
            for (int row = 0; row < Field.Size.height; row++)
                for (int col = 0; col < Field.Size.length; col++)
                    if (IsTarget(card, false, row, col, false) || IsTarget(card, true, row, col, true)) return true;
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
            var effects=spell.Effects.ToArray();
            foreach (var hit in targets)
            {
                var u=hit.unit;
                int excess=hit.power-(u.Max-u.Hp);
                bool allowed=!u.NoHeal && !u.Deny;
                total += healing ? Heal(u,hit.power) : Hurt(u,hit.power);
                if (allowed && healing && excess>0 && !u.Hostile && !u.General)
                    u.Temporary(System.Math.Min(excess,effects.Where(e=>e.type=="reserve").Sum(e=>e.amount)));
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
                            case "mute": if (u.Role=="support") u.Sleep=System.Math.Max(u.Sleep,effect.amount); break;
                            case "freeze": u.Frozen=true; u.Sleep=System.Math.Max(u.Sleep,effect.amount); break;
                            case "noHeal": u.NoHeal=true; break;
                            case "strip": u.Boost=System.Math.Min(0,u.Boost); break;
                            case "bomb": u.Bomb=effect.amount; break;
                        }
                    }
                    else
                    {
                        switch(effect.type)
                        {
                            case "dew": u.Delayed.Add(effect.amount); break;
                            case "moss": u.Moss+=effect.amount; break;
                            case "wake": u.Sleep=0; u.Frozen=false; u.Silencer=null; break;
                            case "restore":
                                u.Weak=u.WeakTime=u.CloudTime=u.Penalty=u.LaterPenalty=0;
                                u.Cloud=0; u.Boost=System.Math.Max(0,u.Boost);
                                if (u.TempMax<0) u.Temporary(-u.TempMax);
                                break;
                            case "thorns": u.Thorns=effect.amount; break;
                            case "protect": u.Protect=true; break;
                            case "seed": u.Seed=effect.amount; break;
                        }
                    }
                    if (effect.type == "blockAttacks") u.Shield = effect.attacks;
                    if (effect.type=="poison" && u.Hostile) u.Poison+=effect.amount;
                    if (effect.type=="cleanse" && !u.Hostile) u.Poison=System.Math.Max(0,u.Poison-effect.amount);
                    if (effect.type=="purify" && !u.Hostile) u.Poison=0;
                    if (effect.type=="removeShield" && u.Hostile) BreakShield(u);
                    if (effect.type == "incomingDamageMultiplier" && u.Hostile)
                    {
                        u.Multiplier = effect.multiplier;
                        u.Vulnerable = effect.turns;
                    }
                }
            }
            foreach(var effect in effects.Where(e=>e.type=="echo"))
                foreach(var hit in targets.Where(h=>h.unit.Alive && !h.unit.General && !h.unit.Hostile))
                {
                    var rear=Behind(hit.unit);
                    if (rear!=null && rear.Type?.magicImmune!=true) total+=Heal(rear,spell.Core.Power);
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
