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
            string text=mode.health==100 ? "Базовая мощность карты" : "Здоровье врагов +"+(mode.health-100)+"%";
            if (mode.damage>100) text+=" · Атаки и прямые заклинания +"+(mode.damage-100)+"%";
            if (mode.firstShield>0) text+="\nПервый боец элиты и босса получает щит.";
            return text;
        }

        void DifficultyPicker()
        {
            Text(80,187,490,38,"Сложность длинного пути",23,Gold,true,true);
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
                "Все сложности открыты для обеих школ.";
            Text(80,450,480,73,hint,18,Dim,false,true);
        }

        void Title()
        {
            if (shelf) { TestShelf(); return; }
            Fill(0, 0, 645, H, Fade(Ink, 0.79f));
            Fill(644, 0, 2, H, Fade(Gold, 0.5f));
            Text(80,35,500,35,"П О Д З Е М Е Л Ь Е     /     Г Л А В А    I",17,Gold,true,true);
            Text(76,75,544,87,"Терновый сад",66,Paper,true,true);
            Fill(80,169,470,2,Edge);
            DifficultyPicker();
            Box(715,157,650,573,Fade(Ink,0.94f),Edge,2,18);
            Text(749,182,582,49,"Выбери персонажа",31,Paper,true);
            Text(749,232,582,34,selecting?"Выбери школу для следующего забега":"Уровни персонажей сохраняются между забегами",18,Dim);
            for (int i=0;i<c.schools.Length;i++)
            {
                int index=i;
                var school=c.schools[i];
                float y=286+203*i;
                bool chosen=i==schoolIndex;
                bool locked=!profile.CanPlay(school);
                int xp=profile.Experience(school);
                Color tone=school.healing ? Mint : Gold;
                Box(750,y,580,184,chosen?Hex("213C40"):Panel,chosen?tone:Edge,chosen?3:1);
                CoreArt(school.healing?6:7,757,y+9,163);
                Text(935,y+12,367,43,school.name+(locked?"   ·   Закрыт":"   ·   Ур. "+c.progression.Level(xp)),26,tone,true,true);
                Text(935,y+55,370,66,locked?"Победи последнего босса за Хранительницу, чтобы открыть Друида.":school.healing?"Лечи союзников, защищай щитом и усиливай атаку.":
                    "Усиливай огонь, отравляй врагов и снижай их атаку.",19,Paper,false,true);
                CoreArt(i,931,y+125,44);
                CoreArt(i+2,980,y+125,44);
                Text(1032,y+128,280,40,locked?"Только на тестовой полке":ProgressLabel(xp),18,chosen?tone:Dim,true);
                if (!locked) Hit(750,y,580,184,()=>SelectSchool(index));
            }
            Button(80,544,450,43,"Короткий путь   ·   Обычная",()=>NewGame(false,shortRoute:true));
            Button(80,594,450,72,"Войти в сад  ·  "+c.prestige[selectedPrestige].name,()=>NewGame(false),true);
            Button(80, 684, 450, 62, "Обучение   /   бой с Вороном", () => NewGame(true));
            Button(80, 762, 450, 62, "Стрелок бастиона   /   тренировка", StartPractice);
            Text(80, 835, 450, 50, "Выбор мышью    ·    1–9  карты    ·    Esc  назад", 17, Dim);
            Button(978,815,236,52,"Бестиарий",OpenBestiary);
            Button(724,815,240,52,"Справка   F1",OpenHelp);
            Button(715,745,650,56,"Тестовая полка   ·   Готовые сборки",()=>shelf=true);
            if (!Application.isEditor) Button(1230, 815, 170, 52, "Выйти", () => Application.Quit());
        }

        int shelfPage;
        void TestShelf()
        {
            Box(142,72,1156,760,Ink,Gold,2,20);
            Button(982,108,264,48,"Сменить школу",()=>schoolIndex=1-schoolIndex);
            Text(193,103,785,65,"Тестовая полка   /   "+c.schools[schoolIndex].name,36,Gold,true,true);
            Text(193,170,1030,68,"Выбери комплект. Переставь вещи и нажми «Готово», затем «Начать». Победи Ворона в отдельном бою на полном поле.",22,Paper,false,true);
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
            Button(982,738,266,57,shelfPage==0?"6–10   ›":"‹   1–5",()=>shelfPage=1-shelfPage);
            Text(501,735,466,68,"Два Барьера и "+(c.schools[schoolIndex].healing?"Родник":"Заноза")+
                ".\nКаталог в рюкзаке. Бой без наград.",19,Dim);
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
