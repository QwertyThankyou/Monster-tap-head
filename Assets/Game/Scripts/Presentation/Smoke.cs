using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Garden
{
    public partial class GardenGame
    {
        void AdvanceCheck()
        {
            if(run.MagicPending)
            {
                var locked=run.LockedOffer;
                var gift=run.SpellOffer.First();
                int dust=run.Dust;
                if(!run.TakeMagic(gift) || run.TakeMagic(gift) || run.Dust!=dust ||
                    !run.Bag.Contains(gift) || run.GearOffer.Count!=c.shop.slots || run.GearOffer.Any(a=>a.Spell!=null))
                    throw new Exception("Награда и лавка");
                if(locked!=null && (!run.GearOffer.Contains(locked) || run.LockedOffer!=null))
                    throw new Exception("Перенос товара");
                if(!run.SecondFloor && run.Depth==0 && !run.ToggleLock(run.GearOffer.First()))
                    throw new Exception("Замок");
            }
            run.Continue();
        }

        void ReachFirstEvent()
        {
            var goal=run.Path.Rows.SelectMany(row=>row).First(n=>n.Kind=="event");
            var path=run.Path.PathsTo(goal,run.Path.Reachable());
            while (run.Phase==Phase.Map)
            {
                run.Enter(run.Path.Choices.First(path.Contains));
                if (run.Phase==Phase.Event) return;
                if (run.Phase==Phase.Camp) { run.Camp(null); continue; }
                if (run.Phase==Phase.Chest) run.Claim(run.Treasure.Items[0]);
                else
                {
                    run.Begin();
                    F.Boss.Hp=0;
                    run.Finish();
                }
                AdvanceCheck();
            }
            throw new Exception("Не удалось войти в событие");
        }

        void ClearLongPath()
        {
            while(run.Phase==Phase.Map)
            {
                run.Enter(run.Path.Choices.First());
                if (run.Phase==Phase.Camp) { run.Camp(null); continue; }
                if (run.Phase==Phase.Event)
                {
                    if(run.SecondFloor)
                    {
                        run.Accept(run.Meeting.Choices.First(a=>a.Answer?.success.drafts>0),Array.Empty<Item>(),null);
                        int left=run.DraftsLeft;
                        while(run.MagicPending)
                        {
                            if (!run.TakeMagic(run.SpellOffer.First()) || --left!=run.DraftsLeft)
                                throw new Exception("Дар глубин");
                        }
                    }
                    else run.Accept(run.Meeting.Choices.Last(),Array.Empty<Item>(),null);
                }
                else if (run.Phase==Phase.Chest) run.Claim(run.Treasure.Items[0]);
                else
                {
                    run.Begin();
                    if(run.SecondFloor && F.Opponent.room=="boss")
                    {
                        var cage=F.Field.Side(true).Single();
                        if(F.Opponent.id!="banatu" || cage.Type.id!="cage" || cage.Col!=0)
                            throw new Exception("Страж темницы");
                        var before=F.Boss.Hp;
                        Battle.Hurt(cage,cage.Hp);
                        var prisoner=F.Field.At(true,cage.Row,cage.Col);
                        if(!c.prison.inmates.Contains(prisoner.Type.id)) throw new Exception("Узник");
                        Battle.Hurt(prisoner,prisoner.Hp);
                        if(F.Boss.Hp!=before-c.prison.backlash) throw new Exception("Гибель узника");
                    }
                    F.Boss.Hp=0;
                    run.Finish();
                    SaveResult();
                }
                AdvanceCheck();
            }
            SaveResult();
        }

#if UNITY_EDITOR
        public void CheckRun()
        {
            // Сбрасываем и уже открытый урок главного меню, например после открытия престижа.
            isolatedGuide=true;
            if(!garden || !sigils || !arena) throw new Exception("Нет фона или значков");
            OpenPaths(false);
            if(pathItems.Length!=5 || pathItems.Any(g=>g.Length!=3)) throw new Exception("Сборки существ");
            OpenPaths(true);
            if(pathItems.Length!=5 || pathItems.Any(g=>g.Length!=3)) throw new Exception("Сборки заклинаний");
            showPaths=false;
            autoLessons=true;
            lesson=null;
            help=false;
            profile=new Profile();
            schoolIndex=0;
            selectedPrestige=0;
            foreach(var key in Lessons) progress[key]=GuideProgress.Restore(key,1,null);
            foreach(var option in c.chest.options)
            {
                float share=option.chance/100f;
                PaintBoard(share);
                for(int roll=1;roll<=100;roll++)
                {
                    bool won=roll<=option.chance;
                    PlanFlight(roll,won,share);
                    var end=BallAt(1);
                    var color=chestBoard.GetPixelBilinear(0.5f+end.x/(2*BoardRadius),0.5f-end.y/(2*BoardRadius));
                    if ((color.g>color.r)!=won || flight.Count!=9 || flight.Any(p=>p.magnitude>BoardRadius))
                        throw new Exception("Сектор сундука "+roll);
                }
            }
            OpenBestiary();
            if(viewed!=null) throw new Exception("Закрытый бестиарий");
            bestiary=false;
            NewGame(false);
            CheckGuide();
            if (lesson!=Lesson.Map || Book.Finish() || Book.Visit(2)) throw new Exception("Пропуск чтения");
            Book.Visit(1);
            progress[Lesson.Map]=GuideProgress.Restore(Lesson.Map,1,JsonUtility.FromJson<GuideProgress>(JsonUtility.ToJson(Book)));
            if (Book.page!=1 || !Book.Visit(2) || !Book.Finish()) throw new Exception("История чтения");
            lesson=null;
            CheckGuide();
            if (Reading) throw new Exception("Повтор первого чтения");
            ReachFirstEvent();
            CheckGuide();
            if (lesson!=Lesson.Event || Book.Finish() || !Book.Visit(1) || !Book.Finish())
                throw new Exception("Первое чтение события");
            lesson=null;
            var meeting=run.Meeting;
            eventDeal=meeting.Choices.First(d=>d.Index>=0 && d.Reason=="");
            var answer=eventDeal;
            if (!CancelEvent() || eventDeal!=null || meeting.Resolved ||
                !run.Accept(answer,answer.Items.Take(answer.Count).ToArray(),answer.Cards.FirstOrDefault()) ||
                run.Accept(meeting.Choices.Last(),Array.Empty<Item>(),null))
                throw new Exception("Подтверждение события");
            AdvanceCheck();
            if (run.Path.Current.Meeting!=meeting || !meeting.Resolved) throw new Exception("Итог события");
            NewGame(false);
            Home();
            if (!parchment || run.Length!=c.run.road.Length || LastScroll<=0) throw new Exception("Карта сада");
            scrollY=LastScroll;
            var firstPath=run.Path;
            var bossNode=run.Path.Rows.Last().Single();
            EnterRoom(bossNode);
            if (run.Phase!=Phase.Map || Point(bossNode).y<0) throw new Exception("Просмотр босса");
            ShowBag();
            inventory=false;
            if (scrollY!=LastScroll) throw new Exception("Камера после колоды");
            Home();
            if (scrollY!=0 || mapFocus!=null) throw new Exception("К отряду");
            while(run.Phase==Phase.Map)
            {
                var goal=run.Path.Rows.SelectMany(row=>row).FirstOrDefault(n=>n.Kind=="chest" && !n.Cleared);
                var path=run.Path.PathsTo(goal,run.Path.Reachable());
                var choice=run.Path.Choices.FirstOrDefault(path.Contains)??run.Path.Choices.Last();
                var pathBefore=run.Path;
                EnterRoom(choice);
                if(run.Phase==Phase.Chest)
                {
                    var chest=run.Treasure;
                    CheckGuide();
                    if (!progress[Lesson.Chest].done)
                    {
                        if(lesson!=Lesson.Chest || !Book.Visit(1) || !Book.Finish()) throw new Exception("Урок сундука");
                        lesson=null;
                    }
                    var item=chest.Items.First(i=>i.Spec!=null);
                    TryChestItem(item);
                    var candidate=editing.BestPlacement(item);
                    if (chest.Resolved || editing.TryOn(item,candidate)==null || run.Bag.Contains(item))
                        throw new Exception("Примерка сундука");
                    LaunchChest();
                    var stop=BallAt(1);
                    var pixel=chestBoard.GetPixelBilinear(0.5f+stop.x/(2*BoardRadius),0.5f-stop.y/(2*BoardRadius));
                    if(flight.Count!=9 || (pixel.g>pixel.r)!=chest.Won || flight.Any(p=>p.magnitude>BoardRadius))
                        throw new Exception("Траектория сундука");
                    if(!chest.Resolved || run.Claim(item) || run.Bag.Contains(item)!=chest.Won)
                        throw new Exception("Бросок сундука");
                    AdvanceCheck();
                }
                else if(run.Phase==Phase.Event)
                {
                    if (!run.Accept(run.Meeting.Choices.Last(),Array.Empty<Item>(),null)) throw new Exception("Уход");
                    AdvanceCheck();
                }
                else if(run.Phase==Phase.Camp) run.Camp(null);
                else
                {
                    if (!inventory) throw new Exception("Пропущено снаряжение");
                    StartFight();
                    F.Boss.Hp=0;
                    run.Finish();
                    AdvanceCheck();
                }
                if (!choice.Cleared || pathBefore.Current!=choice) throw new Exception("Переход "+choice.Id);
            }
            if (run.Phase!=Phase.Victory || !run.SecondFloor || F.Strength!=c.power.At(run.Length-1,run.Length,true) ||
                firstPath.Rows.SelectMany(row=>row).Count(n=>n.Treasure?.Resolved==true)!=c.run.road.chests) throw new Exception("Финал карты");
            foreach(var preset in c.presets)
            {
                TryPreset(preset);
                var spellCard=run.Cards.First(a=>a.Spell);
                if (!sample || !inventory || editing.Gear.Any(i=>editing.Active(i)!=i.Spec.perks.Length) ||
                    spellCard.Targeting(c)!="singleTarget" || spellCard.Gear.Count!=c.demoSpell.shared.Length+1)
                    throw new Exception(preset.name);
                Begin();
                if (!F.Playable(editing)) throw new Exception("Недоступная сборка "+preset.name);
            }
            // Пробный бой. Два зеркала делят свободные клетки, щиты независимы.
            var testSpell=run.Cards.First(a=>a.Spell);
            foreach(var part in testSpell.Gear.ToArray()) testSpell.Remove(part,run.Bag);
            foreach(var id in new[]{"army","hex_copy","hex_copy","hex_shield"})
                if (!testSpell.Equip(run.Bag.First(i=>i.Spell?.id==id),run.Bag)) throw new Exception(id);
            var one=new Unit("A","melee",10,1);
            var two=new Unit("B","melee",10,1);
            F.Field.Add(one,false,0,0);
            F.Field.Add(two,false,1,0);
            F.Field.Add(new Unit("C","ranged",10,1),false,1,1);
            F.Field.Add(new Unit("D","ranged",10,1),false,1,2);
            F.Cast(testSpell,one);
            if (F.Field.Side(false).Count()!=5 || F.Field.Side(false).Any(a=>a.Shield!=1) ||
                Battle.Hurt(one,1,true)!=0 || Battle.Hurt(one,1,true)!=(testSpell.Healing?0:1) || two.Shield!=1)
                throw new Exception("Массовый щит и копирование");
            if (!cores || !garden || !portraits || !arena || !items || !fighters || !shelves || c == null) throw new Exception("Нет ресурсов");
            StartPractice();
            var explanations=editing.Gear.Select(ItemHelp).ToArray();
            if(!explanations.Any(t=>t.Contains("атакует ещё раз"))) throw new Exception("Подсказка двойного удара");
            if (!practice || !inventory || !editing.Gear.All(editing.Linked)) throw new Exception("Сборка");
            Begin();
            F.Practice(editing).ToList();
            int lane = c.bastion.trialRow;
            if (F.Field.First(true,lane).Poison!=3 || F.Field.First(false,lane).Shield!=1)
                throw new Exception("Стрелок бастиона");
            foreach (bool tutorial in new[] { true, false })
            {
                NewGame(tutorial);
                if (!tutorial) run.Choose("normal");
                if (F.Field.Size.length != (tutorial ? c.board.tutorial : c.board.standard).length)
                    throw new Exception("Размеры поля");
                foreach(bool enemy in new[]{false,true})
                {
                    if (!F.Field.Free(enemy,3,2,"ranged") || F.Field.Free(enemy,4,0,"melee") ||
                        F.Field.Free(enemy,0,3,"ranged") || Center(enemy,3,2).y>=575)
                        throw new Exception("Границы поля 3×4");
                }
                if(editing.Weapon!="meleeArc") throw new Exception("Стартовое оружие");
                if(tutorial && !inventory) throw new Exception("Снаряжение перед боем");
                StartFight();
                if(inventory || !Ready) throw new Exception("Начать бой");
                OpenBestiary();
                if(!bestiary || viewed!=null && profile.Defeated(viewed.id)==0)
                    throw new Exception("Бестиарий в бою");
                bestiary=false;
                var hand=F.Player.Hand.ToArray();
                if(hand.Length!=c.hand.limit || hand.Count(k=>k.Spell)!=c.hand.limit/2 || hand.Select(k=>k.Name).Distinct().Count()!=hand.Length)
                    throw new Exception("Стартовая рука");
                foreach(var card in run.Cards.Where(a=>a.Spell))
                {
                    string info=CardInfo(card);
                    if(!info.Contains(Area(card)) || !info.Contains(Direct(card)) || info.Contains("Первое срабатывание") || info.Contains(card.Gear.First().Name))
                        throw new Exception("Описание карты "+info);
                }
                var spell = F.Player.Hand.First(a => a.Spell);
                SelectCard(spell);
                if (spell.Healing) throw new Exception("Школа огня");
                SelectCard(spell);
                var fighter = hand.First(a=>!a.Spell && a.Role!="support");
                var opening=F.Field.Side(true).Single();
                if(!F.Legal(spell,true,opening.Row,opening.Col)) throw new Exception("Первая цель");
                var actions = F.Play(fighter,false,(opening.Row+1)%F.Field.Size.height,fighter.Role=="ranged"?1:0).ToList();
                if (F.Round == 1) F.Play(null).ToList();
                if (actions.Count == 0 || F.Busy || F.Round != 2 || F.Boss.Max <= F.Boss.Hp)
                    throw new Exception("Смена хода");
                if(F.Player.Hand.Count!=c.hand.limit || hand.Any(k=>k!=fighter && !F.Player.Hand.Contains(k))) throw new Exception("Сохранение руки");
                F.Boss.Hp = 0;
                run.Finish();
                var id=F.Opponent.id;
                int wins=profile.Defeated(id);
                SaveResult();
                SaveResult();
                var saved=JsonUtility.FromJson<Profile>(JsonUtility.ToJson(profile));
                if(saved.Defeated(id)!=wins+1) throw new Exception("Счётчик побед");
                OpenBestiary();
                if(viewed!=F.Opponent) throw new Exception("Побеждённый генерал");
                bestiary=false;
                if (run.Dust != run.Earned) throw new Exception("Пыль");
                AdvanceCheck();
                if (run.Depth != 1 || run.Phase != Phase.Map) throw new Exception("Награда");
            }
            menu=true;
            SelectSchool(1);
            if (schoolIndex!=0) throw new Exception("Друид до победы");
            profile.keeperXp=90;
            NewGame(false,shortRoute:true);
            while(run.Phase==Phase.Map)
            {
                if(run.SecondFloor)
                {
                    if(profile.druidUnlocked || run.Score.Saved || run.Length!=c.run.secondRoute.Length)
                        throw new Exception("Преждевременная победа");
                    ClearLongPath();
                    break;
                }
                run.Choose(c.run.route[run.Depth].rooms.Last());
                run.Begin();
                F.Boss.Hp=0;
                run.Finish();
                SaveResult();
                AdvanceCheck();
            }
            SaveResult();
            profile=JsonUtility.FromJson<Profile>(JsonUtility.ToJson(profile));
            if (run.Phase!=Phase.Victory || profile.keeperXp!=430 || !run.Score.NewDruid ||
                !profile.druidUnlocked || profile.druidXp!=0) throw new Exception("Профиль после победы");
            CheckGuide();
            if (lesson!=Lesson.Results || !Book.Visit(1) || !Book.Finish()) throw new Exception("Урок итогов");
            lesson=null;
            menu=true;
            SelectSchool(1);
            if (lesson!=Lesson.Druid || !Book.Visit(1) || !Book.Finish()) throw new Exception("Урок Друида");
            lesson=null;
            NewGame(false);
            run.Choose("normal");
            Begin();
            var cure=F.Player.Hand.First(card=>card.Spell);
            SelectCard(cure);
            if (!cure.Healing || F.Hero.Name!=run.School.name) throw new Exception("Друид");
            var ally=editing.Create(c);
            F.Deploy(ally,0,0);
            ally.Hp--;
            F.Play(cure,false,0,0).ToList();
            if (ally.Hp!=ally.Max || !F.CastSpell) throw new Exception("Душа исцеления");
            if (profile.maxPrestige!=0) throw new Exception("Короткий путь открыл престиж");
            profile=new Profile();
            schoolIndex=0;
            NewGame(false);
            ClearLongPath();
            if (!run.Score.NewDruid || run.Score.NewPrestige!=c.prestige[1]) throw new Exception("Две награды");
            profile=JsonUtility.FromJson<Profile>(JsonUtility.ToJson(profile));
            menu=true;
            CheckGuide();
            if (selectedPrestige!=0 || lesson!=Lesson.Prestige || !Book.Visit(1) || !Book.Finish())
                throw new Exception("Урок престижа");
            lesson=null;
            schoolIndex=1;
            selectedPrestige=1;
            NewGame(false);
            ClearLongPath();
            if (F.Boss.Max!=c.power.secondBoss*run.Mode.health/100 || profile.maxPrestige!=2 || run.Score.NewPrestige!=c.prestige[2] ||
                selectedPrestige!=1 || profile.druidXp!=run.Score.Experience) throw new Exception("Престиж I");
            selectedPrestige=2;
            NewGame(false);
            ClearLongPath();
            if (F.Boss.Max!=c.power.secondBoss*run.Mode.health/100 || run.Score.NewPrestige!=null || profile.maxPrestige!=2)
                throw new Exception("Престиж II");
        }
#endif
        // События остаются внутри Input System этого процесса. Системный курсор не меняется.
        IEnumerator Click(Mouse device, float x, float y)
        {
            var point = Offset + Scale * new Vector2(x, y);
            var state = new MouseState { position = new Vector2(point.x, Screen.height - point.y) };
            InputSystem.QueueStateEvent(device, state.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(device, state.WithButton(MouseButton.Left, false));
            yield return new WaitForSecondsRealtime(0.18f);
        }

        IEnumerator Drag(Mouse mouse, Vector2 start, Vector2 finish)
        {
            for (int i=0; i<=5; i++)
            {
                var point = Offset + Scale * Vector2.Lerp(start,finish,i/4f);
                var state = new MouseState { position = new Vector2(point.x, Screen.height - point.y) };
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left,i<5));
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        IEnumerator CaptureSignal(string folder, BattleSignal signal, string name)
        {
            yield return new WaitWhile(() => F.Busy && current?.Signal != signal);
            if (current?.Signal != signal)
            {
                Debug.LogError("GARDEN: missing " + signal);
                Application.Quit(1);
                yield break;
            }
            yield return new WaitForSecondsRealtime(duration * (signal == BattleSignal.Channel ? 0.35f : 0.51f));
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, name + ".png"));
        }

        IEnumerator PressKey(Keyboard keyboard,Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return new WaitForSecondsRealtime(0.13f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(0.08f);
        }

        void VerifyGuide(bool condition,string label)
        {
            if (condition) return;
            Debug.LogError("GARDEN: guide "+label+" / "+lesson);
            Application.Quit(1);
            throw new Exception(label);
        }

        IEnumerator ReadLesson(Mouse mouse,Keyboard keys,string folder,Lesson key)
        {
            yield return new WaitForSecondsRealtime(0.16f);
            VerifyGuide(lesson==key && Book.page==0,"open "+key);
            int last=GuideProgress.Count(key)-1;
            if (key==Lesson.Map)
            {
                yield return Click(mouse,490,692);
                yield return Click(mouse,1130,685);
                yield return PressKey(keys,Key.Escape);
                yield return PressKey(keys,Key.Enter);
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));
                yield return new WaitForSecondsRealtime(0.13f);
                InputSystem.QueueStateEvent(mouse,new MouseState());
                yield return new WaitForSecondsRealtime(0.09f);
                yield return Click(mouse,1410,35);
                VerifyGuide(lesson==key && Book.page==0 && !quit,"block");
            }
            for(int i=0;i<=last;i++)
            {
                VerifyGuide(lesson==key && Book.page==i,"page "+i);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"guide"+key+i+".png"));
                yield return new WaitForSecondsRealtime(0.12f);
                if(i==last) break;
                if(key==Lesson.Map && i==0) yield return Drag(mouse,new Vector2(854,440),new Vector2(514,440));
                else yield return Click(mouse,712,695);
            }
            if(key==Lesson.Map)
            {
                yield return PressKey(keys,Key.LeftArrow);
                yield return Click(mouse,1120,680);
                VerifyGuide(lesson==key && Book.page==1 && !Book.done,"back");
                yield return PressKey(keys,Key.RightArrow);
                yield return PressKey(keys,Key.Enter);
            }
            else yield return Click(mouse,1110,693);
            VerifyGuide(!Reading && progress[key].done,"close "+key);
        }

        IEnumerator ProfileSmoke(Mouse mouse,Keyboard keys,string folder)
        {
            profile.keeperXp=90;
            NewGame(false,shortRoute:true);
            foreach(var step in c.run.route)
            {
                run.Choose(step.rooms.Last());
                run.Begin();
                F.Boss.Hp=0;
                run.Finish();
                SaveResult();
                AdvanceCheck();
            }
            ClearLongPath();
            yield return ReadLesson(mouse,keys,folder,Lesson.Results);
            yield return Click(mouse,710,819);
            VerifyGuide(revealDruid && skipResults && profile.keeperXp==430,"unlock once");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"unlock.png"));
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Click(mouse,714,668);
            VerifyGuide(!revealDruid && profile.keeperXp==430,"result");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"results.png"));
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Click(mouse,530,818);
            yield return Click(mouse,1100,550);
            yield return ReadLesson(mouse,keys,folder,Lesson.Druid);
            VerifyGuide(menu && schoolIndex==1 && profile.druidXp==0,"select druid");
        }

        // Ручной диагностический запуск сборки с -garden-smoke. Не затрагивает сохранения.
        IEnumerator Start()
        {
            if (!Environment.GetCommandLineArgs().Contains("-garden-smoke")) yield break;
            autoLessons=true;
            Application.runInBackground = true;
            var folder = System.IO.Path.Combine(Application.temporaryCachePath, "GardenSmoke");
            System.IO.Directory.CreateDirectory(folder);
            Debug.Log("GARDEN SCREENSHOTS " + folder);
            yield return new WaitForSecondsRealtime(0.6f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "title.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            var mouse = input.testMouse = InputSystem.AddDevice<Mouse>();
            var keys = input.testKeyboard = InputSystem.AddDevice<Keyboard>();
            yield return Click(mouse,250,450);
            if (Environment.GetCommandLineArgs().Contains("-prestige-only"))
            {
                yield return Click(mouse,250,630);
                yield return ReadLesson(mouse,keys,folder,Lesson.Map);
                ClearLongPath();
                yield return ReadLesson(mouse,keys,folder,Lesson.Results);
                yield return Click(mouse,710,819);
                VerifyGuide(revealDruid && revealPrestige,"two unlocks");
                yield return Click(mouse,714,668);
                yield return Click(mouse,714,668);
                yield return Click(mouse,930,820);
                yield return ReadLesson(mouse,keys,folder,Lesson.Prestige);
                VerifyGuide(selectedPrestige==0 && menu,"keep difficulty");
                yield return Click(mouse,250,450);
                yield return Click(mouse,304,260);
                yield return Click(mouse,250,630);
                VerifyGuide(run.Prestige==1 && run.Path.Generated,"start prestige");
                ClearLongPath();
                VerifyGuide(profile.maxPrestige==2 && F.Boss.Max==c.power.secondBoss*run.Mode.health/100,"unlock II");
                Debug.Log("GARDEN PRESTIGE PASS");
                Application.Quit();
                yield break;
            }
            if (Environment.GetCommandLineArgs().Contains("-event-only"))
            {
                yield return Click(mouse,256,626);
                yield return ReadLesson(mouse,keys,folder,Lesson.Map);
                ReachFirstEvent();
                yield return null;
                yield return ReadLesson(mouse,keys,folder,Lesson.Event);
                var meeting=run.Meeting;
                yield return Click(mouse,1000,790);
                VerifyGuide(eventDeal==meeting.Choices.Last() && !meeting.Resolved,"decline preview");
                yield return Click(mouse,840,810);
                VerifyGuide(eventDeal==null && !meeting.Resolved,"cancel decline");
                yield return Click(mouse,1000,790);
                yield return Click(mouse,1200,810);
                VerifyGuide(meeting.Resolved && meeting.Selected.Index==-1,"leave event");
                yield return Click(mouse,1000,770);
                VerifyGuide(run.Phase==Phase.Map && run.Path.Current.Meeting==meeting,"event complete");
                Debug.Log("GARDEN EVENT PASS");
                Application.Quit();
                yield break;
            }
            if (Environment.GetCommandLineArgs().Contains("-road-only"))
            {
                yield return Click(mouse,256,626);
                yield return ReadLesson(mouse,keys,folder,Lesson.Map);
                VerifyGuide(run.Path.Generated && run.Phase==Phase.Map,"long route");
                yield return Drag(mouse,new Vector2(700,231),new Vector2(700,636));
                VerifyGuide(scrollY>0 && mapFocus==null,"pan");
                float offset=scrollY;
                yield return Click(mouse,157,349);
                yield return ReadLesson(mouse,keys,folder,Lesson.Gear);
                yield return Click(mouse,1251,39);
                VerifyGuide(!inventory && scrollY==offset,"return to map");
                yield return Click(mouse,159,591);
                VerifyGuide(scrollY==0 && run.Depth==0,"home");
                yield return Click(mouse,720,764);
                VerifyGuide(mapFocus==run.Path.Rows[0][0] && run.Phase==Phase.Map,"inspect");
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"road.png"));
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Click(mouse,1232,780);
                VerifyGuide(inventory && run.Phase==Phase.Prepare,"enter");
                Debug.Log("GARDEN ROAD PASS");
                Application.Quit();
                yield break;
            }
            if (Environment.GetCommandLineArgs().Contains("-profile-only"))
            {
                yield return ProfileSmoke(mouse,keys,folder);
                Debug.Log("GARDEN PROFILE PASS");
                Application.Quit();
                yield break;
            }
            yield return Click(mouse, 250, 565);
            yield return ReadLesson(mouse,keys,folder,Lesson.Map);
            if (menu) { Debug.LogError("GARDEN: title click"); Application.Quit(1); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "map.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            var first = Node(0, 0);
            yield return Click(mouse, first.x, first.y);
            yield return Click(mouse,1232,780);
            yield return ReadLesson(mouse,keys,folder,Lesson.Gear);
            if (!inventory) { Debug.LogError("GARDEN: bag click"); Application.Quit(1); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "bag.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            run.Remove(editing,editing.Gear.Single());
            yield return Drag(mouse, new Vector2(920,650), new Vector2(114,289));
            if(editing.Gear.Count!=1 || editing.Gear.First().X!=0 || editing.Gear.First().Y!=0)
            { Debug.LogError("GARDEN: drag"); Application.Quit(1); yield break; }
            yield return Click(mouse, 720, 650);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "equipped.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Click(mouse,555,771);
            yield return ReadLesson(mouse,keys,folder,Lesson.Spell);
            VerifyGuide(editing.Spell && held==null && editing.Gear.Count==1,"spell");
            var scroll=editing.Gear.Single();
            run.Remove(editing,scroll);
            int scrollX=714+103*run.Bag.IndexOf(scroll);
            var pressScroll=Offset+Scale*new Vector2(scrollX,650);
            var scrollState=new MouseState{position=new Vector2(pressScroll.x,Screen.height-pressScroll.y)};
            InputSystem.QueueStateEvent(mouse,scrollState.WithButton(MouseButton.Left));
            yield return new WaitForSecondsRealtime(0.12f);
            yield return PressKey(keys,Key.R);
            VerifyGuide(held==scroll && orientation==1,"rotate spell");
            yield return PressKey(keys,Key.Escape);
            InputSystem.QueueStateEvent(mouse,scrollState.WithButton(MouseButton.Left,false));
            yield return new WaitForSecondsRealtime(0.14f);
            VerifyGuide(held==null && run.Bag.Contains(scroll),"spell cancel");
            yield return Click(mouse,97,771);
            yield return Click(mouse, 1240, 55);
            yield return ReadLesson(mouse,keys,folder,Lesson.Battle);
            if (!editing.Gear.Any() || !Ready) { Debug.LogError("GARDEN: setup"); Application.Quit(1); yield break; }
            // Сценарию переноса нужен именно экипированный мечник.
            if (!F.Player.Hand.Contains(editing))
            {
                var other=F.Player.Hand.First(k=>!k.Spell);
                F.Player.Draw[F.Player.Draw.IndexOf(editing)]=other;
                F.Player.Hand[F.Player.Hand.IndexOf(other)]=editing;
            }
            int index = F.Player.Hand.FindIndex(k => k == editing);
            float w = Mathf.Min(200, 1024f / F.Player.Hand.Count);
            yield return Click(mouse, 720 + (index + 0.5f - F.Player.Hand.Count / 2f) * w, 735);
            yield return PressKey(keys,Key.F1);
            yield return Click(mouse,520,241);
            yield return Click(mouse,490,693);
            VerifyGuide(help && lesson==Lesson.Map && Book.page==2,"replay");
            yield return PressKey(keys,Key.Escape);
            yield return PressKey(keys,Key.Escape);
            VerifyGuide(!Reading && selected==editing && F.Round==1,"resume fight");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "battle.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            var cell = Center(false, 0, 0);
            yield return Click(mouse, cell.x, cell.y);
            yield return new WaitWhile(() => F.Busy);
            if (F.Round == 1)
            {
                var patient = F.Field.First(false, 0);
                var spellIndex=F.Player.Hand.FindIndex(k=>k.Spell);
                yield return Click(mouse,720+(spellIndex+0.5f-F.Player.Hand.Count/2f)*Mathf.Min(200,1024f/F.Player.Hand.Count),735);
                if (selected==null || selected.Healing)
                { Debug.LogError("GARDEN: fire"); Application.Quit(1); yield break; }
                if (!Lit(false,0,0) || selected.Healing)
                { Debug.LogError("GARDEN: crystal"); Application.Quit(1); yield break; }
                int hp=patient.Hp, damage=F.Power(selected);
                yield return Click(mouse,cell.x,cell.y);
                if (patient.Hp != hp-damage || !F.CastSpell)
                { Debug.LogError("GARDEN: fire amount"); Application.Quit(1); yield break; }
                yield return new WaitWhile(()=>F.Busy && current?.Source?.Role!="melee");
                if(F.Busy)
                {
                    yield return new WaitForSecondsRealtime(duration*0.56f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"impact.png"));
                }
                yield return CaptureSignal(folder, BattleSignal.Rally, "rally");
                yield return new WaitWhile(() => F.Busy);
            }
            if (F.Round != 2) { Debug.LogError("GARDEN: turn"); Application.Quit(1); yield break; }
            yield return Click(mouse, 714, 110);

            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "turn.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            // Завершаем встречу принудительно для проверки перехода в магазин.
            F.Boss.Hp=0;
            run.Finish();
            int dustBefore=run.Dust;
            yield return Click(mouse,274,712);
            yield return ReadLesson(mouse,keys,folder,Lesson.Shop);
            VerifyGuide(run.Dust==dustBefore && run.GearOffer.All(i=>i!=null),"shop unchanged");
            yield return new WaitForSecondsRealtime(0.4f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"shop.png"));
            yield return new WaitForSecondsRealtime(0.35f);
            // Для проверки обеих полок пополняем пыль распылением оставшихся стартовых вещей.
            foreach(var spare in run.Bag.ToArray()) run.Salvage(spare);
            for(int i=0;i<2;i++)
            {
                var offers=i==0?run.GearOffer.Take(c.shop.top).ToList():run.GearOffer.Skip(c.shop.top).ToList();
                int n=offers.FindIndex(o=>o!=null && o.Price<=run.Dust);
                if(n<0) { Debug.LogError("GARDEN: test funds"); Application.Quit(1); yield break; }
                int balance=run.Dust-offers[n].Price;
                yield return Click(mouse,803+(n+0.5f)*566/offers.Count,i==0?272:452);
                if(run.Dust!=balance || run.GearOffer[i*c.shop.top+n]!=null) { Debug.LogError("GARDEN: purchase"); Application.Quit(1); yield break; }
            }
            yield return Click(mouse,1290,45);
            if(run.Phase!=Phase.Map || notice!=null){ Debug.LogError("GARDEN: map"); Application.Quit(1); yield break; }
            var second=Node(1,0);
            yield return Click(mouse,second.x,second.y);
            yield return Click(mouse,1232,780);
            VerifyGuide(inventory && run.Phase==Phase.Prepare,"second preparation");
            yield return Click(mouse,1290,45);
            VerifyGuide(Ready && run.Depth==1 && !Reading,"second fight");
            F.Boss.Hp=0;
            run.Finish();
            yield return Click(mouse,274,712);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Click(mouse,1290,45);
            editing=run.Cards.First(a=>a.Role=="ranged");
            foreach(var item in editing.Gear.ToArray()) run.Remove(editing,item);
            var demo=new Loot(c,new System.Random(5));
            foreach(var spec in c.bastion.items)
            {
                var part=demo.Named(spec.id);
                run.Bag.Add(part);
                run.Place(editing,part,spec.x,spec.y);
            }
            var ring=editing.Gear.First(a=>a.Spec.id=="R09");
            VerifyGuide(editing.Linked(ring) && LostEdges().Contains(ring.Name),"old edge");
            var camp=Node(2,0);
            yield return Click(mouse,camp.x,camp.y);
            yield return Click(mouse,1232,780);
            yield return ReadLesson(mouse,keys,folder,Lesson.Camp);
            yield return Click(mouse,1040,663);
            VerifyGuide(editing.Side==c.inventory.upgraded && run.Phase==Phase.Map &&
                !editing.Linked(ring) && editing.Active(ring)==1,"camp");
            // Отдельный обычный бой с магом. Гарантируем наличие накопителя в тестовой руке.
            for (int seed = 0; seed < 100; seed++)
            {
                run = new Expedition(c, false, new System.Random(seed));
                run.Choose("normal");
                if (F.Opponent.id == "madMage") break;
            }
            Begin();
            F.FoeDeck.Draw.Clear();
            F.FoeDeck.Hand.Add(c.enemyCards.First(a => a.id == "mage"));
            Act(false, 0, 0);
            yield return CaptureSignal(folder, BattleSignal.Channel, "channel");
            yield return new WaitWhile(() => F.Busy);
            if (F.EnemyMagic == 0) { Debug.LogError("GARDEN: mage"); Application.Quit(1); yield break; }
            menu=true;
            yield return Click(mouse,250,450);
            yield return Click(mouse,240,790);
            if(!practice || !inventory || editing.Gear.Count!=3 || !editing.Gear.All(editing.Linked))
            { Debug.LogError("GARDEN: practice load"); Application.Quit(1); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"bastion.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            var cloak=editing.Gear.First(a=>a.Spec.id=="R07");
            var bow=editing.Gear.First(a=>a.Spec.id=="R01");
            yield return Click(mouse,214,190);
            yield return ReadLesson(mouse,keys,folder,Lesson.Rare);
            VerifyGuide(held==null && editing.Gear.All(editing.Linked) && progress.Values.All(g=>g.done),"rare before drag");
            var keyboard=keys;
            var origin=Offset+Scale*new Vector2(214,190);
            var press=new MouseState{ position=new Vector2(origin.x,Screen.height-origin.y) };
            InputSystem.QueueStateEvent(mouse,press.WithButton(MouseButton.Left));
            yield return new WaitForSecondsRealtime(0.15f);
            for(int t=1;t<=5;t++)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));
                yield return new WaitForSecondsRealtime(0.1f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSecondsRealtime(0.1f);
                if(proposal==null || proposal.Rotation!=t%4 || cloak.Rotation!=0 ||
                    t==4 && (preview==null || !preview.Linked(bow)))
                { Debug.LogError("GARDEN: rotate "+t); Application.Quit(1); yield break; }
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
            yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            InputSystem.QueueStateEvent(mouse,press.WithButton(MouseButton.Left,false));
            yield return new WaitForSecondsRealtime(0.1f);
            if(held!=null || cloak.Rotation!=0 || !editing.Linked(cloak))
            { Debug.LogError("GARDEN: cancel"); Application.Quit(1); yield break; }
            for(int trial=0;trial<2;trial++)
            {
                if(trial==1)
                {
                    yield return Drag(mouse,new Vector2(214,190),new Vector2(280,190));
                    if(editing.Active(bow)!=3 || editing.Active(cloak)!=3)
                    { Debug.LogError("GARDEN: break links"); Application.Quit(1); yield break; }
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"shift.png"));
                    yield return new WaitForSecondsRealtime(0.25f);
                }
                yield return Click(mouse,1210,40);
                yield return new WaitWhile(()=>F.Busy);
                int lane=c.bastion.trialRow;
                if(inventory || F.Field.First(true,lane).Poison!=3-trial || F.Field.First(false,lane).Shield!=1-trial)
                { Debug.LogError("GARDEN: practice shot"); Application.Quit(1); yield break; }
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"volley"+trial+".png"));
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Click(mouse,720,815);
            }
            yield return Click(mouse,970,38);
            // Без поворота плащ занимает три столбца. Захватываем левую клетку и тянем в последний столбец.
            yield return Drag(mouse,new Vector2(214,190),new Vector2(480,190));
            if(!editing.Gear.All(editing.Linked))
            { Debug.LogError("GARDEN: invalid drop"); Application.Quit(1); yield break; }
            yield return Click(mouse,1020,580);
            yield return Drag(mouse,new Vector2(214,190),new Vector2(410,256));
            if(editing.Gear.First(a=>a.Spec.id=="R07").Rotation!=1)
            { Debug.LogError("GARDEN: rotate button"); Application.Quit(1); yield break; }
            menu=true;
            yield return ProfileSmoke(mouse,keyboard,folder);
            yield return Click(mouse,155,84);
            yield return Click(mouse,260,535);
            if (menu || !run.School.healing || !run.Short)
            { Debug.LogError("GARDEN: school"); Application.Quit(1); yield break; }
            var original=editing.Core;
            yield return Click(mouse,420,121);
            if (editing.Core!=null || editing.Assembled || !run.Reserve.Contains(original))
            { Debug.LogError("GARDEN: doll"); Application.Quit(1); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"doll.png"));
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Click(mouse,253,763);
            yield return Click(mouse,765,583);
            if(editing.Core!=original || run.Reserve.Count!=1)
            { Debug.LogError("GARDEN: move core"); Application.Quit(1); yield break; }
            yield return Click(mouse,420,121);
            foreach(var part in run.Cards[2].Gear.ToArray()) run.Remove(run.Cards[2],part);
            foreach(var extra in run.Cards.Skip(4)) run.MoveCore(extra,null);
            for(int i=2;i<4;i++)
            {
                yield return Click(mouse,84+155*i,763);
                yield return Click(mouse,420,121);
            }
            yield return Click(mouse,1250,43);
            if(!warnEmpty || run.Phase!=Phase.Prepare)
            { Debug.LogError("GARDEN: warning"); Application.Quit(1); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"empty.png"));
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Click(mouse,490,535);
            if (!inventory || warnEmpty)
            { Debug.LogError("GARDEN: edit again"); Application.Quit(1); yield break; }
            yield return Click(mouse,1240,43);
            yield return Click(mouse,900,535);
            if(!Ready || F.Player.Hand.Any(F.Playable))
            { Debug.LogError("GARDEN: empty battle"); Application.Quit(1); yield break; }

            NewGame(true);
            yield return Click(mouse,710,650);
            yield return Click(mouse,420,121);
            // Стартовый доспех может давать атаку. Гарантируем здоровье для проверки стенки.
            if(!editing.Assembled)
            {
                var armor=new Loot(c,new System.Random(5)).Named("R07");
                run.Bag.Add(armor);
                run.Equip(editing,armor);
            }
            yield return Click(mouse,1250,43);
            var defender=editing.Create(c);
            F.Deploy(defender,0,0);
            defender.Hp--;
            int healIndex=F.Player.Hand.FindIndex(k=>k.Spell);
            yield return Click(mouse,720+(healIndex+0.5f-F.Player.Hand.Count/2f)*w,735);
            if (selected==null || !selected.Healing || !Lit(false,0,0) || defender.Role!="wall")
            { Debug.LogError("GARDEN: druid target"); Application.Quit(1); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"heal.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            var injured=Center(false,0,0);
            yield return Click(mouse,injured.x,injured.y);
            if (defender.Hp!=defender.Max || !F.CastSpell || defender.Attack!=0)
            { Debug.LogError("GARDEN: heal wall"); Application.Quit(1); yield break; }
            input.testMouse=null;
            input.testKeyboard=null;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            Debug.Log("GARDEN SMOKE PASS");
            Application.Quit();
        }
    }
}
