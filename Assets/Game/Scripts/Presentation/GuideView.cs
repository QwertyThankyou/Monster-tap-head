using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        const string GuideKey = "Garden.Guide.";
        readonly Dictionary<Lesson,GuideProgress> progress = new Dictionary<Lesson,GuideProgress>();
        static readonly Lesson[] Lessons = (Lesson[])Enum.GetValues(typeof(Lesson));
        static readonly string[] Titles = { "Как пройти сад", "Снаряжение бойца", "Как собрать заклинание",
            "Первый бой", "Лавка садовника", "Связи редких вещей", "Привал", "Итоги и открытия", "Игра за Друида", "Сундук", "Событие", "Престиж" };
        static readonly Rect BackRect = new Rect(151,663,184,64), NextRect = new Rect(632,663,194,64),
            DoneRect = new Rect(943,652,340,76);
        bool help, isolatedGuide, autoLessons;
        Vector2 closingTap;
        float ignoreDoubleTapUntil;
        Lesson? lesson, cue;
        int rareGrade;
        bool Reading => help || lesson.HasValue;
        GuideProgress Book => progress[lesson.Value];
        SchoolSpec GuideSchool => menu ? c.schools[schoolIndex] : run.School;
        bool GearScreen => !menu && (inventory || Market);
        bool HasSword => !menu && run.Cards.Any(a=>a.Gear.Any(i=>i.Base?.id=="sword"));

        void LoadGuide()
        {
            isolatedGuide = Environment.GetCommandLineArgs().Contains("-garden-smoke");
            rareGrade = Array.FindIndex(c.rarities,r=>r.id==c.bastion.grade);
            foreach (var key in Lessons)
            {
                GuideProgress saved = null;
                if (!isolatedGuide && PlayerPrefs.HasKey(GuideKey+key))
                {
                    try { saved = JsonUtility.FromJson<GuideProgress>(PlayerPrefs.GetString(GuideKey+key)); }
                    catch (ArgumentException) { Debug.LogWarning("Не удалось прочитать раздел "+key); }
                }
                progress[key] = GuideProgress.Restore(key,key==Lesson.Battle || key==Lesson.Map?2:1,saved);
            }
        }

        void SaveReading()
        {
            if (isolatedGuide) return;
            PlayerPrefs.SetString(GuideKey+Book.id,JsonUtility.ToJson(Book));
            PlayerPrefs.Save();
        }

        void OpenHelp()
        {
            input.ForgetGesture();
            help = true;
        }

        bool OpenLesson(Lesson key)
        {
            if (Reading || progress[key].done || !autoLessons && (menu || !run.Tutorial)) return false;
            input.ForgetGesture();
            lesson = key;
            SaveReading();
            return true;
        }

        Lesson? ContextLesson()
        {
            if (menu && !shelf && profile.maxPrestige>0) return Lesson.Prestige;
            if (menu || quit || warnEmpty || pile!=null || salvage!=null || practice || sample || held!=null) return null;
            if (run.MagicPending) return null;
            if (run.School.healing && !progress[Lesson.Druid].done) return Lesson.Druid;
            if (GearScreen)
            {
                if (Market && !progress[Lesson.Shop].done) return Lesson.Shop;
                if (editing.Spell) return Lesson.Spell;
                if (run.Depth==0 && !Market) return Lesson.Gear;
                return null;
            }
            switch (run.Phase)
            {
                case Phase.Chest: return Lesson.Chest;
                case Phase.Event: return Lesson.Event;
                case Phase.Victory: case Phase.Defeat: return Lesson.Results;
                case Phase.Map: return Lesson.Map;
                case Phase.Prepare: return Lesson.Gear;
                case Phase.Battle: return Ready ? Lesson.Battle : (Lesson?)null;
                case Phase.Camp: return Lesson.Camp;
                default: return null;
            }
        }

        void CheckGuide()
        {
            if (Reading) return;
            var key = ContextLesson();
            if (key.HasValue) OpenLesson(key.Value);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) input.ForgetGesture();
        }

        Rect IndexRow(int i) => new Rect(255,205+45*i,930,40);
        Rect Dot(int i) => new Rect(370+50*i,673,44,44);
        bool Tapped(Rect rect) => input.Tap && rect.Contains(input.Position) && rect.Contains(input.Down);

        bool GuideInput()
        {
            CheckGuide();
            if (!Reading)
            {
                if (input.Pressed && Time.unscaledTime<ignoreDoubleTapUntil && (input.Position-closingTap).magnitude<32)
                {
                    input.ForgetGesture();
                    return true;
                }
                if (!input.Help || held!=null || current!=null || (!menu && run.Phase==Phase.Battle && F.Busy))
                    return false;
                OpenHelp();
            }
            else if (!lesson.HasValue)
            {
                if (input.Cancel || input.Help || Tapped(new Rect(960,750,225,60))) help = false;
                else foreach (var key in Lessons)
                    if (Tapped(IndexRow((int)key)))
                    {
                        lesson = key;
                        Book.Visit(0);
                        break;
                    }
            }
            else
            {
                var book = Book;
                int count = GuideProgress.Count(lesson.Value);
                if (!help && input.Cancel)
                {
                    while(!book.CanFinish && book.Visit(book.page+1)) {}
                    book.Finish();
                    SaveReading();
                    lesson=null;
                }
                else if (help && (input.Cancel || input.Help || Tapped(DoneRect) || input.Accept))
                    lesson = null;
                else if (!help && (input.Accept || Tapped(DoneRect)) && book.Finish())
                {
                    SaveReading();
                    cue = lesson;
                    lesson = null;
                }
                else
                {
                    int target = book.page;
                    if (input.PageStep!=0) target += input.PageStep;
                    else if (Tapped(BackRect)) target--;
                    else if (Tapped(NextRect)) target++;
                    else for (int i=0;i<count;i++)
                        if (Tapped(Dot(i)) && (help || i<=book.lastSeen)) target = i;
                    if (target!=book.page && book.Visit(target) && !help) SaveReading();
                }
            }
            if (!Reading && input.Tap)
            {
                closingTap=input.Position;
                ignoreDoubleTapUntil=Time.unscaledTime+0.32f;
            }
            input.Consume();
            return true;
        }

        void GuideButton(Rect rect,string label,bool active,bool blue=false)
        {
            bool hot = active && rect.Contains(input.Position);
            var bg = !active ? Hex("243238") : blue ? Hex(hot?"257FD5":"125DB4") : hot?Hex("305753"):Panel;
            Box(rect.x,rect.y,rect.width,rect.height,bg,!active?Edge:blue?Grades[2]:hot?Gold:Mint,2,12);
            Text(rect.x+8,rect.y,rect.width-16,rect.height,label,24,active?Color.white:Hex("99AAAB"),true);
        }

        void DrawGuide()
        {
            Fill(-W,-H,3*W,3*H,Fade(Ink,0.78f));
            Box(95,65,1250,770,Ink,Gold,2,24);
            if (!lesson.HasValue)
            {
                Text(255,93,930,64,"Справка",41,Paper,true,true);
                Text(255,154,930,43,"Выбери тему. Esc вернёт тебя назад.",22,Dim,false,true);
                foreach (var key in Lessons)
                {
                    var row = IndexRow((int)key);
                    GuideButton(row,Titles[(int)key],true);
                }
                GuideButton(new Rect(960,750,225,60),"Вернуться",true);
                return;
            }

            var topic = lesson.Value;
            int page = Book.page, total = GuideProgress.Count(topic);
            Text(151,104,780,65,Titles[(int)topic],40,Paper,true,true);
            Text(948,113,332,45,help?"СПРАВКА":"ПЕРВОЕ ЧТЕНИЕ",19,Gold,true);
            Fill(151,186,1132,2,Edge);
            Box(151,224,580,382,Panel,Edge,2,15);
            GuidePicture(topic,page);
            var copy = GuideCopy(topic,page);
            Text(782,239,490,48,"ШАГ   "+(page+1)+"   /   "+total,20,Mint,true,true);
            Text(782,293,490,132,copy.action,33,Paper,true,true);
            Text(782,435,490,134,copy.result,24,Dim,false,true);
            GuideButton(BackRect,"‹  Назад",page>0);
            GuideButton(NextRect,"Далее  ›",page+1<total);
            for (int i=0;i<total;i++)
            {
                var dot = Dot(i);
                float r = page==i ? 12 : 7;
                Fill(dot.center.x-r,dot.center.y-r,r*2,r*2,page==i?Gold:i<=Book.lastSeen?Mint:Edge,r);
            }
            Text(528,663,95,64,(page+1)+" / "+total,23,Paper,true);
            bool ready = help || Book.CanFinish;
            GuideButton(DoneRect,help?"К разделам":"Понятно",ready,ready);
            if (ready && !help)
            {
                Line(new Vector2(986,690),new Vector2(995,699),Color.white,4);
                Line(new Vector2(995,699),new Vector2(1013,679),Color.white,4);
            }
            Text(151,753,675,40,"Стрелки клавиатуры или свайп для перелистывания",19,Dim,false,true);
            Text(915,750,395,46,!ready?"Esc   ·   Пропустить":help?"Esc   ·   К разделам":"Enter   ·   Продолжить",20,ready?Mint:Gold);
        }

        (string action,string result) GuideCopy(Lesson key,int page)
        {
            bool heal = GuideSchool.healing;
            switch (key)
            {
                case Lesson.Map:
                    if (page==0) return ("Пройди два этажа.","Прокрути карту колёсиком или потяни фон. Победи Смотрителя, затем Банату Аэля на втором этаже.");
                    if (page==1) return ("Сравни дороги на развилке.","Посмотри, где дороги соединяются. До соединения перейти на другую ветвь нельзя.");
                    return ("Вернись кнопкой «К отряду».","Выбери подсвеченную комнату и нажми «Войти». Просмотр карты и колоды не выбирает путь.");
                case Lesson.Gear:
                    if (page==0) return ("Выбери бойца внизу слева.","Внизу слева выбери бойца. У каждого своя сетка. Сравни две карты, переключаясь между ними.");
                    if (page==1) return (HasSword ? "Меч уже надет. Проверь атаку." : "Перетащи меч из рюкзака в сетку.",
                        "Справа от сетки видна атака. Сними меч и сравни атаку. Оружие другой карты останется на месте.");
                    return (heal?"Дай живице оружие для атаки.":"Оставь сердце в гнезде над сеткой.",
                        "Основа оживляет бойца. Без неё кукла с запасом здоровья станет стенкой и не сможет атаковать.");
                case Lesson.Spell:
                    if (page==0) return ("Проверь душу над сеткой.",(heal?"Душа исцеления лечит раненого союзника.":"Душа огня наносит урон.")+" Без души заклинание нельзя сыграть.");
                    if (page==1) return ("Положи свиток в сетку.",heal?"«Капля» усиливает лечение. Сравни силу заклинания до и после.":"«Уголь» усиливает урон. Сравни силу заклинания до и после.");
                    return ("Поставь кристалл в отдельное гнездо.","Кристалл меняет выбор целей. При замене кристалла свиток остаётся в сетке.");
                case Lesson.Battle:
                    if (page==0) return ("Победи генерала справа.","Твой генерал слева. Защити его, пока бойцы пробиваются к противнику.");
                    if (page==1) return ("Выбери бойца и подсвеченную клетку.","Если на линии нет врагов, атакующий боец ударит генерала. От центра поля меч занимает ряды 1 и 2, лук и посох — 2 и 3.");
                    return ("Сыграй существо и заклинание в любом порядке.",$"Нажми «Завершить ход» для атаки. Остальные карты сохраняются. Добор до {c.hand.drawPerTurn} за ход, максимум в руке — {c.hand.limit}.");
                case Lesson.Shop:
                    if (page==0) return ("Снаряди бойцов.","Магический предмет за победу уже в рюкзаке. На обеих полках продаётся только снаряжение существ.");
                    if (page==1) return ("Наведи курсор на товар.","Первое обновление бесплатно. Замок сохраняет товар до следующего боя или обновления.");
                    return ("Найди покупку в рюкзаке.","Предмет можно надеть или распылить значком в углу. Чтобы сохранить пыль, нажми «Дальше» без покупки.");
                case Lesson.Rare:
                    if (page==0) return ("Возьми вещь и нажми R.","Предмет повернётся. На сенсорном экране сначала нажми «Повернуть R», затем потяни вещь.");
                    if (page==1) return ("Прижми лук к левой стенке.","Отмеченный край включает эффекты II и III. У разных вещей нужная стенка может отличаться.");
                    return ("Приложи доспех к луку стороной.","У левой стенки общая сторона даёт связь IV. Первый выстрел даст щит союзнику впереди. Угол не считается. Сосед нужен только при указанной связи.");
                case Lesson.Chest:
                    if (page==0) return ("Выбери один из трёх предметов.","Сравни свойства и примерь вещи на картах. Примерка ничего не меняет и не тратит попытку.");
                    return ("Выбери вещь и запусти мяч.","Чем больше зелёная зона, тем легче забрать вещь. Дождись остановки мяча. За красную зону получишь "+c.chest.compensation+" пыли. Попытка одна.");
                case Lesson.Event:
                    if (page==0) return ("Сравни цену, успех и провал.","Процент показывает шанс на успех. В примере за попытку ты отдаёшь здоровье генерала, а ожерелье получишь только при успехе.");
                    return ("Потеряешь указанную цену даже при неудаче.","Если сделка не подходит, можно уйти. Ничего не потеряешь, но и награды не получишь.");
                case Lesson.Prestige:
                    if (page==0) return ("Новая сложность усиливает врагов.","Престиж открывается для обеих школ. Победи на высшей доступной сложности длинного пути, чтобы открыть следующую.");
                    return ("Сравни опыт и выбери режим до старта.","Выбор действует до конца забега. Опыт за пройденные бои сохранится даже при поражении. Пыль и шанс редких вещей не меняются.");
                case Lesson.Results:
                    if (page==0) return ("Опыт за победы сохранён.","Даже при поражении ты получаешь опыт за пройденные бои. На шкале видно, сколько осталось до открытия.");
                    return ("Ищи открытия в наградах и лавке.","Они доступны со следующего забега. Основы карт снова начнут с первого уровня.");
                case Lesson.Druid:
                    if (page==0) return ("Дай бойцу оружие.","Живица даёт здоровье. Меч или лук добавит атаку, а посох лечит бойца впереди и на ход усиливает его атаку и здоровье.");
                    return ("Выбери раненого союзника.","Душа исцеления восстанавливает здоровье. Пока все целы, можно применить щит или усилить атаку.");
                default:
                    if (page==0) return ("Выбери отдых или улучшение.","Отдых лечит генерала. Для улучшения выбери стрелками одну карту. Расширится только её сетка.");
                    return ("Проверь правый и нижний края.","Вещи останутся на месте, а эти стенки сдвинутся. Верни предметы к нужному краю, чтобы восстановить эффекты.");
            }
        }

        void DrawCue()
        {
            if (!cue.HasValue) return;
            if (menu || quit || warnEmpty || pile!=null || salvage!=null || held!=null) { cue=null; return; }
            switch (cue.Value)
            {
                case Lesson.Map:
                    if (!inventory && run.Phase==Phase.Map)
                    {
                        if (mapFocus==null) Cue(530,840,380,"Выбери подсвеченную комнату");
                        return;
                    }
                    break;
                case Lesson.Gear:
                    if (inventory && !editing.Spell && !HasSword) { Cue(295,22,342,"Перетащи меч в сетку бойца"); return; }
                    break;
                case Lesson.Spell:
                    if (GearScreen && editing.Spell && editing.Gear.Count==0 && editing.Crystal==null)
                    { Cue(300,23,340,editing.Core==null?"Установи душу":"Положи свиток в сетку"); return; }
                    break;
                case Lesson.Battle:
                    if (Ready && selected==null && F.Round==1 && !F.Summoned && !F.CastSpell && F.Player.Hand.Any(F.Playable))
                    { Cue(515,520,410,"Выбери карту в руке"); return; }
                    break;
                case Lesson.Shop:
                    if (Market && inspected==null) { Cue(370,23,267,"Наведи курсор на товар"); return; }
                    break;
                case Lesson.Rare:
                    if (GearScreen && !rotateNext) { Cue(395,21,250,"Возьми вещь и нажми R"); return; }
                    break;
                case Lesson.Camp:
                    if (!inventory && run.Phase==Phase.Camp) { Cue(450,762,540,"Выбери отдых или карту для улучшения"); return; }
                    break;
                case Lesson.Event:
                    if (!inventory && run.Phase==Phase.Event)
                    { Cue(470,840,500,"Сравни условия ответов или уйди без потерь"); return; }
                    break;
            }
            cue=null;
        }

        void Cue(float x,float y,float width,string label)
        {
            Box(x,y,width,46,Ink,Mint,2);
            Text(x+6,y,width-12,46,label,19,Mint,true);
        }
    }
}
