using System;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        const string ProfileKey="Garden.Profile.v1";
        Profile profile;
        Item[] resultItems;
        bool selecting,revealDruid,revealPrestige,skipResults;
        float resultTime;

        void LoadProfile()
        {
            profile=new Profile();
            if (isolatedGuide || !PlayerPrefs.HasKey(ProfileKey)) return;
            try
            {
                var saved=JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(ProfileKey));
                if (saved!=null)
                {
                    profile=saved;
                    profile.maxPrestige=Mathf.Clamp(profile.maxPrestige,0,c.prestige.Length-1);
                    int index=Array.FindIndex(c.schools,s=>s.id==saved.selected && saved.CanPlay(s));
                    if (index>=0) schoolIndex=index;
                }
            }
            catch (ArgumentException) { Debug.LogWarning("Не удалось прочитать профиль сада"); }
        }

        void SaveResult()
        {
            if (sample || practice) return;
            bool victory=profile.RecordVictory(run);
            if (profile.Complete(run) || victory) SaveProfile();
        }

        void SaveProfile()
        {
            if (isolatedGuide) return;
            PlayerPrefs.SetString(ProfileKey,JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }

        void SelectSchool(int index)
        {
            if (!profile.CanPlay(c.schools[index])) return;
            schoolIndex=index;
            profile.selected=c.schools[index].id;
            SaveProfile();
            selecting=false;
            if (c.schools[index].healing) OpenLesson(Lesson.Druid);
        }

        string ProgressLabel(int xp)
        {
            var rules=c.progression;
            int n=rules.Level(xp);
            if (n==rules.maxLevel) return "Максимум   ·   "+xp+" опыта";
            int start=rules.Threshold(n);
            return (xp-start)+" / "+(rules.Threshold(n+1)-start)+" опыта";
        }

        void ExperienceBar(float x,float y,float width,int xp)
        {
            var rules=c.progression;
            int n=rules.Level(xp);
            int start=rules.Threshold(n);
            float fraction=n==rules.maxLevel?1f:(xp-start)/(float)(rules.Threshold(n+1)-start);
            Text(x,y,width,39,"Уровень "+n+"    ·    "+ProgressLabel(xp),23,Paper,true);
            Fill(x,y+47,width,14,Edge,7);
            Fill(x,y+47,width*fraction,14,Mint,7);
            for(int i=1;i<=rules.maxLevel;i++)
                Fill(x+(i-1)*width/rules.maxLevel,y+71,width/rules.maxLevel-4,5,i<=n?Gold:Edge,2);
        }

        void PortraitGarden(bool druid,float x,float y)
        {
            float t=Time.unscaledTime;
            for(int i=0;i<18;i++)
            {
                float f=Mathf.Repeat(i*0.61f+t*0.2f,1);
                float left=x+Mathf.Sin(i*7f+t)*32+(i%2==0?1:-1)*(92+i%5*11);
                float top=y+76-f*151;
                Color tone=Fade(druid?Mint:Gold,Mathf.Sin(f*Mathf.PI));
                if (druid)
                {
                    Line(new Vector2(left,top+14),new Vector2(left+4,top),tone);
                    Fill(left-3,top+5,9,5,tone,3);
                    Fill(left+4,top,9,6,tone,3);
                }
                else
                {
                    Fill(left,top,6,6,tone,3);
                    Line(new Vector2(left,top+8),new Vector2(left-3,top+15),tone);
                }
            }
            CoreArt(druid?6:7,x-92,y-92,184);
        }

        // Между отрезками заполнения задерживаемся на каждом полученном уровне.
        int AnimatedExperience(RunScore score,out int card)
        {
            card=0;
            if (skipResults || score.Before==score.After) return score.After;
            float t=resultTime;
            var rules=c.progression;
            int xp=score.Before;
            while (xp<score.After)
            {
                int next=rules.Level(xp)+1;
                int end=Math.Min(score.After,rules.Threshold(next));
                if (t<1f) return Mathf.FloorToInt(Mathf.Lerp(xp,end,t));
                t-=1f;
                if (end==rules.Threshold(next))
                {
                    if (t<1.6f) { card=next; return end; }
                    t-=1.6f;
                }
                xp=end;
            }
            return xp;
        }

        void End()
        {
            SaveResult();
            var score=run.Score;
            if (resultItems==null)
            {
                resultItems=Profile.Collection(c,run.School);
                resultTime=0;
                skipResults=false;
                revealDruid=score.NewDruid;
                revealPrestige=score.NewPrestige!=null;
            }
            if (!Reading) resultTime+=Time.unscaledDeltaTime;
            int xp=AnimatedExperience(score,out int card);
            bool playing=xp<score.After || card!=0;
            if (!playing && revealDruid)
            {
                Box(318,130,804,640,Ink,Mint,2,24);
                PortraitGarden(true,720,277);
                Text(395,401,650,65,"Открыт Друид",46,Mint,true);
                Text(395,480,650,110,"Ты освободил сад за Хранительницу. Теперь можно начать новый забег с живицей и магией исцеления.",25,Paper);
                Button(530,634,380,70,revealPrestige?"Следующая награда":"К итогам",()=>revealDruid=false,true);
                return;
            }
            if (!playing && revealPrestige)
            {
                var mode=score.NewPrestige;
                Box(318,130,804,640,Ink,Gold,2,24);
                Text(360,180,720,50,"Новая сложность для обеих школ",24,Paper,true);
                Text(360,242,720,82,mode.name,52,Gold,true);
                Text(384,348,672,118,EnemyPreview(mode),24,Paper);
                Text(360,482,720,46,"Опыт персонажа +"+(mode.xp-100)+"%",27,Mint,true);
                Text(360,532,720,48,ExperiencePreview(mode),22,Paper);
                Button(530,634,380,70,"К итогам",()=>revealPrestige=false,true);
                return;
            }
            bool won=run.Phase==Phase.Victory;
            Box(48,42,590,714,Ink,Edge,2,22);
            Box(662,42,730,714,Ink,Edge,2,22);
            PortraitGarden(run.School.healing,343,145);
            Text(75,239,536,56,won?"Сад освобождён":"Генерал пал",39,won?Gold:Red,true);
            Text(75,297,536,37,run.School.name+"   ·   "+run.Mode.name+"   ·   "+xp+" опыта всего",21,Dim);
            int row=0;
            foreach(var room in c.encounters)
            {
                float y=354+row++*39;
                int wins=score.Wins(room.room);
                string name=room.room=="normal"?"Обычные бои":room.room=="elite"?"Элита":"Босс";
                Text(96,y,300,38,name+"   × "+wins,21,Paper,false,true);
                Text(420,y,160,38,"+"+wins*run.Mode.Experience(room)+" опыта",20,Dim);
            }
            Fill(94,479,496,1,Edge);
            Text(90,490,505,52,"+"+score.Experience+" опыта     ·     "+score.Dust+" пыли за бои",24,Gold,true);
            ExperienceBar(94,551,497,xp);
            Text(92,655,502,73,"Опыт персонажа сохранён. Основы карт в новом забеге начнут с первого уровня.",19,Dim);
            Collection(score,xp,card);
            if (playing) Button(481,787,478,68,"Пропустить анимацию",()=>skipResults=true,true);
            else
            {
                Button(530,787,425,68,"Выбрать персонажа",()=>{menu=selecting=true;},true);
                Button(985,787,352,68,"В меню",()=>menu=true);
            }
        }

        void Collection(RunScore score,int xp,int card)
        {
            int before=c.progression.Level(score.Before),level=c.progression.Level(xp);
            float y=63;
            for(int section=0;section<3;section++)
            {
                int from=section==0?before:section==1?0:level;
                int to=section==0?level:section==1?before:resultItems.Length;
                string heading=section==0?"Открыто за забег":section==1?"Уже доступно":"Под замком";
                Text(696,y,650,46,heading+"    ·    "+(to-from),24,section==0?Gold:Paper,true,true);
                y+=49;
                for(int i=from;i<to;i++)
                {
                    var item=resultItems[i];
                    bool locked=i>=level;
                    bool focus=i+1==card || level==before && i==level;
                    Box(693,y,666,46,focus?Hex("2B4B42"):Panel,focus?Gold:Edge);
                    GUI.color=locked?new Color(0.13f,0.2f,0.22f):Color.white;
                    IconItem(item,702,y+2,42,42);
                    GUI.color=Color.white;
                    Text(756,y,312,46,"Ур. "+(i+1)+"   "+item.Name,18,locked?Dim:Grades[item.Grade],true,true);
                    string status=locked?"Ещё "+(c.progression.Threshold(i+1)-xp)+" опыта":
                        c.rarities[item.Grade].id=="legendary"?"После босса со следующего забега":item.Spell!=null?"В наградах со следующего забега":"В лавке со следующего забега";
                    Text(1070,y,280,46,status,16,focus?Gold:Dim);
                    Hit(693,y,666,46,null,item.Name+"\n"+(item.Spec==null?item.Details:item.Spec.perks[0].text));
                    y+=51;
                }
            }
            if (card==0) return;
            var reward=resultItems[card-1];
            Box(692,274,669,226,Ink,Gold,3,14);
            IconItem(reward,714,321,124,124);
            Text(854,291,480,48,"Уровень "+card+"   ·   "+reward.Name,25,Gold,true,true);
            Text(854,345,480,125,reward.Spec==null?reward.Details:reward.Spec.perks[0].text,21,Paper,false,true);
        }
    }
}
