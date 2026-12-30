using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        Item chestItem;
        bool fitting;
        int chestRotation;

        void ResetChest()
        {
            chestItem=proposal=null;
            preview=null;
            fitting=false;
            chestRotation=0;
        }

        void TryChestItem(Item item)
        {
            ResetChest();
            chestItem=item;
            fitting=true;
            editing=run.Cards.First(card=>card.Spell==(item.Spell!=null));
            deckPage=run.Cards.IndexOf(editing)/DeckRows;
        }

        void ChestScreen()
        {
            var chest=run.Treasure;
            Fill(0,0,W,H,Fade(Ink,0.68f));
            Button(1255,20,155,48,"Меню",()=>quit=true);
            Text(34,17,1100,54,fitting?"Примерка   /   "+chestItem.Name:"Сундук сада    ·    Пыль  "+run.Dust,30,Gold,true,true);
            if (chest.Resolved)
            {
                var item=chest.Selected;
                Box(335,152,770,565,Ink,chest.Won?Mint:Gold,2,24);
                IconItem(item,644,192,152,152);
                Text(377,351,686,76,chest.Won?"Получено · "+item.Name:"Замок рассыпался · +"+c.chest.compensation+" пыли",34,chest.Won?Mint:Gold,true);
                Text(385,445,670,96,"Бросок "+chest.Roll+"   /   успех до "+chest.Chance(item)+" включительно\n"+
                    (chest.Won?"Предмет в рюкзаке. Надень его через колоду на карте.":"Вещь осталась в сундуке. Пыль уже начислена."),21,Paper);
                Button(530,585,380,70,"Дальше",()=>{ResetChest();run.Continue();},true);
                return;
            }
            if (fitting) { ChestFitting(); return; }
            if (chestItem!=null)
            {
                Box(313,175,814,540,Ink,Gold,2,24);
                IconItem(chestItem,659,202,122,122);
                Text(351,336,738,78,"Попробовать забрать «"+chestItem.Name+"»?",31,Paper,true);
                Text(369,423,702,110,"Шанс успеха "+chest.Chance(chestItem)+"%   ·   При неудаче +"+c.chest.compensation+
                    " пыли\nПосле броска другие варианты закроются.",23,Gold);
                Button(373,584,319,67,"Передумать",ResetChest);
                Button(742,584,319,67,"Подтвердить",()=>{run.Claim(chestItem); ResetChest();},true);
                return;
            }

            Text(124,76,1192,66,"Выбери один предмет",38,Paper,true);
            Text(110,145,1220,44,"Одна попытка   ·   При неудаче +"+c.chest.compensation+" пыли   ·   Примерять можно сколько угодно",21,Gold);
            for(int i=0;i<chest.Items.Length;i++)
            {
                var item=chest.Items[i];
                float x=48+454*i;
                Color tone=Grades[item.Grade];
                Box(x,215,436,620,Ink,tone,2,19);
                Fill(x+2,217,432,185,Fade(tone,0.1f),16);
                IconItem(item,x+152,225,132,132);
                Text(x+16,349,404,48,c.rarities[item.Grade].n+" качество",19,tone,true);
                Text(x+16,410,404,66,item.Name,28,Paper,true);
                string type=item.Crystal?"Кристалл  ·  отдельный слот":
                    (item.Spell==null?"Существо":"Заклинание")+"  ·  "+item.Width+"×"+item.Height;
                Text(x+17,477,402,37,type,19,Dim);
                Text(x+24,514,388,89,item.Spec==null?item.Details:item.Spec.perks[0].text,18,Paper);
                Text(x+10,605,416,58,"Шанс   "+chest.Chance(item)+"%",30,tone,true);
                Button(x+31,675,374,54,"Свойства и примерка",()=>TryChestItem(item));
                Button(x+31,747,374,60,"Выбрать",()=>chestItem=item,true);
            }
        }

        void ChestFitting()
        {
            bool compatible=editing.Spell==(chestItem.Spell!=null);
            bool grid=compatible && !chestItem.Crystal;
            if (grid && input.Rotate) chestRotation=(chestRotation+1)&3;
            var rotated=chestItem.At(0,0,chestRotation);
            proposal=null;
            if (grid)
            {
                if (Over(GX,GY,GridSize,GridSize))
                {
                    Vector2 cell=(input.Position-new Vector2(GX,GY))*(editing.Side/GridSize);
                    proposal=rotated.At(Mathf.FloorToInt(cell.x),Mathf.FloorToInt(cell.y),chestRotation);
                }
                else proposal=editing.BestPlacement(rotated);
            }
            preview=editing.TryOn(chestItem,proposal);
            EquipmentGrid();
            Describe(proposal??rotated,false);
            string message=!compatible?(chestItem.Spell==null?"Выбери карту существа.":"Выбери карту заклинания."):
                chestItem.Crystal?"Показана временная замена кристалла.":
                preview==null?"Не помещается. Поверни предмет или выбери другую карту.":
                "Наведи на клетку для примерки. Вне сетки показано лучшее место.";
            Box(664,565,746,300,Ink,Edge);
            Text(690,588,694,72,message,22,preview==null?Red:Mint,true);
            Text(690,668,694,43,"Колода и рюкзак не изменяются.",19,Dim);
            if (grid) Button(925,717,230,49,"Повернуть  R",()=>chestRotation=(chestRotation+1)&3);
            Button(696,785,326,56,"К сундуку",ResetChest);
            Button(1052,785,326,56,"Выбрать",()=>{fitting=false; preview=null; proposal=null;},true);
        }
    }
}
