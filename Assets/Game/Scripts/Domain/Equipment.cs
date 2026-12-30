using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public class Item
    {
        public Basis Base;
        public Artifact Spell;
        public int Grade, Health, Damage, X, Y, Price;
        public Shape Shape;
        public EquipmentSpec Spec;
        public string Wall, Neighbor;
        public int Rotation { get; internal set; }
        public int Width => Rotation % 2 == 0 ? Shape.w : Shape.h;
        public int Height => Rotation % 2 == 0 ? Shape.h : Shape.w;
        public Item At(int x, int y, int rotation)
        {
            var copy = (Item)MemberwiseClone();
            copy.X = x;
            copy.Y = y;
            copy.Rotation = rotation & 3;
            return copy;
        }

        public bool AtWall(int side)
        {
            switch (Wall)
            {
                case "left": return X == 0;
                case "top": return Y == 0;
                case "right": return X + Width == side;
                case "bottom": return Y + Height == side;
                case "any": return X==0 || Y==0 || X+Width==side || Y+Height==side;
                default: return false;
            }
        }

        public bool Connects(Item other)
        {
            if (other == this || Neighbor == null || other.Base == null ||
                (other.Base.category != Neighbor && other.Base.attack != Neighbor)) return false;
            int dx = Math.Min(X + Width, other.X + other.Width) - Math.Max(X, other.X);
            int dy = Math.Min(Y + Height, other.Y + other.Height) - Math.Max(Y, other.Y);
            return dx == 0 && dy > 0 || dy == 0 && dx > 0;
        }

        public string Name, Details, Skill;
        public readonly Dictionary<string,int> Percent = new Dictionary<string,int>();
        public bool Crystal => Spell != null && Spell.category == "crystal";
        public int Value(string key) => Percent.TryGetValue(key, out int n) ? n :
            Spec?.perks.FirstOrDefault(p=>p.type==key)?.amount ?? 0;
    }

    // Состояние хранится в самом экземпляре основы, независимо от карты и сетки.
    public sealed class Foundation
    {
        readonly GrowthSpec growth;
        public readonly SchoolSpec School;
        public readonly bool Spell;
        public int Experience { get; private set; }
        public string Name => Spell ? School.soul : School.body;
        public int Level => 1 + (Spell ? Experience / growth.soulInterval :
            growth.bodyThresholds.Count(n=>Experience>=n));
        public int Next => Spell ? Level * growth.soulInterval :
            Level > growth.bodyThresholds.Length ? 0 : growth.bodyThresholds[Level-1];
        public int BattlesLeft => Next==0 ? 0 : (Next-Experience+growth.xpPerBattle-1)/growth.xpPerBattle;
        public int Damage => Spell ? 0 : School.attack + (Level-1)*School.attackGain;
        public int Health => Spell ? 0 : School.health + (Level-1)*School.healthGain;
        public int Power => Spell ? growth.soulPower + (Level-1)*growth.soulGain : 0;

        public Foundation(GrowthSpec rules, SchoolSpec school, bool spell)
        {
            growth=rules;
            School=school;
            Spell=spell;
        }

        internal void CompleteBattle() => Experience += growth.xpPerBattle;
    }

    public partial class Card
    {
        public readonly List<Item> Gear = new List<Item>();
        public Item Crystal { get; private set; }
        public string Targeting(Config c) => Crystal == null ? c.spell.targeting : Crystal.Spell.effects.First().type;
        public IEnumerable<Effect> Effects => Gear.Where(i=>string.IsNullOrEmpty(i.Wall) || i.AtWall(Side)).OrderBy(i=>i.Y).ThenBy(i=>i.X).SelectMany(i => i.Spell.effects);
        public Foundation Core { get; internal set; }
        public bool Healing => Spell && Core != null && Core.School.healing;
        public int Power(Config c) => !Spell || Core == null ? 0 : Core.Power +
            Effects.Where(e => e.type == (Healing ? "addHealing" : "addDamage")).Sum(e => e.amount);
        public int Health => (Core?.Health ?? 0) + Gear.Sum(i => i.Health);
        public bool Assembled => Spell ? Core != null : Health > 0;
        public string Blocked => Spell ? "Нужна душа магии" : "Установи основу или добавь здоровье доспехом";
        public string Weapon
        {
            get
            {
                string last=Gear.LastOrDefault(i=>i.Base?.category=="weapon")?.Base.attack;
                return last=="meleeArc" && Gear.Any(i=>i.Base?.attack=="ranged")?"ranged":last;
            }
        }
        public string Role => Core == null ? "wall" : Weapon == "ranged" || Weapon == "support" ? Weapon : "melee";
        public string Name => Spell ? (Core == null ? "Без души" : SpellName()) :
            Core == null ? (Health > 0 ? "Стенка" : "Кукла") :
            Role == "ranged" ? "Лучница" : Role == "support" ? "Целитель" : Weapon == null ? "Ополченец" : "Мечник";
        string SpellName()
        {
            if (Gear.Count==1)
                switch (Gear[0].Spell.id)
                {
                    case "scroll_damage": return "Усиленный огонь";
                    case "splinter": return "Яд";
                    case "blunt": return "Ослабление";
                    case "hex_shield": return "Щит";
                    case "edge": return "Усиление атаки";
                }
            return Healing ? "Лечение" : "Огонь";
        }

        // Примерка заменяет вещь на том же месте в порядке экипировки.
        Card(Card source, Item original, Item candidate)
        {
            Core = source.Core;
            Spell = source.Spell;
            Side = source.Side;
            MaxSide = source.MaxSide;
            if (candidate.Crystal)
            {
                Crystal=candidate;
                Gear.AddRange(source.Gear);
                return;
            }
            Crystal = source.Crystal;
            foreach (var piece in source.Gear) Gear.Add(piece == original ? candidate : piece);
            if (!source.Gear.Contains(original)) Gear.Add(candidate);
        }

        public bool Linked(Item item) => item.AtWall(Side) && Gear.Any(item.Connects);
        public int Active(Item item) => !item.AtWall(Side) ? 1 : Linked(item) ? 4 : 3;

        public Card Preview(Item original, Item candidate)
        {
            if (original.Spell!=null && !string.IsNullOrEmpty(original.Wall) && !candidate.AtWall(Side)) return null;
            if (original.Crystal || Spell != (original.Spell != null) || candidate.X < 0 || candidate.Y < 0 ||
                candidate.X + candidate.Width > Side || candidate.Y + candidate.Height > Side ||
                Gear.Any(i => i != original && candidate.X < i.X+i.Width && candidate.X+candidate.Width > i.X &&
                         candidate.Y < i.Y+i.Height && candidate.Y+candidate.Height > i.Y)) return null;
            return new Card(this, original, candidate);
        }

        public Card TryOn(Item item,Item candidate)
        {
            if (item.Crystal) return Spell ? new Card(this,item,item) : null;
            return candidate==null ? null : Preview(item,candidate);
        }

        public bool Fits(Item item, int x, int y) => Preview(item, item.At(x,y,item.Rotation)) != null;

        internal bool Place(Item item, int x, int y, List<Item> bag, int? rotation = null)
        {
            var candidate = item.At(x,y,rotation ?? item.Rotation);
            if (Preview(item, candidate) == null) return false;
            if (!Gear.Contains(item))
            {
                if (!bag.Remove(item)) return false;
                Gear.Add(item);
            }
            item.X = x;
            item.Y = y;
            item.Rotation = candidate.Rotation;
            return true;
        }

        public Item BestPlacement(Item item)
        {
            if (item.Crystal || Spell != (item.Spell != null)) return null;
            int best = -1;
            Item result = null;
            for (int y = 0; y <= Side-item.Height; y++)
                for (int x = 0; x <= Side-item.Width; x++)
                {
                    var candidate = item.At(x,y,item.Rotation);
                    var preview = Preview(item,candidate);
                    if (preview == null) continue;
                    int score = preview.Active(candidate);
                    if (score <= best) continue;
                    best = score;
                    result = candidate;
                    if (score == 4 || string.IsNullOrEmpty(item.Wall)) return result;
                }
            return result;
        }

        internal bool Equip(Item item, List<Item> bag)
        {
            if (item.Crystal)
            {
                if (!Spell || !bag.Remove(item)) return false;
                if (Crystal != null) bag.Add(Crystal);
                Crystal = item;
                return true;
            }
            var best = BestPlacement(item);
            return best != null && Place(item,best.X,best.Y,bag);
        }

        internal void Remove(Item item, List<Item> bag)
        {
            if (item == null) return;
            if (Crystal == item) Crystal = null;
            else if (!Gear.Remove(item)) return;
            bag.Add(item);
        }

        public Unit Create(Config c)
        {
            if (Spell) throw new InvalidOperationException();
            var u = new Unit(Name,Role,Health,Core==null ? 0 : Core.Damage+Gear.Sum(i=>i.Damage))
            {
                Arc = Core!=null && Weapon=="meleeArc"
            };
            foreach (var item in Gear)
            {
                if (item.Spec==null) foreach (var p in item.Percent) Apply(u,p.Key,p.Value);
                if (item.Spec==null && Core!=null) u.Mirror |= item.Skill=="mirror";
                if (item.Spec==null) continue;
                int count=Math.Min(Active(item),item.Spec.perks.Length);
                for (int i=0;i<count;i++)
                {
                    var p=item.Spec.perks[i];
                    Apply(u,p.type,p.amount);
                }
            }
            u.DoubleHit=Math.Min(100,u.DoubleHit);
            return u;
        }

        static void Apply(Unit u,string key,int n)
        {
            // Пассивная защита работает и без основы.
            switch(key)
            {
                case "guardDamage": case "turnGuard": case "weakGuard": case "poisonProof":
                case "survive": case "receiveShield": u.AddBonus(key,n); return;
                case "guardHit": u.GuardHit+=n; return;
                case "guardMelee": u.GuardMelee+=n; return;
                case "guardArrow": u.GuardArrow+=n; return;
                case "guardSpell": u.GuardSpell+=n; return;
                case "guardPoison": u.GuardPoison+=n; return;
                case "regen": u.Regen+=n; return;
                case "dew": u.Dew+=n; return;
                case "rescue": u.Rescue+=n; return;
                case "firstRecovery": u.FirstRecovery+=n; return;
                case "purify": u.Purify=true; return;
                case "entryShield": u.OnEntryShield=true; return;
                case "frontShield": u.FrontShield=true; return;
                case "behindShield": u.EntryShield=true; return;
                case "breakHeal": u.BreakHeal+=n; return;
                case "cleanse": u.Cleanse+=n; return;
            }
            if (u.Role=="wall") return;
            switch(key)
            {
                case "splash": u.Splash+=n; break;
                case "lifesteal": u.Lifesteal+=n; break;
                case "doubleHit": u.DoubleHit+=n; break;
                case "magic": u.Magic+=n; break;
                case "coverDamage": u.CoverDamage+=n; break;
                case "poisonedArrow": u.PoisonedArrow+=n; break;
                case "poisonedHit": u.PoisonedHit+=n; break;
                case "firstArrowPoison": u.FirstArrowPoison+=n; break;
                case "firstHitPoison": u.FirstHitPoison+=n; break;
                case "shieldAhead": u.ShieldAhead=true; break;
                case "turnPoison": u.TurnPoison+=n; break;
                case "killPoison": u.KillPoison+=n; break;
                case "entryBoost": u.EntryBoost+=n; break;
                case "entryCure": u.EntryCure+=n; break;
                case "entryHeal": u.EntryHeal+=n; break;
                case "hunter": u.Hunter+=n; break;
                case "woundedShot": u.WoundedShot+=n; break;
                case "poisonFang": u.PoisonFang+=n; break;
                case "reflect": u.Reflect+=n; break;
                case "thornPoison": u.ThornPoison+=n; break;
                case "charger": u.Charger+=n; break;
                case "entryCharge": u.EntryCharge+=n; break;
                case "castHeal": u.CastHeal+=n; break;
                case "wounded": u.Wounded+=n; break;
                case "firstBlow": u.FirstBlow+=n; break;
                case "killHeal": u.KillHeal+=n; break;
                case "killBoost": u.KillBoost+=n; break;
                case "overhealShield": u.OverhealShield=true; break;
                case "staffPower": u.StaffPower+=n; break;
                case "healCure": u.HealCure+=n; break;
                case "firstCure": u.FirstCure+=n; break;
                case "firstShield": u.FirstShield=true; break;
                case "selfCare": u.SelfCare+=n; break;
                case "firstBoost": u.FirstBoost+=n; break;
                case "healBoost": u.HealBoost+=n; break;
                case "fullShield": u.FullShield=true; break;
                case "mirror": u.Mirror=true; break;
                default: u.AddBonus(key,n); break;
            }
        }
    }
}
