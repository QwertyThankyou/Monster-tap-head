using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public sealed class Meeting
    {
        public readonly EventSpec Spec;
        public readonly Deal[] Choices;
        public Deal Selected { get; internal set; }
        public bool Resolved => Selected!=null;
        public int Roll { get; internal set; }
        public bool Won => Resolved && Roll<=Selected.Chance;
        public Item Reward { get; internal set; }
        public string Result { get; internal set; }

        internal Meeting(EventSpec spec,IEnumerable<Deal> answers)
        {
            Spec=spec;
            Choices=answers.Concat(new[]{new Deal()}).ToArray();
        }
    }

    public sealed class Deal
    {
        public readonly int Index=-1;
        public readonly Item[] Items=Array.Empty<Item>();
        public readonly Card[] Cards=Array.Empty<Card>();
        public readonly Item Prize,Consolation;
        public readonly string Text="Уйти без потерь и награды",Reason="";
        internal readonly EventAnswer Answer;
        public int Chance => Answer?.chance??100;
        public int Count => Answer?.count??0;

        internal Deal() {}
        internal Deal(Expedition run,EventSpec spec,int index,Item[] items,Item prize,Item consolation)
        {
            Index=index;
            Answer=spec.answers[index];
            Prize=prize;
            Consolation=consolation;
            Items=items;
            var a=Answer;
            bool expand=a.success.expand || a.failure.expand;
            if (expand)
                Cards=run.Cards.Where(c=>c.Side<c.MaxSide && (spec.id!="tailor" || !c.Spell)).ToArray();
            if (a.hp>=run.Health) Reason="Недостаточно здоровья";
            else if (a.hp-Math.Min(a.success.hp,a.failure.hp)>=run.Health) Reason="Недостаточно здоровья при неудаче";
            else if (a.dust>run.Dust) Reason="Нужно ещё "+(a.dust-run.Dust)+" пыли";
            else if (Count>Items.Length) Reason="В рюкзаке: "+Items.Length+" из "+Count;
            else if (expand && Cards.Length==0) Reason=spec.id=="tailor"?"Все существа уже расширены":"Все карты уже расширены";
            else if (!string.IsNullOrEmpty(a.success.prize) && prize==null ||
                     !string.IsNullOrEmpty(a.failure.prize) && consolation==null) Reason="Награда пока недоступна";

            var price=new List<string>();
            if (Count>0) price.Add("−"+Count+" "+Offering(a.sacrifice,items.FirstOrDefault()));
            if (a.dust>0) price.Add("−"+a.dust+" пыли");
            if (a.hp>0) price.Add("−"+a.hp+" здоровья");
            if (a.success.refresh<0) price.Add("Только первое обновление в следующей лавке");
            string upgrade=spec.id=="tailor"?"Существо до "+run.C.inventory.upgraded+"×"+run.C.inventory.upgraded:
                "Расширить сетку выбранной карты";
            Text=(price.Count>0?string.Join(" · ",price)+"\n":"")+
                (Chance<100?Chance+"%: ":"")+Benefit(a.success,Prize,upgrade);
            if (Chance<100) Text+="\n"+(100-Chance)+"%: "+Benefit(a.failure,Consolation,upgrade);
        }

        static string Offering(string key,Item item)
        {
            switch(key)
            {
                case "commonNecklace": return "обычное или необычное ожерелье";
                case "commonWeapon": return "обычное оружие";
                case "uncommonWeapon": return "необычное оружие"+Role(item);
                case "commonScroll": return "обычн. свиток";
                case "uncommonArmor": return "необычный доспех";
                case "commonArmor": return "обычный доспех";
                case "rareGear": return "редкая вещь существа";
                case "rareMagic": return "редкий магический предмет";
                default: throw new ArgumentException(key);
            }
        }

        static string Role(Item item)
        {
            if (item?.Base?.category!="weapon") return "";
            return " ("+item.Base.name+")";
        }

        static string Benefit(EventOutcome outcome,Item item,string upgrade)
        {
            if(outcome.drafts>0) return "Легендарная магия. Выбери по одному предмету "+outcome.drafts+" раза";
            if(outcome.restore) return "Полностью восстановить здоровье генерала";
            if (item!=null) return "+"+item.Name+Role(item);
            if (outcome.expand) return upgrade;
            if (outcome.dust>0) return "+"+outcome.dust+" пыли";
            if (outcome.hp!=0) return outcome.hp.ToString("+0;−0")+" здоровья";
            if (outcome.refresh>0) return "+"+outcome.refresh+" бесплатных обновления в следующей лавке";
            return "без награды";
        }
    }

    public partial class Expedition
    {
        public Meeting Meeting => Phase==Phase.Event ? entered.Meeting : null;
        // −1 запрещает платные обновления; положительное значение — остаток бесплатных обновлений.
        public int ShopEffect { get; private set; }

        Meeting ChooseMeeting()
        {
            if (SecondFloor) return new Meeting(C.sanctuary,Offers(C.sanctuary));
            var seen=new HashSet<string>(Path.Rows.SelectMany(row=>row)
                .Where(n=>n.Meeting!=null).Select(n=>n.Meeting.Spec.id));
            foreach(var spec in C.events.Where(e=>e.id!="roots" && !seen.Contains(e.id)).OrderBy(e=>rng.Next()))
            {
                if (spec.id=="clock" && (ShopEffect!=0 || !ShopAhead())) continue;
                var meeting=new Meeting(spec,Offers(spec));
                if (meeting.Choices.Any(d=>d.Index>=0 && d.Reason=="")) return meeting;
            }
            var fallback=C.events.Single(e=>e.id=="roots");
            return new Meeting(fallback,Offers(fallback));
        }

        bool ShopAhead()
        {
            var next=new HashSet<RoomNode>(entered.Next);
            for(int depth=entered.Depth+1;depth<Length;depth++)
                foreach(var node in Path.Rows[depth])
                {
                    if (!next.Contains(node)) continue;
                    if (C.encounters.Any(e=>e.room==node.Kind)) return true;
                    next.UnionWith(node.Next);
                }
            return false;
        }

        IEnumerable<Deal> Offers(EventSpec spec)
        {
            for(int index=0;index<spec.answers.Length;index++)
            {
                var a=spec.answers[index];
                var items=Bag.Where(i=>Eligible(i,a.sacrifice)).ToArray();
                if (a.success.prize=="rareSameWeapon" && items.Length>0)
                {
                    foreach(var group in items.GroupBy(i=>i.Base.attack))
                        yield return new Deal(this,spec,index,group.ToArray(),Prize(a.success.prize,group.Key),null);
                }
                else yield return new Deal(this,spec,index,items,Prize(a.success.prize),Prize(a.failure.prize));
            }
        }

        bool Eligible(Item item,string key)
        {
            string grade=C.rarities[item.Grade].id;
            switch(key)
            {
                case "commonNecklace": return item.Base?.category=="necklace" && (grade=="common" || grade=="uncommon");
                case "commonWeapon": return item.Base?.category=="weapon" && grade=="common";
                case "uncommonWeapon": return item.Base?.category=="weapon" && grade=="uncommon";
                case "commonScroll": return item.Spell?.category=="scroll" && grade=="common";
                case "uncommonArmor": return item.Base?.category=="armor" && grade=="uncommon";
                case "commonArmor": return item.Base?.category=="armor" && grade=="common";
                case "rareGear": return item.Base!=null && grade=="rare";
                case "rareMagic": return item.Spell!=null && grade=="rare";
                default: return false;
            }
        }

        Item Prize(string key,string role=null)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string tier=key=="crystal"?"rare":new[]{"common","uncommon","rare","epic"}.First(t=>key.StartsWith(t,StringComparison.Ordinal));
            bool magic=key=="crystal" || key=="rareCrystal" || key.EndsWith("Magic",StringComparison.Ordinal) || key.EndsWith("Scroll",StringComparison.Ordinal);
            var pool=loot.Available(tier,magic,SchoolLevel).Select(id=>loot.Make(id,0));
            switch(key)
            {
                case "rareNecklace": case "epicNecklace": pool=pool.Where(i=>i.Base.category=="necklace"); break;
                case "rareSameWeapon": pool=pool.Where(i=>i.Base.category=="weapon" && i.Base.attack==role); break;
                case "epicArmor": case "uncommonArmor": case "rareArmor": pool=pool.Where(i=>i.Base.category=="armor"); break;
                case "commonScroll": case "rareScroll": case "epicScroll": pool=pool.Where(i=>i.Spell.category=="scroll"); break;
                case "crystal": pool=pool.Where(i=>i.Spell.id=="crystal_target"); break;
                case "rareCrystal": pool=pool.Where(i=>i.Crystal); break;
                case "uncommonRanged": case "rareBow": pool=pool.Where(i=>i.Base.id=="bow"); break;
                case "epicWeapon": case "rareWeapon": pool=pool.Where(i=>i.Base.category=="weapon"); break;
                case "rareMagic": case "epicMagic": break;
                default: throw new ArgumentException(key);
            }
            var choices=pool.ToArray();
            return choices.Length==0?null:choices[rng.Next(choices.Length)];
        }

        public bool Accept(Deal deal,Item[] payment,Card card)
        {
            var m=Meeting;
            if (m==null || m.Resolved || deal==null || !m.Choices.Contains(deal) || deal.Reason!="") return false;
            if (payment==null || payment.Length!=deal.Count || payment.Distinct().Count()!=deal.Count ||
                payment.Any(i=>!deal.Items.Contains(i) || !Bag.Contains(i))) return false;
            if (deal.Cards.Length==0 ? card!=null : !deal.Cards.Contains(card) || !Cards.Contains(card) || card.Side>=card.MaxSide)
                return false;
            m.Selected=deal;
            if (deal.Index<0)
            {
                m.Result="Вы прошли мимо. Без изменений.";
                return true;
            }
            if (deal.Chance<100) m.Roll=rng.Next(1,101);
            var a=deal.Answer;
            var outcome=m.Won?a.success:a.failure;
            m.Reward=m.Won?deal.Prize:deal.Consolation;
            var changes=new List<string>();
            foreach(var item in payment)
            {
                Bag.Remove(item);
                changes.Add("−"+item.Name);
            }
            Dust-=a.dust;
            Health-=a.hp;
            if (a.dust>0) changes.Add("−"+a.dust+" пыли");
            if (a.hp>0) changes.Add("−"+a.hp+" здоровья");
            Dust+=outcome.dust;
            if (outcome.dust>0) changes.Add("+"+outcome.dust+" пыли");
            if (outcome.drafts>0)
            {
                DraftsLeft=outcome.drafts;
                SpellOffer=loot.Offer("boss",true,SchoolLevel);
                changes.Add("Легендарные артефакты получены");
            }
            int delta=outcome.restore?C.run.health-Health:Math.Min(C.run.health-Health,outcome.hp);
            Health+=delta;
            if (outcome.restore || outcome.hp!=0) changes.Add(delta==0?"Здоровье уже полное":delta.ToString("+0;−0")+" здоровья");
            if (m.Reward!=null)
            {
                Bag.Add(m.Reward);
                changes.Add("+"+m.Reward.Name);
            }
            if (outcome.expand)
            {
                card.Side=card.MaxSide;
                changes.Add("Карта №"+(Cards.IndexOf(card)+1)+" · "+card.Name+" "+card.Side+"×"+card.Side);
            }
            if (outcome.refresh!=0)
            {
                ShopEffect=outcome.refresh;
                changes.Add("Следующая лавка: "+(ShopEffect<0?"только первое обновление":"бесплатных обновлений — "+ShopEffect));
            }
            m.Result=(m.Won?"Сделка состоялась.":"Неудача.")+"\n"+string.Join(" · ",changes);
            return true;
        }
    }
}
