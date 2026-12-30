using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public enum BattleSignal { None, Rally, Channel, Guard, Weaken }

    // Одна запись соответствует одному видимому шагу разрешения хода.
    public class Beat
    {
        public readonly Unit Source, Target;
        public readonly string Text;
        public readonly BattleSignal Signal;
        public Beat(string text, Unit source = null, Unit target = null, BattleSignal signal = BattleSignal.None)
        {
            Signal = signal;
            Text = text;
            Source = source;
            Target = target;
        }
    }

    public partial class Battle
    {
        readonly Config c;
        readonly Random rng;
        public readonly Board Field;
        public readonly Unit Hero, Boss;
        public readonly General Opponent;
        public bool Finished => !Hero.Alive || !Boss.Alive;
        public bool Won => !Hero.Alive ? false : !Boss.Alive;
        public int Round { get; private set; } = 1;
        public bool Busy { get; private set; }

        readonly double strength;
        readonly PrestigeSpec mode;
        public int Strength => (int)Math.Round(strength,MidpointRounding.AwayFromZero);
        int ScaleStat(int value, bool damage = false)
        {
            // Не округлять ни мощность ряда, ни характеристику до применения престижа.
            decimal bonus = ((decimal)strength - 100) * (damage ? (decimal)c.power.unitDamageShare : 1m);
            int percent=damage ? mode.damage : mode.health;
            return (int)Math.Round(value*(100+bonus)*percent/10000m, MidpointRounding.AwayFromZero);
        }

        public Battle(Config config, Random random, General opponent, int health, bool tutorial, int depth = 0, SchoolSpec school = null,int? length=null,PrestigeSpec mode=null)
        {
            c = config;
            this.mode=mode??c.prestige[0];
            rng = random;
            Opponent = opponent;
            strength = c.power.At(depth,length??c.run.route.Length);
            Field = new Board(tutorial ? c.board.tutorial : c.board.standard,this);
            Hero = new Unit((school ?? c.schools[0]).name, "general", c.run.health, 0) { Hp = health };
            Boss = new Unit(opponent.name, "general", ScaleStat(c.encounters.First(e => e.room == opponent.room && e.tier == opponent.tier).health), 0) { Hostile = true };
        }

        public Unit Target(Unit u) => Field.First(!u.Hostile, u.Row) ?? (u.Hostile ? Hero : Boss);

        static void BreakShield(Unit u)
        {
            if (u.Shield==0) return;
            u.Shield=0;
            u.PrestigeShield=false;
            Heal(u,u.BreakHeal);
            u.BreakHeal=0;
            u.Owner?.Broken(u);
        }

        internal static int MagicHurt(Unit u,int amount)
        {
            int damage=Hurt(u,amount-u.GuardSpell);
            u.GuardSpell=0;
            return damage;
        }

        internal static int Hurt(Unit target, int amount, bool attack = false, bool arrow = false,bool bypass=false,bool explosion=false)
        {
            if (!target.Alive) return 0;
            if (attack && !bypass && target.Shield > 0) { BreakShield(target); return 0; }
            if (attack)
            {
                amount+=target.Mark-target.Moss-target.Once("turnGuard");
                target.Mark=target.Moss=0;
                amount-=target.GuardHit+(arrow?target.GuardArrow:target.GuardMelee);
                target.GuardHit=0;
                if (arrow) target.GuardArrow=0;
                else target.GuardMelee=0;
            }
            if (amount>0) amount-=target.Take("guardDamage");
            if (target.Vulnerable > 0) amount *= target.Multiplier;
            int dealt = Math.Min(target.Hp, Math.Max(0, amount));
            if (target.TempHp>0) target.TempHp=Math.Max(0,target.TempHp-dealt);
            target.Hp -= dealt;
            if (dealt>0) target.Owner?.Damaged(target,attack,explosion);
            if (target.Alive && target.Rescue>0 && target.Hp*2<target.Max && (target.Hp+dealt)*2>=target.Max)
            {
                Heal(target,target.Rescue);
                target.Rescue=0;
            }
            return dealt;
        }

        internal static int Heal(Unit target, int amount)
        {
            if (!target.Alive || amount<=0 || target.Hp>=target.Max) return 0;
            if (target.NoHeal) return 0;
            if (target.Deny) { target.Deny=false; return 0; }
            target.Boost+=target.Once("bud");
            if (target.Take("receiveShield")>0) target.Shield=1;
            int gain = Math.Min(target.Max - target.Hp, amount+target.FirstRecovery);
            target.FirstRecovery=0;
            if (target.Purify) { target.Poison=0; target.Purify=false; }
            target.Hp += gain;
            return gain;
        }

        internal void Weaken(Unit u, int turns)
        {
            if (u == null || u.General) return;
            u.Weak = c.combat.weaken;
            u.WeakTime = Math.Max(u.WeakTime, turns);
        }

        Beat Support(Unit u)
        {
            var ally = Field.First(u.Hostile, u.Row);
            if (u.Type?.id == "bard")
            {
                Weaken(Field.First(!u.Hostile, u.Row), u.Type.weakenTurns);
                if (ally != null && ally.Col < u.Col) ally.Boost += c.combat.bardBonus;
                return new Beat(u.Name + " меняет силу передних бойцов", u, ally);
            }
            if (ally == null || ally.Col >= u.Col) return new Beat(u.Name + " ждёт союзника впереди", u);
            ally=Ahead(u);
            int gain=Heal(ally,u.Attack+c.combat.supportHealing+u.StaffPower);
            string note="";
            if (gain>0)
            {
                ally.Poison=Math.Max(0,ally.Poison-u.FirstCure-u.HealCure);
                ally.Boost+=u.FirstBoost+u.HealBoost;
                u.FirstCure=u.FirstBoost=0;
                bool full=u.FullShield && ally.Hp==ally.Max;
                if (u.FirstShield || full) { ally.Shield=1; note+="   •   Щит"; }
                u.FirstShield=false;
                if (full) u.FullShield=false;
                u.Charged=u.Charger;
                if (u.Charged>0) note+="   •   Магия +"+u.Charged;
                Staff(u,ally,gain);
                Heal(u,u.SelfCare);
            }
            return new Beat(u.Name+" лечит "+ally.Name+" на "+gain+note,u,ally);
        }

        int Strike(Unit u, Unit victim, int power, bool secondary=false,bool bypass=false)
        {
            var type = u.Type;
            bool eat = type?.effect == "devour" && !victim.General;
            bool collect = type != null && type.consumesAllPoison && victim.Poison > 0;
            if (collect) power = (int)(victim.Poison * type.damagePerConsumedStack);
            if (eat) power = victim.Hp;
            if (secondary) victim=Intercept(victim);
            if (u.Weak+u.Penalty>0 || u.Cloud>0) power-=victim.Take("weakGuard");
            int dealt = Hurt(victim,power,true,u.Role=="ranged",bypass);
            if (dealt>0 && !secondary && !victim.General) OnHit(u,victim);
            if (dealt<=0 || victim.General || secondary) return dealt;
            if (u.Role=="melee" && victim.Reflect>0)
            {
                Hurt(u,victim.Reflect);
                if (u.Alive) u.Poison+=victim.ThornPoison;
                victim.ThornPoison=0;
            }
            if (collect) victim.Poison = 0;
            if (eat) u.Digest = type.digestTurns;
            if (type?.effect == "applyPoison") victim.Poison += c.combat.poisonStacks;
            if (victim.Type?.effect == "poisonAttacker") u.Poison += c.combat.poisonStacks;
            if (type != null && type.weakenTurns > 0) Weaken(victim, type.weakenTurns);
            return dealt;
        }

        public Unit Ahead(Unit u) => Field.Line(u.Hostile, u.Row).LastOrDefault(a => a.Col < u.Col);

        public void Deploy(Unit unit, int row, int col)
        {
            Field.Add(unit, false, row, col);
            var ally=Ahead(unit);
            if (unit.OnEntryShield || unit.EntryShield && ally!=null ||
                unit.FrontShield && Field.Line(false,row).Any(a=>a.Col>col)) unit.Shield=1;
            if (ally!=null && unit.Role!="wall")
            {
                ally.Boost+=unit.EntryBoost;
                ally.Poison=Math.Max(0,ally.Poison-unit.EntryCure);
                Heal(ally,unit.EntryHeal);
            }
            var rear=Behind(unit);
            if (rear!=null) rear.Boost+=unit.Bonus("rearBoost");
            if (ally!=null && unit.Bonus("wakeFront")>0 && (ally.Sleep>0 || ally.Silencer!=null))
            {
                ally.Sleep=0;
                ally.Frozen=false;
                ally.Silencer=null;
                ally.Boost+=unit.Bonus("wakeBoost");
            }
            if (unit.Mirror) Copy(unit);
        }

        int PrimaryStrike(Unit u, Unit victim, bool firstOfTurn, bool firstHitOfTurn, out string note,bool extra=false)
        {
            note = "";
            bool arrow = u.Role == "ranged";
            var front = arrow ? Ahead(u) : null;
            int power = u.Attack + (front == null ? 0 : u.CoverDamage);
            if (!u.HitOnce) power+=u.FirstBlow;
            bool injured=!victim.General && victim.Hp<victim.Max;
            bool poisoned=!victim.General && victim.Poison>0;
            if (injured) power+=u.Wounded+(arrow?u.WoundedShot:0);
            if (poisoned) power+=u.Hunter+u.PoisonFang+(firstHitOfTurn?u.PoisonedHit:0)+
                (arrow && firstOfTurn?u.PoisonedArrow:0);

            if (u.Hp<u.Max) power+=u.Bonus("rage");
            if (!victim.General)
            {
                if (victim.Weak+victim.Penalty>0 || victim.Boost<0 || victim.Cloud>0) power+=u.Bonus("weakBonus");
                if (!Allies(victim).Any(a=>a!=victim)) power+=u.Bonus("alone");
                if ((u.Take("shatter")>0 || arrow && u.Take("shatterArrow")>0) && victim.Shield>0)
                {
                    BreakShield(victim);
                    if (u.Bonus("steal")>0) u.Shield=1;
                }
            }
            int damage = Strike(u,victim,power,false,u.Take("bypass")>0);
            if (injured && arrow) u.WoundedShot=0;
            if (poisoned && damage>0) u.PoisonFang=0;
            bool opening = arrow && !u.Fired;
            u.Fired |= arrow;
            if (opening && u.ShieldAhead && front != null)
            {
                front.Shield = Math.Max(1,front.Shield);
                note += "   •   Щит союзнику";
            }
            int stacks = opening ? u.FirstArrowPoison : 0;
            if (damage > 0)
            {
                if (!u.HitOnce) stacks += u.FirstHitPoison;
                if (firstHitOfTurn) stacks += u.TurnPoison;
                u.HitOnce = true;
            }
            if (!victim.General && victim.Alive && stacks > 0)
            {
                victim.Poison += stacks;
                note += "   •   Яд +" + stacks;
            }
            if (damage>0) OnPrimary(u,victim,poisoned,firstOfTurn,extra);
            if (!victim.General && !victim.Alive && !u.Killed)
            {
                u.Killed = true;
                Heal(u,u.KillHeal);
                u.NextBoost+=u.KillBoost;
                var next = Field.First(!u.Hostile,u.Row);
                if (next != null && u.KillPoison > 0)
                {
                    next.Poison += u.KillPoison;
                    note += "   •   Яд следующему +" + u.KillPoison;
                }
            }
            return damage;
        }

        // Изолированная демонстрация первого выстрела до дополнительной атаки.
        public IEnumerable<Beat> Practice(Card card)
        {
            Busy = true;
            int row = c.bastion.trialRow;
            Field.Add(new Unit("Защитник","melee",c.schools[0].health,c.schools[0].attack),false,row,0);
            var target = new Unit("Мишень","melee",c.bastion.targetHealth,0);
            Field.Add(target,true,row,0);
            var archer = card.Create(c);
            Deploy(archer,row,1);
            yield return new Beat("Лучница выходит за защитником",Hero,archer);
            string note;
            int damage = PrimaryStrike(archer,target,true,true,out note);
            yield return new Beat("Первый выстрел   −" + damage + note,archer,target);
            Busy = false;
        }

        internal IEnumerable<Beat> AttackPhase(bool enemy)
        {
            var order = Field.Side(enemy).OrderByDescending(u => u.Role == "support").ToArray();
            foreach (var u in order)
            {
                if (Finished) yield break;
                if (!u.Alive) continue;
                if (u.Frozen && u.Sleep>0 && u.Take("thaw")>0)
                {
                    u.Sleep--;
                    u.Boost+=u.Bonus("wakeBoost");
                }
                u.Frozen=false;
                if (u.Sleep > 0 || u.Digest > 0 || u.Skip || u.Silencer!=null)
                {
                    if (u.Silencer!=null && u.Silencer.Take("silenceShield")>0) ShieldLine(u.Silencer);
                    u.Silencer=null;
                    u.Skip=u.Extra=false;
                    if (u.Sleep > 0) u.Sleep--;
                    if (u.Digest > 0) u.Digest--;
                    yield return new Beat(u.Name + " пропускает атаку", u);
                    continue;
                }
                if (u.Role == "support") { yield return Support(u); continue; }
                if (u.Role=="wall" || u.Attack==0 && !enemy) { u.Extra=false; continue; }
                bool firstOfTurn = true, firstHitOfTurn = true;
                bool repeat = rng.Next(100) < u.DoubleHit;
                bool granted=u.Extra;
                u.Extra=false;
                do
                {
                    var v = Intercept(Target(u));
                    string note;
                    var dealt = PrimaryStrike(u,v,firstOfTurn,firstHitOfTurn,out note,!firstOfTurn);
                    if (dealt>0) firstHitOfTurn=false;
                    firstOfTurn = false;
                    if (u.Splash > 0 && !v.General && v.Row==u.Row)
                    {
                        foreach (var other in Field.Line(!enemy, u.Row).Where(t => t != v).ToArray())
                            dealt += Strike(u, other, Math.Max(c.combat.minHit, u.Attack * u.Splash / 100),true);
                    }
                    if (u.Alive && u.Lifesteal>0 && dealt>0)
                    {
                        int amount=Math.Max(c.modifiers.First(m=>m.id=="lifesteal").minHeal,dealt*u.Lifesteal/100);
                        if (amount>u.Max-u.Hp && u.Once("spill")>0) HealIfPresent(Behind(u),amount-(u.Max-u.Hp));
                        if (u.OverhealShield && amount>u.Max-u.Hp)
                        {
                            u.Shield=1;
                            u.OverhealShield=false;
                            note+="   •   Щит";
                        }
                        Heal(u,amount);
                    }
                    yield return new Beat(u.Name + "  →  " + v.Name + "   −" + dealt + note, u, v);
                    if (!u.Alive || Finished) break;
                    if (granted) granted=false;
                    else if (u.Extra) u.Extra=false;
                    else if (repeat) repeat=false;
                    else break;
                } while (true);
            }
            if (Finished) yield break;
            foreach (var u in Field.Side(enemy).Concat(new[] { enemy ? Boss : Hero }).ToArray())
            {
                u.Refresh();
                u.Fresh=false;
                u.Penalty=u.LaterPenalty;
                u.LaterPenalty=0;
                foreach(var n in u.Delayed)
                    if (n>0) Heal(u,n); else Hurt(u,-n);
                u.Delayed.Clear();
                u.Boost=u.NextBoost;
                u.NextBoost=0;
                if (u.WeakTime > 0 && --u.WeakTime == 0) u.Weak = 0;
                if (u.CloudTime > 0 && --u.CloudTime == 0) u.Cloud = 0;
                if (u.Vulnerable > 0) u.Vulnerable--;
                if (u.Type != null) u.Growth += u.Type.spellDamagePerLivingTurn;
                if (u.Cleanse > 0 && u.Poison > 0)
                {
                    int removed = Math.Min(u.Cleanse,u.Poison);
                    u.Poison -= removed;
                    yield return new Beat(u.Name + " снимает яд   −" + removed,null,u);
                }
                if (u.Poison > 0)
                {
                    int loss=Tick(u);
                    yield return new Beat("Яд  →  " + u.Name + "   −" + loss, null, u);
                }
                if (u.Alive && (u.Regen>0 || u.Dew>0) && u.Hp<u.Max)
                {
                    int gain=Heal(u,u.Dew+u.Max*u.Regen/100);
                    if (gain > 0) yield return new Beat(u.Name + " восстанавливает " + gain, u);
                }
                u.Dew=0;
                u.Deny=u.NoHeal=false;
                u.Bomb=0;
                if (u.TempMax!=0)
                {
                    u.Max-=u.TempMax;
                    if (u.Alive) u.Hp=Math.Min(u.Max,u.Hp-u.TempHp);
                    u.TempMax=u.TempHp=0;
                }
            }
            foreach(var other in Field.Side(!enemy)) other.Thorns=0;
            if (enemy && !Finished && EnemyMagic > 0)
                yield return new Beat("Маги усиливают заклинания генерала. Бонус к урону +" + EnemyMagic,
                    Boss, signal: BattleSignal.Channel);
        }
    }
}
