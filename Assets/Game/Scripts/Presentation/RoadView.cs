using System;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        Texture2D parchment;
        const float StepY=159,StartY=764;
        static readonly Color Sepia=Hex("643F23"), Cream=Hex("F8E3B7"), Jade=Hex("12685F");
        static readonly string[] Types={"normal","elite","camp","chest","event","boss"};
        static readonly string[] Labels={"Бой","Элита","Привал","Сундук","Событие","Смотритель"};
        string Room(string key) => key=="boss" && run?.SecondFloor==true ? "Банату Аэль" : Labels[Array.IndexOf(Types,key)];
        int mapDepth=-1;
        float scrollY,dragOrigin;
        bool mapDrag,moved,folded;
        RoomNode mapFocus;
        float LastScroll => Mathf.Max(0,(run.Length-1)*StepY-StartY+122);

        Vector2 Node(int depth,int option)
        {
            int width=run.Path.Rows[depth].Length;
            float side=option-(width-1)*0.5f;
            float gap=width==3?223:308;
            return new Vector2(720+side*gap+Mathf.Sin(depth*1.74f+side)*33,StartY+scrollY-depth*StepY);
        }
        Vector2 Point(RoomNode n) => Node(n.Depth,n.Column);
        void Home()
        {
            mapDepth=run.Depth;
            scrollY=Mathf.Clamp((run.Depth-1)*StepY,0,LastScroll);
            mapDrag=moved=false;
            mapFocus=null;
            cue=null;
        }
        RoomNode UnderPointer()
        {
            if (Reading || moved) return null;
            foreach(var row in run.Path.Rows)
                foreach(var n in row)
                    if (Vector2.Distance(input.Position,Point(n))<(n.Kind=="boss"?72:57)) return n;
            return null;
        }
        void RoadInput()
        {
            if (mapDepth!=run.Depth) Home();
            if (input.Wheel!=0)
            {
                scrollY=Mathf.Clamp(scrollY+Mathf.Sign(input.Wheel)*StepY,0,LastScroll);
                mapFocus=null;
                cue=null;
            }
            if (input.Pressed && input.Position.x>330 && input.Position.x<1065)
            {
                mapDrag=true;
                moved=false;
                dragOrigin=scrollY;
            }
            if (!mapDrag) return;
            Vector2 delta=input.Position-input.Down;
            moved|=delta.magnitude>10;
            if (moved)
            {
                scrollY=Mathf.Clamp(dragOrigin+delta.y,0,LastScroll);
                mapFocus=null;
                cue=null;
            }
            if (input.Released)
            {
                if (!moved && input.Tap) { mapFocus=UnderPointer(); cue=null; }
                mapDrag=moved=false;
            }
        }

        void Trail(Vector2 from,Vector2 to,Color color,bool active)
        {
            if (from.y<0 || to.y>H) return;
            Vector2 prev=from;
            for(int i=1;i<=16;i++)
            {
                float t=i/16f;
                var p=new Vector2(Mathf.SmoothStep(from.x,to.x,t)+Mathf.Sin(t*Mathf.PI)*12,Mathf.Lerp(from.y,to.y,t));
                Line(prev,p,Fade(Cream,color.a),32);
                if (active) Line(prev,p,color,5);
                else if (i%2==0) Fill(p.x-2,p.y-2,5,5,color,2);
                prev=p;
            }
        }

        // Знаки рисуются в координатах медальона, одинаково на пути и в легенде.
        void Sign(string kind,Vector2 p,float size,Color tone)
        {
            var saved=GUI.matrix;
            GUI.matrix=saved*Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*size);
            switch(kind)
            {
                case "normal":
                    Line(new Vector2(-14,14),new Vector2(13,-13),tone,6);
                    Line(new Vector2(-15,1),new Vector2(-1,15),tone,4);
                    Fill(-18,13,6,6,tone,3);
                    break;
                case "elite":
                    Fill(-14,-10,28,21,tone,8);
                    for(int i=-1;i<=1;i++) Fill(10*i-3,-17,6,13,tone);
                    Fill(-11,-1,22,4,Cream);
                    Fill(-2,-5,4,22,tone);
                    break;
                case "camp":
                    Line(new Vector2(-14,16),new Vector2(14,9),tone,4);
                    Line(new Vector2(14,16),new Vector2(-14,9),tone,4);
                    Fill(-10,-10,20,17,tone,9);
                    Line(new Vector2(1,-16),new Vector2(-5,-4),tone,6);
                    Fill(-3,-3,6,9,Cream,3);
                    break;
                case "chest":
                    Fill(-16,-12,32,25,tone,4);
                    Fill(-16,-3,32,3,Cream);
                    Fill(-4,-5,8,10,Cream,1);
                    Fill(-1,-3,2,5,tone);
                    break;
                case "event":
                    Fill(-15,-12,30,22,tone,8);
                    Fill(-9,0,18,16,tone,8);
                    Fill(-11,-5,8,5,Cream,2);
                    Fill(3,-5,8,5,Cream,2);
                    Fill(-4,7,8,2,Cream);
                    break;
                case "boss":
                    Fill(-16,-16,32,31,tone,10);
                    Fill(-9,-7,18,24,Cream,8);
                    for(int i=-1;i<=1;i++) Fill(i*6-1,-7,2,19,tone);
                    Fill(-20,11,40,5,tone);
                    break;
            }
            GUI.matrix=saved;
        }

        void Map()
        {
            if(mapDepth!=run.Depth) Home();
            GUI.DrawTexture(new Rect(0,0,W,H),parchment,ScaleMode.StretchToFill);
            var road=run.Path;
            var hover=UnderPointer();
            var focus=hover??mapFocus;
            var reachable=road.Reachable();
            var path=road.PathsTo(focus,reachable);
            foreach(var row in road.Rows)
            foreach(var n in row)
            foreach(var next in n.Next)
            {
                bool walked=n.Cleared && next.Cleared;
                bool trace=(n==road.Current || path.Contains(n)) && path.Contains(next);
                bool future=(n==road.Current || reachable.Contains(n)) && reachable.Contains(next);
                Trail(Point(n),Point(next),walked?Jade:trace?Hex("A05E20"):Fade(Sepia,future?0.86f:0.31f),walked || trace);
            }
            foreach(var row in road.Rows)
            foreach(var n in row)
            {
                var p=Point(n);
                if (p.y< -90 || p.y>H+90) continue;
                bool now=road.Choices.Contains(n),boss=n.Kind=="boss",here=n==road.Current;
                bool dim=!reachable.Contains(n) && !n.Cleared;
                float r=boss?57:40;
                Color ink=dim?Fade(Sepia,0.42f):now || here?Jade:boss?Hex("842F21"):Sepia;
                if(now || here || n==focus)
                {
                    float ring=r+9+(now?Mathf.Sin(Time.unscaledTime*3)*2:0);
                    Fill(p.x-ring,p.y-ring,ring*2,ring*2,n==focus?Ink:Jade,ring);
                }
                Box(p.x-r,p.y-r,2*r,2*r,now?Hex("BDE7C9"):dim?Hex("D7B786"):Cream,ink,3,r);
                if(here) CoreArt(run.School.healing?6:7,p.x-34,p.y-35,70);
                else Sign(n.Kind,p,boss?1.95f:1.32f,ink);
                string name=(n.Depth+1)+"  "+Room(n.Kind);
                if (n.Cleared) name=here?"Отряд":name+"  ✓";
                Box(p.x-73,p.y+r-3,146,29,now || here?Jade:Cream,ink,1,10);
                Text(p.x-72,p.y+r-3,144,29,name,16,now || here?Paper:ink,true);
            }
            RoadPanels(focus,reachable.Contains(focus));
        }
        string NextJunction(RoomNode end)
        {
            if (end.Next.Count>1) return "Развилка в ряду "+(end.Depth+2);
            if (end.Next.Count==0) return "Финальный бой";
            var next=end.Next[0];
            bool merge=run.Path.Rows[end.Depth].Count(n=>n.Next.Contains(next))>1;
            return merge?"Слияние в ряду "+(next.Depth+1):"Дальше · "+Room(next.Kind);
        }

        void RoadPanels(RoomNode focus,bool accessible)
        {
            Box(49,44,274,351,Ink,Gold,2,18);
            CoreArt(run.School.healing?6:7,122,57,128);
            Text(55,191,262,36,run.School.name,24,Gold,true);
            Fill(75,238,222,10,Edge,5);
            Fill(75,238,222f*run.Health/c.run.health,10,Red,5);
            Text(62,257,248,33,"Здоровье  "+run.Health+" / "+c.run.health,19,Paper,true);
            Text(60,290,252,31,"Пыль  "+run.Dust+"   ·   "+run.Mode.name,16,Dim);
            Button(68,329,236,48,"Колода и инвентарь",ShowBag);
            Box(49,415,274,131,Cream,Sepia,2,13);
            Text(55,425,262,32,run.SecondFloor?"ТЕРНОВЫЙ САД  ·  II":run.LongRoute?"ТЕРНОВЫЙ САД  ·  I":"КОРОТКИЙ ПУТЬ   ·   I",18,Sepia,true);
            Text(60,462,252,34,"Ряд "+(run.Depth+1)+" из "+run.Length,24,Sepia,true);
            Text(56,499,260,32,"Колесо или свайп по карте",16,Sepia);
            Button(52,563,268,54,"К отряду",Home,true);
            Button(52,630,268,48,"Меню",()=>quit=true);
            if (run.SecondFloor)
                Text(48,699,276,98,"Второй этаж. Новые вещи сильнее. Победи Банату, чтобы завершить поход.",17,Sepia,true);
            else if (run.Path.Generated)
            {
                Box(48,699,276,89,Cream,Sepia,1);
                if (run.ShopEffect==0)
                    Text(64,706,244,74,"Ларец — одна попытка. Маска — сделка без боя. Можно уйти.",17,Sepia,true);
                else
                {
                    Sign("event",new Vector2(78,743),0.85f,Sepia);
                    Text(103,705,212,76,"Следующая лавка:\n"+(run.ShopEffect<0?"только первое обновление":
                        "бесплатных обновлений: "+(run.ShopEffect+c.shop.freeRefresh)),17,Sepia,true);
                }
            }

            Button(1091,46,298,54,folded?"Легенда   +":"Легенда   −",()=>folded=!folded);
            if (!folded)
            {
                Box(1091,105,298,294,Cream,Sepia,2,14);
                for(int i=0;i<Types.Length;i++)
                {
                    float y=137+46*i;
                    Sign(Types[i],new Vector2(1133,y),0.83f,Sepia);
                    Text(1170,y-18,203,36,Room(Types[i]),20,Sepia,true,true);
                }
            }

            var choices=run.Path.Choices.ToArray();
            if (focus==null)
            {
                Box(1091,424,298,375,Ink,Gold,2,16);
                Text(1104,440,272,54,choices.Length>1?"Выбор пути":"Следующий шаг",23,Gold,true);
                for(int i=0;i<choices.Length;i++)
                {
                    var n=choices[i];
                    var branch=run.Path.Branch(n).ToArray();
                    float y=487+i*84;
                    int count=run.Path.Rows[n.Depth].Length;
                    string side=choices.Length==1?"Впереди":n.Column==0?"Слева":n.Column==count-1?"Справа":"В центре";
                    Text(1111,y,254,32,side+"   ·   "+Room(n.Kind),20,Mint,true,true);
                    string details=string.Join("   ",branch.GroupBy(a=>a.Kind).Select(g=>Room(g.Key)+" ×"+g.Count()));
                    details=(branch.Length>1?details+"\n":"")+NextJunction(branch.Last());
                    Text(1111,y+31,254,52,details,16,Paper,false,true);
                }
                Text(1106,741,268,47,"Выбери подсвеченный узел",16,Gold,true);
                return;
            }

            Box(1091,425,298,399,Ink,Gold,2,16);
            Text(1108,445,264,35,"РЯД  "+(focus.Depth+1),17,Dim,true);
            Text(1102,482,276,46,Room(focus.Kind),28,Gold,true);
            var encounter=c.encounters.FirstOrDefault(e=>e.room==focus.Encounter);
            string info=focus.Kind=="chest" ? "Одна попытка   ·   без боя\nМяч в зелёной зоне — вещь"+
                "\nПри неудаче +"+c.chest.compensation+" пыли" : focus.Kind=="event"?
                (focus.Meeting?.Spec.title??"Сделка без боя и лавки\nМожно уйти без потерь"):
                encounter==null?"Отдых или расширение сетки карты":(
                "Мощность  "+Math.Round(c.power.At(focus.Depth,run.Length,run.SecondFloor),MidpointRounding.AwayFromZero)+"%\n"+
                encounter.dust+" пыли   ·   "+run.Mode.Experience(encounter)+" опыта");
            if (run.SecondFloor && focus.Kind=="chest") info="Выбери легендарную вещь. Успех гарантирован.";
            if (run.SecondFloor && focus.Kind=="event") info=c.sanctuary.title+"\nПыль, магия или лечение";
            if (focus.Kind=="elite")
                info+="\nЛавка   ·   редких "+c.dungeon1.elite[2]+", эпических "+c.dungeon1.elite[3];
            if (encounter!=null && run.Prestige>0)
                info+="\nЗдоровье +"+(run.Mode.health-100)+"%"+
                    (run.Mode.damage>100?" · Урон +"+(run.Mode.damage-100)+"%":"")+
                    (run.Mode.Shield(focus.Kind)>0?"\nПервый боец со щитом":"");
            Text(1102,531,276,108,info,19,Paper);
            bool enter=run.Path.Choices.Contains(focus);
            var end=run.Path.Branch(focus).Last();
            string reason=focus.Cleared?"Комната пройдена":!accessible?"Другая ветвь":!enter?"Просмотр пути":
                NextJunction(end);
            Text(1107,643,266,72,reason,19,accessible?Mint:Dim,true);
            if (enter && mapFocus==focus)
            {
                float pulse=0.55f+0.45f*Mathf.Sin(Time.unscaledTime*4.2f);
                Fill(1100,740,280,78,Fade(Gold,0.18f+0.16f*pulse),18);
                Box(1104,744,272,70,Hex("F6C15A"),Paper,3,14);
                Button(1112,752,256,54,"Войти",()=>{EnterRoom(focus); mapFocus=null;},true);
            }
            else if (mapFocus!=null)
                Button(1112,752,256,54,"К обзору",()=>mapFocus=null);
            else Text(1109,744,262,60,enter?"Нажми на узел для входа":"Осмотр не меняет путь",17,Gold);
        }
    }
}
