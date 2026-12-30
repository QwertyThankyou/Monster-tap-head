using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public partial class Unit
    {
        internal Battle Owner;
        Dictionary<string,int> bonuses=new Dictionary<string,int>();
        HashSet<string> spent=new HashSet<string>();
        internal int Mark, Moss, Seed, Bomb, Thorns, Prayer, SilencedAt=-1, Penalty, LaterPenalty;
        internal bool Deny, NoHeal, Protect, Fresh, Frozen, Extra, Skip;
        internal Unit Silencer;
        internal List<int> Delayed=new List<int>();

        internal void AddBonus(string key,int value) => bonuses[key]=Bonus(key)+value;
        internal int Bonus(string key) => bonuses.TryGetValue(key,out var n)?n:0;
        internal int Take(string key)
        {
            int value=Bonus(key);
            if (value!=0) bonuses.Remove(key);
            return value;
        }
        internal int Once(string key) => Bonus(key)>0 && spent.Add(key)?Bonus(key):0;
        internal void Refresh() => spent.Clear();
        internal void Temporary(int n)
        {
            Max+=n;
            Hp+=n;
            TempMax+=n;
            TempHp+=n;
        }
        internal bool PrestigeShield;
        public Unit Duplicate()
        {
            var copy=(Unit)MemberwiseClone();
            copy.bonuses=new Dictionary<string,int>(bonuses);
            copy.spent=new HashSet<string>(spent);
            copy.Delayed=new List<int>(Delayed);
            copy.Mirror=false;
            if (PrestigeShield)
            {
                copy.Shield=0;
                copy.PrestigeShield=false;
            }
            return copy;
        }
    }

    public partial class Battle
    {
        IEnumerable<Unit> Allies(Unit u) => Field.Line(u.Hostile,u.Row);
        IEnumerable<Unit> Enemies(Unit u) => Field.Line(!u.Hostile,u.Row);
        Unit Behind(Unit u) => Allies(u).FirstOrDefault(a=>a.Col>u.Col);
        void ShieldLine(Unit u)
        {
            foreach(var ally in Allies(u)) ally.Shield=1;
        }
        void Broken(Unit u)
        {
            int line=u.Take("breakLine"), army=u.Take("breakArmy");
            if (line+army>0)
                foreach(var ally in Field.Side(u.Hostile)) Heal(ally,army+(ally.Row==u.Row?line:0));
        }

        void Damaged(Unit u,bool attack,bool explosion)
        {
            int debuff=u.Take("lineDebuff");
            if (debuff>0) foreach(var enemy in Enemies(u)) enemy.Penalty+=debuff;
            if (!u.Alive && attack)
            {
                if (u.Seed>0) { u.Hp=u.Seed; u.Seed=0; }
                else if (u.Bonus("survive")>0) { u.Hp=u.Take("survive"); u.Skip=true; }
            }
            if (!u.Alive)
            {
                var rear=Behind(u);
                if (rear!=null && rear.Bonus("revive")>0) u.Hp=rear.Take("revive");
            }
            if (u.Alive) return;
            if (Opponent.id=="banatu" && u.Hostile)
            {
                if (u.Type?.id=="cage")
                {
                    var inmates=c.prison.inmates;
                    string id=inmates[rng.Next(inmates.Length)];
                    var released=EnemyUnit(c.enemyCards.First(e=>e.id==id));
                    Field.Add(released,true,u.Row,u.Col);
                    reactions.Enqueue(new Beat("Клетка взорвалась. На свободу вышел "+released.Name,null,released,BattleSignal.Release));
                }
                else if (c.prison.inmates.Contains(u.Type?.id))
                {
                    int loss=Hurt(Boss,c.prison.backlash);
                    reactions.Enqueue(new Beat(u.Name+" погиб. Банату Аэль теряет "+loss+" здоровья",u,Boss,BattleSignal.Backlash));
                }
            }
            if (u.Poison>0)
                foreach(var source in Enemies(u))
                {
                    int n=source.Take("spores");
                    if (n>0) foreach(var other in Allies(u)) other.Poison+=n;
                }
            if (!explosion && u.Bomb>0)
                foreach(var other in Allies(u).Where(a=>Math.Abs(a.Col-u.Col)==1).ToArray())
                    Hurt(other,u.Bomb,explosion:true);
        }

        Unit Intercept(Unit target)
        {
            if (target.General)
                return Field.Side(target.Hostile).FirstOrDefault(a=>a.Take("generalGuard")>0)??target;
            var back=Behind(target);
            if (back!=null && back.Protect) { back.Protect=false; return back; }
            var front=Ahead(target);
            if (front==null || front.Take("intercept")==0) return target;
            if (front.Bonus("guardAlly")>0) target.Shield=1;
            return front;
        }

        void OnHit(Unit u,Unit v)
        {
            u.LaterPenalty+=v.Take("retaliate");
            u.Poison+=v.Take("sting");
            int life=v.Take("rearLife");
            if (life>0) Behind(v)?.Temporary(life);
            if (v.Take("shieldLine")>0) ShieldLine(v);
            if (v.Thorns>0) Hurt(u,v.Thorns);
        }

        void OnPrimary(Unit u,Unit v,bool first,bool extra)
        {
            if (v.General) return;
            int buff=u.Take("behindHit");
            if (buff>0 && Behind(u)!=null) Behind(u).Boost+=buff;
            v.Penalty+=u.Take("weakenHit");
            if (u.Take("denyHeal")>0) v.Deny=true;
            if (first && v.Alive && u.Role=="ranged" && u.Bonus("silence")>0 && v.SilencedAt<Round-1)
            {
                v.SilencedAt=Round;
                v.Silencer=u;
            }
            if (v.Alive && u.Bonus("extraTick")>0 && v.Poison>=u.Bonus("extraTick"))
            {
                u.Take("extraTick");
                Tick(v);
            }
            if (v.Alive || !u.Alive) return;
            Heal(u,u.Bonus("healKill"));
            if (u.Take("killShield")>0) u.Shield=1;
            int weaken=u.Take("killWeaken"),extend=u.Take("extend");
            foreach(var enemy in Enemies(u))
            {
                enemy.Penalty+=weaken;
                if (enemy.WeakTime>0) enemy.WeakTime+=extend;
                if (enemy.Penalty>0 && extend>0) enemy.LaterPenalty+=enemy.Penalty;
            }
            var next=Enemies(u).FirstOrDefault();
            if (u.Once("transfer")>0 && next!=null) next.Poison+=v.Poison;
            if (u.Take("harvest")>0 && !extra && next!=null) u.Extra=true;
            if (!extra && u.Once("lightning")>0)
            {
                var adjacent=Field.Side(!u.Hostile).FirstOrDefault(a=>Math.Abs(a.Row-u.Row)==1);
                if (adjacent!=null) Strike(u,adjacent,u.Attack/2,true);
            }
        }

        int Tick(Unit u)
        {
            int loss=u.Take("poisonProof")>0?0:Hurt(u,u.Poison*c.poison.damagePerStack-u.GuardPoison);
            u.GuardPoison=0;
            u.Poison=(int)(u.Poison*c.poison.remainingFraction);
            return loss;
        }

        void Staff(Unit u,Unit ally,int gain)
        {
            if (u.Take("firstPurify")>0 || u.Bonus("healPurify")>0) ally.Poison=0;
            if (u.Once("share")>0)
                HealIfPresent(Allies(u).FirstOrDefault(a=>a!=ally && a!=u && a.Hp<a.Max),gain/2);
            if (ally.Hp==ally.Max && u.Take("fullLine")>0) ShieldLine(u);
            if (u.Once("encore")>0 && ally.Role!="support" && ally.Role!="wall") ally.Extra=true;
            u.Prayer+=u.Take("prayer");
        }
        static void HealIfPresent(Unit u,int gain) { if (u!=null) Heal(u,gain); }
    }
}
