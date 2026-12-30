using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public enum Phase { Map, Prepare, Battle, Reward, Chest, Event, Camp, Victory, Defeat }

    public partial class Expedition
    {
        public readonly Config C;
        public readonly List<Card> Cards = new List<Card>();
        public readonly List<Item> Bag = new List<Item>();
        public readonly bool Tutorial;
        public readonly SchoolSpec School;
        public readonly List<Foundation> Reserve = new List<Foundation>();
        Foundation[] participants;
        public bool HasAssembly => Cards.Any(card=>card.Assembled);

        public bool MoveCore(Card card, Foundation incoming)
        {
            if (!CanEdit || !Cards.Contains(card)) return false;
            if (incoming != null && (incoming.School != School || incoming.Spell != card.Spell ||
                !Reserve.Remove(incoming))) return false;
            if (card.Core != null) Reserve.Add(card.Core);
            card.Core = incoming;
            return true;
        }
        readonly Random rng;
        Loot loot;
        public readonly int SchoolLevel;
        public readonly RunScore Score;
        public readonly int Prestige;
        public PrestigeSpec Mode => C.prestige[Prestige];
        public Road Path {get; private set;}
        public bool SecondFloor {get; private set;}
        public readonly bool LongRoute;
        public int Progress => Depth+(SecondFloor?(LongRoute?C.run.road.Length:C.run.route.Length):0);
        public int Length => Path.Rows.Length;
        public Chest Treasure => Phase==Phase.Chest ? entered.Treasure : null;
        RoomNode entered;
        public int Depth { get; private set; }
        public int Health { get; private set; }
        public int Dust { get; private set; }
        public Phase Phase { get; private set; }
        public Battle Fight { get; private set; }
        public List<Item> GearOffer, SpellOffer;
        public int DraftsLeft {get; private set;}
        public bool MagicPending => SpellOffer!=null && (Phase==Phase.Reward || DraftsLeft>0);
        public int Earned { get; private set; }
        public bool CanEdit => Phase == Phase.Prepare || Phase == Phase.Reward || Phase == Phase.Camp || Phase == Phase.Map;
        public bool Short => Tutorial && Depth == 0;
        public int RestAmount => Math.Min(C.run.health - Health, (int)Math.Round(C.run.health * C.camp.healFraction, MidpointRounding.AwayFromZero));

        public Expedition(Config config, bool tutorial, Random random, SchoolSpec school = null, Profile profile=null,bool shortRoute=false,int prestige=0)
        {
            C = config;
            Path=tutorial || shortRoute ? new Road(C.run.route,C.run.road.maxNormals) : new Road(C.run.road,new Random(random.Next()));
            LongRoute=Path.Generated;
            Prestige=Path.Generated && prestige>=0 && prestige<C.prestige.Length &&
                prestige<=(profile?.maxPrestige??0) ? prestige : 0;
            Score=new RunScore(Mode);
            Tutorial = tutorial;
            rng = random;
            School = school ?? C.schools[0];
            loot = new Loot(C, rng, School);
            SchoolLevel=C.progression.Level(profile?.Experience(School)??0);
            Health = C.run.health;
            for (int i = 0; i < C.run.creatures; i++) Cards.Add(new Card(C, false, School));
            for (int i = 0; i < C.run.spells; i++) Cards.Add(new Card(C, true, School));
            foreach (var id in C.run.starter) Bag.Add(loot.Make(id, 0));
            for (int i=0;i<School.spellKit.Length;i++)
            {
                var spell=loot.Make(School.spellKit[i],0);
                Bag.Add(spell);
                Equip(Cards[C.run.creatures+i],spell);
            }
            for (int i=0; i<School.weapons.Length; i++)
                Equip(Cards[i],Bag.First(p=>p.Base?.id==School.weapons[i]));
            if (!string.IsNullOrEmpty(School.starterItem))
            {
                var bonus=loot.Named(School.starterItem);
                Bag.Add(bonus);
                if (!Equip(Cards.First(),bonus)) throw new InvalidOperationException(School.starterItem);
            }
        }

        public void Choose(string room) => Enter(Path.Choices.FirstOrDefault(n=>n.Kind==room));

        public void Enter(RoomNode node)
        {
            if (Phase!=Phase.Map || node==null || !Path.Choices.Contains(node)) return;
            entered=node;
            string room=node.Encounter;
            if (room=="event")
            {
                node.Meeting=ChooseMeeting();
                Phase=Phase.Event;
                return;
            }
            if (room=="chest")
            {
                if (node.Treasure==null) node.Treasure=new Chest(SecondFloor?C.secondChest:C.chest,loot,rng,SchoolLevel);
                Phase=Phase.Chest;
                return;
            }
            if (room == "camp") { Phase = Phase.Camp; return; }
            var tier = C.encounters.First(e => e.room == room).tier;
            var options = C.generals.Where(g => g.room == room && g.tier == tier && g.second==SecondFloor).ToList();
            if (options.Count > 1) options.RemoveAll(g => g.id == Fight?.Opponent.id);
            General opponent = Short ? C.generals.First(g => g.id == C.run.tutorialEnemy) : options[rng.Next(options.Count)];
            Fight = new Battle(C, rng, opponent, Health, Short, Depth, School,Length,Mode,SecondFloor);
            Phase = Phase.Prepare;
        }

        internal void PreparePractice()
        {
            Fight = new Battle(C, rng, C.generals.First(g => g.id == C.run.tutorialEnemy), Health, false, 0);
            Phase = Phase.Prepare;
        }

        // Отдельная вылазка с полки. Обычная колода и экономика забега остаются прежними.
        public void PreparePreset(Preset preset)
        {
            if (Phase!=Phase.Map || Depth!=0) throw new InvalidOperationException();
            var card=Cards.First();
            foreach(var item in card.Gear.ToArray()) Remove(card,item);
            if (preset.expanded) card.Side=C.inventory.upgraded;
            if (preset.doll) MoveCore(card,null);
            foreach (var slot in preset.items)
            {
                var part=loot.Named(slot.id);
                Bag.Add(part);
                if (!Place(card,part,slot.x,slot.y,slot.rotation)) throw new InvalidOperationException(slot.id);
            }
            var spell=Cards.First(a=>a.Spell);
            spell.Side=spell.MaxSide;
            foreach(var part in spell.Gear.ToArray()) Remove(spell,part);
            Equip(spell,Bag.First(i=>i.Crystal));
            var demo=C.demoSpell;
            foreach(var id in demo.shared.Concat(new[]{School.healing?demo.druid:demo.keeper}))
            {
                var part=loot.Make(id,0);
                Bag.Add(part);
                if (!Equip(spell,part)) throw new InvalidOperationException(id);
            }
            // Полный каталог доступен только в изолированном пробном бою.
            foreach (var id in C.artifacts.Where(a=>string.IsNullOrEmpty(a.school) || a.school==School.id)
                .OrderByDescending(a=>a.category=="crystal").Select(a=>a.id)
                .Concat(new[]{"hex_copy"}).Concat(C.equipment.Select(g=>g.id)))
                Bag.Add(loot.Make(id,0));
            PreparePractice();
        }

        public void Begin()
        {
            if (Phase != Phase.Prepare) return;
            participants = Cards.Select(card=>card.Core).Where(core=>core!=null).Distinct().ToArray();
            Fight.Start(Cards,entered!=null);
            Phase = Phase.Battle;
        }

        public void Finish()
        {
            if (Phase != Phase.Battle || !Fight.Finished || Fight.Busy) return;
            foreach (var core in participants) core.CompleteBattle();
            Health = Fight.Hero.Hp;
            if (!Fight.Won) { Phase = Phase.Defeat; return; }
            Phase = Phase.Reward;
            var encounter=C.encounters.First(e=>e.room==Fight.Opponent.room);
            Score.Record(Progress,encounter);
            Earned=encounter.dust;
            Dust += Earned;
            SpellOffer=loot.Offer(Fight.Opponent.room,true,SchoolLevel,Depth,Length);
            GearOffer=null;
            FreeRefresh=C.shop.freeRefresh;
        }

        public bool TakeMagic(Item item)
        {
            if (!MagicPending || item?.Spell==null || !SpellOffer.Contains(item) ||
                !loot.Available(C.rarities[item.Grade].id,true,SchoolLevel).Contains(item.Shape.id)) return false;
            Bag.Add(item);
            SpellOffer=null;
            if (Phase==Phase.Reward) Restock();
            else
            {
                Meeting.Result+="\n"+item.Name;
                if (--DraftsLeft>0) SpellOffer=loot.Offer("boss",true,SchoolLevel);
            }
            return true;
        }

        public Item LockedOffer {get; private set;}

        public bool ToggleLock(Item item)
        {
            if (Phase!=Phase.Reward || MagicPending || item==null || !GearOffer.Contains(item)) return false;
            LockedOffer=LockedOffer==item?null:item;
            return true;
        }

        void Restock()
        {
            GearOffer=loot.Offer(Fight.Opponent.room,false,SchoolLevel,Depth,Length);
            if (LockedOffer==null) return;
            // Сначала заменяем совпавший товар, затем позицию той же редкости.
            int slot=GearOffer.FindIndex(i=>i.Shape.id==LockedOffer.Shape.id);
            if (slot<0) slot=GearOffer.FindIndex(i=>i.Grade==LockedOffer.Grade);
            if (slot<0) slot=GearOffer.Count-1;
            GearOffer[slot]=LockedOffer;
            LockedOffer=null;
        }

        public bool Buy(Item item)
        {
            if (Phase != Phase.Reward || MagicPending || item == null || item.Spell!=null || item.Price > Dust) return false;
            var list = GearOffer;
            int index = list.IndexOf(item);
            if (index < 0 || !loot.Available(C.rarities[item.Grade].id,item.Spell!=null,SchoolLevel)
                .Contains(item.Shape.id)) return false;
            if (LockedOffer==item) LockedOffer=null;
            Dust -= item.Price;
            list[index] = null;
            Bag.Add(item);
            return true;
        }

        public int FreeRefresh {get; private set;}
        public int FreeLeft => FreeRefresh+Math.Max(0,ShopEffect);
        public bool CanRefresh => Phase==Phase.Reward && !MagicPending && (FreeLeft>0 || ShopEffect==0 && Dust>=C.shop.refresh);

        public void RefreshShop()
        {
            if (!CanRefresh) return;
            if (FreeRefresh>0) FreeRefresh--;
            else if (ShopEffect>0) ShopEffect--;
            else Dust -= C.shop.refresh;
            Restock();
        }

        public bool Claim(Item item)
        {
            var chest=Treasure;
            if (chest==null || !chest.TryRoll(item,rng)) return false;
            if (chest.Won) Bag.Add(item);
            else Dust+=C.chest.compensation;
            return true;
        }

        public void Continue()
        {
            if (MagicPending) return;
            if (Phase==Phase.Reward) ShopEffect=0;
            else if (Treasure?.Resolved!=true && Meeting?.Resolved!=true) return;
            Advance();
        }

        void Advance()
        {
            Path.Complete(entered);
            Depth++;
            if (Depth==Length && !SecondFloor)
            {
                SecondFloor=true;
                Path=new Road(C.run.secondRoute,C.run.road.maxNormals);
                loot=new Loot(C,rng,School,true);
                Depth=0;
                entered=null;
                Fight=null;
                GearOffer=null;
            }
            Phase = Depth == Length ? Phase.Victory : Phase.Map;
        }

        public void Camp(Card upgrade)
        {
            if (Phase != Phase.Camp) return;
            if (upgrade == null) Health += RestAmount;
            else if (Cards.Contains(upgrade) && upgrade.Side < upgrade.MaxSide) upgrade.Side = upgrade.MaxSide;
            else return;
            Advance();
        }

        public bool Place(Card card, Item item, int x, int y, int? rotation = null) => CanEdit && Cards.Contains(card) && card.Place(item, x, y, Bag, rotation);
        public bool Equip(Card card, Item item) => CanEdit && Cards.Contains(card) && card.Equip(item, Bag);
        public void Remove(Card card, Item item)
        {
            if (CanEdit && Cards.Contains(card)) card.Remove(item, Bag);
        }

        public void Salvage(Item item)
        {
            if (CanEdit && Bag.Remove(item)) Dust += C.dust.salvageYield;
        }

        public void Craft(bool spell)
        {
            int cost = spell ? C.dust.spellCost : C.dust.creatureCost;
            if (!CanEdit || Dust < cost) return;
            Dust -= cost;
            Cards.Add(new Card(C, spell));
        }
    }
}
