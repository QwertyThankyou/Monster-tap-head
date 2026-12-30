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
        public Loot(Config config, Random random, SchoolSpec owner = null)
        {
            c = config;
            rng = random;
            school = owner ?? c.schools[0];
        }

        public int Roll(string room)
        {
            int roll = rng.Next(100);
            int i = 0;
            foreach (var weight in c.dungeon1.For(room))
            {
                roll -= weight;
                if (roll < 0) return i;
                i++;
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
            return piece;
        }
        public Item Make(string id, int grade)
        {
            if (c.equipment.Any(g=>g.id==id)) return Named(id);
            var shape = c.shapes.First(s => s.id == id);
            var basis = c.bases.FirstOrDefault(b => b.id == id);
            if (basis == null)
            {
                var art = c.artifacts.First(a => a.id == id);
                grade = Array.FindIndex(c.rarities,r=>r.id==art.grade);
                return new Item { Shape = shape, Price = c.shop.prices[grade], Grade = grade, Spell = art, Name = art.name,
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

        static string Describe(Effect e)
        {
            if (!string.IsNullOrEmpty(e.text)) return e.text;
            switch (e.type)
            {
                case "wither": return "Атака и здоровье врага −"+e.amount+" на ход";
                case "bloom": return "Атака и здоровье союзника +"+e.amount+" на ход";
                case "addDamage": return "+" + e.amount + " к урону огня";
                case "addHealing": return "+" + e.amount + " к исцелению";
                case "lowerAttack": return "Атака врага −"+e.amount+" до конца его хода";
                case "raiseAttack": return "Атака союзника +"+e.amount+" до конца его хода";
                case "lowerHealth": return "Здоровье врага −"+e.amount+" до конца его хода";
                case "raiseHealth": return "Временное здоровье союзника +"+e.amount+" до конца его хода";
                case "woundedDamage": return "+"+e.amount+" урона по раненому бойцу";
                case "criticalHeal": return "+"+e.amount+" к лечению бойца ниже половины здоровья";
                case "shieldDamage": return "+"+e.amount+" урона по бойцу со щитом";
                case "shieldHeal": return "+"+e.amount+" к лечению бойца со щитом";
                case "poisonDamage": return "+"+e.amount+" урона по отравленному бойцу";
                case "poisonHeal": return "+"+e.amount+" к лечению отравленного бойца. Яд сохраняется";
                case "poison": return "Вражеский боец получает яд +"+e.amount;
                case "cleanse": return "Снять до "+e.amount+" яда с союзного бойца";
                case "purify": return "Снять весь яд с союзного бойца";
                case "removeShield": return "Снять щит вражеского бойца";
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

        public List<Item> Offer(string room, bool spells,int level=0)
        {
            var offer=new List<Item>();
            for(int i=0;i<c.run.rewardCount;i++)
            {
                int grade=Roll(room);
                string tier=c.rarities[grade].id;
                var ids=Available(tier,spells,level);
                var available=ids.Where(id=>offer.All(item=>item.Shape.id!=id)).ToArray();
                offer.Add(Make(available[rng.Next(available.Length)],grade));
            }
            return offer;
        }
    }
}
