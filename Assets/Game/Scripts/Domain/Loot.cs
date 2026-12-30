using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public class Loot
    {
        readonly Config c;
        readonly Random rng;
        readonly SchoolSpec school;
        readonly int factor;
        public Loot(Config config, Random random, SchoolSpec owner = null,bool second=false)
        {
            c = config;
            rng = random;
            school = owner ?? c.schools[0];
            factor=second?c.power.secondGear:1;
        }

        internal int GradeForSlot(string room,int slot,bool magic=false,int depth=0,int length=1)
        {
            var rules=c.dungeon1;
            var weights=room=="elite" && magic?rules.eliteMagic:rules.For(room);
            int span=room=="normal"?Math.Max(1,c.run.road.Length-1):1;
            int progress=Math.Max(0,Math.Min(depth,span));
            int roll=room=="elite"?slot:rng.Next(100*span);
            for(int i=0;i<weights.Length;i++)
            {
                int weight=weights[i]*span;
                if(room=="normal") weight+=(rules.late[i]-weights[i])*progress;
                roll-=weight;
                if (roll<0) return i;
            }
            throw new InvalidOperationException(room);
        }

        public Item Named(string id)
        {
            var spec = c.equipment.First(s=>s.id==id);
            int grade = Array.FindIndex(c.rarities,r=>r.id==spec.grade);
            var piece = new Item {
                Spec=spec, Name=spec.name, Wall=spec.wall, Neighbor=spec.neighbor,
                Shape=c.shapes.First(s=>s.id==id), Base=c.bases.First(b=>b.id==spec.basis),
                Grade=grade, Price=c.shop.prices[grade]
            };
            if (spec.stat=="damage") piece.Damage=c.rarities[grade].damage;
            else piece.Health=c.rarities[grade].health;
            if(factor>1)
            {
                piece.Name+="  II";
                piece.Damage*=factor;
                piece.Health*=factor;
            }
            return piece;
        }

        Effect Stronger(Effect e)
        {
            // Состояния, выбор целей и число срабатываний не меняются.
            switch(e.type)
            {
                case "addDamage": case "addHealing": case "raiseHealth": case "lowerHealth":
                case "raiseAttack": case "lowerAttack": case "bloom": case "wither":
                case "chain": case "mark": case "moss": case "burn": case "dew": case "poison":
                case "frontAllies": case "frontEnemies": case "bomb": case "seed": case "thorns":
                    return new Effect{ type=e.type, amount=e.amount*factor,
                        text=e.text?.Replace(e.amount.ToString(),(e.amount*factor).ToString()) };
                default: return e;
            }
        }

        public Item Make(string id, int grade)
        {
            if (c.equipment.Any(g=>g.id==id)) return Named(id);
            var shape = c.shapes.First(s => s.id == id);
            var basis = c.bases.FirstOrDefault(b => b.id == id);
            if (basis == null)
            {
                var art = c.artifacts.First(a => a.id == id);
                if(factor>1)
                    art=new Artifact{path=art.path,id=art.id,category=art.category,grade=art.grade,level=art.level,school=art.school,
                        name=art.name+"  II",wall=art.wall,effects=art.effects.Select(Stronger).ToArray()};
                grade = Array.FindIndex(c.rarities,r=>r.id==art.grade);
                return new Item { Shape = shape, Price = c.shop.prices[grade], Grade = grade, Spell = art, Wall = art.wall, Name = art.name,
                    Details = string.Join(" · ", art.effects.Select(Describe)) };
            }
            var rarity = c.rarities[grade];
            var item = new Item { Shape = shape, Price = c.shop.prices[grade], Grade = grade, Base = basis };
            item.Name = (basis.gender == "m" ? rarity.m : rarity.n) + " " + basis.name;
            if (basis.stats[rng.Next(basis.stats.Length)] == "damage")
            {
                item.Damage = rarity.damage;
                item.Details = "+" + item.Damage + " к урону";
            }
            else
            {
                item.Health = rarity.health;
                item.Details = "+" + item.Health + " к здоровью";
            }
            if (basis.attack == "ranged") item.Details += " · дальний бой";
            if (basis.attack == "support") item.Details += " · лечение впереди";
            if (basis.attack == "meleeArc") item.Details += " · ближний бой";
            var pool = c.modifiers.ToList();
            var rolled=new List<Modifier>();
            for (int i = 0; i < rarity.count; i++)
            {
                var m = pool[rng.Next(pool.Count)];
                pool.Remove(m);
                rolled.Add(m);
                item.Percent[m.id] = m.percent[grade - 1];
                item.Name += (i == 0 ? " " : i == rarity.count - 1 ? " и " : ", ") + m.name;
                item.Details += " · " + item.Value(m.id) + "% " + m.name;
            }
            if (rarity.special)
            {
                var skill = c.skills[rng.Next(c.skills.Length)];
                item.Skill = skill.id;
                item.Name += " «" + skill.name + "»";
                item.Details += " · копия при выходе";
            }
            if (rarity.count>=2)
            {
                var perks=new List<Perk>();
                foreach (var m in rolled)
                    perks.Add(PercentPerk(m,grade));
                if (perks.Count<3) perks.Add(PercentPerk(pool[rng.Next(pool.Count)],grade));
                item.Wall="any";
                item.Neighbor="";
                if (rarity.special || rarity.id=="epic")
                {
                    item.Neighbor=basis.category=="armor"?"weapon":"armor";
                    perks.Add(rarity.special ? new Perk{type=item.Skill,amount=1,text="Копия при выходе"} :
                        PercentPerk(pool[rng.Next(pool.Count)],grade));
                }
                item.Spec=new EquipmentSpec{id=id,name=item.Name,basis=id,grade=rarity.id,
                    wall=item.Wall,neighbor=item.Neighbor,perks=perks.ToArray()};
            }
            return item;
        }

        static Perk PercentPerk(Modifier m,int grade) =>
            new Perk{type=m.id,amount=m.percent[grade-1],text=m.name+" "+m.percent[grade-1]+"%"};

        string Describe(Effect e)
        {
            if (!string.IsNullOrEmpty(e.text)) return e.text;
            switch (e.type)
            {
                case "chain": return "По "+e.amount+" урона ещё "+c.combat.chainTargets+" ближайшим врагам вне области.";
                case "multiplyPoison": return "Умножает яд на "+e.amount+" после всех свитков. Без яда накладывает "+c.combat.poisonSeed+".";
                case "freeze": return "Заморозка. Пропуск атак: "+e.amount;
                case "thorns": return "До следующего хода возвращает "+e.amount+" урона за попадание.";
                case "wither": return "Атака и здоровье врага −"+e.amount+" на ход";
                case "bloom": return "Атака и здоровье союзника +"+e.amount+" на ход";
                case "addDamage": return "+" + e.amount + " к урону огня";
                case "addHealing": return "+" + e.amount + " к исцелению";
                case "lowerAttack": return "Атака врага −"+e.amount+" до конца его хода";
                case "raiseAttack": return "Атака союзника +"+e.amount+" до конца его хода";
                case "lowerHealth": return "Здоровье врага −"+e.amount+" до конца его хода";
                case "raiseHealth": return "Временное здоровье союзника +"+e.amount+" до конца его хода";
                case "burn": return "Ещё "+e.amount+" урона врагу в конце его хода";
                case "dew": return "В конце хода союзник восстанавливает "+e.amount+" здоровья";
                case "mark": return "Следующий удар по врагу наносит ещё "+e.amount+" урона";
                case "moss": return "Следующий удар по союзнику слабее на "+e.amount;
                case "poison": return "Вражеский боец получает яд +"+e.amount;
                case "copyUnit": return "Копия рядом с целью";
                case "blockAttacks": return "Блок атак: " + e.attacks;
                case "incomingDamageMultiplier": return "Получаемый урон ×" + e.multiplier + " на ход";
                case "wholeLane": return "Вся линия стороны";
                case "singleTarget": return "Любая цель, включая генерала";
                case "wholeField": return "Обе армии и генералы";
                default: return e.type;
            }
        }

        public IEnumerable<string> Available(string tier,bool spells,int level=0) => spells
            ? c.artifacts.Where(a=>a.grade==tier && a.level<=level &&
                (string.IsNullOrEmpty(a.school) || a.school==school.id)).Select(a=>a.id)
            : c.equipment.Where(g=>g.grade==tier && g.level<=level &&
                (string.IsNullOrEmpty(g.school) || g.school==school.id)).Select(g=>g.id);

        public List<Item> Offer(string room, bool spells,int level=0,int depth=0,int length=1)
        {
            var offer=new List<Item>();
            int count=spells?c.run.rewardCount:c.shop.slots;
            for(int i=0;i<count;i++)
            {
                int grade=GradeForSlot(room,i,spells,depth,length);
                string tier=c.rarities[grade].id;
                var ids=Available(tier,spells,level);
                var available=ids.Where(id=>offer.All(item=>item.Shape.id!=id)).ToArray();
                var chosen=Make(available[rng.Next(available.Length)],grade);
                if (spells) chosen.Price=0;
                offer.Add(chosen);
            }
            return offer;
        }
    }
}
