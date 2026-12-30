using System;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        int selectedPrestige;

        string ExperiencePreview(PrestigeSpec mode) =>
            "Опыт за бой / элиту / босса:  "+string.Join(" / ",c.encounters.Select(e=>mode.Experience(e)));

        static string EnemyPreview(PrestigeSpec mode)
        {
            string text=mode.health==100 ? "Обычные характеристики врагов" : "Здоровье врагов +"+(mode.health-100)+"%";
            if (mode.damage>100) text+=" · Атаки и прямые заклинания +"+(mode.damage-100)+"%";
            if (mode.firstShield>0) text+="\nПервый боец элиты и босса получает щит.";
            return text;
        }

        void DifficultyPicker()
        {
            Text(80,187,490,38,"Сложность похода",23,Gold,true,true);
            for(int i=0;i<c.prestige.Length;i++)
            {
                int index=i;
                bool locked=i>profile.maxPrestige;
                float x=80+i*161;
                Button(x,237,152,57,c.prestige[i].name,locked?null:()=>selectedPrestige=index,i==selectedPrestige);
                if (locked && Over(x,237,152,57))
                    tip="Победи на длинном пути: "+c.prestige[i-1].name;
            }
            var mode=c.prestige[selectedPrestige];
            Text(80,305,490,93,EnemyPreview(mode),20,Paper,false,true);
            Text(80,400,490,42,ExperiencePreview(mode),21,Mint,true,true);
            string hint=profile.maxPrestige<c.prestige.Length-1 ?
                "Для открытия «"+c.prestige[profile.maxPrestige+1].name+"» пройди сад на сложности «"+c.prestige[profile.maxPrestige].name+"».":
                "Можно менять сложность перед каждым походом.";
            Text(80,450,480,73,hint,18,Dim,false,true);
        }

        void Title()
        {
            if (shelf) { TestShelf(); return; }
            if (!selecting)
            {
                // Тихий левый край иллюстрации оставляем для навигации.
                for (int i=0;i<36;i++) Fill(i*22,0,23,H,Fade(Ink,0.56f*(1-i/36f)));
                for (int i=0;i<26;i++)
                {
                    float t=Time.unscaledTime;
                    float x=648+(i*137)%746+Mathf.Sin(t*0.52f+i)*16;
                    float y=810-Mathf.Repeat(i*57+t*(6+i%9),640);
                    Fill(x,y,4,4,Fade(Gold,0.36f+0.32f*Mathf.Sin(t+i)),2);
                }
                Text(89,133,510,42,"К А Р Т О Ч Н О Е    П Р И К Л Ю Ч Е Н И Е",15,Gold,true,true);
                Text(83,177,605,104,"Терновый сад",74,Paper,true,true);
                Fill(91,297,440,2,Fade(Gold,0.55f));
                Text(91,315,500,67,"Собери отряд и победи двух стражей сада.",22,Paper,false,true);
                Button(90,414,423,75,"Новый поход",()=>selecting=true,true);
                Button(90,505,423,64,"Обучение",()=>NewGame(true),false,"Первый бой с подсказками. Снаряжение уже надето.");
                Button(90,585,423,61,"Мастерская",()=>shelf=true,false,"Попробуй готовые сборки или собери свою.");
                Button(90,680,201,52,"Бестиарий",OpenBestiary);
                Button(302,680,211,52,"Справка   F1",OpenHelp);
                if (!Application.isEditor) Button(90,801,132,46,"Выйти",()=>Application.Quit());
                return;
            }
            Fill(0,0,W,H,Fade(Ink,0.64f));
            Button(80,57,152,52,"‹  Назад",()=>selecting=false);
            Text(260,42,900,86,"Подготовка к походу",40,Paper,true);
            Box(58,157,550,577,Fade(Ink,0.95f),Edge,2,18);
            DifficultyPicker();
            Box(650,157,720,577,Fade(Ink,0.95f),Edge,2,18);
            Text(698,184,610,50,"Выбери персонажа",27,Paper,true,true);
            for (int i=0;i<c.schools.Length;i++)
            {
                int index=i;
                var school=c.schools[i];
                float y=259+213*i;
                bool chosen=i==schoolIndex;
                bool locked=!profile.CanPlay(school);
                int xp=profile.Experience(school);
                Color tone=school.healing ? Mint : Gold;
                Box(690,y,640,188,chosen?Hex("213C40"):Panel,chosen?tone:Edge,chosen?3:1);
                Art(702,y+12,155,164,school.healing?9:0);
                if (locked) Fill(702,y+12,155,164,Fade(Ink,0.56f));
                Text(881,y+18,425,42,school.name+(locked?"   ·   Закрыт":"   ·   Ур. "+c.progression.Level(xp)),25,tone,true,true);
                Text(881,y+65,425,66,locked?"Победи Банату за Хранительницу.":school.healing?"Лечит, усиливает отряд и отражает удары.":"Поджигает, отравляет и замораживает врагов.",20,Paper,false,true);
                if(!locked)
                {
                    Text(881,y+137,415,32,ProgressLabel(xp),17,Dim,false,true);
                    Hit(690,y,640,188,()=>SelectSchool(index));
                }
            }
            Button(80,544,500,43,"Короткий путь   ·   Обычная",()=>NewGame(false,shortRoute:true));
            Button(80,600,500,82,"Войти в сад",()=>NewGame(false),true);
            Button(90,773,365,58,"Тренировка снаряжения",StartPractice);
            Button(958,773,370,58,autoLessons?"Уроки в походе   ·   Вкл":"Уроки в походе   ·   Выкл",()=>autoLessons=!autoLessons);
        }

        int shelfPage;
        void TestShelf()
        {
            Box(142,72,1156,760,Ink,Gold,2,20);
            Button(982,108,264,48,"Сменить школу",()=>schoolIndex=1-schoolIndex);
            Text(193,103,785,65,"Мастерская   ·   "+c.schools[schoolIndex].name,36,Gold,true,true);
            Text(193,170,1030,68,"Выбери сборку для пробного боя. В рюкзаке доступны все предметы школы.",22,Paper,false,true);
            var loot=new Loot(c,new System.Random(0));
            int row=0;
            foreach(var preset in c.presets.Skip(shelfPage*5).Take(5))
            {
                int y=255+row++*92;
                bool hot=Over(192,y,1056,82);
                Box(192,y,1056,82,hot?Hex("25504F"):Panel,hot?Gold:Edge,2);
                Text(214,y,322,82,preset.name,24,Paper,true,true);
                int x=542;
                foreach(var slot in preset.items)
                {
                    var item=loot.Named(slot.id);
                    IconItem(item,x,y+4,74,74);
                    Text(x+74,y,56,82,slot.id,18,Grades[item.Grade],true);
                    x+=136;
                }
                Text(982,y,244,82,preset.doll?"Без основы   ›":"Примерить   ›",21,Gold,true);
                Hit(192,y,1056,82,()=>TryPreset(preset));
            }
            Button(192,738,288,57,"Назад",()=>{shelf=false; if (!profile.CanPlay(c.schools[schoolIndex])) schoolIndex=0;});
            Button(509,738,430,57,"Сочетания предметов",()=>OpenPaths(false),true);
            Button(982,738,266,57,shelfPage==0?"6–10   ›":"‹   1–5",()=>shelfPage=1-shelfPage);
        }

        void Confirm()
        {
            Box(410, 303, 620, 294, Ink, Gold);
            Text(450, 341, 540, 92, "Покинуть забег?\nПрогресс этого забега будет потерян.", 26, Paper, true);
            Button(454, 485, 248, 64, "Продолжить", () => quit = false, true);
            Button(734, 485, 248, 64, "В главное меню", () => { menu = true; quit = false; });
            Button(532,616,376,58,"Справка   F1",OpenHelp);
        }

        void Trait(General general,out string title,out string rule,out string advice,out Color accent)
        {
            switch (general.id)
            {
                case "raven":
                    title = "Боевой клич";
                    rule = "Каждый клич даёт всей стае ещё +" + c.enemyCards.First(a => a.id == "rally").damageBonus + " к атаке.";
                    advice = "Убирай усиленных разведчиков первыми. Бонус остаётся до их гибели.";
                    accent = Gold;
                    break;
                case "madMage":
                    title = "Усиление заклинаний";
                    rule = "Живые маги усиливают генерала каждый ход.";
                    advice = "Убей мага-накопителя, чтобы убрать весь его вклад. Големы невосприимчивы к магии.";
                    accent = Hex("CCAAFF");
                    break;
                case "legionnaire":
                    title = "Двойной строй";
                    rule = "Лучники выходят парами. Слабость действует на одну линию.";
                    advice = "Бей по линии, пока черепаха не прикрыла лучников. Для призыва нужна соседняя клетка.";
                    accent = Hex("FFA575");
                    break;
                case "chad":
                    title = "Стойкость";
                    rule = "Чад укрепляет бойцов одной линии. Бард меняет силу передних бойцов.";
                    advice = "Достань барда точным заклинанием. Он усиливает союзника перед собой и ослабляет твоего бойца.";
                    accent = Hex("96D5FF");
                    break;
                case "vineLady":
                    title = "Хищный сад";
                    rule = "Цветы съедают бойцов. Шипы накапливают яд.";
                    advice = "Подставь цветку слабого бойца. Пока цветок переваривает добычу, он пропускает атаку.";
                    accent = Mint;
                    break;
                case "abraham":
                    title = "Телепортация";
                    rule = "Перед атакой меняет своего зверя на твоего бойца в одной линии.";
                    advice = "Выставляй слабых бойцов напротив зверей. Обмен сохраняет урон и эффекты.";
                    accent = Mint;
                    break;
                case "erik":
                    title = "Сафари";
                    rule = "Лев держит удар, верблюд плюётся издалека, кабан атакует вблизи.";
                    advice = "Кормление навсегда усиливает зверя и даёт щит. Бей верблюда точной магией.";
                    accent = Gold;
                    break;
                case "banatu":
                    title = "Темница";
                    rule = "Клетка выпускает узника. Цепи оглушают одну линию на ход.";
                    advice = "Гибель узника отнимает у Банату "+c.prison.backlash+" здоровья. Распредели бойцов по разным линиям.";
                    accent = Hex("FFB377");
                    break;
                case "gardener":
                    title = "Сбор яда";
                    rule = "Розы отравляют в ответ. Собиратели превращают яд в урон.";
                    advice = "Убирай собирателей до их атаки. Чем больше яда на цели, тем опаснее удар.";
                    accent = Hex("B4E879");
                    break;
                default:
                    title = general.name;
                    rule = advice = general.strategy;
                    accent = Paper;
                    break;
            }
        }

        void GeneralTrait()
        {
            Trait(F.Opponent,out var title,out var rule,out var advice,out var accent);
            if (F.Opponent.id=="madMage") title+="   +"+F.EnemyMagic;
            bool active = current != null && current.Signal != BattleSignal.None;
            Box(220, 6, 718, 64, Color.Lerp(Panel, accent, active ? 0.18f : 0.025f), active ? accent : Edge, active ? 2 : 1);
            Tile(fighters, Sprite(F.Boss), new Rect(231, 7, 61, 61));
            Text(305, 8, 620, 28, title, 21, accent, true, true);
            Text(305, 35, 620, 31, rule, 19, Paper, false, true);
            Hit(220, 6, 718, 64, null, advice);
        }

        void Header()
        {
            Fill(0, 0, W, 76, Fade(Ink, 0.94f));
            Fill(0, 75, W, 1, Edge);
            if (practice)
            {
                Text(48,0,1240,76,"СТРЕЛОК БАСТИОНА     /     Пробный выстрел",25,Gold,true,true);
                Button(1280,14,130,48,"Меню",F.Busy ? null : (Action)(()=>menu=true));
                return;
            }
            int depth = Math.Min(run.Depth + 1, run.Length);
            if (run.Phase == Phase.Battle || run.Phase == Phase.Prepare)
            {
                Text(16, 8, 188, 30, "Комната   " + depth + " / " + run.Length, 20, Paper, true);
                Text(16, 37, 188, 29, "Пыль   " + run.Dust, 19, Gold);
                GeneralTrait();
            }
            else
            {
                Text(38, 0, 258, 76, "ТЕРНОВЫЙ  САД", 25, Gold, true, true);
                Text(300, 0, 235, 76, "Комната   " + depth + " / " + run.Length, 21, Dim);
                Text(557, 0, 210, 76, "Здоровье  " + run.Health + " / " + c.run.health, 20, Mint, true);
                Text(778, 0, 150, 76, "Пыль   " + run.Dust, 20, Gold, true);
            }
            if (run.CanEdit) Button(960, 14, 304, 48, "Колода и инвентарь", ShowBag);
            if (run.Phase == Phase.Battle)
            {
                Button(950,14,146,48,"Журнал боя",()=>OpenPile("Журнал боя"));
                Button(1106,14,158,48,"Бестиарий",F.Busy || current!=null?null:(Action)OpenBestiary);
            }
            Button(1280, 14, 130, 48, "Меню", current != null ? null : (Action)(() => quit = true));
        }

        string[] LostEdges() => editing.Gear.Where(i=>i.AtWall(editing.Side) && !i.AtWall(editing.MaxSide))
            .Select(i=>i.Name).ToArray();

        void Camp()
        {
            Text(40, 120, 1360, 80, "Привал", 50, Paper, true);
            Text(60, 214, 1320, 60, "Отдохни или увеличь вместимость одной карты.", 24, Paper);
            Box(150, 318, 506, 415, Ink, Edge);
            Art(170, 338, 466, 155, 11);
            Text(174, 509, 458, 103, "Восстановить здоровье генерала\n+" + run.RestAmount + " до " + (run.Health + run.RestAmount) + " / " + c.run.health, 25, Mint, true);
            Button(184, 628, 438, 66, "Отдохнуть", run.RestAmount > 0 ? (Action)(() => run.Camp(null)) : null);
            Box(784, 318, 506, 415, Ink, Gold);
            CardArt(editing,804,338,466,155);
            Button(813, 515, 58, 60, "<", () => ChangeUpgrade(-1));
            Button(1203, 515, 58, 60, ">", () => ChangeUpgrade(1));
            Text(880, 499, 316, 95, CardTitle(editing) + "\nСетка   " + editing.Side + "×" + editing.Side + " → " + editing.MaxSide + "×" + editing.MaxSide, 22, Paper, true);
            var lost = LostEdges();
            if (lost.Any()) Text(795,584,482,40,"Потеряют стенку: " + string.Join(", ",lost),17,Red,true);
            Button(818, 628, 438, 66, editing.Side == editing.MaxSide ? "Уже улучшена" : "Улучшить карту", editing.Side == editing.MaxSide ? null : (Action)(() => run.Camp(editing)), true);
        }

        void ChangeUpgrade(int delta)
        {
            cue=null;
            editing = run.Cards[(run.Cards.IndexOf(editing) + delta + run.Cards.Count) % run.Cards.Count];
            deckPage = run.Cards.IndexOf(editing) / DeckRows;

        }


    }
}
