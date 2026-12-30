using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Garden;

class PrototypeTests
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
    }

    static void Reading()
    {
        var json = new JavaScriptSerializer();
        int pages=0;
        foreach (Lesson key in Enum.GetValues(typeof(Lesson)))
        {
            var book=GuideProgress.Restore(key,1,null);
            int total=GuideProgress.Count(key);
            pages+=total;
            Check(!book.Visit(-1) && !book.Visit(2) && !book.Finish(), "guide starts locked");
            for(int i=1;i<total;i++) Check(book.Visit(i), "guide next");
            Check(book.CanFinish && !book.Visit(total) && book.Visit(0) && !book.Finish(), "guide back");
            var saved=json.Deserialize<GuideProgress>(json.Serialize(book));
            book=GuideProgress.Restore(key,1,saved);
            Check(book.page==0 && book.lastSeen==total-1 && !book.done, "guide resume");
            Check(book.Visit(total-1) && book.Finish() && book.Visit(0) && book.done, "guide replay");
            Check(!GuideProgress.Restore(key,2,book).done, "guide new version");
            book.page=total;
            Check(GuideProgress.Restore(key,1,book).page==0, "guide invalid page");
        }
        Check(pages==30 && GuideProgress.Count(Lesson.Event)==2 && GuideProgress.Count(Lesson.Prestige)==2, "guide content");
    }

    static void Gift(Expedition run)
    {
        if(!run.MagicPending) return;
        var choices=run.SpellOffer.ToArray();
        int dust=run.Dust;
        run.Continue();
        Check(run.MagicPending && !run.CanRefresh && choices.Length==3 && choices.All(i=>i.Spell!=null && i.Price==0)
            && choices.Select(i=>i.Shape.id).Distinct().Count()==3 && !run.Buy(choices[0]),"free choice first");
        Check(run.TakeMagic(choices[0]) && run.Bag.Contains(choices[0]) && !run.TakeMagic(choices[1]) &&
            run.Dust==dust && run.GearOffer.Count==run.C.shop.slots && run.GearOffer.All(i=>i.Base!=null),"one free spell");
    }

    static void Advance(Expedition run)
    {
        Gift(run);
        run.Continue();
    }

    static void Main()
    {
        var c = new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText("Assets/Resources/GameConfig.json"));
        Reading();
        Roads(c);
        Opening(c);
        DungeonGuard(c);
        ShopLock(c);
        Combinations(c);
        PlaytestChanges(c);
        CatalogueAndGenerals(c);
        Chests(c);
        Events(c);
        Profiles(c);
        Prestige(c);
        Stock(c);
        Expanded(c);
        int starterWins=Enumerable.Range(0,100).Count(seed=>StarterRoute(c,seed));
        Console.WriteLine("starter route wins {0}/100",starterWins);
        Foundations(c);
        Bastion(c);
        var r = new Random(123);
        foreach (var size in new[] { c.board.standard, c.board.tutorial })
        {
            var b = new Board(size);
            Check(size.length==3 && size.height==4,"3 columns by 4 lines");
            foreach(bool enemy in new[]{false,true})
            {
                Check(b.Free(enemy,3,0,"melee") && b.Free(enemy,3,2,"ranged"),"last lane");
                Check(!b.Free(enemy,4,0,"melee") && !b.Free(enemy,3,3,"ranged"),"outside field");
            }
            Check(b.Free(false, 0, 0, "melee") && !b.Free(false, 0, 0, "support"), "front");
            Check(!b.Free(false, 0, size.length, "ranged"), "bounds");
            if (size.length > 1)
            {
                Check(b.Free(false,0,1,"melee") && !b.Free(false,0,2,"melee") && !b.Free(true,0,0,"ranged") && b.Free(true,0,2,"ranged") && b.Free(false, 0, 1, "support"), "back");
                b.Add(new Unit("a", "ranged", 2, 1), false, 0, 1);
            }
            var u = new Unit("b", "melee", 1, 1);
            b.Add(u, false, 0, 0);
            Check(b.First(false, 0) == u && !b.Free(false, 0, 0, "ranged"), "occupied");
            u.Hp = 0;
            Check((b.First(false, 0) != null) == (size.length > 1), "advance");
        }
        var fight = new Battle(c, r, c.generals.First(), c.run.health, false);
        var a = new Unit("a", "melee", 3, 5);
        var b1 = new Unit("b", "melee", 4, 1);
        fight.Field.Add(a, false, 0, 0);
        fight.Field.Add(b1, true, 0, 0);
        fight.AttackPhase(false).ToList();
        Check(!b1.Alive && fight.Target(a) == fight.Boss, "kill");
        fight.Boss.Hp = a.Attack;
        fight.AttackPhase(false).ToList();
        Check(fight.Finished && fight.Won, "exact lethal");
        fight.Hero.Hp = 0;
        Check(!fight.Won, "tie");
        var cards = Enumerable.Range(0, c.run.creatures + c.run.spells).Select(i => new Card(c, i >= c.run.creatures,c.schools[0])).ToList();
        var deck = new Deck<Card>(cards, c.hand, r);
        for (int turn = 0; turn < 30; turn++)
        {
            int expected=Math.Min(c.hand.limit,deck.Hand.Count+c.hand.drawPerTurn);
            deck.Deal();
            Check(deck.Hand.Count==expected,"draw");
            Check(deck.Hand.Concat(deck.Draw).Concat(deck.Discard).Distinct().Count() == cards.Count, "instances");
            var kept=deck.Hand.Skip(1).ToArray();
            deck.End(deck.Hand.First());
            Check(deck.Hand.SequenceEqual(kept),"unplayed hand preserved");
        }
        var tiny = new Deck<Card>(cards.Take(1), c.hand, r);
        tiny.Deal();
        Check(tiny.Hand.Count == 1, "tiny");
        var sword = new Loot(c, r).Make("sword", 0);
        var bag = new System.Collections.Generic.List<Item> { sword };
        var fighter = new Card(c, false,c.schools[0]);
        var spell = new Card(c, true,c.schools[0]);
        Check(!spell.Equip(sword, bag) && fighter.Equip(sword, bag), "compatibility");
        Check(fighter.Create(c).Damage == c.schools[0].attack + sword.Damage && !bag.Any(), "stats");
        var other = new Loot(c,r).Make("armor",0);
        bag.Add(other);
        Check(!fighter.Place(other,0,0,bag) && !fighter.Place(other,fighter.Side-1,0,bag), "overlap and bounds");
        Check(fighter.Place(sword,1,1,bag) && fighter.Gear.Count == 1, "move in grid");
        bag.Remove(other);
        fighter.Remove(sword, bag);
        Check(fighter.Create(c).Damage == c.schools[0].attack && bag.Single() == sword, "remove");
        foreach (var art in c.artifacts.Where(x => x.category == "crystal"))
        {
            var gem = new Item { Spell = art };
            bag.Add(gem);
            Check(spell.Equip(gem, bag) && spell.Crystal == gem && !spell.Gear.Any(), "crystal");
        }
        var loot = new Loot(c, r);
        for (int i = 0; i < c.rarities.Length; i++)
        {
            var item = loot.Make("sword", i);
            Check(item.Percent.Count == c.rarities[i].count && (item.Skill != null) == c.rarities[i].special, "loot");
        }
        foreach (var room in c.encounters)
            for (int i = 0; i < 100; i++)
                Check(c.dungeon1.For(room.room)[loot.GradeForSlot(room.room,i%c.run.rewardCount)] > 0, "weight");
        var fx = new Battle(c, r, c.generals.First(), c.run.health, false);
        var striker = new Unit("a", "melee", 20, 4) { Hp = 1, Lifesteal = 50, DoubleHit = 100, Splash = 50, Regen = 10 };
        var rear = new Unit("b", "ranged", 12, 1);
        fx.Field.Add(striker, false, 0, 0);
        fx.Field.Add(new Unit("b", "melee", 11, 1), true, 0, 0);
        fx.Field.Add(rear, true, 0, 1);
        fx.AttackPhase(false).ToList();
        Check(striker.Hp == 9 && rear.Hp == 8, "double, splash, regen, vamp");
        var spells = new Battle(c, r, c.generals.First(), c.run.health, false);
        var plain = new Card(c, true,c.schools[1]);
        Check(!spells.Playable(plain) && !spells.Copy(spells.Hero), "empty and general");
        var patient = new Unit("patient", "ranged", 5, 1) { Hp = 2 };
        spells.Field.Add(patient, false, 0, 1);
        Check(spells.Legal(plain, false, 0, 1), "aim");
        spells.Cast(plain, patient);
        Check(patient.Hp == 2 + c.foundations.soulPower && spells.Copy(patient), "heal/copy");
        Check(spells.Field.Side(false).Count() == 2, "one copy");
        var ward = new Unit("g", "melee", 3, 1) { Type = c.enemyCards.First(x => x.id == "golem") };
        spells.Field.Add(ward, true, 0, 0);
        Check(!spells.Legal(plain, true, 0, 0), "immune");
        foreach (var g in c.generals)
        {
            var test = new Battle(c, r, g, c.run.health, false);
            test.Start(cards);
            Check(!test.Play(new Card(c, false,c.schools[0])).Any() && !test.Busy, "foreign card");
            var first = test.Player.Hand.FirstOrDefault(x => !x.Spell);
            var steps = test.Play(first);
            Check(test.Busy && !test.Play(first).Any(), "one action");
            steps.ToList();
            if (test.Round == 1)
            {
                Check(test.Summoned && !test.Play(test.Player.Hand.First(x => !x.Spell)).Any(), "no second summon");
                Check(test.Field.Side(false).Count() == 1 && test.Boss.Hp == test.Boss.Max, "hold attacks");
                test.Play(null).ToList();
            }
            Check(test.Round == 2 && !test.Busy && test.Boss.Hp < test.Boss.Max, "first strike");
            if (test.Plan.id == "adaptive")
            {
                test.Boss.Hp = test.Boss.Max / 2;
                Check(test.Priorities == test.Plan.priorities, "50%");
                test.Boss.Hp--;
                Check(test.Priorities == test.Plan.defensive, "below");
            }
        }
        EnemyRounds(c, cards);
        var sample = new Expedition(c, true, r,shortRoute:true);
        sample.Salvage(sample.Bag.First());
        Check(sample.Dust == c.dust.salvageYield, "salvage");
        sample.Craft(false);
        Check(sample.Cards.Count == cards.Count + 1, "craft");
        sample.Choose("normal");
        sample.Begin();
        var initial=sample.Fight.Player.Hand.ToArray();
        Check(initial.Length==4 && initial.Count(k=>k.Spell)==2,"balanced opening with crafted card");
        sample.Fight.Play(null).ToList();
        Check(initial.SequenceEqual(sample.Fight.Player.Hand) && sample.Fight.Player.Draw.Count==3,"pass keeps all cards");
        var player=sample.Fight.Player;
        player.End(initial[0]);
        player.End(initial[2]);
        player.Deal();
        Check(player.Hand.Count==4 && player.Draw.Count==1 && player.Discard.Count==2,"two played");
        player.End(initial[1]);
        player.Deal();
        Check(player.Hand.Count==4 && player.Draw.Count==0 && player.Discard.Count==3,"one slot");
        player.Deal();
        Check(player.Discard.Count==3 && player.Draw.Count==0,"full hand does not reshuffle");
        Check(!sample.Equip(sample.Cards.First(), sample.Bag.First()), "lock");
        sample.Fight.Hero.Hp = 0;
        sample.Finish();
        Check(sample.Phase == Phase.Defeat, "defeat");
        var reverse = new Battle(c, r, c.generals.First(), c.run.health, false);
        reverse.Start(cards);
        reverse.Field.Add(new Unit("foe","melee",10,1),true,0,0);
        reverse.Play(reverse.Player.Hand.First(x => x.Spell),true,0,0).ToList();
        Check(reverse.CastSpell && !reverse.Summoned && !reverse.Play(reverse.Player.Hand.Last(x=>x.Spell),true,0,0).Any(), "spell first");
        reverse.Play(reverse.Player.Hand.First(k=>!k.Spell),false,1,0).ToList();
        Check(reverse.Round == 2 && !reverse.CastSpell && reverse.Player.Hand.Count==4 &&
            reverse.Player.Draw.Count==0 && reverse.Player.Discard.Count==2,"reset and draw two");
        int bosses = 0, epic = 0, epicWins = 0, lastHpLosses = 0;
        int wins = 0, battles = 0, turns = 0, passes = 0, choices = 0, single = 0;
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int game = 0; game < 100; game++)
        {
            var run = new Expedition(c, game % 2 == 0, new Random(game),shortRoute:true);
            var units = run.Cards.Where(x => !x.Spell).ToArray();
            foreach (var item in run.Bag.ToArray())
            {
                var who = item.Spell != null ? run.Cards.First(x => x.Spell) :
                    item.Base.id == "bow" ? units[1] : units[0];
                if (item.Base?.id != "staff") run.Equip(who, item);
            }
            string last = null;
            while (run.Phase == Phase.Map)
            {
                var rooms = run.Path.Choices.ToArray();
                run.Enter(rooms[r.Next(rooms.Length)]);
                if (run.Phase==Phase.Chest) { run.Claim(run.Treasure.Items.First()); Advance(run); continue; }
                if (run.Phase==Phase.Event) { run.Accept(run.Meeting.Choices.First(),Array.Empty<Item>(),null); Advance(run); continue; }
                if (run.Phase == Phase.Camp)
                {
                    var upgrade = run.Cards.First(x => x.Side < x.MaxSide);
                    int health = run.Health + run.RestAmount;
                    if (game % 2 == 0) { run.Camp(null); Check(run.Health == health, "rest"); }
                    else { run.Camp(upgrade); Check(upgrade.Side == upgrade.MaxSide, "upgrade"); }
                    continue;
                }
                var f = run.Fight;
                Check(f.Opponent.id != last || f.Opponent.room == "boss", "no repeat");
                if (f.Opponent.room == "boss") bosses++;
                Check(f.Strength == Math.Round(c.power.At(run.Depth,run.Length,run.SecondFloor),MidpointRounding.AwayFromZero), "power");
                last = f.Opponent.id;
                seen.Add(last);
                run.Begin();
                battles++;
                while (!f.Finished)
                {
                    var opts = f.Player.Hand.Where(f.Playable).ToArray();
                    var unit = opts.Where(x => !x.Spell).OrderByDescending(x => x.Create(c).Damage).FirstOrDefault();
                    var magic = opts.FirstOrDefault(x => x.Spell && f.Legal(x, true, -1, -1));
                    if (unit != null && opts.Any(x => x.Spell)) choices++;
                    if (unit != null && (unit.Create(c).Damage > c.schools[0].attack || magic == null))
                    {
                        var cells = from row in Enumerable.Range(0, f.Field.Size.height)
                                    from col in Enumerable.Range(0, f.Field.Size.length)
                                    where f.Legal(unit, false, row, col)
                                    orderby f.Field.First(true, row) == null descending, col descending
                                    select new { row, col };
                        var cell = cells.First();
                        f.Play(unit, false, cell.row, cell.col).ToList();
                    }
                    else if (magic != null) f.Play(magic, true, -1, -1).ToList();
                    else if (opts.Length > 0)
                    {
                        var s = opts.First();
                        var t = f.Field.Side(true).Concat(f.Field.Side(false)).First(x => f.Legal(s, x.Hostile, x.Row, x.Col));
                        f.Play(s, t.Hostile, t.Row, t.Col).ToList();
                    }
                    else { passes++; f.Play(null).ToList(); }
                    if (f.Finished || (!f.Summoned && !f.CastSpell)) turns++;
                    Check(f.Finished || f.Round <= 500, "test watchdog");
                }
                if (f.Round==1)
                {
                    single++;
                    if (!f.Won && run.Health==1) lastHpLosses++;
                }
                run.Finish();
                if (run.Phase == Phase.Defeat) break;
                // Бот предпочитает прямой урон и сразу ставит бесплатную награду.
                var reward=run.SpellOffer.OrderByDescending(item=>item.Spell.effects
                    .Where(e=>e.type=="addDamage").Sum(e=>e.amount)).ThenByDescending(item=>item.Grade).First();
                Check(run.TakeMagic(reward),"bot reward");
                foreach(var candidateSpell in run.Cards.Where(x=>x.Spell && (!reward.Crystal || x.Crystal==null))
                    .OrderByDescending(x=>x.Crystal!=null).ThenByDescending(x=>x.Power(c)))
                    if(run.Equip(candidateSpell,reward)) break;
                int start = run.Dust;
                Check(start >= run.Earned, "payout");
                foreach (var pick in run.GearOffer.OrderByDescending(x => x.Damage).ThenByDescending(x => x.Health).ToArray())
                {
                    if (pick.Base.id == "staff" || run.SecondFloor && f.Opponent.room == "boss") continue;
                    int old = run.Dust;
                    if (!run.Buy(pick)) { Check(run.Dust == old, "no overdraft"); continue; }
                    Check(!run.Buy(pick) && run.Dust == old - pick.Price, "purchase once");
                    foreach (var u in units.Where(x=>x.Role!="support").OrderBy(x => x.Gear.Count)) if (run.Equip(u, pick)) break;
                }
                Advance(run);
            }
            if (run.Phase == Phase.Victory) wins++;
            if (units.SelectMany(x => x.Gear).Any(i => c.rarities[i.Grade].id == "epic"))
            {
                epic++;
                if (run.Phase == Phase.Victory) epicWins++;
            }
        }
        Console.WriteLine("boss attempts {0}, epic wins {1}/{2}", bosses, epicWins, epic);
        Console.WriteLine("wins {0}/100 battles {1} turns {2} passes {3} choices {4} first turn finishes {5}", wins,battles,turns,passes,choices,single);
        Check(c.generals.Where(g=>!g.second).All(g=>seen.Contains(g.id)), "coverage");
        Console.WriteLine("first-turn defeats entering on last HP: "+lastHpLosses);
        var market = new Expedition(c, false, new Random(79),shortRoute:true);
        market.Choose("normal");
        market.Begin();
        market.Fight.Boss.Hp = 0;
        market.Finish();
        int coins = market.Dust;
        market.Finish();
        Check(coins == market.Dust, "no double payment");
        var bought=market.SpellOffer.First();
        Gift(market);
        var oldOffer=market.GearOffer.First();
        market.RefreshShop();
        Check(!market.Buy(oldOffer) && market.Dust==coins,"expired offer");
        var original=market.Cards.Last();
        foreach(var part in original.Gear.ToArray()) market.Remove(original,part);
        Check(market.Equip(original,bought),"magic reward");
        Check(!market.Place(original,bought,-1,0), "grid off edge");
        Advance(market);
        market.Choose("normal");
        market.Begin();
        market.Fight.Boss.Hp = 0;
        market.Finish();
        Advance(market);
        market.Choose("camp");
        market.Camp(original);
        Check(original.Side == c.inventory.spellUpgraded && original.Slots == c.inventory.spellUpgraded*c.inventory.spellUpgraded &&
            (original.Gear.Contains(bought) || original.Crystal == bought), "expanded equipment");
        market.Choose("normal");
        market.Begin();
        market.Fight.Boss.Hp = 0;
        market.Finish();
        Advance(market);
        market.Choose("camp");
        market.Camp(original);
        Check(market.Phase == Phase.Camp && original.Side == c.inventory.spellUpgraded, "no second upgrade");
        Statuses(c);
        Console.WriteLine("Rules OK");
        Check(wins>0 && wins<bosses && single==lastHpLosses && lastHpLosses<=1,"balance regression");
        Check(starterWins>0 && epic>epicWins,
            "Balance: starter wins "+starterWins+", epic losses "+(epic-epicWins)+" (both must be positive)");
        Console.WriteLine("OK");
    }

    // Целый бой на стандартных правилах без подмены здоровья и колод.
    static void OpeningFight(Config c, SchoolSpec school)
    {
        int wins=0,casts=0;
        for(int seed=0;seed<12;seed++)
        {
            var run=new Expedition(c,true,new Random(seed),school,shortRoute:true);
            var bodies=run.Cards.Where(card=>!card.Spell).ToArray();
            foreach(var item in run.Bag.ToArray())
            {
                if(item.Spell!=null) run.Equip(run.Cards.Last(),item);
                else if(item.Base.id!="staff") run.Equip(bodies[item.Base.id=="bow"?1:0],item);
            }
            run.Choose("normal");
            run.Begin();
            var b=run.Fight;
            while(!b.Finished && b.Round<100)
            {
                var spell=b.Player.Hand.FirstOrDefault(card=>card.Spell && b.Playable(card));
                if (spell!=null)
                {
                    bool foes=!spell.Healing;
                    var victim=b.Field.Side(foes).Concat(new[]{foes?b.Boss:b.Hero})
                        .FirstOrDefault(u=>b.Legal(spell,foes,u.Row,u.Col));
                    if(victim!=null)
                    {
                        b.Play(spell,foes,victim.Row,victim.Col).ToList();
                        casts++;
                        continue;
                    }
                }
                var choice=(from card in b.Player.Hand where !card.Spell
                            from row in Enumerable.Range(0,b.Field.Size.height)
                            from col in Enumerable.Range(0,b.Field.Size.length)
                            where b.Legal(card,false,row,col)
                            orderby b.Field.First(true,row)==null descending, card.Create(c).Attack descending
                            select new{card,row,col}).FirstOrDefault();
                if(choice!=null) b.Play(choice.card,false,choice.row,choice.col).ToList();
                else b.Play(null).ToList();
            }
            Check(b.Finished,"opening watchdog");
            run.Finish();
            if(run.Phase==Phase.Reward)
            {
                wins++;
                int dust=run.Dust;
                Advance(run);
                run.Choose("normal");
                run.Begin();
                Check(run.Depth==1 && run.Phase==Phase.Battle && run.Dust==dust &&
                    !run.Short && run.Fight.Field.Size.length==c.board.standard.length,"second battle without purchase");
            }
        }
        Console.WriteLine("{0}: opening victories {1}/12, casts {2}",school.id,wins,casts);
        Check(wins>0 && casts>0,"opening fight "+school.id);
    }

    static void Foundations(Config c)
    {
        var rng=new Random(120);
        foreach (var school in c.schools) OpeningFight(c,school);
        var druid=c.schools.First(s=>s.id=="druid");
        var loot=new Loot(c,rng);
        var route=c.run.route;
        try
        {
            // Удлиняем только тестовый маршрут. Каждая комната проходит через Begin и Finish.
            c.run.route=Enumerable.Repeat(route.First(),16).ToArray();
            foreach(var school in c.schools)
            {
                var run=new Expedition(c,false,rng,school,shortRoute:true);
                Check(run.Cards.Count==6 && run.Cards.Select(a=>a.Core).Distinct().Count()==6,"unique start");
                var body=run.Cards.First();
                var spell=run.Cards.Last();
                var root=body.Core;
                var soul=spell.Core;
                var spare=run.Cards.First(a=>a.Spell);
                var idle=spare.Core;
                Check(run.MoveCore(spare,null) && !run.MoveCore(body,idle) && run.Reserve.Contains(idle),"compatibility");
                Check(spare.Gear.Any(i=>i.Spell?.id==school.scroll) && spell.Healing==school.healing,"starter scroll");
                if(school==druid) Check(run.Cards.Where(a=>!a.Spell).Select(a=>a.Weapon).Distinct().Count()==3,"druid weapons");
                for(int n=1;n<=15;n++)
                {
                    run.Choose("normal");
                    run.Begin();
                    Check(!run.MoveCore(body,null) && !run.MoveCore(spare,idle),"combat lock");
                    run.Fight.Boss.Hp=0;
                    run.Finish();
                    run.Finish();
                    Check(run.SpellOffer.All(i=>string.IsNullOrEmpty(i.Spell.school) || i.Spell.school==school.id),"school reward");
                    Gift(run);
                    run.RefreshShop();
                    Check(root.Experience==n && soul.Experience==n && idle.Experience==0,"xp once");
                    int level=n>=15?3:n>=5?2:1;
                    Check(root.Level==level && root.Damage==(school==druid?0:level) &&
                        root.Health==(school==druid?2*level:level+2),"body growth");
                    Check(soul.Power==1+n/5 && soul.BattlesLeft==5-n%5,"soul growth");
                    Advance(run);
                }
                Check(run.MoveCore(spell,null) && run.MoveCore(spare,soul) && !run.MoveCore(spell,soul) &&
                    spare.Power(c)==5 && spell.Power(c)==0,"transfer soul");
                Check(run.MoveCore(body,null) && run.MoveCore(run.Cards[1],root) &&
                    run.Cards[1].Core.Level==3 && run.Reserve.Count==2,"transfer body");
                Check(new Expedition(c,false,rng,school,shortRoute:true).Cards.All(card=>card.Core.Level==1 && card.Core.Experience==0),"reset");
            }
        }
        finally { c.run.route=route; }
        var game=new Expedition(c,false,rng,shortRoute:true);
        var puppet=game.Cards.First();
        var magic=game.Cards.Last();
        foreach(var card in game.Cards) { game.MoveCore(card,null); foreach(var piece in card.Gear.ToArray()) game.Remove(card,piece); }
        Check(!game.HasAssembly && !puppet.Assembled && !magic.Assembled,"stripped deck");
        foreach(var id in new[]{"scroll_damage","hex_shield","crystal_target"})
        {
            var item=loot.Make(id,0);
            game.Bag.Add(item);
            Check(game.Equip(magic,item),"keep spell gear");
        }
        Check(game.Equip(puppet,game.Bag.First(i=>i.Base?.id=="sword")) && !puppet.Assembled &&
            puppet.Create(c).Attack==0 && magic.Power(c)==0,"no core no action");
        game.Choose("normal");
        game.Begin();
        var f=game.Fight;
        Check(!f.Play(magic,true,-1,-1).Any() && !f.Play(puppet).Any() && !f.CastSpell && !f.Summoned &&
            f.Player.Hand.Count==c.hand.limit && !f.Player.Discard.Any() && !f.Finished,"invalid action preserved");
        while(!f.Finished && f.Round<100) f.Play(null).ToList();
        Check(f.Finished && !f.Won,"pass to defeat");
        var armor=loot.Named("R07");
        var bag=new List<Item>{armor};
        foreach(var id in new[]{"bow","staff"})
        {
            var weapon=loot.Make(id,0);
            bag.Add(weapon);
            puppet.Equip(weapon,bag);
        }
        puppet.Equip(armor,bag);
        var b=new Battle(c,rng,c.generals.First(),c.run.health,false);
        b.Start(new[]{puppet});
        Check(puppet.Assembled && b.Playable(puppet) && !b.Legal(puppet,false,0,1),"wall placement");
        var wall=puppet.Create(c);
        b.Deploy(wall,0,0);
        wall.Boost=10;
        Check(wall.Attack==0 && wall.Max>0 && !b.AttackPhase(false).Any() && b.Boss.Hp==b.Boss.Max,"wall cannot act");
        var living=new Card(c,false,druid);
        var sap=living.Create(c);
        b.Deploy(sap,1,0);
        Check(!b.AttackPhase(false).Any() && sap.Attack==0,"zero attack");
        var staff=loot.Make("staff",0);
        bag.Add(staff);
        living.Equip(staff,bag);
        b.Deploy(living.Create(c),0,1);
        wall.Hp--;
        b.AttackPhase(false).ToList();
        Check(wall.Hp==wall.Max,"support heals wall");
        var bow=loot.Make("bow",0);
        bag.Add(bow);
        living.Equip(bow,bag);
        b.Deploy(living.Create(c),1,1);
        b.AttackPhase(false).ToList();
        Check(b.Boss.Hp==b.Boss.Max-bow.Damage-staff.Damage && staff.Health==0 && staff.Damage>0,"open druid lane");
        var cure=new Card(c,true,druid);
        cure.Gear.Add(loot.Make("scroll_heal",0));
        cure.Gear.Add(loot.Make("scroll_damage",0));
        Check(cure.Power(c)==2 && !b.Legal(cure,false,0,0),"only matching scroll and missing hp");
        wall.Hp-=2;
        b.Cast(cure,wall);
        Check(wall.Hp==wall.Max,"heal from soul");
        cure.Gear.Add(loot.Make("hex_shield",0));
        b.Cast(cure,wall);
        b.Cast(cure,wall);
        Check(wall.Shield==1 && Battle.Hurt(wall,2,true)==0 && wall.Shield==0,"refresh shield");
        var exact=loot.Make("crystal_target",0);
        bag.Add(exact);
        cure.Equip(exact,bag);
        b.Hero.Hp--;
        Check(b.Legal(cure,false,-1,-1),"heal general with crystal");
        b.Cast(cure,b.Hero);
        Check(b.Hero.Hp==b.Hero.Max && b.Hero.Shield==0 && !b.Legal(cure,false,-1,-1),
            "no shield or overheal general");
        var fire=new Card(c,true,c.schools[0]);
        var barrier=new Unit("immune","melee",10,2) { Type=c.enemyCards.First(e=>e.id=="golem") };
        b.Field.Add(barrier,true,1,0);
        b.Field.Add(new Unit("protected","ranged",2,1),true,1,1);
        Check(!b.Legal(fire,true,1,0) && !b.Legal(fire,true,1,1) && !b.Legal(fire,true,-1,-1),
            "line blocked by immunity");
        var swap=new Expedition(c,false,rng,shortRoute:true);
        var original=swap.Cards.First();
        var replacement=swap.Cards[1];
        var heart=original.Core;
        for(int i=0;i<5;i++)
        {
            if(i==4)
            {
                Check(heart.BattlesLeft==1 && swap.MoveCore(original,null) && swap.MoveCore(replacement,heart),"move before threshold");
                Check(swap.Reserve.Single().Experience==4,"spare before level");
            }
            swap.Choose(c.run.route[swap.Depth].rooms.Last());
            Check(swap.Phase==Phase.Prepare,"combat route");
            swap.Begin();
            swap.Fight.Boss.Hp=0;
            swap.Finish();
            Advance(swap);
        }
        Check(replacement.Core==heart && heart.Level==2 && swap.Reserve.Single().Experience==4,"moved heart levels");
        var craft=new Expedition(c,false,rng,shortRoute:true);
        foreach(var piece in craft.Bag.ToArray()) craft.Salvage(piece);
        craft.Craft(false);
        craft.Craft(true);
        Check(craft.Cards.Count==8 && craft.Cards.Skip(6).All(a=>a.Core==null),"craft blank");
    }

    // Зафиксированный маршрут без покупок. Лук надевается последним, поэтому боец стреляет.
    static bool StarterRoute(Config c,int seed)
    {
        var run=new Expedition(c,true,new Random(seed),shortRoute:true);
        var archer=run.Cards.First(k=>k.Role=="ranged");
        var fire=run.Cards.First(k=>k.Spell);
        foreach(var body in run.Cards.Where(k=>!k.Spell))
            foreach(var g in body.Gear.ToArray()) run.Remove(body,g);
        foreach (var piece in run.Bag.OrderBy(g=>g.Base?.id=="bow").ToArray())
            Check(run.Equip(piece.Spell==null?archer:fire,piece),"starter loadout");
        while(run.Phase==Phase.Map)
        {
            run.Enter(run.Path.Choices.First());
            if (run.Phase==Phase.Chest) { run.Claim(run.Treasure.Items.First()); Advance(run); continue; }
            if (run.Phase==Phase.Event) { run.Accept(run.Meeting.Choices.Last(d=>d.Index>=0),Array.Empty<Item>(),null); Advance(run); continue; }
            if (run.Phase==Phase.Camp)
            {
                run.Camp(run.RestAmount>0?null:run.Cards.First(k=>k.Side<k.MaxSide));
                continue;
            }
            run.Begin();
            var b=run.Fight;
            while(!b.Finished && b.Round<100)
            {
                var cell=(from card in b.Player.Hand where !card.Spell
                    from row in Enumerable.Range(0,b.Field.Size.height)
                    from col in Enumerable.Range(0,b.Field.Size.length)
                    where b.Legal(card,false,row,col)
                    orderby card==archer descending,b.Field.First(true,row)==null descending,row descending,col descending
                    select new {card,row,col}).FirstOrDefault();
                if (cell!=null) b.Play(cell.card,false,cell.row,cell.col).ToList();
                else if (b.Player.Hand.Contains(fire) && b.Legal(fire,true,-1,-1)) b.Play(fire,true,-1,-1).ToList();
                else
                {
                    var cast=(from card in b.Player.Hand where card.Spell
                        from foe in b.Field.Side(true)
                        where b.Legal(card,true,foe.Row,foe.Col)
                        orderby foe.Attack descending select new {card,foe}).FirstOrDefault();
                    if (cast==null) b.Play(null).ToList();
                    else b.Play(cast.card,true,cast.foe.Row,cast.foe.Col).ToList();
                }
            }
            Check(b.Finished,"starter room "+run.Depth);
            if(!b.Won) return false;
            run.Finish();
            Advance(run);
        }
        return run.Phase==Phase.Victory;
    }

    sealed class PercentRandom : Random
    {
        public int Value,Calls;
        public PercentRandom(int seed):base(seed) {}
        public override int Next(int min,int max)
        {
            if(Value==0 || min!=1 || max!=101) return base.Next(min,max);
            Calls++;
            return Value;
        }
    }

    static void CatalogueAndGenerals(Config c)
    {
        var shelf=new HashSet<string>();
        var offers=new HashSet<string>();
        var rng=new Random(54321);
        foreach(var school in c.schools)
        {
            var practice=new Expedition(c,false,rng,school,shortRoute:true);
            practice.PreparePreset(c.presets.First());
            var loot=new Loot(c,rng,school);
            foreach(var item in practice.Bag.Where(i=>i.Spec!=null || i.Spell!=null).ToArray())
            {
                var card=new Card(c,item.Spell!=null,school);
                Check(card.Equip(item,practice.Bag),"shelf fit "+item.Name);
                Check(item.Spec!=null?item.Spec.perks.All(p=>!string.IsNullOrWhiteSpace(p.text)):
                    !string.IsNullOrEmpty(item.Details) && item.Details!=item.Spell.effects[0].type,"display "+item.Name);
                shelf.Add(item.Shape.id);
            }
            foreach (var room in c.encounters)
            foreach (bool magic in new[]{true,false})
            for(int trial=0;trial<250;trial++)
            {
                var row=loot.Offer(room.room,magic,c.progression.maxLevel);
                if (room.room=="elite")
                    Check(row.Count==(magic?3:5) && row.Count(i=>c.rarities[i.Grade].id=="rare")== (magic?2:3) &&
                        row.Count(i=>c.rarities[i.Grade].id=="epic")== (magic?1:2) && row.All(i=>(i.Spell!=null)==magic),"elite row");
                offers.UnionWith(row.Select(i=>i.Shape.id));
            }
        }
        var catalogue=c.artifacts.Select(a=>a.id).Concat(c.equipment.Select(i=>i.id));
        Check(shelf.SetEquals(catalogue),"missing on shelf "+string.Join(",",catalogue.Except(shelf)));
        Check(offers.SetEquals(catalogue),"shop coverage "+string.Join(",",catalogue.Except(offers)));

        var game=new Expedition(c,false,rng,shortRoute:true);
        var profile=new Profile();
        foreach(var room in new[]{"normal","elite"})
        {
            game.Choose(room);
            game.Begin();
            Check(!profile.RecordVictory(game),"no early bestiary");
            game.Fight.Boss.Hp=0;
            game.Finish();
            Check(profile.RecordVictory(game) && !profile.RecordVictory(game) &&
                profile.Defeated(game.Fight.Opponent.id)==1,"one victory");
            if(room=="elite")
            {
                Check(game.SpellOffer.Count(i=>i.Grade==2)==2,"elite magic");
                Gift(game);
                game.RefreshShop();
                Check(game.GearOffer.Count(i=>i.Grade==2)==3 && game.GearOffer.Count(i=>i.Grade==3)==2,"elite refresh");
            }
            Advance(game);
        }
        var legion=c.generals.First(g=>g.id=="legionnaire");
        var battle=new Battle(c,rng,legion,c.run.health,false);
        battle.Start(game.Cards);
        battle.FoeDeck.Draw.Clear();
        battle.FoeDeck.Hand.Add(c.enemyCards.First(e=>e.id=="weaken"));
        var weak=new Unit("weak","melee",6,1);
        var strong=new Unit("strong","melee",6,4);
        var rear=new Unit("rear","ranged",6,2);
        battle.Field.Add(weak,false,0,0);
        battle.Field.Add(strong,false,1,0);
        battle.Field.Add(rear,false,1,1);
        var step=battle.Play(null).First(a=>a.Signal==BattleSignal.Weaken);
        Check(step.Lane==1 && weak.Weak==0 && strong.Weak==c.combat.weaken && rear.Weak==strong.Weak,"weaken one lane");
        battle=new Battle(c,rng,legion,c.run.health,false);
        battle.Start(game.Cards);
        battle.FoeDeck.Draw.Clear();
        battle.FoeDeck.Hand.Add(c.enemyCards.First(e=>e.id=="archer"));
        battle.Play(null).First(a=>a.Source==battle.Boss);
        Check(battle.Field.Side(true).Count()==2 && battle.Field.Side(true).All(u=>u.Max==2),"two archers");
        battle=new Battle(c,rng,legion,c.run.health,false);
        battle.Field.Add(new Unit("a","melee",6,1),false,0,0);
        battle.Field.Add(new Unit("b","ranged",6,1),false,0,1);
        battle.Field.Add(new Unit("c","ranged",6,1),true,0,1);
        var spell=game.Cards.First(a=>a.Spell);
        Check(battle.Legal(spell,false,0,0) && !battle.Legal(spell,false,0,1) && battle.Legal(spell,true,0,1),"direct aim");
        foreach(var order in new[]{new[]{"bow","sword"},new[]{"sword","bow"}})
        {
            var card=new Card(c,false,c.schools[0]);
            var loot=new Loot(c,rng);
            foreach(var id in order)
            {
                var item=loot.Make(id,0);
                Check(card.Equip(item,new List<Item>{item}),"mixed weapon fit");
            }
            Check(card.Role=="ranged" && !battle.Legal(card,false,1,0) && battle.Legal(card,false,1,1) &&
                battle.Legal(card,false,1,2),"bow priority");
        }
        Console.WriteLine("Catalogue OK: "+shelf.Count+" shelf, "+offers.Count+" shop. Generals, elite refresh, bow and aim OK");
    }

    sealed class ShopRoll : Random { public int Value; public override int Next(int max) => Value; }

    static void Combinations(Config c)
    {
        var rng=new Random(478);
        var loot=new Loot(c,rng);
        Func<Battle> fight=()=>new Battle(c,rng,c.generals.First(),c.run.health,false);
        Func<bool,string[],Card> spell=(heal,ids)=>{
            var card=new Card(c,true,c.schools[heal?1:0]);
            var bag=ids.Select(id=>loot.Make(id,0)).ToList();
            foreach(var item in bag.ToArray()) Check(card.Equip(item,bag),"spell fit "+item.Name);
            return card;
        };
        Func<string[],Unit> unit=ids=>{
            var card=new Card(c,false,c.schools[0]);
            var bag=ids.Select(id=>loot.Named(id)).ToList();
            foreach(var item in bag.ToArray()) Check(card.Equip(item,bag),"unit fit "+item.Name);
            return card.Create(c);
        };
        var b=fight();
        var victim=new Unit("one","melee",100,5);
        var rear=new Unit("two","ranged",100,5);
        var other=new Unit("three","melee",100,5);
        b.Field.Add(victim,true,0,0);
        b.Field.Add(rear,true,0,1);
        b.Field.Add(other,true,1,0);
        var frost=spell(false,new[]{"toxicBomb","venomDrop","frost","iceLane"});
        Check(b.Legal(frost,true,0,1),"lane target");
        b.Cast(frost,rear);
        Check(victim.Sleep==1 && rear.Sleep==1 && victim.Poison==8 && rear.Poison==8 &&
            other.Sleep==0 && other.Poison==0,"freeze lane and multiply after poison");
        var arc=spell(false,new[]{"arcBolt"});
        b.Cast(arc,other);
        Check(other.Hp==99 && victim.Hp==95 && rear.Hp==95,"chain once per secondary");
        var mage=unit(new[]{"C_focus"});
        b.Deploy(mage,1,0);
        var weaken=spell(false,new[]{"blunt"});
        b.Cast(weaken,other);
        Check(other.Hp==97 && other.Attack==3,"mage damage and debuff");
        var boost=spell(true,new[]{"edge"});
        int old=mage.Attack;
        b.Cast(boost,mage);
        Check(mage.Attack==old+2,"mage buff");
        b=fight();
        var striker=unit(new[]{"C_venom","R_doubleHit","R_doubleHit"});
        victim=new Unit("tank","melee",150,1);
        b.Deploy(striker,0,0);
        b.Field.Add(victim,true,0,0);
        b.AttackPhase(false).ToList();
        Check(striker.DoubleHit==100 && victim.Poison==2,"venom on both hits");
        b=fight();
        var axe=unit(new[]{"C_lifesteal","C_splash"});
        b.Deploy(axe,0,0);
        axe.Hp=1;
        b.Field.Add(victim,true,0,0);
        b.Field.Add(rear,true,0,1);
        int start=rear.Hp;
        b.AttackPhase(false).ToList();
        Check(axe.Hp>1 && rear.Hp<start,"cleave and lifesteal");
        Console.WriteLine("Combinations OK: poison, frost, chain, spell power, double hit, cleave, leech");
    }

    static void ShopLock(Config c)
    {
        var rng=new Random(56);
        for(int depth=0;depth<c.run.road.Length;depth++)
        {
            var weights=new int[c.rarities.Length];
            var roll=new ShopRoll();
            var shop=new Loot(c,roll);
            for(int i=0;i<100;i++)
            {
                roll.Value=i*(c.run.road.Length-1);
                weights[shop.GradeForSlot("normal",0,false,depth,c.run.road.Length)]++;
            }
            Check(weights.SequenceEqual(new[]{63-3*depth,32,4+2*depth,1+depth,0}),"room odds "+depth);
        }
        var run=new Expedition(c,false,rng,shortRoute:true);
        WinRoom(run,run.Health);
        Gift(run);
        var first=run.GearOffer[0];
        var second=run.GearOffer[1];
        Check(run.ToggleLock(first) && run.ToggleLock(second) && run.LockedOffer==second,"exclusive lock");
        int before=run.Dust;
        run.RefreshShop();
        Check(run.Dust==before && run.LockedOffer==null && run.GearOffer.Contains(second) && !run.GearOffer.Contains(first),"carry once");
        run.RefreshShop();
        Check(run.Dust==before-c.shop.refresh && !run.GearOffer.Contains(second) && !run.ToggleLock(second),"lock expired");
        var carried=run.GearOffer.First(i=>i.Grade<2);
        Check(run.ToggleLock(carried) && run.ToggleLock(carried) && run.LockedOffer==null,"unlock");
        run.ToggleLock(carried);
        run.Continue();
        run.Choose("elite");
        run.Begin();
        run.Fight.Boss.Hp=0;
        run.Finish();
        Gift(run);
        Check(run.GearOffer.Contains(carried) && run.LockedOffer==null &&
            run.GearOffer.Select(i=>i.Shape.id).Distinct().Count()==c.shop.slots,"carry through battle");
        Check(run.ToggleLock(carried) && run.Buy(carried) && run.LockedOffer==null,"purchase releases lock");
        Console.WriteLine("Shop lock, first free refresh and 19 rows OK");
    }

    static void DungeonGuard(Config c)
    {
        var seen=new System.Collections.Generic.HashSet<string>();
        var random=new Random(658);
        Func<string,Battle> start=id=>{
            var b=new Battle(c,random,c.generals.Single(g=>g.id==id),c.run.health,false,second:true);
            b.Start(Array.Empty<Card>(),true);
            b.FoeDeck.Draw.Clear();
            b.FoeDeck.Discard.Clear();
            return b;
        };
        var erik=start("erik");
        var animal=erik.Field.Side(true).Single();
        int hp=animal.Hp, damage=animal.Attack;
        erik.FoeDeck.Hand.Add(c.enemyCards.Single(e=>e.id=="feed"));
        Check(erik.Play(null).ToList().Any(e=>e.Signal==BattleSignal.Feed) && animal.Shield==1 &&
            animal.Max==hp+1 && animal.Hp==hp+1 && animal.Attack==damage+1,"feed one animal");
        Check(Battle.Hurt(animal,20,true)==0 && animal.Shield==0,"animal shield");
        erik.AttackPhase(true).ToList();
        Check(animal.Attack==damage+1 && animal.Max==hp+1,"food persists");
        for(int i=0;i<60;i++)
        {
            var b=start("banatu");
            var cage=b.Field.Side(true).Single();
            Check(b.Boss.Max==500 && cage.Type.id=="cage" && cage.Col==0 && cage.Attack==0,"prison start");
            int row=(cage.Row+1)%b.Field.Size.height;
            var a=new Unit("one","melee",50,1);
            var z=new Unit("two","ranged",50,1);
            b.Deploy(a,row,0);
            b.Deploy(z,row,1);
            b.FoeDeck.Hand.AddRange(c.enemyCards.Where(e=>e.id=="cage" || e.id=="chains"));
            var steps=b.Play(null).ToArray();
            Check(b.Field.Side(true).Count()==2 && b.Field.At(true,row,0).Type.id=="cage" &&
                a.Sleep==1 && z.Sleep==1 && steps.Any(x=>x.Signal==BattleSignal.Chains && x.Lane==row),"same lane prison and chains");
            b.AttackPhase(false).ToList();
            Check(a.Sleep==0 && z.Sleep==0 && b.Field.At(true,row,0).Hp==cage.Max,"stun once");
            b.AttackPhase(false).ToList();
            Check(b.Field.At(true,row,0).Hp==cage.Max-2,"resume after chains");
            int before=b.Boss.Hp;
            Battle.Hurt(cage,cage.Hp,i%2==0);
            var prisoner=b.Field.At(true,cage.Row,0);
            var id=prisoner.Type.id;
            seen.Add(id);
            Check(prisoner.Attack==(id=="prisoner"?12:id=="death"?20:6) &&
                prisoner.Max==(id=="prisoner"?12:id=="death"?5:20) && b.Boss.Hp==before,"fixed prison stats");
            if(i==0) b.Boss.Hp=before=25;
            Battle.Hurt(prisoner,prisoner.Hp,i%2==1);
            Battle.Hurt(prisoner,100);
            Check(b.Boss.Hp==before-25 && b.Won==(before==25),"prison death once");
        }
        Check(seen.SetEquals(c.prison.inmates),"all inmate types");
        var live=start("banatu");
        var cell=live.Field.Side(true).Single();
        live.Deploy(new Unit("breaker","melee",100,100),cell.Row,0);
        Check(live.Play(null).ToList().Any(e=>e.Signal==BattleSignal.Release),"release animation");
        Check(live.Play(null).ToList().Any(e=>e.Signal==BattleSignal.Backlash),"prisoner death animation");
        Console.WriteLine("Banatu and Erik OK");
    }

    static void Opening(Config c)
    {
        var rng=new Random(19);
        var deck=new Expedition(c,false,rng);
        foreach (var general in c.generals)
        {
            var fight=new Battle(c,rng,general,c.run.health,false);
            fight.Start(deck.Cards,true);
            var first=fight.Field.Side(true).Single();
            Check(fight.Player.Hand.Where(x=>x.Spell).All(x=>fight.Legal(x,true,first.Row,first.Col)
                && !fight.Legal(x,true,-1,-1)),"opening enemy "+general.id);
        }
        var b=new Battle(c,rng,c.generals.First(),c.run.health,false);
        var u=new Unit("front","melee",10,1);
        var healer=deck.Cards.First(x=>x.Role=="support").Create(c);
        b.Deploy(u,0,0);
        b.Deploy(healer,0,1);
        b.AttackPhase(false).ToList();
        int n=healer.InspirationPower(c);
        Check(n>0 && u.Ward==n && u.Attack==1+n && b.Boss.Hp==b.Boss.Max-u.Attack,"staff before attack");
        Check(Battle.Hurt(u,1)==0 && u.Hp==u.Max,"temporary hit points");
        b.AttackPhase(true).ToList();
        Check(u.Attack==1 && u.Ward==0 && u.Max==10,"buff expires");
        Console.WriteLine("Opening and staff OK");
    }

    static void PlaytestChanges(Config c)
    {
        var rng=new Random(12);
        var keeper=c.schools.First(s=>!s.healing);
        var run=new Expedition(c,false,rng,c.schools.First(s=>s.healing),shortRoute:true);
        Check(run.Cards.First().Gear.Any(i=>i.Shape.id=="C09") && run.Cards.First().Create(c).Attack>1,"druid damage");
        Check(run.Path.Rows[1].Single(n=>n.Kind=="normal").Next.All(n=>n.Kind!="normal"),"short road break");
        var loot=new Loot(c,rng,keeper);
        foreach(var spec in c.equipment)
        {
            var item=loot.Named(spec.id);
            if(item.Base.category=="armor") Check(item.Damage==0 && item.Health>0,spec.id);
            if(item.Base.category=="weapon") Check(item.Health==0 && item.Damage>0,spec.id);
        }
        var spell=new Card(c,true,keeper);
        var hex=loot.Make("hex_vulnerability",0);
        var bag=new List<Item>{hex};
        Check(c.rarities[hex.Grade].id=="legendary" && hex.Spell.category=="hex" &&
            c.rarities.Where(r=>r.id!="legendary").All(r=>!loot.Available(r.id,true,10).Contains(hex.Shape.id)),"hex rarity");
        Check(!spell.Place(hex,-1,1,bag) && spell.Place(hex,spell.Side-hex.Width,0,bag) && spell.Effects.Any(),"hex edge");
        Check(spell.Place(hex,spell.Side-hex.Width,1,bag),"right wall");
        spell.Side=spell.MaxSide;
        Check(!spell.Effects.Any() && !spell.Place(hex,1,1,bag) && spell.Place(hex,0,1,bag) && spell.Effects.Any(),"hex after expansion");

        var fight=new Battle(c,rng,c.generals.First(g=>g.id=="chad"),c.run.health,false);
        fight.Start(run.Cards);
        fight.FoeDeck.Draw.Clear();
        fight.FoeDeck.Hand.Add(c.enemyCards.First(a=>a.id=="guard"));
        var front=new Unit("front","melee",5,1);
        var rear=new Unit("rear","ranged",5,1);
        var other=new Unit("other","melee",5,1);
        fight.Field.Add(front,true,1,0);
        fight.Field.Add(rear,true,1,1);
        fight.Field.Add(other,true,0,0);
        var beat=fight.Play(null).First(a=>a.Signal==BattleSignal.Guard);
        Check(beat.Lane==1 && front.Max==5+c.combat.guardHealth && rear.Max==front.Max &&
            front.Hp==front.Max && rear.Hp==rear.Max && other.Max==5 && other.Hp==5,"Chad buffs one lane");
        Console.WriteLine("Playtest OK: gear, druid, short road, edge hex, guard lane");
    }

    static void Chests(Config c)
    {
        var chances=new[]{90,50,10};
        var successes=new int[chances.Length];
        for(int pick=0;pick<chances.Length;pick++)
        for(int roll=1;roll<=100;roll++)
        {
            var rng=new PercentRandom(pick*100+roll);
            var school=c.schools[roll%2];
            var profile=new Profile{keeperXp=roll%4<2?0:5500,druidXp=roll%4<2?0:5500,druidUnlocked=true};
            var run=new Expedition(c,false,rng,school,profile);
            var road=run.Path;
            var goal=road.Rows.SelectMany(row=>row).First(n=>n.Kind=="chest");
            while(run.Depth<goal.Depth)
            {
                var path=road.PathsTo(goal,road.Reachable());
                run.Enter(road.Choices.First(path.Contains));
                if(run.Phase==Phase.Camp) run.Camp(null);
                else if(run.Phase==Phase.Event) LeaveEvent(run);
                else { run.Begin(); run.Fight.Boss.Hp=0; run.Finish(); Advance(run); }
            }
            int dust=run.Dust,xp=run.Score.Experience,health=run.Health;
            var growth=run.Cards.Select(a=>a.Core.Experience).ToArray();
            var bag=run.Bag.ToArray();
            var battle=run.Fight;
            run.Enter(goal);
            var chest=run.Treasure;
            Check(run.Phase==Phase.Chest && chest.Items.Length==3 && chest.Items.Any(i=>i.Spec!=null) &&
                chest.Items.Any(i=>i.Spell!=null) && run.Fight==battle,"chest mix");
            var loot=new Loot(c,new Random(0),school);
            rng.Value=roll;
            foreach(var item in chest.Items)
            {
                int i=Array.IndexOf(chest.Items,item);
                string tier=new[]{"uncommon","rare","epic"}[i];
                Check(c.rarities[item.Grade].id==tier && chest.Chance(item)==chances[i] &&
                    loot.Available(tier,item.Spell!=null,run.SchoolLevel).Contains(item.Shape.id),"chest filter");
                var card=run.Cards.First(k=>k.Spell==(item.Spell!=null));
                var old=card.Gear.ToArray();
                var gem=card.Crystal;
                var candidate=card.BestPlacement(item);
                var view=card.TryOn(item,candidate);
                Check(view!=null && (item.Crystal?view.Crystal==item:view.Gear.Contains(candidate)) &&
                    card.Gear.SequenceEqual(old) && card.Crystal==gem && !run.Equip(card,item),"read only preview");
            }
            var selected=chest.Items[pick];
            Advance(run);
            run.Enter(goal);
            Check(!run.Claim(selected.At(0,0,0)) && run.Treasure==chest && !chest.Resolved &&
                rng.Calls==0 && run.Bag.SequenceEqual(bag),"no early roll");
            Check(run.Claim(selected) && !run.Claim(chest.Items[(pick+1)%3]) && !run.Claim(selected),"one claim");
            bool won=roll<=chances[pick];
            if(won) successes[pick]++;
            Check(chest.Won==won && chest.Selected==selected && chest.Roll==roll &&
                run.Dust==dust+(won?0:c.chest.compensation) && run.Bag.Count==bag.Length+(won?1:0) &&
                run.Bag.Contains(selected)==won,"exclusive reward");
            Advance(run);
            Advance(run);
            run.Enter(goal);
            Check(run.Depth==goal.Depth+1 && run.Phase==Phase.Map && !run.Claim(selected) &&
                goal.Treasure==chest && rng.Calls==1 && run.Score.Experience==xp && run.Health==health &&
                growth.SequenceEqual(run.Cards.Select(a=>a.Core.Experience)),"no repeated result or XP");
        }
        Check(successes.SequenceEqual(chances),"exact odds");
        Console.WriteLine("Chest OK: "+string.Join("/",successes)+" successes per 100");
    }

    static void LeaveEvent(Expedition run)
    {
        Check(run.Phase==Phase.Event && run.Meeting.Choices.Last().Index==-1 &&
            run.Accept(run.Meeting.Choices.Last(),new Item[0],null),"leave event");
        Advance(run);
    }

    static void WinRoom(Expedition run,int hp)
    {
        run.Choose("normal");
        run.Begin();
        run.Fight.Hero.Hp=hp;
        run.Fight.Boss.Hp=0;
        run.Finish();
        Check(run.Phase==Phase.Reward,"shop after fight");
    }

    static Expedition EventRoute(Config c,Random random,SchoolSpec school,params string[] rooms)
    {
        c.run.route=rooms.Select(room=>new Stage{rooms=new[]{room}}).ToArray();
        return new Expedition(c,false,random,school,shortRoute:true);
    }

    static void EventItem(Expedition run,Item item,string expected)
    {
        if(expected==null) { Check(item==null,"unexpected event prize"); return; }
        var loot=new Loot(run.C,new Random(0),run.School);
        var tier=run.C.rarities[item.Grade].id;
        var category=item.Spell?.category ?? item.Base.category;
        Check(tier!="legendary" && loot.Available(tier,item.Spell!=null,run.SchoolLevel).Contains(item.Shape.id) &&
            (expected==tier+" "+category || expected==tier+" magic" && item.Spell!=null) &&
            (category!="scroll" || item.Spell.school==run.School.id),"event prize: "+expected);
    }

    // Проверяем обе стороны порога, включая цену при неудаче и именно показанную награду.
    static void EventCase(Config c,string id,int index,int hp,int dust,string prize=null,
        int chance=100,int failHp=0,int failDust=0,string consolation=null,params string[] cost)
    {
        foreach(var school in c.schools)
        foreach(int roll in chance==100 ? new[]{100} : new[]{chance,chance+1})
        {
            string label=id+" / "+index+" / "+school.id+" / "+roll;
            var rng=new PercentRandom(13+roll);
            var run=EventRoute(c,rng,school,"normal","event","camp","normal","normal");
            WinRoom(run,run.Health-12);
            Advance(run);
            var loot=new Loot(c,new Random(5),school);
            run.Bag.Clear();
            var paid=cost.Select(key=>loot.Make(key=="scroll"?school.scroll:key,0)).ToArray();
            run.Bag.AddRange(paid);
            if(id=="mill") run.Bag.AddRange(new[]{"U01","U02","U03","C03"}.Select(loot.Named));
            if(id=="bell") run.Bag.AddRange(new[]{"C09","U11","R11"}.Select(loot.Named));
            var bag=run.Bag.ToArray();
            int before=run.Health,money=run.Dust,xp=run.Score.Experience;
            var cores=run.Cards.Select(a=>a.Core).ToArray();
            var growth=cores.Select(core=>core.Experience).ToArray();
            var battle=run.Fight;
            var node=run.Path.Choices.Single();
            rng.Value=roll;
            run.Enter(node);
            var m=run.Meeting;
            Check(run.Phase==Phase.Event && m==node.Meeting && m.Spec.id==id &&
                !string.IsNullOrWhiteSpace(m.Spec.title) && !string.IsNullOrWhiteSpace(m.Spec.story) &&
                m.Choices.Last().Index==-1 && m.Choices.All(d=>!string.IsNullOrWhiteSpace(d.Text)),label+" scene");
            Advance(run);
            run.Enter(node);
            run.Begin();
            Check(run.Phase==Phase.Event && run.Meeting==m && !m.Resolved && !run.CanEdit &&
                run.Fight==battle && run.Treasure==null && !node.Cleared,label+" pending");
            if(id=="mill")
            {
                var variants=m.Choices.Where(d=>d.Index==1).ToArray();
                Check(variants.Length==3 && variants.All(d=>d.Items.Length>0 &&
                    d.Items.All(i=>i.Grade==1 && i.Base.attack==d.Prize.Base.attack)) &&
                    variants.Select(d=>d.Prize.Base.attack).Distinct().Count()==3,label+" mill roles");
            }
            if(id=="bell")
                Check(m.Choices.Single(d=>d.Index==0).Items.Length==bag.Count(i=>i.Grade<=1),label+" necklace tiers");
            var deal=m.Choices.Single(d=>d.Index==index && (paid.Length==0 || d.Items.Contains(paid[0])));
            Check(string.IsNullOrEmpty(deal.Reason) && deal.Chance==chance && deal.Count==paid.Length &&
                paid.All(i=>deal.Items.Contains(i)) && deal.Items.All(run.Bag.Contains),label+" price");
            EventItem(run,deal.Prize,prize);
            EventItem(run,deal.Consolation,consolation);
            if(id=="glass" && index==0) Check(deal.Prize.Shape.id=="crystal_target",label+" target");
            if(id=="nest") Check(deal.Prize.Base.id=="bow",label+" ranged");
            bool upgrade=index>=0 && (id=="binder" || id=="tailor");
            var card=upgrade?run.Cards.Last(a=>id=="binder" || !a.Spell):null;
            if(upgrade)
            {
                Check(new HashSet<Card>(deal.Cards).SetEquals(run.Cards.Where(a=>id=="binder" || !a.Spell)) &&
                    !run.Accept(deal,paid,null) && !run.Accept(deal,paid,new Card(c,false)),label+" card required");
                if(id=="tailor") Check(!run.Accept(deal,paid,run.Cards.Last(a=>a.Spell)),label+" creatures only");
            }
            else Check(deal.Cards.Length==0,label+" no card");
            if(paid.Length>0)
            {
                var fake=(Item[])paid.Clone();
                fake[0]=paid[0].At(0,0,0);
                Check(!run.Accept(deal,new Item[0],card) && !run.Accept(deal,fake,card),label+" real sacrifice");
                if(paid.Length==2) Check(!run.Accept(deal,new[]{paid[0],paid[0]},card),label+" distinct items");
                if(id=="mill" && index==1)
                    Check(!run.Accept(deal,new[]{bag.First(i=>i.Grade==1 && i.Base.id!=paid[0].Base.id)},card),label+" wrong role");
            }
            Check(!m.Resolved && rng.Calls==0 && run.Bag.SequenceEqual(bag) && run.Health==before &&
                run.Dust==money && run.Cards.All(a=>a.Side==(a.Spell?4:7)),label+" no early payment");
            Check(run.Accept(deal,paid,card) && m.Resolved && !string.IsNullOrWhiteSpace(m.Result) &&
                !run.Accept(deal,paid,card) && !run.Accept(m.Choices.Last(),new Item[0],null),label+" one deal");
            bool won=roll<=chance;
            var reward=won?deal.Prize:deal.Consolation;
            var expected=bag.Except(paid).ToList();
            if(reward!=null) expected.Add(reward);
            var result=m.Result;
            Advance(run);
            Advance(run);
            run.Enter(node);
            Check(run.Phase==Phase.Map && run.Depth==node.Depth+1 && node.Cleared && node.Meeting==m &&
                m.Result==result && m.Reward==reward && !run.Accept(deal,paid,card),label+" stored outcome");
            Check(rng.Calls==(chance==100?0:1) && (chance==100 || m.Roll==roll && m.Won==won) &&
                run.Health==before+(won?hp:failHp) && run.Dust==money+(won?dust:failDust) &&
                run.Bag.Count==expected.Count && expected.All(run.Bag.Contains),label+" settlement");
            Check(run.Score.Experience==xp && cores.SequenceEqual(run.Cards.Select(a=>a.Core)) &&
                growth.SequenceEqual(cores.Select(core=>core.Experience)) &&
                run.Cards.All(a=>a.Side==(a==card && won?a.MaxSide:a.Spell?4:7)),label+" progression");
            int effect=id=="clock"?(index==0?-1:2):0;
            Check(run.ShopEffect==effect,label+" deferred effect");
            if(effect==0) continue;
            rng.Value=0;
            run.Choose("camp");
            run.Camp(null);
            Check(run.ShopEffect==effect,label+" across camp");
            WinRoom(run,run.Health);
            int balance=run.Dust;
            Gift(run);
            var stock=run.GearOffer.ToArray();
            run.RefreshShop();
            Check(run.Dust==balance && !stock.SequenceEqual(run.GearOffer) && run.CanRefresh==(effect>=0) &&
                run.SpellOffer==null,label+" first refresh");
            if(effect>0 && school==c.schools[0])
            {
                Check(run.ShopEffect==effect,label+" event bonus saved");
                run.RefreshShop();
                Check(run.ShopEffect==1,label+" one left");
                run.RefreshShop();
                Check(run.ShopEffect==0 && run.Dust==balance,label+" second free");
                run.RefreshShop();
                Check(run.Dust==balance-c.shop.refresh,label+" third paid");
            }
            Advance(run);
            Check(run.ShopEffect==0,label+" expires on exit");
            WinRoom(run,run.Health);
            Gift(run);
            balance=run.Dust;
            run.RefreshShop();
            Check(run.Dust==balance,label+" next shop normal");
        }
    }

    static void Events(Config c)
    {
        var route=c.run.route;
        var catalog=c.events;
        try
        {
            foreach(string id in new[]{"bell","mill","garden","binder","pharmacy","scrolls","graft",
                "glass","nest","clock","tailor","market","springwell","observatory","roots"})
            {
                c.events=catalog.Where(e=>e.id==id || e.id=="roots").ToArray();
                switch(id)
                {
                    case "bell":
                        EventCase(c,id,0,0,0,"rare necklace",cost:new[]{"U11"});
                        EventCase(c,id,1,-4,0,"epic necklace",35,-4); break;
                    case "mill":
                        EventCase(c,id,0,0,4,cost:new[]{"C03"});
                        EventCase(c,id,1,0,0,"rare weapon",60,0,1,cost:new[]{"U02"}); break;
                    case "garden":
                        EventCase(c,id,0,-3,4);
                        EventCase(c,id,1,-6,0,"epic armor",40,-6,0,"uncommon armor"); break;
                    case "binder":
                        EventCase(c,id,0,0,-6);
                        EventCase(c,id,1,0,-2,null,35,0,-2); break;
                    case "pharmacy":
                        EventCase(c,id,0,8,-4);
                        EventCase(c,id,1,10,-1,null,70,-3,-1); break;
                    case "scrolls":
                        EventCase(c,id,0,0,0,"rare scroll",cost:new[]{"scroll","scroll"});
                        EventCase(c,id,1,0,0,"epic scroll",30,0,1,cost:new[]{"scroll"}); break;
                    case "graft":
                        EventCase(c,id,0,-4,-3,"rare armor");
                        EventCase(c,id,1,0,0,"epic armor",50,cost:new[]{"U07"}); break;
                    case "glass":
                        EventCase(c,id,0,0,-6,"rare crystal");
                        EventCase(c,id,1,-4,0,"rare crystal",50,-4,0,"common scroll"); break;
                    case "nest":
                        EventCase(c,id,0,-2,0,"uncommon weapon");
                        EventCase(c,id,1,0,-3,"rare weapon",45,0,-2); break;
                    case "clock":
                        EventCase(c,id,0,6,0);
                        EventCase(c,id,1,-4,0); break;
                    case "tailor":
                        EventCase(c,id,0,0,0,cost:new[]{"C05"});
                        EventCase(c,id,1,-5,0,null,50,-3); break;
                    case "market":
                        EventCase(c,id,0,0,0,"rare magic",cost:new[]{"R05"});
                        EventCase(c,id,1,0,0,"epic weapon",30,0,0,"rare weapon","crystal_target"); break;
                    case "springwell":
                        EventCase(c,id,0,0,0,"rare magic");
                        EventCase(c,id,1,-4,0,"epic scroll"); break;
                    case "observatory":
                        EventCase(c,id,0,0,0,"rare crystal");
                        EventCase(c,id,1,0,-3,"epic magic"); break;
                    case "roots":
                        EventCase(c,id,0,0,1);
                        EventCase(c,id,1,2,0); break;
                }
            }
            EventLimits(c,catalog);
        }
        finally { c.run.route=route; c.events=catalog; }
        Console.WriteLine("Events OK: 14 meetings and fallback, both schools, risk boundaries and shops");
    }

    static void EventLimits(Config c,EventSpec[] catalog)
    {
        foreach(string id in new[]{"garden","pharmacy","bell","nest","scrolls","binder","clock","mill","tailor"})
        {
            c.events=catalog.Where(e=>e.id==id || e.id=="roots").ToArray();
            var run=EventRoute(c,new Random(42),c.schools[0],"normal","event","event");
            int health=id=="pharmacy"?3:id=="garden"?4:id=="bell"?5:c.run.health-1;
            WinRoom(run,health);
            Advance(run);
            run.Bag.Clear();
            if(id=="nest")
            {
                // Без начального боя нет пыли для второго ответа.
                run=EventRoute(c,new Random(43),run.School,"event","event");
                health=run.Health;
            }
            if(id=="scrolls") run.Bag.Add(new Loot(c,new Random(1)).Make(run.School.scroll,0));
            if(id=="binder" || id=="tailor")
                foreach(var a in run.Cards.Where(a=>id=="binder" || !a.Spell)) a.Side=a.MaxSide;
            int dust=run.Dust;
            var bag=run.Bag.ToArray();
            run.Choose("event");
            bool fallback=id=="clock" || id=="mill" || id=="binder" || id=="tailor";
            Check(run.Meeting.Spec.id==(fallback?"roots":id),id+" eligibility");
            if(!fallback)
            {
                var blocked=run.Meeting.Choices.Single(d=>d.Index==(id=="bell" || id=="scrolls"?0:1));
                Check(!string.IsNullOrWhiteSpace(blocked.Reason) &&
                    !run.Accept(blocked,new Item[0],null) && !run.Meeting.Resolved,id+" disabled reason");
            }
            var first=run.Meeting;
            LeaveEvent(run);
            Check(first.Resolved && first.Reward==null && run.Health==health && run.Dust==dust &&
                run.ShopEffect==0 && bag.SequenceEqual(run.Bag),id+" decline");
            if(fallback) continue;
            run.Choose("event");
            Check(run.Meeting.Spec.id=="roots" && run.Meeting!=first,id+" no repeat after leaving");
            LeaveEvent(run);
        }
        c.events=catalog.Where(e=>e.id=="pharmacy" || e.id=="roots").ToArray();
        var heal=EventRoute(c,new Random(17),c.schools[0],"normal","event","event");
        WinRoom(heal,c.run.health-1);
        Advance(heal);
        heal.Choose("event");
        Check(heal.Accept(heal.Meeting.Choices.Single(d=>d.Index==0),new Item[0],null) &&
            heal.Health==c.run.health,"healing cap");
        Advance(heal);
        heal.Choose("event");
        Check(heal.Meeting.Spec.id=="roots","no repeat after payment");
    }

    static void Roads(Config c)
    {
        var patterns=new HashSet<string>();
        var eliteCounts=new HashSet<int>();
        bool split=false,merge=false,alternate=false;
        for(int seed=0;seed<1000;seed++)
        {
            var run=new Expedition(c,false,new Random(seed));
            var road=run.Path;
            var rows=road.Rows;
            var all=rows.SelectMany(row=>row).ToArray();
            var boss=rows.Last().Single();
            Check(road.Generated && rows.Length==19 && rows[0].Single().Kind=="normal" && boss.Kind=="boss","road shape");
            Check(all.Select(n=>n.Id).Distinct().Count()==all.Length && road.PathsTo(boss,road.Reachable()).SetEquals(all),"connected road");
            var pattern=string.Concat(rows.Select(row=>row.Length.ToString()));
            patterns.Add(pattern);
            alternate|=pattern.Contains("2323");
            int span=0;
            for(int d=1;d<rows.Length;d++)
            {
                if(rows[d].Length==1)
                {
                    Check(span==3 || span==4,"stretch length");
                    span=0;
                }
                else
                {
                    Check(rows[d].Length==2 || rows[d].Length==3,"width");
                    span++;
                }
                split|=rows[d-1].Length==2 && rows[d].Length==3;
                merge|=rows[d-1].Length==3 && rows[d].Length==2;
                int col=0;
                foreach(var n in rows[d-1])
                {
                    Check(n.Next.Count>0 && n.Next.All(to=>to.Depth==d && to.Column>=col),"no crossing");
                    col=n.Next.Last().Column;
                }
            }
            var elites=all.Where(n=>n.Kind=="elite").ToArray();
            eliteCounts.Add(elites.Length);
            Check(elites.All(n=>n.Depth>=9) && elites.Length>=3 && elites.Length<=4,"late elites");
            Check(all.Count(n=>n.Kind=="chest")==2 && all.Count(n=>n.Kind=="event")>=c.run.road.events,"special rooms");
            var totals=new Dictionary<RoomNode,HashSet<int>>();
            var consecutive=new Dictionary<RoomNode,int>();
            foreach(var n in all.Reverse())
            {
                int add=n.Kind=="chest"?1:0;
                totals[n]=n==boss?new HashSet<int>{0}:new HashSet<int>(n.Next.SelectMany(to=>totals[to]).Select(v=>v+add));
                consecutive[n]=n.Kind=="normal"?1+n.Next.Max(to=>consecutive[to]):0;
                Check(consecutive[n]<=c.run.road.maxNormals,"normal streak");
            }
            Check(totals[rows[0][0]].SetEquals(new[]{0,1,2}),"route variants");
            if(seed>=32) continue;
            var rng=new Random(seed);
            while(run.Phase==Phase.Map)
            {
                road=run.Path;
                var options=road.Choices.ToArray();
                var chosen=options[rng.Next(options.Length)];
                foreach(var invalid in all.Except(options)) run.Enter(invalid);
                Check(run.Phase==Phase.Map,"locked nodes");
                run.Enter(chosen);
                if(chosen.Kind=="chest")
                {
                    Check(run.Claim(run.Treasure.Items[0]),"road claim");
                    Advance(run);
                }
                else if(chosen.Kind=="event") LeaveEvent(run);
                else if(chosen.Kind=="camp") run.Camp(null);
                else
                {
                    Check(run.Fight.Opponent.room==chosen.Encounter && run.Fight.Strength==
                        Math.Round(c.power.At(run.Depth,run.Length,run.SecondFloor),MidpointRounding.AwayFromZero),"room power");
                    run.Begin();
                    run.Fight.Boss.Hp=0;
                    run.Finish();
                    Advance(run);
                }
                Check(road.Current==chosen && chosen.Cleared && (run.Depth==chosen.Depth+1 || run.SecondFloor && run.Depth==0 && chosen.Kind=="boss"),"visit once");
            }
            Check(run.Phase==Phase.Victory && run.Progress==26 && run.Score.Wins("boss")==2,"complete road");
        }
        Check(patterns.Count>1 && split && merge && alternate && eliteCounts.SetEquals(new[]{3,4}),"random layouts");
        Check(c.power.At(0,1)==c.power.start && c.power.At(18,19)==c.power.finish,"power endpoints");
        Console.WriteLine("Road OK: 1000 maps, "+patterns.Count+" width patterns, 32 complete routes");
    }

    static void Prestige(Config c)
    {
        var json=new JavaScriptSerializer();
        var profile=json.Deserialize<Profile>("{\"keeperXp\":50}");
        Check(new Expedition(c,false,new Random(1),profile:profile,prestige:1).Prestige==0,"locked on old profile");
        var expectedXp=new[]{120,132,144};
        var health=new[]{50,55,60};
        int dust=-1,coreXp=-1;
        string stock=null;
        foreach(int level in new[]{0,1,2,1,0})
        {
            var mode=c.prestige[level];
            var score=new RunScore(mode);
            for(int i=0;i<c.encounters.Length;i++)
            {
                score.Record(i,c.encounters[i]);
                score.Record(i,c.encounters[i]);
            }
            Check(score.Experience==expectedXp[level] && score.Dust==34,"prestige room totals");
            var school=c.schools[level==1?1:0];
            int before=profile.Experience(school);
            int unlocked=profile.maxPrestige;
            var run=new Expedition(c,false,new Random(871),school,profile,prestige:level);
            int xp=0;
            Check(run.Prestige==level && profile.CanPlay(school),"shared unlock");
            while(run.Phase==Phase.Map)
            {
                var node=run.Path.Choices.First();
                run.Enter(node);
                if (run.Phase==Phase.Camp) { run.Camp(null); continue; }
                if (run.Phase==Phase.Event) { LeaveEvent(run); continue; }
                if (run.Phase==Phase.Chest) { run.Claim(run.Treasure.Items[0]); Advance(run); continue; }
                if (node.Kind=="boss") Check(run.Fight.Boss.Max==(run.SecondFloor?c.power.secondBoss*run.Mode.health/100:health[level]),"single rounding, boss "+level);
                run.Begin();
                run.Fight.Boss.Hp=0;
                run.Finish();
                xp+=c.encounters.Single(e=>e.room==node.Kind).xp*(10+level)/10;
                Check(profile.Complete(run)==(run.SecondFloor && node.Kind=="boss"),"unlock at last shop");
                Advance(run);
            }
            bool next=unlocked==level && level<2;
            Check(run.Phase==Phase.Victory && !profile.Complete(run) && run.Score.Experience==xp &&
                profile.Experience(school)==before+xp && run.Score.NewDruid==(unlocked==0) &&
                run.Score.NewPrestige==(next?c.prestige[level+1]:null) &&
                profile.maxPrestige==unlocked+(next?1:0),"sequential unlock / replay "+level);
            if(dust<0) { dust=run.Dust; coreXp=run.Cards[0].Core.Experience; }
            Check(run.Dust==dust && run.Cards[0].Core.Experience==coreXp,"no multiplier on dust or foundations");
            profile=json.Deserialize<Profile>(json.Serialize(profile));

            var loss=new Expedition(c,false,new Random(39),school,new Profile{maxPrestige=2},prestige:level);
            WinRoom(loss,loss.Health);
            var rewards=loss.SpellOffer;
            Gift(loss);
            var grades=string.Join(",",loss.GearOffer.Concat(rewards).Select(x=>x.Grade));
            if (stock==null) stock=grades;
            Check(stock==grades,"same shop rolls");
            Advance(loss);
            loss.Choose("normal");
            loss.Begin();
            loss.Fight.Hero.Hp=0;
            loss.Finish();
            before=profile.Experience(school);
            int limit=profile.maxPrestige;
            Check(profile.Complete(loss) && profile.maxPrestige==limit &&
                profile.Experience(school)==before+20+level*2,"retain earned xp on defeat");
        }
        Check(c.prestige[1].Experience(new Encounter{xp=5})==6,"half up xp");
        Check(new Expedition(c,false,new Random(1),profile:profile,shortRoute:true,prestige:2).Prestige==0 &&
            new Expedition(c,true,new Random(1),profile:profile,prestige:2).Prestige==0,"short paths stay normal");

        var cards=new Expedition(c,false,new Random(1)).Cards;
        foreach(var room in c.encounters)
        for(int level=0;level<c.prestige.Length;level++)
        {
            var battle=new Battle(c,new Random(19),c.generals.First(g=>g.room==room.room),
                c.run.health,false,mode:c.prestige[level]);
            battle.Start(cards);
            battle.FoeDeck.Draw.Clear();
            battle.FoeDeck.Hand.Add(c.enemyCards.Single(e=>e.id=="ice"));
            battle.Play(null).ToList();
            Check(battle.Hero.Max-battle.Hero.Hp==(level==2?6:5),"direct damage");
            battle.FoeDeck.Discard.Clear();
            battle.FoeDeck.Hand.Add(c.enemyCards.Single(e=>e.id=="archer"));
            var played=battle.Play(null).ToList().Single(b=>b.Source==battle.Boss).Target;
            var pair=battle.Field.Side(true).ToArray();
            int shield=level==2 && room.room!="normal"?1:0;
            Check(pair.Length==2 && played.Shield==shield && pair.Single(u=>u!=played).Shield==0 &&
                played.Duplicate().Shield==0 && battle.Boss.Shield==0,"shield only on played unit");
            battle.FoeDeck.Discard.Clear();
            battle.FoeDeck.Hand.Add(c.enemyCards.Single(e=>e.id=="spear"));
            battle.Play(null).ToList();
            var spear=battle.Field.Side(true).Single(u=>u.Type.id=="spear");
            Check(spear.Shield==0 && spear.Max==(level==0?7:8) && spear.Damage==(level==2?6:5),"unit stats and second deployment");
        }
        Console.WriteLine("Prestige OK: 120/132/144 xp, boss 50/55/60, unlocks, loss, shields and damage");
    }

    static void SecondFloor(Expedition run,Profile profile)
    {
        var c=run.C;
        Check(run.SecondFloor && !run.Score.Saved && run.Length==7 && run.Depth==0,"second floor");
        var old=run.Cards.First();
        var rng=new Random(1);
        var loot=new Loot(c,rng,run.School,true);
        var baseLoot=new Loot(c,rng,run.School);
        Check(loot.Named("C03").Damage==baseLoot.Named("C03").Damage*2 &&
            loot.Make("scroll_damage",0).Spell.effects[0].amount==2*baseLoot.Make("scroll_damage",0).Spell.effects[0].amount,"double stats");
        foreach(var room in new[]{"normal","chest","event","elite","event","camp","boss"})
        {
            Check(run.Path.Choices.Single().Kind==room,"linear path "+room);
            run.Choose(room);
            if(room=="chest")
            {
                Check(run.Treasure.Items.All(i=>i.Grade==4 && run.Treasure.Chance(i)==100) &&
                    run.Claim(run.Treasure.Items.First()) && run.Treasure.Won,"guaranteed chest");
            }
            else if(room=="event")
            {
                int count=run.Bag.Count,dust=run.Dust;
                int index=run.Depth==2?1:run.School.healing?2:0;
                Check(run.Accept(run.Meeting.Choices[index],Array.Empty<Item>(),null),"sanctuary");
                if(index==1)
                {
                    for(int i=3;i>0;i--)
                    {
                        run.Continue();
                        var choice=run.SpellOffer.First();
                        Check(run.DraftsLeft==i && run.SpellOffer.Count==3 && run.SpellOffer.All(a=>a.Grade==4)
                            && run.TakeMagic(choice) && !run.TakeMagic(choice),"repeat draft");
                    }
                    Check(!run.MagicPending && run.Bag.Count==count+3 && run.Dust==dust,"three free");
                }
                else Check(index==2?run.Health==c.run.health:run.Dust==dust+50,"healing or dust");
            }
            else if(room=="camp") {run.Camp(null); continue;}
            else
            {
                run.Begin();
                var f=run.Fight;
                if(room=="normal")
                {
                    var animal=f.Field.Side(true).Single();
                    var unit=old.Create(c);
                    f.Deploy(unit,animal.Row,0);
                    Check(f.Opponent.id=="abraham" && animal.Attack==(animal.Type.id=="rabbit"?1:5) &&
                        animal.Max==animal.Attack && f.Teleport()!=null && !animal.Hostile && unit.Hostile,"same lane teleport");
                }
                if(room=="elite") Check(f.Opponent.id=="erik","safari");
                f.Hero.Hp--;
                f.Boss.Hp=0;
                run.Finish();
                Check(profile.Complete(run)==(room=="boss"),"only final boss");
                if(room=="boss") return;
            }
            Advance(run);
        }
    }

    static void Profiles(Config c)
    {
        var keeper=c.schools.First(s=>!s.healing);
        var druid=c.schools.First(s=>s.healing);
        var rng=new Random(508);
        var profile=new Profile();
        Action<Expedition,string,bool> fight=(run,room,won)=>{
            run.Choose(room);
            run.Begin();
            if (won) run.Fight.Boss.Hp=0;
            else run.Fight.Hero.Hp=0;
            run.Finish();
            run.Finish();
        };
        Check(!profile.CanPlay(druid) && profile.CanPlay(keeper),"new profile");
        var loss=new Expedition(c,false,rng,keeper,profile,shortRoute:true);
        fight(loss,"normal",false);
        Check(profile.Complete(loss) && profile.keeperXp==0 && !profile.CanPlay(druid),"early defeat");
        profile.keeperXp=1460;
        loss=new Expedition(c,false,rng,keeper,profile,shortRoute:true);
        fight(loss,"normal",true);
        Check(!profile.Complete(loss) && loss.Score.Experience==20,"pending reward");
        Advance(loss);
        fight(loss,"elite",true);
        Advance(loss);
        loss.Choose("camp");
        loss.Camp(null);
        fight(loss,"normal",false);
        Check(profile.Complete(loss) && !profile.Complete(loss) && profile.keeperXp==1520 &&
            loss.SchoolLevel==4 && !profile.CanPlay(druid) && loss.Score.Wins("elite")==1,"lost after camp");
        var json=new JavaScriptSerializer();
        profile=json.Deserialize<Profile>(json.Serialize(profile));
        Check(new Expedition(c,false,rng,keeper,profile,shortRoute:true).SchoolLevel==5,"next run");
        profile.keeperXp=90;
        foreach(var school in c.schools)
        {
            var win=new Expedition(c,false,rng,school,profile,shortRoute:true);
            foreach(var step in c.run.route)
            {
                fight(win,step.rooms.Last(),true);
                Check(!profile.Complete(win),"no early victory");
                Advance(win);
            }
            SecondFloor(win,profile);
            Advance(win);
            Check(win.Phase==Phase.Victory && !profile.Complete(win) && win.Score.Experience==340 &&
                win.Score.NewDruid==!school.healing && profile.druidUnlocked && profile.keeperXp==430 &&
                profile.druidXp==(school.healing?340:0),"independent levels");
            var collection=Profile.Collection(c,school);
            Check(collection.Length==10 && collection[4].Spell.id==(school.healing?"bloom":"wither"),"family unlock");
            for(int i=0;i<collection.Length;i++)
                Check((collection[i].Spec?.level??collection[i].Spell.level)==i+1,"ordered collection");
            foreach(int xp in new[]{1499,1500,5500})
            {
                var test=new Profile{keeperXp=xp,druidXp=xp,druidUnlocked=true};
                var market=new Expedition(c,false,rng,school,test,shortRoute:true);
                fight(market,"normal",true);
                string id=collection[4].Spell.id;
                var locked=new Loot(c,rng,school).Make(id,0);
                var other=new Loot(c,rng).Make(school.healing?"wither":"bloom",0);
                market.SpellOffer[0]=other;
                Check(!market.TakeMagic(other),"foreign reward");
                market.SpellOffer[0]=locked;
                int coins=market.Dust;
                Check(market.TakeMagic(locked)==(xp>=1500) && market.Dust==coins,"reward threshold");
                if(market.MagicPending) market.TakeMagic(market.SpellOffer[1]);
                market.RefreshShop();
                foreach(var part in market.GearOffer.Where(p=>p!=null))
                {
                    var owner=part.Spec?.school??part.Spell.school;
                    Check((string.IsNullOrEmpty(owner)||owner==school.id) &&
                        (part.Spec?.level??part.Spell.level)<=market.SchoolLevel &&
                        c.rarities[part.Grade].id!="legendary","restock level");
                }
            }
        }
        var veteran=new Profile{keeperXp=5500};
        var finalRun=new Expedition(c,false,rng,keeper,veteran,shortRoute:true);
        foreach(var step in c.run.route)
        {
            fight(finalRun,step.rooms.Last(),true);
            if(finalRun.Depth+1<c.run.route.Length) Advance(finalRun);
        }
        Check(finalRun.SpellOffer.All(i=>i.Grade==4),"boss magic");
        Gift(finalRun);
        Check(finalRun.GearOffer.All(i=>i.Grade==4) && finalRun.Buy(finalRun.GearOffer[0]),"legendary boss shop");
        Check(!veteran.Complete(finalRun),"first boss not final");
        Advance(finalRun);
        SecondFloor(finalRun,veteran);
        Check(finalRun.Score.Saved && finalRun.Score.NewDruid && finalRun.Score.Before==finalRun.Score.After &&
            finalRun.Score.Experience==340,"unlock without level");
        Advance(finalRun);
        Check(!veteran.Complete(finalRun),"final reward only once");
        profile.keeperXp=5490;
        var cap=new Expedition(c,false,rng,keeper,profile,shortRoute:true);
        fight(cap,"normal",true);
        Advance(cap);
        fight(cap,"normal",false);
        Check(profile.Complete(cap) && profile.keeperXp==5500 && cap.Score.Experience==20 &&
            c.progression.Level(profile.keeperXp)==10,"cap");
    }

    static void Expanded(Config c)
    {
        var random=new Random(609);
        var loot=new Loot(c,random);
        Func<Battle> battle=()=>new Battle(c,random,c.generals.First(),c.run.health,false);
        foreach(var school in c.schools)
        {
            var shop=new Loot(c,random,school);
            foreach(var rarity in c.rarities)
            {
                foreach(bool spells in new[]{true,false})
                {
                    var all=shop.Available(rarity.id,spells,10).ToArray();
                    var start=shop.Available(rarity.id,spells).ToArray();
                    Check(start.Length>=c.run.rewardCount && start.All(all.Contains),"offer size "+rarity.id);
                    foreach(var id in all)
                    {
                        var piece=shop.Make(id,0);
                        int level=piece.Spec?.level??piece.Spell.level;
                        Check(level==0 || !shop.Available(rarity.id,spells,level-1).Contains(id) &&
                            shop.Available(rarity.id,spells,level).Contains(id),"unlock "+id);
                    }
                }
            }
        }
        foreach(var basis in c.bases)
        for(int rank=2;rank<c.rarities.Length;rank++)
        {
            var gear=loot.Make(basis.id,rank);
            var card=new Card(c,false,c.schools[0]);
            var bag=new List<Item>{gear};
            var perks=gear.Spec.perks;
            Check(card.Place(gear,1,1,bag) && card.Active(gear)==1,"rolled center");
            Check(card.Place(gear,0,0,bag) && card.Active(gear)==3 && perks==gear.Spec.perks,"rolled edge");
            if(perks.Length==4)
            {
                var other=loot.Named(gear.Neighbor=="armor"?"E05":"C01");
                bag.Add(other);
                Check(card.Place(other,gear.Width,0,bag) && card.Active(gear)==4,"rolled link");
                card.Remove(other,bag);
                Check(card.Active(gear)==3 && !card.Create(c).Mirror,"lost link");
            }
        }

        Func<string[],Card> spell=ids=>{
            var card=new Card(c,true,c.schools[1]);
            card.Side=card.MaxSide;
            foreach(var id in ids)
            {
                var part=loot.Make(id,0);
                Check(card.Equip(part,new List<Item>{part}),"place "+id);
            }
            return card;
        };
        var b=battle();
        var a=new Unit("A","melee",20,2);
        var d=new Unit("D","ranged",20,2);
        b.Field.Add(a,false,0,0);
        b.Field.Add(d,false,0,2);
        b.Field.Add(new Unit("B","melee",20,2),false,1,0);
        var mass=spell(new[]{"army","hex_copy","hex_copy","hex_shield","hex_shield"});
        b.Cast(mass,a);
        Check(b.Field.Side(false).Count()==5 && b.Field.At(false,0,1).Name=="A" &&
            b.Field.Side(false).All(u=>u.Shield==1),"mass snapshot and conflict");
        b.Cast(mass,a);
        Check(b.Field.Side(false).Count()==5 && Battle.Hurt(a,3,true)==0 &&
            Battle.Hurt(a,3,true)==3 && d.Shield==1,"full lane and shield refresh");
        b.Cast(spell(new[]{"bloom","bloom"}),a);
        Check(a.Attack==4 && a.Max==22,"paired sum");
        b.AttackPhase(false).ToList();
        Check(a.Attack==2 && a.Max==20,"paired expiry");
        b=battle();
        var attacker=new Unit("A","melee",50,6);
        attacker.AddBonus("harvest",1);
        b.Deploy(attacker,0,0);
        b.Field.Add(new Unit("1","melee",1,1),true,0,0);
        b.Field.Add(new Unit("2","melee",1,3),true,0,1);
        b.Field.Add(new Unit("3","ranged",1,2),true,0,2);
        var hunt=new Card(c,true,c.schools[0]);
        var gem=loot.Make("strongest",0);
        hunt.Equip(gem,new List<Item>{gem});
        Check(!b.Legal(hunt,true,0,0) && b.Legal(hunt,true,0,1),"strongest");
        b.AttackPhase(false).ToList();
        Check(b.Field.Side(true).Single().Name=="3","bounded extra attack");
        b=battle();
        var front=new Unit("front","melee",10,1);
        var rear=new Unit("rear","support",10,1);
        b.Deploy(front,0,0);
        b.Deploy(rear,0,1);
        b.Field.Add(new Unit("enemy","melee",10,5),true,0,0);
        b.Cast(spell(new[]{"protect"}),rear);
        b.AttackPhase(true).ToList();
        Check(rear.Hp==5 && front.Hp==10,"intercept once");
        b.AttackPhase(true).ToList();
        Check(front.Hp==5,"interception consumed");
        rear.AddBonus("revive",1);
        Battle.Hurt(front,20,true);
        Check(front.Hp==1,"save before removal");
        Battle.Hurt(front,20,true);
        Check(!front.Alive,"save spent");
    }

    static void Stock(Config c)
    {
        var random=new Random(946);
        var loot=new Loot(c,random);
        foreach(var school in c.schools)
        {
            var store=new Loot(c,random,school);
            var seen=new HashSet<string>();
            foreach(var room in new[]{"normal","elite","boss"})
            for(int i=0;i<200;i++)
            {
                var row=store.Offer(room,true);
                Check(row.Select(g=>g.Spell.id).Distinct().Count()==c.run.rewardCount,"different spells");
                foreach(var g in row)
                {
                    Check((g.Spell.school==school.id || g.Spell.school=="") && c.rarities[g.Grade].id==g.Spell.grade &&
                        c.dungeon1.For(room)[g.Grade]>0 && g.Price==0,"fixed school stock");
                    seen.Add(g.Spell.id);
                }
            }
            Check(seen.SetEquals(c.artifacts.Where(a=>a.level==0 && (a.school==school.id || a.school=="")).Select(a=>a.id)),"school coverage");
            foreach(var preset in c.presets)
            {
                var demo=new Expedition(c,false,random,school,shortRoute:true);
                demo.PreparePreset(preset);
                var card=demo.Cards.First();
                var magic=demo.Cards.First(k=>k.Spell);
                Check(magic.Targeting(c)=="singleTarget" && magic.Gear.Count(g=>g.Spell.id=="hex_shield")==2,
                    "test spell "+preset.name);
                Check(card.Gear.Count==preset.items.Length && card.Assembled && (card.Core==null)==preset.doll,"preset "+preset.name);
                foreach(var p in card.Gear)
                    Check(card.Active(p)==p.Spec.perks.Length,"placement "+p.Spec.id);
                demo.Begin();
                Check(demo.Fight.Playable(card),"playable preset "+preset.name);
            }
        }
        foreach(var spec in c.equipment)
        {
            var item=loot.Named(spec.id);
            var card=new Card(c,false,c.schools[0]);
            var bag=new List<Item>{item};
            Check(card.Place(item,1,1,bag) && card.Active(item)==1 && card.Create(c).Max==card.Health,"center "+spec.id);
            if (item.Wall=="") continue;
            int x=item.Wall=="right"?card.Side-item.Width:0;
            int y=item.Wall=="bottom"?card.Side-item.Height:0;
            Check(card.Place(item,x,y,bag) && card.Active(item)==3 && card.Create(c).Max==card.Health,"edge "+spec.id);
        }
        Func<int,Card> build=index=>{
            var demo=new Expedition(c,false,random,shortRoute:true);
            demo.PreparePreset(c.presets[index]);
            return demo.Cards.First();
        };
        Func<Battle> fight=()=>new Battle(c,random,c.generals.First(),c.run.health,false);
        var b=fight();
        var duelist=build(1).Create(c);
        b.Deploy(duelist,0,0);
        var foe=new Unit("target","melee",20,1);
        b.Field.Add(foe,true,0,0);
        foe.Hp--;
        b.AttackPhase(false).ToList();
        Check(duelist.Shield==1 && foe.Hp==19-duelist.Attack-duelist.Bonus("strikePower") && !duelist.OverhealShield,"duelist");
        b=fight();
        var patient=new Unit("ally","melee",10,1){Hp=7,Poison=2};
        var staff=build(2).Create(c);
        b.Deploy(patient,0,0);
        b.Deploy(staff,0,1);
        b.AttackPhase(false).ToList();
        Check(patient.Hp==patient.Max && patient.Poison==1 && patient.Shield==1 && staff.Charged>0,"staff");
        var flame=new Card(c,true,c.schools[0]);
        int power=b.Power(flame);
        b.Cast(flame,b.Boss);
        Check(b.Power(flame)<power && staff.Charged==0,"charge consumed");
        b=fight();
        var hedge=build(3).Create(c);
        b.Deploy(hedge,0,0);
        var attacker=new Unit("target","melee",30,5);
        b.Field.Add(attacker,true,0,0);
        b.AttackPhase(true).ToList();
        Check(hedge.Hp==hedge.Max-2 && attacker.Hp<attacker.Max && hedge.ThornPoison==0,"hedge reflects once");
        b=fight();
        var wall=build(4).Create(c);
        wall.Hp--;
        b.Deploy(wall,0,0);
        Check(wall.Shield==1 && wall.Attack==0 && Battle.Hurt(wall,4,true)==0 && wall.Hp==wall.Max-1,"empty armor");
        Check(Battle.MagicHurt(wall,3)==1 && Battle.MagicHurt(wall,3)==3,"magic resistance once");
        b=fight();
        var target=new Unit("ally","melee",10,1){Poison=2};
        b.Deploy(target,0,0);
        var heal=new Card(c,true,c.schools[1]);
        foreach(var id in new[]{"hex_shield","hex_shield","spring","bark","edge"})
            heal.Gear.Add(loot.Make(id,0));
        b.Start(new[]{heal});
        Check(b.Legal(heal,false,0,0),"full health buff");
        b.Cast(heal,target);
        Check(target.Poison==2 && target.Ward==0 && target.Hp==13 && target.Max==13 && target.Attack==2 && target.Shield==1,"stacked protection");
        Check(Battle.Hurt(target,3,true)==0 && Battle.Hurt(target,3,true)==3,"shield replaces");
        b.AttackPhase(false).ToList();
        Check(target.Hp==8 && target.Max==10 && target.Attack==1,"temporary health spent first");
        b=fight();
        var victim=new Unit("enemy","melee",20,4){Shield=1};
        b.Field.Add(victim,true,0,0);
        foreach(var id in new[]{"splinter","blunt","wound","siege","flame","salt"})
            flame.Gear.Add(loot.Make(id,0));
        int hit=b.Power(flame,victim);
        b.Cast(flame,victim);
        Check(hit==1 && victim.Hp==18 && victim.Mark==3 && victim.Attack==0 && victim.Poison==1 && victim.Shield==1,"fire conditions");
        Check(b.Power(flame,victim)==hit && b.Power(flame,b.Boss)==hit,"no status prerequisites");
        b.AttackPhase(true).ToList();
        Check(victim.Max==20 && victim.Hp==16 && victim.Attack==4,"wound expires after poison");
        b.Cast(flame,b.Boss);
        Check(b.Boss.Poison==0 && b.Boss.Hp==b.Boss.Max-hit,"general direct only");
    }

    static void Bastion(Config c)
    {
        var loot = new Loot(c, new Random(1234));
        var seen = new HashSet<string>();
        for(int i=0; i<200; i++)
            foreach(var offer in loot.Offer("elite",false).Concat(loot.Offer("normal",false)).Where(item=>item.Spec!=null))
            {
                Check(c.rarities[offer.Grade].id==offer.Spec.grade && offer.Price==c.shop.prices[offer.Grade],"named offer");
                seen.Add(offer.Spec.id);
            }
        Check(seen.SetEquals(c.equipment.Where(i=>i.level==0 && i.grade!="legendary").Select(i=>i.id)),"all stock offers");
        var bag = c.bastion.items.Select(x=>loot.Named(x.id)).ToList();
        var bow = bag[0]; var cloak = bag[1]; var ring = bag[2];
        var card = new Card(c,false,c.schools[0]);
        Check(card.Place(bow,2,1,bag) && card.Active(bow)==1 && card.Create(c).DoubleHit==0,"center");
        Check(!card.Place(bow,5,4,bag,1) && bow.Rotation==0 && bow.X==2,"failed rotation");
        Check(card.Place(bow,0,1,bag) && card.Active(bow)==3,"edge");
        Check(card.Place(cloak,2,5,bag) && !card.Linked(bow),"corner only");
        Check(card.Place(cloak,2,0,bag) && card.Linked(bow) && card.Linked(cloak),"shared edge");
        Check(card.Place(ring,0,5,bag) && card.Linked(ring),"ring");
        Check(!card.Place(ring,0,4,bag) && ring.Y==5,"overlap");
        Check(!card.Place(bow,0,1,bag,1) && bow.Rotation==0 && card.Linked(bow),"rotation rollback");
        Check(!card.Place(cloak,-1,0,bag,3) && cloak.X==2 && cloak.Rotation==0 && card.Linked(bow),"negative edge");
        Check(bow.Rotation==0 && card.Weapon=="ranged","weapon order");
        var rng = new Random(99);
        var b = new Battle(c,rng,c.generals.First(),c.run.health,false);
        b.Practice(card).ToList();
        int row=c.bastion.trialRow;
        var front=b.Field.First(false,row);
        var target=b.Field.First(true,row);
        var archer=b.Field.At(false,row,1);
        Check(!b.Busy && front.Shield==1 && archer.Shield==1 && target.Poison==3 &&
              target.Hp==target.Max-archer.Attack-bow.Value("coverDamage")-archer.FirstBlow-archer.Bonus("turnStrike") && archer.DoubleHit==2*bow.Value("doubleHit"),"first volley");
        Check(card.Place(cloak,3,0,bag) && card.Active(cloak)==3 && card.Active(bow)==3 &&
              !card.Create(c).ShieldAhead && archer.ShieldAhead,"break both and snapshot");
        var solo=new Battle(c,rng,c.generals.First(),c.run.health,false);
        solo.Practice(card).ToList();
        Check(solo.Field.First(true,row).Poison==2 && solo.Field.First(false,row).Shield==0,"broken volley");
        card.Side=c.inventory.upgraded;
        Check(card.Active(ring)==1 && ring.X==0 && ring.Y==5,"expanded bottom");
        Check(card.Place(ring,0,7,bag) && card.Active(ring)==3,"larger grid disconnect");
        Check(card.Place(bow,0,3,bag) && card.Linked(ring),"larger grid reconnect");
        Check(card.Place(bow,3,3,bag,1) && card.Active(bow)==1 && !card.Linked(ring) &&
            card.Create(c).CoverDamage==bow.Value("coverDamage") && card.Create(c).FirstArrowPoison==0,"center loses wall");
        archer.DoubleHit=0;
        target.Hp=target.Max;
        int hp=target.Hp;
        b.AttackPhase(false).ToList();
        Check(archer.Poison==0 && target.Poison==4 && hp-target.Hp==front.Attack+archer.Attack+archer.CoverDamage+
              archer.Bonus("turnStrike"),"later turn");
        var next=new Unit("next","ranged",20,1);
        b.Field.Add(next,true,row,1);
        target.Hp=front.Attack+1;
        b.AttackPhase(false).ToList();
        Check(next.Poison==ring.Value("killPoison"),"first kill");
        var fresh=new Card(c,false,c.schools[0]);
        var blade=loot.Make("sword",0);
        var bow2=loot.Named("R01");
        bag.Add(blade);bag.Add(bow2);
        Check(fresh.Place(blade,0,0,bag) && fresh.Place(bow2,5,0,bag),"two weapons");
        for(int i=1;i<=4;i++)Check(fresh.Place(blade,0,0,bag,i),"rotate");
        Check(fresh.Weapon=="ranged" && blade.Rotation==0,"rotate keeps order");
        var auto=new Card(c,false,c.schools[0]);
        var armor=loot.Named("R07");
        var weapon=loot.Named("R01");
        bag.Add(armor); bag.Add(weapon);
        Check(auto.Place(armor,2,0,bag) && auto.Equip(weapon,bag) && auto.Linked(armor) && auto.Linked(weapon),"auto link");
        var clone=weapon.At(1,2,1);
        Check(auto.Preview(weapon,clone)!=null && weapon.Rotation==0 && auto.Linked(armor),"preview isolation");
        var field = new Battle(c,rng,c.generals.First(),c.run.health,false);
        var shooter = auto.Create(c);
        shooter.DoubleHit=100;
        field.Deploy(shooter,row,1);
        Check(shooter.Shield==0,"no entry shield without ally");
        var dummy=new Unit("shield","melee",c.bastion.targetHealth,0){Shield=1};
        field.Field.Add(dummy,true,row,0);
        field.AttackPhase(false).ToList();
        Check(dummy.Shield==0 && dummy.Hp==dummy.Max-shooter.Attack-shooter.FirstBlow &&
            dummy.Poison==weapon.Value("firstArrowPoison")+armor.Value("turnPoison"),"first hit after shield");
        var spell=new Card(c,true);
        var hex=loot.Make("hex_vulnerability",0);
        var crystal=loot.Make("crystal_target",0);
        bag.Add(hex); bag.Add(crystal);
        Check(!auto.Place(hex,0,4,bag,1) && bag.Contains(hex) && hex.Rotation==0,"wrong card");
        Check(spell.Place(hex,0,0,bag,1) && hex.Width==hex.Shape.h && hex.Height==hex.Shape.w,"rotate spell");
        Check(spell.Equip(crystal,bag) && !spell.Place(crystal,4,4,bag,1) && spell.Crystal==crystal,"fixed crystal");
        var scroll=loot.Make("scroll_damage",0);
        var lane=loot.Make("crystal_lane",0);
        bag.Add(scroll);
        bag.Add(lane);
        Check(spell.Place(scroll,0,hex.Height,bag,1) && spell.Equip(lane,bag) && spell.Crystal==lane &&
            bag.Contains(crystal) && spell.Gear.Contains(scroll) && scroll.Rotation==1 && spell.Gear.Contains(hex),
            "crystal swap keeps scroll");
        var run=new Expedition(c,false,rng,shortRoute:true);
        run.Choose("normal");
        var live=run.Cards.First();
        var sword=live.Gear.First(i=>i.Base?.id=="sword");
        run.Remove(live,sword);
        Check(run.Equip(live,sword),"prepare equipment");
        run.Begin();
        run.Remove(live,sword);
        Check(live.Gear.Contains(sword) && !run.Place(live,sword,1,1,1) && sword.Rotation==0,"combat equipment lock");
    }

    static void EnemyRounds(Config c, System.Collections.Generic.List<Card> cards)
    {
        var rng = new Random(42);
        var raven = new Battle(c, rng, c.generals.First(g => g.id == "raven"), c.run.health, false);
        raven.Start(cards);
        var opening = raven.Play(null).ToList();
        Check(opening.Count(x => x.Signal == BattleSignal.Rally) == 1, "rally cue");
        var scout = raven.Field.Side(true).Single();
        int damage = c.enemyStats.First(e => e.id == "scout").damage + c.enemyCards.First(e => e.id == "rally").damageBonus;
        Check(scout.Attack == damage && scout.Rally == damage - scout.Damage && raven.Hero.Hp == raven.Hero.Max - damage, "raven deploy + rally before one attack");
        Check(!raven.FoeDeck.Hand.Any() && raven.FoeDeck.Discard.Count == c.enemyHand.drawPerTurn, "one enemy hand");

        var mage = new Battle(c, rng, c.generals.First(g => g.id == "madMage"), c.run.health, false);
        mage.Start(cards);
        var ice = c.enemyCards.First(x => x.id == "ice");
        var golem = c.enemyCards.First(x => x.id == "golem");
        mage.FoeDeck.Draw.Clear();
        mage.FoeDeck.Hand.AddRange(new[] { ice, ice, golem, golem, golem });
        var threat = new Unit("threat","melee",100,1);
        mage.Field.Add(threat,false,0,0);
        var log = mage.Play(null).ToList();
        Check(log.First(x => x.Source == mage.Boss).Target == threat && threat.Sleep == ice.freezeTurns, "spell first");
        Check(mage.Field.Side(true).Count() == 1 && log.Count(x => x.Source == mage.Boss) == 2, "one of each");
        var caster = c.enemyCards.First(x => x.id == "mage");
        var channel = new Battle(c, rng, mage.Opponent, c.run.health, false);
        channel.Start(cards);
        channel.FoeDeck.Draw.Clear();
        channel.FoeDeck.Hand.Add(caster);
        Check(channel.Play(null).Count(x => x.Signal == BattleSignal.Channel) == 1, "mage cue");
        var source = channel.Field.Side(true).Single();
        int bonus = caster.spellDamagePerLivingTurn;
        Check(channel.EnemyMagic == bonus, "living mage");
        int oldHp = channel.Hero.Hp;
        channel.FoeDeck.Discard.Clear();
        channel.FoeDeck.Hand.Add(ice);
        channel.Play(null).ToList();
        Check(channel.Hero.Hp == oldHp - c.combat.mediumDamage - bonus - source.Attack, "ice gets bonus");
        Check(channel.EnemyMagic == 2 * bonus, "mage growth");
        source.Hp = 0;
        Check(channel.EnemyMagic == 0, "remove dead mage contribution");
        var aggressive = new General { room = mage.Opponent.room, tier = mage.Opponent.tier, strategy = "reckless", deck = mage.Opponent.deck };
        var lethal = new Battle(c, rng, aggressive, c.combat.mediumDamage, false);
        lethal.Start(cards);
        lethal.FoeDeck.Draw.Clear();
        lethal.FoeDeck.Hand.AddRange(new[] { ice, golem });
        lethal.Play(null).ToList();
        Check(lethal.Finished && !lethal.Field.Side(true).Any() && !lethal.Busy, "stop on lethal spell");
        var empty = new Battle(c, rng, raven.Opponent, c.run.health, false);
        empty.Start(cards);
        empty.FoeDeck.Draw.Clear();
        empty.FoeDeck.Hand.Add(c.enemyCards.First(x => x.id == "rally"));
        empty.Play(null).ToList();
        Check(empty.Round == 2 && !empty.FoeDeck.Hand.Any() && empty.Hero.Hp == empty.Hero.Max, "no legal targets");
        var boss = new Battle(c, rng, c.generals.First(g => g.room == "boss"), c.run.health, false);
        boss.Start(cards);
        boss.Play(null).ToList();
        Check(boss.Field.Side(true).Count() == 1, "boss cannot deploy twice");
    }

    static void Statuses(Config c)
    {
        var rng = new Random(11);
        var loot = new Loot(c, rng);
        var b = new Battle(c, rng, c.generals.First(), c.run.health, false);
        var actor = new Unit("a", "melee", 100, 1);
        var victim = new Unit("b", "melee", 100, 2);
        b.Field.Add(actor, false, 0, 0);
        b.Field.Add(victim, true, 0, 0);
        foreach (var n in new[] { 8, 2, 1 })
        {
            int hp = actor.Hp;
            actor.Poison = n;
            b.AttackPhase(false).ToList();
            Check(actor.Hp == hp - n && actor.Poison == (int)(n * c.poison.remainingFraction), "poison");
        }
        victim.Type = c.enemyCards.First(x => x.id == "collector");
        actor.Poison = 8;
        int before = actor.Hp;
        b.AttackPhase(true).ToList();
        Check(actor.Hp == before - 12 && actor.Poison == 0, "harvest");
        victim.Type = c.enemyCards.First(x => x.id == "maw");
        b.AttackPhase(true).ToList();
        Check(!actor.Alive && victim.Digest > 0, "devour");
        b.AttackPhase(true).ToList();
        Check(b.Hero.Hp == b.Hero.Max && victim.Digest == 0, "digest");
        b.AttackPhase(true).ToList();
        Check(b.Hero.Hp == b.Hero.Max - victim.Damage, "no general devour");
        var shield = new Card(c, true,c.schools[1]);
        shield.Gear.Add(loot.Make("hex_shield", 0));
        b.Cast(shield, b.Hero);
        before = b.Hero.Hp;
        b.AttackPhase(true).ToList();
        Check(b.Hero.Hp == before-victim.Damage && b.Hero.Shield == 0, "no general shield");
        var both = new Card(c, true,c.schools[0]);
        var gem = loot.Make("crystal_field", 0);
        both.Equip(gem, new System.Collections.Generic.List<Item>{gem});
        var immune = new Unit("g", "melee", 20, 1) { Type = c.enemyCards.First(x => x.id == "golem") };
        b.Field.Add(immune, true, 1, 0);
        b.Cast(both, b.Boss);
        Check(immune.Hp == immune.Max && b.Hero.Hp < before && b.Boss.Hp < b.Boss.Max, "whole field");
        var blocked = new Battle(c, rng, c.generals.First(), c.run.health, true);
        var mirror = new Card(c, false,c.schools[0]);
        mirror.Gear.Add(loot.Make("sword", c.rarities.Length - 1));
        Check(!mirror.Create(c).Mirror,"mirror requires link");
        var plate=loot.Named("E05");
        plate.X=mirror.Gear.First().Width;
        mirror.Gear.Add(plate);
        var unit = mirror.Create(c);
        blocked.Field.Add(unit, false, 0, 0);
        blocked.Field.Add(new Unit("ally","ranged",2,1),false,0,1);
        Check(unit.Mirror && !blocked.Copy(unit), "blocked mirror");
        var noTarget = new Battle(c, rng, c.generals.First(), c.run.health, true);
        noTarget.Start(new[] { new Card(c, true,c.schools[0]) });
        Check(noTarget.CanPass, "pass offered");
        noTarget.Play(null).ToList();
        Check(noTarget.Round == 2, "pass resolved");
    }
}
