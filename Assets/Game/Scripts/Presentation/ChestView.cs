using System.Linq;
using System.Collections.Generic;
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
            flight.Clear();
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
            Text(34,17,1100,54,chest.Resolved?"Сундук сада":fitting?"Примерка   /   "+chestItem.Name:"Сундук сада    ·    Пыль  "+run.Dust,30,Gold,true,true);
            if (chest.Resolved) { ChestOutcome(chest); return; }
            if (fitting) { ChestFitting(); return; }
            if (chestItem!=null)
            {
                Box(313,175,814,540,Ink,Gold,2,24);
                IconItem(chestItem,659,202,122,122);
                Text(351,336,738,78,run.SecondFloor?"Забрать «"+chestItem.Name+"»?":"Попробовать забрать «"+chestItem.Name+"»?",31,Paper,true);
                ChancePreview(462,395,516,86,chest.Chance(chestItem));
                Text(369,472,702,89,run.SecondFloor?"Успех гарантирован. Можно выбрать только одну вещь.":"Зелёная зона — предмет. Красная — "+c.chest.compensation+
                    " пыли.\nПосле запуска другие варианты закроются.",22,Paper);
                Button(373,584,319,67,"Передумать",ResetChest);
                Button(742,584,319,67,"Запустить мяч",LaunchChest,true);
                return;
            }

            Text(124,76,1192,66,"Выбери один предмет",38,Paper,true);
            Text(110,145,1220,44,run.SecondFloor?"Три легендарные вещи. Выбери одну без риска.":"Одна попытка   ·   Зелёная зона — предмет   /   Красная — "+c.chest.compensation+" пыли",21,Gold);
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
                ChancePreview(x+46,596,344,76,chest.Chance(item));
                Button(x+31,675,374,54,"Свойства и примерка",()=>TryChestItem(item));
                Button(x+31,747,374,60,"Выбрать",()=>chestItem=item,true);
            }
        }

        const float BoardRadius=253, BallRadius=12, FlightSeconds=3.6f;
        readonly List<Vector2> flight=new List<Vector2>();
        Texture2D chestBoard;
        float launchTime, distance;

        readonly Dictionary<int,Texture2D> chanceIcons=new Dictionary<int,Texture2D>();
        void ChancePreview(float x,float y,float width,float size,int percent)
        {
            if (!chanceIcons.TryGetValue(percent,out var icon) || !icon)
                chanceIcons[percent]=icon=PaintPentagon(null,128,percent/100f);
            float mid=x+width/2;
            Text(mid-size,y,size,size,"Шанс",Mathf.Min(21,Mathf.RoundToInt(size*0.32f)),Gold,true);
            GUI.DrawTexture(new Rect(mid,y,size,size),icon);
            var center=new Vector2(mid+size/2,y+size/2);
            for(int i=0;i<5;i++)
                Line(center+Corner(i)*size/2,center+Corner(i+1)*size/2,Gold,2);
        }

        static Vector2 Corner(int i)
        {
            float angle=i*2*Mathf.PI/5;
            return new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
        }

        // Пять равновеликих треугольников. Доля периметра задаёт ту же долю площади.
        static Vector2 Rim(float fraction)
        {
            float step=fraction*5;
            int edge=Mathf.FloorToInt(step);
            return Vector2.Lerp(Corner(edge),Corner(edge+1),step-edge);
        }

        void PaintBoard(float share) => chestBoard=PaintPentagon(chestBoard,512,share);

        Texture2D PaintPentagon(Texture2D board,int size,float share)
        {
            if(!board) board=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color32[size*size];
            var corners=Enumerable.Range(0,6).Select(Corner).ToArray();
            Color32 win=Hex("16745C"), loss=Hex("893748");
            for(int edge=0;edge<5;edge++)
            {
                var a=corners[edge];
                var b=corners[edge+1];
                float cross=a.x*b.y-a.y*b.x;
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    float px=(x+0.5f)*2/size-1, py=1-(y+0.5f)*2/size;
                    float u=(px*b.y-py*b.x)/cross, v=(py*a.x-px*a.y)/cross;
                    if(u<0 || v<0 || u+v>1) continue;
                    pixels[y*size+x]=edge+v/(u+v)<5*share?win:loss;
                }
            }
            board.SetPixels32(pixels);
            board.Apply();
            return board;
        }

        void LaunchChest()
        {
            var chest=run.Treasure;
            if(!run.Claim(chestItem)) return;
            ResetChest();
            float share=chest.Chance(chest.Selected)/100f;
            PaintBoard(share);
            PlanFlight(chest.Roll,chest.Won,share);
            launchTime=Time.unscaledTime;
        }

        // Строим отражения от места остановки. Анимация не меняет бросок и случайные числа забега.
        void PlanFlight(int roll,bool won,float share)
        {
            flight.Clear();
            distance=0;
            var random=new System.Random(roll);
            float inside=0.2f+0.6f*(float)random.NextDouble();
            float sector=won?share*inside:share+(1-share)*inside;
            Vector2 point=Rim(sector)*BoardRadius*0.68f;
            Vector2 direction=Rim((float)random.NextDouble()).normalized;
            flight.Add(point);
            float bound=BoardRadius*Mathf.Cos(Mathf.PI/5)-BallRadius-3;
            for(int bounce=0;bounce<8;bounce++)
            {
                float nearest=float.PositiveInfinity;
                Vector2 normal=Vector2.zero;
                for(int i=0;i<5;i++)
                {
                    Vector2 face=(Corner(i)+Corner(i+1)).normalized;
                    float speed=Vector2.Dot(face,direction);
                    if(speed<=0) continue;
                    float travel=(bound-Vector2.Dot(point,face))/speed;
                    if(travel>=0 && travel<nearest) { nearest=travel; normal=face; }
                }
                if(float.IsInfinity(nearest)) break;
                if(bounce==7) nearest*=0.5f;
                distance+=nearest;
                point+=direction*nearest;
                flight.Add(point);
                direction=Vector2.Reflect(direction,normal);
            }
        }

        Vector2 BallAt(float time)
        {
            float remaining=distance*(1-time)*(1-time);
            for(int i=1;i<flight.Count;i++)
            {
                float length=Vector2.Distance(flight[i-1],flight[i]);
                if(length>0 && remaining<=length) return Vector2.Lerp(flight[i-1],flight[i],remaining/length);
                remaining-=length;
            }
            return flight.Last();
        }

        void ChestOutcome(Chest chest)
        {
            var center=new Vector2(720,420);
            float share=chest.Chance(chest.Selected)/100f;
            float time=Mathf.Clamp01((Time.unscaledTime-launchTime)/FlightSeconds);
            Text(260,57,920,64,chest.Selected.Name,32,Gold,true);
            GUI.DrawTexture(new Rect(center.x-BoardRadius,center.y-BoardRadius,2*BoardRadius,2*BoardRadius),chestBoard);
            for(int i=0;i<5;i++)
            {
                Vector2 a=center+Corner(i)*BoardRadius;
                Line(a,center+Corner(i+1)*BoardRadius,Gold,5);
                Fill(a.x-6,a.y-6,12,12,Paper,6);
            }
            Line(center,center+Corner(0)*BoardRadius,Paper,2);
            Line(center,center+Rim(share)*BoardRadius,Paper,2);
            for(int i=8;i>=0;i--)
            {
                Vector2 p=center+BallAt(Mathf.Max(0,time-i*0.004f));
                float radius=BallRadius-i;
                if(i==0)
                {
                    Fill(p.x-15,p.y-15,30,30,Ink,15);
                    Fill(p.x-12,p.y-12,24,24,Gold,12);
                    Fill(p.x-7,p.y-8,10,10,Paper,5);
                }
                else if(time<1) Fill(p.x-radius,p.y-radius,2*radius,2*radius,Fade(Paper,0.36f-i*0.035f),radius);
            }
            Text(126,312,319,56,"Предмет",26,Mint,true);
            IconItem(chest.Selected,220,375,130,130);
            if (!run.SecondFloor)
            {
                Text(995,312,319,56,"Компенсация",26,Red,true);
            Tile(items,13,new Rect(1099,364,110,110));
            Text(997,477,314,52,"+"+c.chest.compensation+" пыли",24,Gold,true);
            }
            if(time<1)
            {
                Text(300,715,840,58,"Дождись остановки мяча",24,Paper,true);
                return;
            }
            Text(210,676,1020,68,chest.Won?"Предмет в рюкзаке":"Замок рассыпался   ·   +"+c.chest.compensation+" пыли",32,chest.Won?Mint:Gold,true);
            Button(535,763,370,66,"Дальше",()=>{ResetChest();run.Continue();},true);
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
