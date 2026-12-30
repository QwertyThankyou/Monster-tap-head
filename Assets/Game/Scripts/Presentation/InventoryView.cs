using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        const int DeckRows = 4, BagRows = 14;
        Texture2D items, shelves;
        Item held;
        Vector2 grip;
        bool fromBag, rotateNext, turned;
        float pickedAt;
        int orientation;
        Vector2 anchor;
        Item inspected, proposal, touchingOffer;
        Card preview;
        Card Shown => preview ?? editing;
        bool Market => run.Phase == Phase.Reward && !run.MagicPending;
        int CoreIcon(Foundation core) => (core.Spell ? 2 : 0)+(core.School.healing ? 1 : 0);

        // Значок зависит от самой карты, а не от выделения в руке.
        void CardBadge(Card card,float x,float y,float size)
        {
            bool healing=card.Spell && card.Healing;
            Color tone=card.Spell ? (healing?Mint:Red) : card.Role=="support"?Mint:card.Role=="ranged"?Grades[2]:Gold;
            Box(x,y,size,size,Ink,tone,2,size/2);
            int icon=card.Spell ? (healing?15:14) : card.Role=="support"?3:card.Role=="ranged"?2:1;
            Tile(items,icon,new Rect(x+3,y+3,size-6,size-6));
        }

        void CardArt(Card card,float x,float y,float w,float h)
        {
            if (card.Core!=null && !card.Spell)
            {
                Art(x,y,w,h,card.Role=="support" ? 9 : card.Role=="ranged" ? 8 : 7);
                float badge=Mathf.Min(w,h)*0.41f;
                CardBadge(card,x+w-badge,y+h-badge,badge);
                return;
            }
            if(card.Spell && card.Core!=null)
            {
                Emblem(Sigil(SpellTheme(card)),new Rect(x,y,w,h));
                return;
            }
            float size=Mathf.Min(w,h);
            CoreArt(card.Spell?(run.School.healing?3:2):card.Assembled?5:4,x+(w-size)/2,y+(h-size)/2,size);
        }

        string CoreInfo(Foundation core)
        {
            string stats=core.Spell ? (core.School.healing?"Лечение  ":"Урон  ")+core.Power :
                "Атака  "+core.Damage+"   /   Здоровье  "+core.Health;
            return core.Name+"   ·   Ур. "+core.Level+"\n"+stats+"\nОпыт  "+core.Experience+
                (core.Next==0?"   ·   Высший уровень":" / "+core.Next+"   ·   Осталось боёв "+core.BattlesLeft);
        }

        void CoreSlot()
        {
            var core=editing.Core;
            bool hot=!fitting && held==null && Over(293,98,335,52);
            Box(293,98,335,52,Panel,hot ? Paper : core==null ? Red : Mint,2);
            if (core==null)
            {
                Text(299,99,323,50,editing.Spell?"Нет души  /  взять из рюкзака":"Нет основы  /  взять из рюкзака",17,Red,true);
                if (!hot) return;
                var match=run.Reserve.FirstOrDefault(p=>p.Spell==editing.Spell);
                if(Market || match==null) tip=match==null?"Сними подходящую основу с другой карты.":CoreInfo(match)+"\nНажми, чтобы установить";
                if(input.Pressed && match!=null) pending=()=>run.MoveCore(editing,match);
                return;
            }
            CoreArt(CoreIcon(core),301,100,47);
            Text(352,100,195,48,core.Name,18,Paper,true,true);
            Text(546,100,76,48,"Ур. "+core.Level,18,Mint,true);
            if (!hot) return;
            if (Market) tip=CoreInfo(core)+"\nНажми, чтобы убрать в рюкзак. Снаряжение останется на карте.";
            if(input.Pressed) pending=()=>run.MoveCore(editing,null);
        }

        void ReserveSlots()
        {
            if (run.Reserve.Count==0)
            {
                Text(686,567,180,41,"РЮКЗАК   /   "+run.Bag.Count,18,Gold,true,true);
                return;
            }
            Text(680,565,69,44,"Основы",15,Gold,true,true);
            float step=Mathf.Min(49,220f/run.Reserve.Count);
            for (int i=0;i<run.Reserve.Count;i++)
            {
                var core=run.Reserve[i];
                float x=750+i*step;
                bool valid=core.Spell==editing.Spell;
                Box(x,564,step-3,44,Panel,valid?Mint:Edge);
                CoreArt(CoreIcon(core),x+1,566,Mathf.Min(40,step-4));
                if(held!=null || !Over(x,564,step-3,44)) continue;
                tip=CoreInfo(core)+"\n"+(valid ? editing.Core==null?"Установить":"Поменять с основой на карте" :
                    core.Spell?"Сначала выбери заклинание":"Сначала выбери существо");
                if(valid && input.Pressed) pending=()=>run.MoveCore(editing,core);
            }
        }

        string CardTitle(Card card) => ActionName(card) + "  #" + (run.Cards.IndexOf(card) + 1);
        string Summary(Card card)
        {
            if (!card.Assembled) return card.Blocked;
            if (card.Role=="wall") return "Без основы только защищает. Здоровье  "+card.Health;
            if (card.Spell) return Direct(card)+"   ·   "+Area(card);
            var u = card.Create(c);
            if (u.Role=="support") return "Лечение "+u.SupportPower(c)+"   ·   На ход +"+u.InspirationPower(c)+" к атаке и HP";
            return "Атака  " + u.Damage + "    Здоровье  " + u.Max;
        }

        void Pager(float x, float y, float w, int count, int pageSize, ref int page)
        {
            int last = Mathf.Max(0, (count - 1) / pageSize);
            page = Mathf.Clamp(page, 0, last);
            if (last == 0) return;
            // Переход не меняет коллекции и не требует отложенного действия.
            if (input.Pressed && Over(x, y, 52, 40)) page = Mathf.Max(0, page - 1);
            if (input.Pressed && Over(x + w - 52, y, 52, 40)) page = Mathf.Min(last, page + 1);
            Button(x, y, 52, 40, "<", () => {});
            Button(x + w - 52, y, 52, 40, ">", () => {});
            Text(x + 54, y, w - 108, 40, (page + 1) + " / " + (last + 1), 18, Dim);
        }

        void Tile(Texture2D tex, int icon, Rect rect, bool flip = false)
        {
            float unit = 0.25f;
            float x = (icon % 4) * unit, y = (3 - icon / 4) * unit;
            GUI.DrawTextureWithTexCoords(rect, tex, new Rect(flip ? x + unit : x, y, flip ? -unit : unit, unit));
        }

        void IconItem(Item item, float x, float y, float w, float h)
        {
            if(item.Spell!=null || !string.IsNullOrEmpty(item.Spec?.path))
            {
                float side=Mathf.Min(w,h);
                int icon=Sigil(item.Spell!=null?item.Spell.effects[0].type:item.Spec.perks[0].type);
                Emblem(icon,new Rect(x+(w-side)/2,y+(h-side)/2,side,side));
                return;
            }
            var saved = GUI.matrix;
            GUI.matrix=saved*Matrix4x4.TRS(new Vector3(x+w/2,y+h/2,0),Quaternion.Euler(0,0,item.Rotation*90),Vector3.one);
            float size = Mathf.Min(Mathf.Min(w,h) * (item.Shape.w < item.Shape.h && item.Base != null ? 1.65f : 1f),Mathf.Max(w,h));
            if (Mathf.Abs(w-h)<40) size=Mathf.Min(w,h);
            Tile(items,item.Shape.icon,new Rect(-size/2,-size/2,size,size));
            GUI.matrix = saved;
        }

        void Inventory()
        {
            if (salvage != null)
            {
                Box(386,260,668,368,Ink,Red);
                Text(410,295,620,120,"Распылить предмет?\n" + salvage.Name,26,Paper,true);
                Text(410,423,620,56,"Предмет исчезнет. Пыль  +" + c.dust.salvageYield,22,Red);
                Button(422,516,276,64,"Отмена",()=>salvage=null);
                Button(742,516,276,64,"Распылить",()=>{run.Salvage(salvage);salvage=null;},true);
                return;
            }
            Fill(0,0,W,H,Fade(Ink,0.76f));
            inspected = proposal = null;
            preview = null;
            if (held != null && !held.Crystal)
            {
                if (input.Rotate) TurnItem();
                if (Over(GX,GY,GridSize,GridSize))
                {
                    var p = (input.Position-new Vector2(GX,GY)) * (editing.Side/GridSize) - anchor;
                    proposal = held.At(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),orientation);
                    preview = editing.Preview(held,proposal);
                }
            }
            if (practice)
            {
                Text(34,10,510,69,"Стрелок бастиона",35,Paper,true,true);
                Button(670,17,142,49,"В меню",()=>menu=true);
                Button(825,17,227,49,"Собрать заново",StartPractice);
                bool ready = !editing.Spell && editing.Role=="ranged";
                Button(1065,17,345,49,ready?"Проверить выстрел":"Нужна карта с луком",ready?(Action)Shoot:null,true);
            }
            else InventoryHeader();
            EquipmentGrid();
            if (Market) Shop();
            Backpack();
            var focus = proposal ?? held ?? inspected;
            if (focus == null && practice && tip==null) focus = editing.Gear.FirstOrDefault(i=>i.Spec!=null);
            if (focus != null)
            {
                tip = null;
                Describe(focus,Market && run.GearOffer.Contains(focus));
            }
            else if (!Market) CardPanel();
            if (input.Released) touchingOffer = null;
            if (held == null) return;
            if (input.Released) DropItem();
            else if (proposal == null && (input.Position-grip).magnitude > 6)
                IconItem(held.At(0,0,orientation),input.Position.x-42,input.Position.y-42,84,84);
        }

        void InventoryHeader()
        {
            bool preparing=run.Phase==Phase.Prepare;
            if (preparing && !sample)
            {
                Text(34,8,424,37,F.Opponent.name,25,Paper,true,true);
                Text(34,45,424,27,"Отряд готов. Проверь карты или сразу начни бой.",17,Dim,false,true);
                Button(994,17,175,49,"Меню",()=>quit=true);
            }
            else Text(34,10,427,69,Market ? "Лавка садовника" : sample?"Пробный бой":"Снаряжение",36,Paper,true,true);
            Button(474,17,166,49,"Сочетания",()=>OpenPaths(editing.Spell));
            if (sample) Button(960,17,210,49,"К сборкам",()=>{CancelDrag(); menu=shelf=true;});
            Tile(items,13,new Rect(656,12,60,60));
            Text(723,14,254,56,"Пыль  " + run.Dust + (Market ? "   (+" + run.Earned + " за бой)" : ""),21,Gold,true,true);
            if (Market) Button(974,17,195,49,run.FreeLeft>0?"Обновить бесплатно"+(run.FreeLeft>1?" ×"+run.FreeLeft:""):run.ShopEffect<0?"Закрыто":"Обновить  ·  "+c.shop.refresh,
                run.CanRefresh ? (Action)run.RefreshShop : null);
            if (preparing) Button(1190,17,220,49,"Начать бой",StartFight,true);
            else Button(1190,17,220,49,Market ? (run.Depth+1 == run.Length ? (run.SecondFloor?"Завершить":"На второй этаж") : "Дальше") : "Готово",
                ()=>{CancelDrag(); notice=null; inventory=false; if(Market) run.Continue();},true);
        }

        void CardPanel()
        {
            Box(664,92,746,458,Panel,Edge,2,15);
            CardArt(editing,687,116,226,228);
            Text(938,112,445,55,ActionName(editing),32,Gold,true,true);
            Text(938,174,445,259,CardInfo(editing),20,Paper,false,true);
            if(editing.Core!=null)
                Text(684,350,236,68,"Ур. "+editing.Core.Level+"   ·   Опыт "+editing.Core.Experience,18,Mint,true);
            Fill(687,450,700,1,Edge);
            string hint=editing.Core==null?"Выбери основу из резерва.":editing.Spell?
                "Свитки складываются. Кристалл меняет область всего заклинания.":
                editing.Gear.Any(i=>i.Base?.attack=="ranged") && editing.Gear.Any(i=>i.Base?.attack=="meleeArc")?
                "Лук ограничивает размещение вторым и третьим рядами.":
                "Перетащи вещь в сетку. R поворачивает её, щелчок снимает.";
            Text(690,460,695,78,hint,19,Dim);
        }

        const float GX = 48, GY = 157, GridSize = 462;

        void CancelDrag()
        {
            held = touchingOffer = null;
            rotateNext = false;
        }

        void TurnItem()
        {
            int height = held.At(0,0,orientation).Height;
            anchor = new Vector2(height-anchor.y,anchor.x);
            orientation = (orientation+1)&3;
            turned = true;
        }

        void DropItem()
        {
            var item = held;
            CancelDrag();
            bool click = (input.Position-grip).magnitude < 7;
            if (click && !turned && Time.unscaledTime-pickedAt > 0.45f) return;
            if (!fromBag && (click && !turned || Over(664,562,746,232)))
                run.Remove(editing,item);
            else if (fromBag && (click || item.Crystal && Over(30,92,610,550)))
            {
                var place = turned ? editing.BestPlacement(item.At(0,0,orientation)) : null;
                if (turned ? place==null || !run.Place(editing,item,place.X,place.Y,orientation) : !run.Equip(editing,item))
                    Message("Нужна совместимая карта со свободным местом");
            }
            else if (proposal != null && (preview==null || !run.Place(editing,item,proposal.X,proposal.Y,orientation)))
                Message("Перенос отменён. Проверь свободное место и тип карты.");
        }

        void Handle(Item item,bool bag,float x,float y)
        {
            if (held != null) return;
            inspected = item;
            if (!input.Pressed) return;
            if (!sample && item.Base != null && item.Grade >= rareGrade && OpenLesson(Lesson.Rare)) return;
            held = item;
            grip = input.Position;
            pickedAt = Time.unscaledTime;
            fromBag = bag;
            orientation = item.Rotation;
            turned = false;
            float s = GridSize/editing.Side;
            anchor = bag ? new Vector2(item.Width/2f,item.Height/2f) :
                new Vector2(Mathf.Floor((grip.x-x)/s)+0.5f,Mathf.Floor((grip.y-y)/s)+0.5f);
            if ((rotateNext || input.Rotate) && !item.Crystal) TurnItem();
            rotateNext = false;
        }

        void EquipmentGrid()
        {
            Box(28,92,612,550,Ink,Edge);
            Text(46,99,242,50,CardTitle(editing),23,Paper,true,true);
            CoreSlot();
            float s = GridSize / editing.Side;
            for (int y=0;y<editing.Side;y++)
                for (int x=0;x<editing.Side;x++)
                    Box(GX+x*s,GY+y*s,s-2,s-2,Panel,Edge,1,5);
            foreach (var item in Shown.Gear)
            {
                float x=GX+item.X*s, y=GY+item.Y*s, w=item.Width*s-2, h=item.Height*s-2;
                bool moving = item==proposal;
                Box(x,y,w,h,moving?Fade(Mint,0.22f):Color.Lerp(Ink,Grades[item.Grade],0.24f),moving?Mint:Grades[item.Grade],4);
                var color = GUI.color;
                if (moving) GUI.color=Fade(color,0.72f);
                IconItem(item,x,y,w,h);
                Fill(x+5,y+h-10,w-10,6,Grades[item.Grade],3);
                if (item.Spell!=null && !string.IsNullOrEmpty(item.Wall) && !item.AtWall(Shown.Side))
                    Text(x,y,w,h,"К краю!",19,Red,true);
                GUI.color = color;
                if (!fitting && Over(x,y,w,h)) Handle(item,false,x,y);
            }
            foreach (var piece in Shown.Gear.Where(g=>g.Spec!=null)) DrawConnections(piece,s);
            if (proposal!=null && preview==null)
            {
                for (int j=0;j<proposal.Height;j++)
                    for(int k=0;k<proposal.Width;k++)
                    {
                        int x=proposal.X+k,y=proposal.Y+j;
                        if(x>=0 && y>=0 && x<editing.Side && y<editing.Side)
                            Fill(GX+x*s,GY+y*s,s-2,s-2,Fade(Red,0.52f));
                    }
            }
            CardArt(Shown,527,159,96,96);
            if (editing.Spell)
            {
                Text(517,272,116,64,(Shown.Healing?"Лечение\n":"Урон\n")+Shown.Power(c),21,Gold,true);
                Text(516,363,118,45,"Кристалл",18,Mint);
                Box(527,414,96,96,Panel,Mint);
                if (Shown.Crystal != null)
                {
                    IconItem(Shown.Crystal,530,417,90,90);
                    if(!fitting && Over(527,414,96,96)) Handle(editing.Crystal,false,527,414);
                }
                else Text(528,414,94,96,"+",36,Mint);
            }
            else
            {
                var u=Shown.Create(c);
                Text(518,262,114,112,u.Role=="support"?"Лечение\n"+u.SupportPower(c)+"\nБонус +"+u.InspirationPower(c):"Атака\n"+u.Attack,21,Gold,true);
                Text(518,361,114,100,"Здоровье\n"+u.Max,19,Mint,true);
            }
            Text(518,520,114,90,editing.Side+"×"+editing.Side+"\n"+Shown.Gear.Sum(piece=>piece.Width*piece.Height)+" / "+editing.Slots,18,Dim);
            Text(36,650,260,44,"КАРТЫ  /  "+run.Cards.Count,18,Gold,true,true);
            Pager(350,651,278,run.Cards.Count,DeckRows,ref deckPage);
            int i=0;
            foreach (var card in run.Cards.Skip(deckPage*DeckRows).Take(DeckRows))
            {
                int x=28+i++*155;
                Box(x,703,146,164,Panel,card==editing?Gold:Edge,card==editing?3:1);
                CardArt(card,x+8,712,130,94);
                if (card.Core==null) Text(x+8,711,130,25,card.Assembled?"Защита":"Недоступно",15,card.Assembled?Gold:Red,true);
                Text(x+6,807,134,55,CardTitle(card),18,Paper,true);
                Hit(x,703,146,164,()=>editing=card,Over(x,703,146,164)?CardInfo(card):null);
            }
        }

        static string Rank(int value) => value==4 ? "IV" : value==3 ? "III" : "I";

        void DrawConnections(Item item,float s)
        {
            float x=GX+item.X*s,y=GY+item.Y*s;
            int rank=Shown.Active(item);
            var original = item==proposal ? held : item;
            int before=editing.Gear.Contains(original) ? editing.Active(original) : rank;
            var col=before>rank ? Red : rank==4 ? Mint : rank==3 ? Gold : Dim;
            string label=before==rank ? Rank(rank) : Rank(before)+" > "+Rank(rank);
            float width=before==rank ? 40 : 82;
            Box(x+7,y+7,width,29,Ink,col,1,6);
            Text(x+7,y+7,width,29,label,16,col,true);
            float badgeX=x+item.Width*s-56,badgeY=y+item.Height*s-34;
            Box(badgeX,badgeY,46,25,Ink,Edge,1,6);
            Text(badgeX,badgeY,46,25,item.Spec.id,15,Grades[item.Grade],true);
            if(rank!=4) return;
            foreach(var other in Shown.Gear.Where(item.Connects))
            {
                float left=GX+Math.Max(item.X,other.X)*s, top=GY+Math.Max(item.Y,other.Y)*s;
                float right=GX+Math.Min(item.X+item.Width,other.X+other.Width)*s;
                float bottom=GY+Math.Min(item.Y+item.Height,other.Y+other.Height)*s;
                Fill(left-4,top-4,right-left+6,bottom-top+6,Mint,3);
            }
        }

        void WallMark(string wall,float x,float y,float side,Color color)
        {
            switch(wall)
            {
                case "any":
                    foreach(var edge in new[]{"left","right","top","bottom"}) WallMark(edge,x,y,side,color);
                    break;
                case "left": Fill(x-6,y,5,side,color); break;
                case "top": Fill(x,y-6,side,5,color); break;
                case "bottom": Fill(x,y+side,side,5,color); break;
                case "right": Fill(x+side,y,5,side,color); break;
            }
        }

        void Miniature(Item piece,float x,float y,bool placed)
        {
            float s=126f/editing.Side;
            for(int j=0;j<editing.Side;j++)
                for(int i=0;i<editing.Side;i++)
                    Fill(x+i*s,y+j*s,s-2,s-2,Hex("28414B"),2);
            foreach(var other in Shown.Gear)
            {
                var shade=piece==other ? Grades[piece.Grade] :
                    placed && piece.Connects(other) ? Mint : Edge;
                Fill(x+other.X*s,y+other.Y*s,other.Width*s-2,other.Height*s-2,shade,2);
            }
            Color edge=placed && piece.AtWall(editing.Side) ? Mint : Gold;
            WallMark(piece.Wall,x,y,126,edge);
            WallMark(piece.Wall,GX,GY,GridSize,edge);
        }

        void Describe(Item item,bool shop)
        {
            float x=shop?28:664,w=shop?612:746;
            Color color=Grades[item.Grade];
            var spec=item.Spec;
            bool placed=Shown.Gear.Contains(item);
            string type=item.Crystal ? "Кристалл  /  отдельный слот" :
                item.Spell!=null ? (item.Spell.category=="hex"?"Сглаз":"Свиток") : item.Base.category=="armor" ? "Доспех" :
                item.Base.category!="weapon" ? "Ожерелье" :
                item.Base.attack=="ranged" ? "Оружие  /  дальний бой" :
                item.Base.attack=="support" ? "Оружие  /  поддержка" : "Оружие  /  ближний бой";
            if(!string.IsNullOrEmpty(item.Spell?.path)) type+="   ·   "+item.Spell.path;
            if(!string.IsNullOrEmpty(spec?.path)) type+="   ·   "+spec.path;
            if(string.IsNullOrEmpty(type)) type=item.Crystal?"Кристалл":item.Spell!=null?"Магия":"Снаряжение";
            Box(x,92,w,458,Ink,color,2);
            Fill(x+2,94,w-4,101,Fade(color,0.12f),8);
            Text(x+24,99,w-148,52,item.Name,28,color,true,true);
            Text(x+24,151,w-132,35,c.rarities[item.Grade].n+" качество  ·  "+type+
                (item.Crystal?"":"  ·  "+item.Width+"×"+item.Height),18,Paper,false,true);
            IconItem(item,x+w-108,100,88,88);
            if (spec==null)
            {
                Text(x+24,205,w-48,120,item.Details,23,Paper,true,true);
                Text(x+24,343,w-48,91,!string.IsNullOrEmpty(item.Wall)?
                    (placed && !item.AtWall(Shown.Side)?"Неактивно. Перемести к любому краю сетки.":"Требуется касание любого края сетки."):
                    item.Crystal?"Кристалл заменяет прежний в отдельном слоте.":
                    "Свободное размещение. Свойства действуют в любой части сетки.",20,Dim,false,true);
            }
            else
            {
                int level=placed ? Shown.Active(item) : 1;
                Text(x+24,202,w-205,34,item.Health>0?"+"+item.Health+" к здоровью":"+"+item.Damage+" к атаке",22,Paper,true,true);
                Miniature(item,x+w-157,214,placed);
                Text(x+24,237,w-205,56,"I    "+spec.perks[0].text,16,Paper,false,true);
                if (spec.perks.Length==1)
                    Text(x+24,340,w-48,90,"Действует в любой части сетки.",20,Mint,false,true);
                else
                {
                    string edge=item.Wall=="left"?"Левая стенка":item.Wall=="top"?"Верхняя стенка":
                        item.Wall=="right"?"Правая стенка":item.Wall=="any"?"Любая стенка":"Нижняя стенка";
                    Color wall=level>=3?Mint:Dim;
                    Text(x+24,294,w-205,29,edge+(level>=3?"   /   АКТИВНА":"   /   ЗАКРЫТО"),18,level>=3?Mint:Gold,true,true);
                    Text(x+24,324,w-205,34,"II    "+spec.perks[1].text,16,wall,false,true);
                    Text(x+24,359,w-48,33,"III   "+spec.perks[2].text,16,wall,false,true);
                    if (spec.perks.Length>3)
                    {
                        string near=item.Neighbor=="meleeArc"?"ближнее оружие":item.Neighbor=="ranged"?"дальнобойное оружие":item.Neighbor=="armor"?"доспех":
                            item.Neighbor=="support"?"посох":item.Neighbor=="necklace"?"ожерелье":"оружие";
                        string need=level<3 ? (placed && Shown.Gear.Any(item.Connects) ? "Сосед есть. Подвинь к стенке" : "Нужны стенка и "+near+" рядом") : level<4 ? "Приставь вплотную "+near : "Связь активна  /  рядом "+near;
                        Text(x+24,394,w-48,33,need,18,level==4?Mint:Gold,true,true);
                        Text(x+24,427,w-48,46,"IV   "+spec.perks[3].text,15,level==4?Mint:Dim,false,true);
                    }
                    else Text(x+24,403,w-48,56,"Сосед не требуется",18,Dim,false,true);
                }
            }
            Fill(x+22,478,w-44,1,Edge);
            bool invalid=proposal!=null && preview==null;
            string action=fitting?("Одна попытка   ·   При неудаче +"+c.chest.compensation+" пыли"):invalid?"Не помещается. При отпускании вернётся на место.":
                shop?"Купить за "+item.Price+" пыли":held!=null?"R   повернуть     /     Esc   отменить":
                placed || editing.Crystal==item?"Клик   снять     /     Перетаскивание + R   повернуть":
                "Клик   надеть     /     Распыление   +"+c.dust.salvageYield+" пыли";
            Text(x+23,484,w-147,56,action,17,invalid?Red:Gold,true,true);
            Text(x+w-129,484,114,56,"Alt  эффекты",16,Dim);
            if(input.Terms)
            {
                Box(x+12,199,w-24,338,Panel,color,2);
                Text(x+28,211,w-56,310,ItemHelp(item),19,Paper,false,true);
            }
        }

        string Explain(string type,int n,string fallback)
        {
            switch(type)
            {
                case "splash": return "Рассекающий удар — остальные враги в линии основной цели получают "+n+"% атаки, минимум "+c.combat.minHit+". По генералу не срабатывает.";
                case "doubleHit": return "Двойной удар — с шансом "+n+"% боец атакует ещё раз. Шанс проверяется один раз перед атакой.";
                case "lifesteal": return "Вампиризм — возвращает "+n+"% нанесённого урона как здоровье, включая рассечение. Минимум "+c.modifiers.First(m=>m.id==type).minHeal+" при попадании с уроном.";
                case "regen": return "Регенерация — в конце хода восстанавливает "+n+"% максимального здоровья с округлением вниз.";
                case "magic": return "Колдовство — сила заклинаний владельца выше на "+n+"%, пока боец на поле.";
                default: return fallback;
            }
        }

        string ExtraHelp(string text)
        {
            string key=text.ToLowerInvariant();
            if (key.Contains("яда") || key.Contains("отрав") || key.Contains("яд "))
                text+="\nЯд наносит "+c.poison.damagePerStack+" урона за заряд в конце хода. Остаётся "+(int)(c.poison.remainingFraction*100)+"% зарядов.";
            if (System.Text.RegularExpressions.Regex.IsMatch(key,@"\bщит\b") && !key.Contains("щит блокирует")) text+="\nЩит блокирует атаку. Новый щит обновляет защиту.";
            return text;
        }

        string FirstTriggerHelp(string text)
        {
            string key=text.ToLowerInvariant();
            if (key.Contains("перв") && !key.Contains("за ход")) text+="\nПервое срабатывание считается за бой, если не указано иначе.";
            return text;
        }

        string ItemHelp(Item item)
        {
            string description;
            if (item.Spec!=null)
            {
                int active=Shown.Gear.Contains(item)?Shown.Active(item):1;
                description=string.Join("\n",item.Spec.perks.Select((p,index)=>
                    (index<active?"• ":index==3?"Стенка и сосед — ":"У стенки — ")+Explain(p.type,p.amount,p.text)));
                if (item.Spec.perks.Length>3) description+="\nСосед должен касаться стороной, угол не считается.";
            }
            else if (item.Percent.Count>0)
                description=string.Join("\n",item.Percent.Select(p=>Explain(p.Key,p.Value,item.Details)));
            else description=item.Details;
            if (item.Spell!=null && !string.IsNullOrEmpty(item.Wall)) description+="\nРаботает только у края сетки.";
            return ExtraHelp(item.Spec!=null?FirstTriggerHelp(description):description);
        }

        void MagicReward()
        {
            Fill(0,0,W,H,Fade(Ink,0.82f));
            Text(75,44,1290,76,run.DraftsLeft>0?"Дар глубин   ·   Осталось выборов "+run.DraftsLeft:"Награда за победу",40,Gold,true);
            Text(75,124,1290,54,run.DraftsLeft>0?"Выбери один легендарный артефакт. Остальные сменятся.":"Выбери один магический артефакт бесплатно. Затем откроется лавка снаряжения.",23,Paper);
            Button(1134,53,226,52,"Сочетания",()=>OpenPaths(true));
            float width=1350f/run.SpellOffer.Count;
            for(int i=0;i<run.SpellOffer.Count;i++)
            {
                var item=run.SpellOffer[i];
                float x=55+i*width,w=width-20;
                Color tone=Grades[item.Grade];
                Box(x,215,w,575,Ink,tone,3,18);
                Fill(x+4,219,w-8,174,Color.Lerp(Ink,tone,0.17f),13);
                IconItem(item,x+w/2-72,225,144,144);
                Text(x+12,351,w-24,42,c.rarities[item.Grade].n+" качество",19,tone,true);
                Text(x+12,404,w-24,61,item.Name,28,Paper,true);
                string type=item.Crystal?"Кристалл   ·   отдельное гнездо":
                    (item.Spell.category=="hex"?"Сглаз":"Свиток")+"   ·   "+item.Width+"×"+item.Height+
                    (string.IsNullOrEmpty(item.Wall)?"":"   ·   у края");
                Text(x+16,465,w-32,40,string.IsNullOrEmpty(item.Spell.path)?type:item.Spell.path+"   ·   "+type,19,Dim);
                Text(x+30,510,w-60,148,item.Details,21,Paper);
                Button(x+31,686,w-62,66,"Забрать бесплатно",()=>{
                    if(!run.TakeMagic(item)) return;
                    bagPage=(run.Bag.Count-1)/BagRows;
                    editing=run.Cards.First(card=>card.Spell);
                    deckPage=run.Cards.IndexOf(editing)/DeckRows;
                },true);
            }
        }

        void Shop()
        {
            Box(664,92,746,458,Ink,Edge,2,15);
            for (int row=0;row<2;row++)
            {
                var list=row==0 ? run.GearOffer.Take(c.shop.top).ToList() : run.GearOffer.Skip(c.shop.top).ToList();
                if (list.Count==0) continue;
                int y=row==0?142:323;
                Text(675,y+9,122,109,row==0?"Лавка":"",23,Gold,true);
                float width=566f/list.Count;
                for(int i=0;i<list.Count;i++)
                {
                    float x=803+i*width;
                    var item=list[i];
                    if(item==null) { Text(x,y+44,width,48,"Куплено",19,Paper,true); continue; }
                    var col=Grades[item.Grade];
                    bool hot=Over(x,y,width,167);
                    Box(x+5,y,width-10,117,Color.Lerp(Ink,col,hot?0.36f:0.17f),col,3);
                    IconItem(item,x+6,y+19,width-12,74);
                    Fill(x+5,y,width-10,24,col,6);
                    Text(x+7,y,width-14,24,c.rarities[item.Grade].n+(string.IsNullOrEmpty(item.Spec?.path)?"":" · "+item.Spec.path),16,Ink,true);
                    Box(x+5,y+86,width-10,32,Ink,col);
                    Text(x+8,y+86,width-16,32,item.Name,16,col,true);
                    float price=x+(width-164)/2;
                    Box(price,y+120,116,42,Ink,col,2);
                    Text(price+2,y+120,112,42,item.Price+" пыли",20,run.Dust>=item.Price?Gold:Red,true);
                    bool locked=run.LockedOffer==item;
                    float lx=price+120, ly=y+120;
                    Color metal=locked?Ink:Gold;
                    Box(lx,ly,44,42,locked?Gold:Panel,Gold,2,7);
                    Box(lx+(locked?14:20),ly+7,16,19,locked?Gold:Panel,metal,3,7);
                    Fill(lx+10,ly+17,24,18,metal,4);
                    Fill(lx+20,ly+22,4,8,locked?Gold:Ink,2);
                    if (Over(lx,ly,44,42))
                    {
                        if(held==null) Hit(lx,ly,44,42,()=>run.ToggleLock(item),
                            locked?"Снять замок":"Оставить до следующего обновления или боя. Замок действует один раз.");
                        continue;
                    }
                    if (!hot || held!=null) continue;
                    inspected=item;
                    if(input.Pressed && input.Touch) { touchingOffer=item; pickedAt=Time.unscaledTime; }
                    if(input.Touch ? input.Released && touchingOffer==item && Time.unscaledTime-pickedAt<0.45f : input.Pressed)
                        pending=()=>{
                        if(run.Buy(item)) { bagPage=(run.Bag.Count-1)/BagRows; Message("Куплено • "+item.Name); }
                        else Message("Недостаточно пыли");
                        };
                }
            }
            Text(682,509,710,38,"Клик — купить. Замок сохраняет один товар на следующую витрину.",17,Paper,true);
        }

        void Backpack()
        {
            Box(664,562,746,232,Ink,Edge);
            ReserveSlots();
            Button(973,566,127,38,rotateNext?"Отмена":"Повернуть R",()=>rotateNext=!rotateNext,rotateNext);
            Pager(1104,566,280,run.Bag.Count,BagRows,ref bagPage);
            int i=0;
            foreach(var item in run.Bag.Skip(bagPage*BagRows).Take(BagRows))
            {
                int x=679+i%7*103,y=611+i/7*89;
                i++;
                Color tone=Grades[item.Grade];
                Box(x,y,96,82,Color.Lerp(Ink,tone,0.2f),tone,3);
                IconItem(item,x+4,y+2,88,60);
                Fill(x,y+60,96,22,tone,5);
                Text(x+2,y+60,92,22,c.rarities[item.Grade].n,14,Ink,true);
                if(Over(x,y,96,82) && !Over(x+68,y,28,26)) Handle(item,true,x,y);
                Box(x+68,y,28,26,Ink,Gold);
                Tile(items,13,new Rect(x+70,y+1,24,24));
                if(held==null && Over(x+68,y,28,26))
                {
                    Hit(x+68,y,28,26,()=>salvage=item,"Распылить • +"+c.dust.salvageYield+" пыли");
                }
            }
            if(run.Bag.Count==0) Text(680,634,710,100,"В рюкзаке пока нет предметов",20,Dim);
            if (rotateNext || held!=null || practice)
            {
                Text(665,806,744,64,rotateNext ? "Теперь потяни предмет. Он повернётся на четверть оборота." :
                    held!=null ? "R  повернуть     /     Esc или ПКМ  отменить     /     В рюкзак  снять" :
                    "Подвинь плащ вправо и проверь выстрел. Чтобы вернуть комплект, нажми «Собрать заново».",19,Gold,true);
                return;
            }
            Text(666,808,208,60,"Создать карту",20,Gold,true);
            CraftButton(880,false,c.dust.creatureCost);
            CraftButton(1155,true,c.dust.spellCost);
        }

        void CraftButton(float x,bool spell,int cost)
        {
            Button(x,809,252,56,(spell?"Заклинание":"Существо")+"  ·  "+cost,
                run.Dust<cost?null:(Action)(()=>{
                    run.Craft(spell);
                    editing=run.Cards.Last();
                    deckPage=(run.Cards.Count-1)/DeckRows;
                }));
        }

        void OpenPile(string title) { pile = title; pilePage = 0; }
        void Pile()
        {
            Box(236, 56, 968, 788, Ink, Edge);
            Text(268, 80, 612, 70, pile, 32, Gold, true, true);
            Button(948, 88, 220, 54, "К бою", () => pile = null);
            var lines = history;
            if (pile != "Журнал боя")
            {
                IEnumerable<Card> source = pile == "Сброс" ? F.Player.Discard.AsEnumerable() : F.Player.Draw.OrderBy(CardTitle);
                lines = source.Select(a => CardTitle(a) + "    /    " + Summary(a)).ToList();
            }
            Pager(537, 778, 366, lines.Count, 10, ref pilePage);
            if (!lines.Any()) Text(328, 300, 784, 160, "Пока пусто", 25, Dim);
            int i = 0;
            foreach (var line in lines.Skip(pilePage * 10).Take(10))
            {
                int y = 174 + i++ * 58;
                Fill(272, y, 896, 1, Edge);
                Text(288, y, 862, 55, line, 22, Paper, false, true);
            }
        }
    }
}
