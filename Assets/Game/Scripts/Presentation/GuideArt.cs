using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        // Миниатюры рисуются из тех же атласов, что и игра. У них нет зон ввода и генератора добычи.
        void GuidePicture(Lesson key,int page)
        {
            switch (key)
            {
                case Lesson.Map: MapPicture(page); break;
                case Lesson.Gear: GearPicture(page); break;
                case Lesson.Spell: SpellPicture(page); break;
                case Lesson.Battle: BattlePicture(page); break;
                case Lesson.Shop: ShopPicture(page); break;
                case Lesson.Rare: RarePicture(page); break;
                case Lesson.Camp: CampPicture(page); break;
                case Lesson.Event: EventPicture(page); break;
                case Lesson.Prestige:
                    for(int i=0;i<c.prestige.Length;i++)
                    {
                        var mode=c.prestige[i];
                        float y=225+i*116;
                        Box(172,y,536,108,Ink,i==profile.maxPrestige?Gold:Edge,2);
                        Text(185,y+3,510,32,mode.name,21,i==profile.maxPrestige?Gold:Paper,true);
                        Text(185,y+36,510,66,page==0?EnemyPreview(mode):ExperiencePreview(mode),18,page==0?Paper:Mint);
                    }
                    break;
                case Lesson.Chest:
                    for(int i=0;i<c.chest.options.Length;i++)
                    {
                        var option=c.chest.options[i];
                        float x=184+176*i;
                        Box(x,274,158,168,Ink,page==0?Gold:Edge,2);
                        if (!menu && run.Treasure!=null) IconItem(run.Treasure.Items[i],x+30,285,98,98);
                        else Tile(items,c.shapes.First(a=>a.id==(i==1?"scroll_damage":"sword")).icon,new Rect(x+30,285,98,98));
                        ChancePreview(x+10,383,138,54,!menu && run.Treasure!=null?run.Treasure.Chance(run.Treasure.Items[i]):option.chance);
                    }
                    Caption(254,482,374,page==0?"Примерить":"Запустить мяч",true);
                    break;
                case Lesson.Results:
                    var school=GuideSchool;
                    int xp=profile.Experience(school);
                    int n=c.progression.Level(xp);
                    var rewards=Profile.Collection(c,school);
                    var reward=rewards[Mathf.Min(n,rewards.Length-1)];
                    IconItem(reward,372,253,132,132);
                    Caption(195,397,490,(n==rewards.Length?"Всё открыто":"Дальше · "+reward.Name),page==1);
                    ExperienceBar(216,476,448,xp);
                    break;
                case Lesson.Druid:
                    CoreArt(6,215,275,177);
                    Arrow(398,367,470,367);
                    if (page==0) Tile(items,c.shapes.First(a=>a.id=="sword").icon,new Rect(474,285,150,150));
                    else CoreArt(3,475,286,148);
                    Caption(195,491,490,page==0?"Живица + оружие":"Душа исцеления → раненый союзник");
                    break;
            }
        }

        void EventPicture(int page)
        {
            var bell=c.events.First(e=>e.id=="bell");
            var chain=bell.answers.First(a=>a.success.prize=="epicNecklace");
            Text(175,241,530,47,bell.title,26,Paper,true);
            Box(242,303,457,179,Ink,page==0?Gold:Edge,2,12);
            Text(255,310,431,42,"Потянуть за цепь",24,Paper,true);
            Text(265,355,410,36,$"Цена: −{chain.hp} здоровья генерала",21,Gold,true,true);
            Text(265,393,410,36,$"Успех ({chain.chance}%): + эпическое ожерелье",21,Mint,true,true);
            Text(265,431,410,36,"Провал: без награды",21,Paper,true,true);
            Caption(242,515,457,"Уйти без потерь и награды",page==1);
            float y=page==0?393:540;
            Arrow(175,y,231,y);
        }

        void Arrow(float x,float y,float endX,float endY)
        {
            var a=new Vector2(x,y);
            var b=new Vector2(endX,endY);
            var dir=(a-b).normalized;
            var side=new Vector2(dir.y,-dir.x);
            for(int layer=0;layer<2;layer++)
            {
                bool dark=layer==0;
                Color color=dark?Ink:Gold;
                float w=dark?10:5;
                Line(a,b,color,w);
                Line(b,b+dir*18+side*12,color,w);
                Line(b,b+dir*18-side*12,color,w);
            }
        }

        void Caption(float x,float y,float width,string label,bool focus=true)
        {
            Box(x,y,width,49,Ink,focus?Gold:Edge,focus?2:1,9);
            Text(x+5,y,width-10,49,label,20,focus?Gold:Paper,true);
        }

        void MiniGrid(float x,float y,int side,float size)
        {
            float s=size/side;
            for(int j=0;j<side;j++)
                for(int i=0;i<side;i++) Box(x+i*s,y+j*s,s-2,s-2,Hex("1A333B"),Edge,1,4);
        }

        void SampleItem(string key,float x,float y,float size)
        {
            Tile(items,c.shapes.First(a=>a.id==key).icon,new Rect(x,y,size,size));
        }

        void MapPicture(int page)
        {
            Vector2[] nodes={new Vector2(441,526),new Vector2(293,408),new Vector2(589,408),new Vector2(441,303)};
            int[] icons={1,4,11,6};
            string[] names={"Бой","Элита","Привал","Босс"};
            for(int i=1;i<=2;i++)
            {
                Line(nodes[0],nodes[i],Gold,3);
                Line(nodes[i],nodes[3],Edge,3);
            }
            for(int i=0;i<nodes.Length;i++)
            {
                float x=nodes[i].x-68,y=nodes[i].y-69;
                bool focus=page==0?i==3:page==1?i==1 || i==2:i==0;
                Box(x,y,136,138,Ink,focus?Gold:Edge,focus?4:1);
                Art(x+9,y+9,118,81,icons[i]);
                Text(x,y+91,136,43,names[i],20,focus?Gold:Paper,true);
            }
            if(page==0) Arrow(615,275,525,287);
            if(page==1) Arrow(384,410,491,410);
            if(page==2) Arrow(267,535,350,535);
        }

        void GearPicture(int page)
        {
            bool heal=GuideSchool.healing;
            if(page==0)
            {
                for(int i=0;i<2;i++)
                {
                    float x=210+252*i;
                    Box(x,308,210,239,Ink,i==0?Gold:Edge,i==0?3:1);
                    Art(x+12,321,186,154,i==0?7:8);
                    Text(x,480,210,56,i==0?"Боец  #1":"Лучница  #2",23,Paper,true);
                }
                Arrow(315,246,315,299);
                return;
            }
            if(page==1)
            {
                MiniGrid(182,264,c.inventory.size,294);
                var shape=c.shapes.First(s=>s.id=="sword");
                float unit=294f/c.inventory.size;
                float w=shape.w*unit,h=shape.h*unit;
                Box(182,264,w,h,Ink,Mint,2);
                Tile(items,shape.icon,new Rect(182+(w-h)/2,264,h,h));
                SampleItem("sword",520,263,157);
                Arrow(506,362,193+w,362);
                var owner=menu?null:run.Cards.FirstOrDefault(a=>a.Gear.Any(i=>i.Base?.id=="sword"));
                int gain=owner?.Gear.First(i=>i.Base?.id=="sword").Damage ?? c.rarities.First().damage;
                int attack=owner?.Create(c).Attack ?? GuideSchool.attack+gain;
                Caption(488,466,220,"Атака   "+(attack-gain)+" → "+attack);
                return;
            }
            CoreArt(heal?1:0,215,270,154);
            Arrow(396,350,480,350);
            Art(501,270,160,154,7);
            Caption(199,463,224,GuideSchool.body);
            Caption(454,463,230,heal?"Нужно оружие":"Может атаковать",false);
        }

        void SpellPicture(int page)
        {
            bool heal=GuideSchool.healing;
            MiniGrid(188,325,c.inventory.spellSize,245);
            CoreArt(heal?3:2,179,241,78);
            Caption(267,256,216,GuideSchool.soul,page==0);
            float s=245f/c.inventory.spellSize;
            var scroll=c.shapes.First(i=>i.id==GuideSchool.scroll);
            Box(188,325,scroll.w*s,scroll.h*s,Ink,page==1?Gold:Edge,2);
            SampleItem(scroll.id,188,325,scroll.w*s);
            Caption(492,346,204,"Кристалл",page==2);
            Box(526,409,132,132,Ink,page==2?Gold:Mint,2);
            SampleItem("crystal_target",532,415,120);
            if(page==0) Arrow(587,279,497,279);
            if(page==1) Arrow(393,466,302,395);
            if(page==2) Arrow(440,476,515,476);
        }

        void BattlePicture(int page)
        {
            GUI.DrawTexture(new Rect(166,239,550,352),arena,ScaleMode.ScaleAndCrop);
            if(page==2)
            {
                Box(266,267,350,295,Ink,Edge);
                Caption(294,287,294,"Существо  •  готово",false);
                Caption(294,346,294,"Магия  •  готова",false);
                Box(294,454,294,74,Gold,Gold);
                Text(294,454,294,74,"Завершить ход",24,Ink,true);
                Arrow(438,405,438,448);
                return;
            }
            Fill(439,272,4,277,Fade(Paper,0.6f));
            Tile(fighters,3,new Rect(175,301,172,184));
            Tile(fighters,!menu && run.Fight!=null?Sprite(F.Boss):4,new Rect(531,301,172,184),true);
            if(page==0)
            {
                Caption(182,497,196,"Твой генерал",false);
                Caption(504,497,196,"Противник");
                Arrow(389,383,543,383);
            }
            else
            {
                Box(336,344,94,116,Fade(Mint,0.42f),Paper,4);
                Text(336,344,94,116,"+",54,Paper,true);
                Caption(226,517,218,"Боец");
                Arrow(378,507,378,468);
            }
        }

        void ShopPicture(int page)
        {
            GUI.DrawTexture(new Rect(166,240,550,349),shelves,ScaleMode.ScaleAndCrop);
            if(page==2)
            {
                Box(192,308,496,223,Ink,Edge);
                Text(206,319,226,48,"РЮКЗАК",21,Gold,true,true);
                Box(214,370,142,137,Panel,Mint,2);
                SampleItem("sword",220,374,130);
                Box(310,370,46,46,Ink,Gold);
                Tile(items,13,new Rect(311,371,44,44));
                Caption(444,367,211,"Распылить");
                Arrow(433,393,366,393);
                return;
            }
            for(int i=0;i<2;i++)
            {
                float y=254+i*163;
                Caption(182,y+45,150,"Снаряжение",page==0);
                SampleItem(i==0?"sword":"bow",358,y,119);
                SampleItem(i==0?"armor":"staff",558,y,119);
                Caption(342,y+101,154,c.shop.prices[0]+" пыли",page==1 && i==0);
                Caption(540,y+101,154,c.shop.prices[0]+" пыли",false);
            }
            if(page==1) Arrow(513,284,455,347);
        }

        void RarePicture(int page)
        {
            float s=308f/c.inventory.size;
            MiniGrid(197,262,c.inventory.size,308);
            var bow=c.shapes.First(a=>a.id=="R01");
            var cape=c.shapes.First(a=>a.id=="R07");
            float x=197+(page==0?s:0),y=262+s;
            Box(x,y,s*bow.w,s*bow.h,Ink,Grades[rareGrade],2);
            SampleItem(bow.id,x+(bow.w-bow.h)*s/2,y,bow.h*s);
            if(page==0)
            {
                Caption(510,330,190,"Повернуть  R");
                Arrow(501,357,x+s*bow.w+14,357);
                return;
            }
            WallMark("left",197,262,308,Gold);
            Caption(517,271,184,"II  +  III");
            Caption(516,501,185,"Левый край");
            Arrow(504,525,199,525);
            if(page==1) return;
            float seam=x+bow.w*s;
            Box(seam,262,cape.w*s,cape.h*s,Ink,Mint,2);
            SampleItem(cape.id,seam+(cape.w-cape.h)*s/2,262,cape.h*s);
            Fill(seam-4,y,8,s*(cape.h-1),Mint);
            Caption(515,383,185,"Связь IV");
            Arrow(506,402,seam+10,y+s/2);
        }

        void CampPicture(int page)
        {
            if(page==0)
            {
                Art(190,282,232,159,11);
                Art(458,282,232,159,7);
                Caption(190,462,232,"Отдохнуть");
                Caption(458,462,232,"Улучшить карту");
                Arrow(307,544,307,518);
                Arrow(573,544,573,518);
                return;
            }
            int small=c.inventory.size,large=c.inventory.upgraded;
            float s=214f/large;
            for(int i=0;i<2;i++)
            {
                int side=i==0?small:large;
                float x=194+i*282;
                MiniGrid(x,261,side,side*s);
                WallMark("right",x,261,side*s,Gold);
                WallMark("bottom",x,261,side*s,Gold);
                var ring=c.shapes.First(a=>a.id=="R09");
                SampleItem(ring.id,x,261+(small-ring.h)*s,ring.w*s);
                Text(x,485,214,44,side+" × "+side,23,Gold,true);
            }
            Arrow(387,351,460,351);
            var lost=menu || run.Phase!=Phase.Camp?null:LostEdges();
            Text(175,529,534,57,lost==null?"Проверь вещи у старых стенок":lost.Length==0?
                "На выбранной карте все связи сохранятся":"Потеряют стенку: "+string.Join(", ",lost),18,Paper,true);
        }
    }
}
