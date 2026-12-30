using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        Texture2D arena, fighters;
        readonly Dictionary<Unit,int> snapshot = new Dictionary<Unit,int>();
        float BeatTime => current == null ? 1 : Mathf.Clamp01((Time.unscaledTime - stepStart) / duration);
        float CellWidth => Mathf.Min(172, 538f / F.Field.Size.length);
        float CellHeight => 395f / F.Field.Size.height;
        Vector2 Center(bool enemy, int row, int col)
        {
            if (row < 0) return new Vector2(enemy ? 1350 : 90, 355);
            return new Vector2(720 + (enemy ? 1 : -1) * (15 + CellWidth * (col + 0.5f)),
                153 + (row + 0.5f) * CellHeight);
        }

        Vector2 Point(Unit u) => Center(u.Hostile,u.Row,u.Col);
        int Sprite(Unit unit)
        {
            if (unit.General)
            {
                if (!unit.Hostile) return 3;
                return GeneralIcon(F.Opponent.id);
            }
            switch (unit.Type?.id)
            {
                case "prisoner": return 7;
                case "death": return 14;
                case "six": return 9;
                case "lion": return 10;
                case "camel": return 13;
                case "boar": return 8;
                case "rabbit": return 4;
                case "sheep": return 9;
                case "scout": return 4;
                case "turtle": return 10;
                case "golem": return 9;
                case "archer": case "spear": return 12;
                case "mage": return 6;
                case "collector": return 14;
                case "rose": return 11;
                case "knight": return 7;
                case "maw": return 8;
                case "thorn": return 13;
            }
            return unit.Role == "support" ? 2 : unit.Role == "ranged" ? 1 : 0;
        }

        void DrawArena()
        {
            var saved=GUI.matrix;
            float t=BeatTime;
            bool hit=current!=null && snapshot.Any(p=>p.Value>p.Key.Hp);
            if(hit && t>0.48f && t<0.78f)
                GUI.matrix=saved*Matrix4x4.Translate(new Vector3(Mathf.Sin(t*90)*4,Mathf.Cos(t*70)*3,0));
            GUI.DrawTexture(new Rect(-5,73,1450,505),arena,ScaleMode.ScaleAndCrop);
            Fill(0,78,W,498,Fade(Ink,0.08f));
            for (int i=0;i<38;i++)
            {
                float clock=Time.unscaledTime;
                float x=Mathf.Repeat(i*239+clock*9,W);
                float y=552-Mathf.Repeat(i*53+clock*(14+i%6),398);
                Fill(x,y,4,4,Fade(Paper,0.38f+Mathf.Sin(clock*3+i)*0.32f),2);
            }
            for (int row=0;row<F.Field.Size.height;row++)
            {
                float y=Center(false,row,0).y;
                Fill(719,y-CellHeight*0.44f,2,CellHeight*0.88f,Fade(Ink,0.4f));
                Fill(705,y-15,30,30,Ink,15);
                Text(705,y-15,30,30,(row+1).ToString(),16,Gold,true);
                for (int col=0;col<F.Field.Size.length;col++)
                {
                    Ground(false,row,col);
                    Ground(true,row,col);
                }
            }
            DrawLeader(F.Hero);
            DrawLeader(F.Boss);
            foreach(var unit in F.Field.Side(false).Concat(F.Field.Side(true)))
                if(current?.Source!=unit) DrawUnit(unit);
            if(current!=null)
            {
                foreach(var pair in snapshot)
                    if(!pair.Key.General && !pair.Key.Alive && t<0.54f) DrawUnit(pair.Key);
                if(current.Source!=null && !current.Source.General && current.Signal!=BattleSignal.Backlash) DrawUnit(current.Source);
                DrawAction(t);
            }
            GUI.matrix=saved;
            Box(475,86,490,52,Fade(Ink,0.94f),Gold);
            if (practice)
            {
                Text(478,86,484,52,F.Busy?"Тренировка":"Результат выстрела",21,Paper,true);
                return;
            }
            string stage=run.Phase==Phase.Prepare?"Подготовка":F.EnemyTurn?"Ход врага":F.Busy?"Действие":"Ваш ход";
            string caption=(run.Phase==Phase.Prepare?"":F.Round+"   /   ")+stage+"    •    Мощность "+F.Strength+"%";
            if (run.Prestige>0) caption+="   ·   "+run.Mode.name;
            Text(478,86,484,52,caption,21,Paper,true);
            if (run.Prestige>0 && Over(475,86,490,52)) tip=EnemyPreview(run.Mode);
        }

        void Ground(bool enemy,int row,int col)
        {
            var p=Center(enemy,row,col);
            float w=CellWidth-6,h=CellHeight-7,x=p.x-w/2,y=p.y-h/2;
            bool valid=Lit(enemy,row,col);
            bool hot=Over(x,y,w,h);
            Color color=enemy?Hex("8F2924"):Hex("155C48");
            var u=F.Field.At(enemy,row,col);
            Box(x,y,w,h,Fade(valid ? Mint : color,valid ? (hot?0.68f:0.34f) : 0.08f),
                valid ? Paper : Fade(color,col==0?0.72f:0.34f),valid?4:2,13);
            if(valid)
            {
                if(u==null) Text(x,y,w,h,"+",48,Ink,true);
                Hit(x,y,w,h,()=>Act(enemy,row,col),selected.Spell ? SpellTip(u) : null);
            }
            else if(hot && u!=null && current==null)
                tip=selected?.Spell==true && u.Type?.magicImmune==true ? "Иммунитет к магии" : u.Name+"\nАтака "+u.Attack+"   Здоровье "+u.Hp+" / "+u.Max+"\n"+Ability(u)+"\n"+Status(u);
            if (hot && input.Terms && u!=null && current==null) tip=UnitHelp(u);
        }

        void DrawLeader(Unit u)
        {
            bool enemy=u.Hostile;
            float x=enemy?989:20;
            var p=Point(u);
            bool valid=Lit(enemy,-1,-1);
            Color color=enemy?Red:Mint;
            Box(x,86,431,57,Fade(Ink,0.94f),valid?Gold:color,valid?3:1);
            Text(x+10,86,303,43,u.Name,20,Paper,true,true);
            Text(x+314,86,110,43,u.Hp+" / "+u.Max,20,color,true);
            Fill(x+14,129,403,6,Edge,3);
            Fill(x+14,129,403f*u.Hp/u.Max,6,color,3);
            if(valid)
            {
                Box(p.x-82,p.y-100,164,200,Fade(Gold,0.22f),Gold,4,30);
                Hit(p.x-82,p.y-100,164,200,()=>Act(enemy,-1,-1),SpellTip(u));
                Hit(x,86,431,57,()=>Act(enemy,-1,-1),SpellTip(u));
            }
            else if(enemy)
            {
                string info=F.Plan.name+"\n"+string.Join(", ",F.Opponent.deck.Select(e=>c.enemyCards.First(a=>a.id==e.card).name+" ×"+e.copies));
                Hit(x,86,431,57,null,info);
                Hit(p.x-80,p.y-90,160,180,null,info);
            }
            DrawUnit(u);
        }

        void DrawUnit(Unit u)
        {
            Vector2 pos=Point(u);
            float size=u.General?165:Mathf.Min(124,CellWidth-5,CellHeight-8);
            float dir=u.Hostile?-1:1;
            float t=BeatTime;
            bool active=current?.Source==u && current.Target!=null;
            float pulse=Mathf.Sin(Time.unscaledTime*3.4f+u.Row*3+u.Col+dir);
            float tilt=1.6f*pulse;
            if(active)
            {
                if(u.Role=="melee")
                {
                    float dash=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-0.12f)*2.8f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-0.6f)*2.5f)));
                    var origin=pos;
                    pos=Vector2.Lerp(pos,Point(current.Target)-Vector2.right*dir*84,dash);
                    var streak=u.Hostile?Red:Mint;
                    if (t>0.14f && t<0.68f)
                    {
                        for(int i=1;i<=9;i++)
                        {
                            float off=i*0.059f;
                            var ghost=Vector2.Lerp(pos,origin,off);
                            ghost.y-=18*Mathf.Sin((t-off*0.3f)*Mathf.PI);
                            var prior=GUI.color;
                            GUI.color=Fade(streak,0.23f*(1-i/10f));
                            Tile(fighters,Sprite(u),new Rect(ghost.x-size/2,ghost.y-size*0.57f,size,size),u.Hostile);
                            GUI.color=prior;
                            float lift=26*Mathf.Sin(i*8.3f);
                            var line=ghost+Vector2.up*lift;
                            Line(line-Vector2.right*dir*(72-i*4),line,Fade(streak,(1-i/10f)*0.86f),3);
                        }
                    }
                    pos.y-=Mathf.Sin(t*Mathf.PI)*18;
                }
                tilt+=dir*18*Mathf.Sin(t*Mathf.PI*2-Mathf.PI);
            }
            if(current!=null && snapshot.TryGetValue(u,out int old) && old>u.Hp)
                pos.x-=dir*Mathf.Max(0,Mathf.Sin((t-0.5f)*Mathf.PI*2))*19;
            float floor=pos.y+size*0.28f;
            Fill(pos.x-size*0.37f,floor-8,size*0.74f,17,Fade(Color.black,0.38f),10);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(tilt,new Vector2(pos.x,floor));
            float scale=current?.Target==u && !snapshot.ContainsKey(u)?Mathf.Min(1,t*3):1;
            size*=scale;
            if(u.Type?.id=="cage")
            {
                float x=pos.x-35, y=floor-86;
                Box(x,y,70,68,Ink,Gold,3,9);
                Tile(fighters,7,new Rect(x+9,y+6,52,55),true);
                for(int bar=1;bar<=4;bar++)
                {
                    Fill(x+bar*14-3,y+3,6,62,Ink);
                    Fill(x+bar*14-2,y+3,3,62,Dim);
                }
                Box(x-3,y+6,76,7,Dim,Ink);
                Box(x-3,y+51,76,7,Dim,Ink);
                Box(x+26,y+36,18,16,Gold,Ink,1,3);
                Fill(x+33,y+40,4,8,Ink,2);
            }
            else if(u.Role=="wall" || u==F.Hero && run.School.healing)
                CoreArt(u.Role=="wall"?5:6,pos.x-size/2,floor-size*0.92f-3*pulse,size);
            else Tile(fighters,Sprite(u),new Rect(pos.x-size/2,floor-size*0.86f-3*pulse,size,size),u.Hostile);
            GUI.matrix=matrix;
            if(!u.General)
            {
                var tint=u.Hostile?Red:Mint;
                string role=u.Type?.id=="rose"?"Роза":u.Type?.id=="maw"?"Цветок":
                    u.Type?.id=="collector"?"Сборщик":u.Type?.id=="spear"?"Копьё":u.Name.Split(' ','-')[0];
                Box(pos.x-80,floor-25,67,23,Ink,tint,1,6);
                Text(pos.x-80,floor-25,67,23,role,14,tint,true);
                float hp=t<0.5f && current!=null && snapshot.TryGetValue(u,out int prev)?prev:u.Hp;
                Box(pos.x-44,floor+1,88,26,Ink,Edge);
                Text(pos.x-43,floor,42,26,u.Attack.ToString(),17,Gold,true);
                Text(pos.x+1,floor,42,26,hp.ToString(),17,u.Hostile?Red:Mint,true);
                Fill(pos.x-38,floor+24,76*Mathf.Clamp01(hp/Mathf.Max(1,u.Max)),3,u.Hostile?Red:Mint);
            }
            string status=Status(u);
            if(status.Length>0)
            {
                Fill(pos.x-58,pos.y-size*0.55f,116,22,Ink,7);
                Text(pos.x-58,pos.y-size*0.55f,116,22,status,14,Paper,true);
            }
        }

        void SignalTrail(Vector2 from, Vector2 to, Color hue, float t)
        {
            float rise = Mathf.Min(80, Vector2.Distance(from, to) * 0.27f);
            // Световая нить остаётся между источником и целью до конца импульса.
            var last = from;
            for (int i = 1; i <= 16; i++)
            {
                float f = i / 16f * Mathf.Clamp01(t * 1.64f);
                var next = Vector2.Lerp(from, to, f) - Vector2.up * (rise * 4 * f * (1 - f));
                Line(last, next, Fade(hue, 0.35f * (1 - t)), 9);
                Line(last, next, Fade(Paper, 0.85f * (1 - t)), 2);
                last = next;
            }
            for (int i = 17; i >= 0; i--)
            {
                float k = t * 1.64f - i * 0.016f;
                if (k < 0 || k > 1) continue;
                var p = Vector2.Lerp(from, to, k) - Vector2.up * (rise * 4 * k * (1 - k));
                float r = 10 - i * 0.5f;
                Fill(p.x - 2*r, p.y - 2*r, 4*r, 4*r, Fade(hue, 0.12f), 2*r);
                Fill(p.x - r, p.y - r, 2*r, 2*r, Fade(hue, 0.82f), r);
                if (i < 4) Fill(p.x - r/2, p.y - r/2, r, r, Paper, r/2);
            }
        }

        void SignalLabel(Vector2 p, string label, Color hue, float t)
        {
            float k = Mathf.Clamp01((t - 0.4f) / 0.6f);
            if (k <= 0) return;
            float r = 32 + Mathf.Sqrt(k) * 43;
            GUI.DrawTexture(new Rect(p.x-r,p.y-r,r*2,r*2),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,Fade(hue,1-k),6*(1-k),r);
            float y = p.y - 12 - k * 24;
            Box(p.x - 62, y, 124, 34, Ink, hue, 2, 9);
            Text(p.x - 61, y, 122, 34, label, 18, hue, true);
        }

        void DrawSignal(float t)
        {
            var leader = Point(F.Boss);
            if(current.Signal==BattleSignal.Release)
            {
                var cell=Point(current.Target);
                Sparks(cell,t,Gold,-1);
                SignalLabel(cell,"На свободе",Gold,t);
                return;
            }
            if(current.Signal==BattleSignal.Backlash)
            {
                SignalTrail(Point(current.Source),leader,Red,t);
                SignalLabel(leader,"−"+c.prison.backlash,Red,t);
                return;
            }
            if(current.Signal==BattleSignal.Feed)
            {
                SignalLabel(Point(current.Target),"Еда и щит",Mint,t);
                return;
            }
            if(current.Signal==BattleSignal.Chains)
            {
                foreach(var unit in F.Field.Line(false,current.Lane))
                {
                    SignalTrail(leader,Point(unit),Gold,t);
                    SignalLabel(Point(unit),"Цепи",Gold,t);
                }
                return;
            }
            bool channel = current.Signal == BattleSignal.Channel;
            bool weaken = current.Signal == BattleSignal.Weaken;
            bool guard = current.Signal == BattleSignal.Guard;
            Color hue = channel ? Hex("CE98FF") : weaken ? Red : guard ? Mint : Gold;
            foreach (var u in F.Field.Side(!weaken))
            {
                if (current.Lane>=0 && u.Row!=current.Lane) continue;
                var p = Point(u);
                if (channel)
                {
                    if (u.Growth > 0) SignalTrail(p, leader, hue, t);
                    continue;
                }
                SignalTrail(leader, p, hue, t);
                if (guard) continue; // Изменение здоровья уже показывает DrawAction.
                string label = weaken ? "Атака −" + c.combat.weaken : "Атака +" + c.enemyCards.First(a => a.id == "rally").damageBonus;
                SignalLabel(p, label, hue, t);
            }
            if (channel) SignalLabel(leader, "Магия +" + F.EnemyMagic, hue, t);
        }

        void DrawAction(float t)
        {
            if (current.Signal != BattleSignal.None) DrawSignal(t);
            if (current.Signal==BattleSignal.Backlash) return;
            var src=current.Source;
            var dst=current.Target;
            float launch=Mathf.Clamp01(t*2);
            if(src!=null && dst!=null)
            {
                var a=Point(src);
                var b=Point(dst);
                bool heal=snapshot.TryGetValue(dst,out int hp) && dst.Hp>hp;
                var hue=heal?Mint:src.Hostile?Hex("FF5467"):Gold;
                if(src.Role=="melee")
                {
                    float dir=src.Hostile?-1:1;
                    for(int i=0;i<25;i++)
                    {
                        float f=t*3.4f-1.16f-i*0.027f;
                        if(f<0 || f>1) continue;
                        float angle=(f-0.5f)*3.7f;
                        Vector2 p=b+new Vector2(dir*(Mathf.Cos(angle)*85-56),Mathf.Sin(angle)*76);
                        float radius=15-i*0.55f;
                        Fill(p.x-radius,p.y-radius,radius*2,radius*2,Fade(hue,0.5f),radius);
                        Fill(p.x-radius/2,p.y-radius/2,radius,radius,Paper,radius/2);
                    }
                }
                else if(t<0.55f)
                {
                    for(int i=19;i>=0;i--)
                    {
                        float q=Mathf.Max(0,launch-i*0.018f);
                        Vector2 p=Vector2.Lerp(a,b,q)-Vector2.up*Mathf.Sin(q*Mathf.PI)*57;
                        float r=(20-i)*(src.General?0.92f:0.53f);
                        Fill(p.x-r,p.y-r,r*2,r*2,Fade(hue,0.64f),r);
                        Fill(p.x-r*0.45f,p.y-r*0.45f,r*0.9f,r*0.9f,Paper,r);
                        if(i==0 && src.General) Tile(items,heal?15:14,new Rect(p.x-25,p.y-25,50,50));
                    }
                }
            }
            if(t<0.48f) return;
            float k=(t-0.48f)/0.52f;
            bool burst=false;
            foreach(var pair in snapshot)
            {
                int delta=pair.Key.Hp-pair.Value;
                if(delta==0) continue;
                burst=true;
                Sparks(Point(pair.Key),k,delta>0?Mint:src==null?Color.green:Red,delta);
            }
            if(!burst && dst!=null) Sparks(Point(dst),k,Mint,0);
        }

        void Sparks(Vector2 p,float k,Color color,int amount)
        {
            float radius=20+85*Mathf.Sqrt(k);
            var glow=amount>0?Mint:amount==0?Gold:Hex("FF803E");
            for(int ring=0;ring<10;ring++)
            {
                float r=radius*(1.28f-0.1f*ring);
                Fill(p.x-r,p.y-r,r*2,r*2,Fade(glow,0.09f*(1-k)),r);
            }
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4+0.24f;
                var ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                for(int part=0;part<8;part++)
                {
                    float extent=(i%2==0?116:78)*(1-k)*(1-k);
                    Line(p+ray*(part*extent/8),p+ray*((part+1)*extent/8),Fade(Paper,1-k),14-part*1.8f);
                }
            }
            GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,2*radius,2*radius),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,Fade(Paper,1-k),7*(1-k),radius);
            for(int i=0;i<20;i++)
            {
                float angle=i*2.4f;
                var ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                Vector2 end=p+ray*radius*(0.6f+0.2f*(i%5))+Vector2.up*k*k*31;
                Line(end-ray*(1-k)*32,end,Fade(i%2==0?color:Paper,1-k*k),i%3+2);
            }
            if(amount==0) return;
            string label=(amount>0?"+":"")+amount;
            float y=Mathf.Max(124,p.y-113-49*k);
            Fill(p.x-38,y+3,76,48,Fade(Ink,0.8f),18);
            Text(p.x-48,y+3,100,56,label,43,Ink,true);
            Text(p.x-50,y,100,56,label,42,amount>0?Mint:Paper,true);
        }
    }
}
