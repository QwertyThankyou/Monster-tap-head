using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        Deal eventDeal;
        readonly List<Item> offerings = new List<Item>();
        Card eventTarget, eventViewer;
        int answerOffset, offeringPage;
        float eventTouchStart;

        void ResetEvent()
        {
            answerOffset=0;
            CancelAnswer();
        }

        void CancelAnswer()
        {
            eventViewer=eventTarget=null;
            eventDeal=null;
            offerings.Clear();
            offeringPage=0;
        }

        bool CancelEvent()
        {
            if (eventViewer!=null) eventViewer=null;
            else if (eventDeal!=null && !run.Meeting.Resolved) CancelAnswer();
            else return false;
            return true;
        }

        void EventScreen()
        {
            var meeting=run.Meeting;
            if (input.Touch && input.Pressed) eventTouchStart=Time.unscaledTime;
            Fill(0,0,W,H,Fade(Ink,0.76f));
            Text(32,16,584,54,"Здоровье  "+run.Health+" / "+c.run.health+"     ·     Пыль  "+run.Dust,24,Paper,true,true);
            Button(1255,20,155,48,"Меню",()=>quit=true);
            EventPicture(meeting.Spec.id);
            Text(36,565,596,82,meeting.Spec.title,36,Gold,true);
            if (!meeting.Resolved && eventViewer==null)
                Button(154,688,360,60,"Посмотреть карты",()=>eventViewer=eventTarget??run.Cards[0]);

            if (eventViewer!=null) { EventCard(); return; }
            Box(666,92,746,774,Ink,Edge,1,20);
            if (meeting.Resolved)
            {
                if (meeting.Reward!=null) EventItem(meeting.Reward,971,162,136);
                if (eventDeal!=null && eventDeal.Chance<100)
                    Text(704,316,670,54,"Бросок  "+meeting.Roll+"   /   успех до "+eventDeal.Chance+" включительно",22,Gold,true);
                Text(708,380,662,248,meeting.Result,28,Paper,true);
                Button(855,735,368,68,"Дальше",()=>{ResetEvent();run.Continue();},true);
                return;
            }
            if (eventDeal!=null) { ConfirmAnswer(); return; }

            Text(698,112,682,122,meeting.Spec.story,24,Paper,false,true);
            var choices=meeting.Choices;
            int count=choices.Length-1;
            // Уход остаётся видимым и при длинном списке ролей на мельнице.
            const int visible=3;
            if (count>visible)
            {
                answerOffset=Mathf.Clamp(answerOffset+EventScroll(),0,count-visible);
                Button(696,244,66,44,"<",answerOffset>0?()=>answerOffset--:null);
                Text(770,244,538,44,"Ответы  "+(answerOffset+1)+"–"+(answerOffset+visible)+" из "+count,18,Dim);
                Button(1316,244,66,44,">",answerOffset<count-visible?()=>answerOffset++:null);
            }
            float top=count>visible?302:250;
            float step=(742-top)/Mathf.Clamp(count,1,visible);
            for (int i=0;i<visible && answerOffset+i<count;i++)
                Answer(choices[answerOffset+i],top+i*step,step-12);
            Answer(choices[count],748,90);
        }

        int EventScroll() => Reading ? 0 : input.Wheel>0 ? -1 : input.Wheel<0 ? 1 : input.PageStep;

        bool EventClick(Rect bounds) => input.Touch
            ? Tapped(bounds) && Time.unscaledTime-eventTouchStart<0.45f
            : input.Pressed;

        void Answer(Deal deal,float y,float h)
        {
            bool enabled=string.IsNullOrEmpty(deal.Reason);
            bool hot=enabled && eventDeal==null && Over(692,y,694,h);
            Box(692,y,694,h,hot?Hex("234944"):enabled?Panel:Ink,hot?Gold:Edge,hot?2:1,13);
            float left=712, right=1366;
            if (deal.Chance<100)
            {
                float cy=y+h/2;
                Box(724,cy-37,36,36,Gold,Paper,1,7);
                for (int i=-1;i<=1;i++)
                {
                    Fill(739+i*9,cy-22+i*9,6,6,Ink,3);
                    if (i!=0) Fill(739+i*9,cy-22-i*9,6,6,Ink,3);
                }
                Text(704,cy+3,76,34,deal.Chance+"%",21,Gold,true);
                left=790;
            }
            if (deal.Consolation!=null) { right-=86; EventItem(deal.Consolation,right,y+h/2-36,72); }
            if (deal.Prize!=null) { right-=86; EventItem(deal.Prize,right,y+h/2-36,72); }
            Text(left,y+8,right-left,h-(enabled?16:50),deal.Text,21,enabled?Paper:Dim,true,true);
            if (!enabled) Text(left,y+h-42,right-left,37,deal.Reason,18,Red,true,true);
            else if (hot && EventClick(new Rect(692,y,694,h)))
                pending=()=>eventDeal=deal;
        }

        void ConfirmAnswer()
        {
            var deal=eventDeal;
            Text(698,108,682,54,"Подтвердить выбор?",29,Gold,true,true);
            Answer(deal,178,156);
            if (deal.Count>0)
            {
                Text(698,350,391,48,"Отдать из рюкзака:  "+offerings.Count+" / "+deal.Count,20,Gold,true,true);
                const int pageSize=6;
                offeringPage+=EventScroll();
                Pager(1110,354,266,deal.Items.Length,pageSize,ref offeringPage);
                int index=0;
                foreach (var item in deal.Items.Skip(offeringPage*pageSize).Take(pageSize))
                {
                    float x=696+index%3*232, y=408+index/3*88;
                    index++;
                    bool chosen=offerings.Contains(item);
                    Box(x,y,222,80,chosen?Hex("493430"):Panel,chosen?Red:Edge,chosen?2:1);
                    IconItem(item,x+5,y+6,68,68);
                    Text(x+78,y+4,136,72,(chosen?"− ":"")+item.Name,17,chosen?Red:Grades[item.Grade],true,true);
                    if (!Over(x,y,222,80)) continue;
                    EventDescription(item);
                    if (!EventClick(new Rect(x,y,222,80))) continue;
                    if (!offerings.Remove(item))
                    {
                        if (deal.Count==1) offerings.Clear();
                        if (offerings.Count==deal.Count) { Message("Сначала сними отметку с выбранной вещи."); continue; }
                        offerings.Add(item);
                    }
                }
                Text(698,586,682,58,string.Join("   ·   ",offerings.Select(i=>"− "+i.Name)),19,Red,true,true);
            }
            if (deal.Cards.Length>0)
                Button(696,653,686,60,eventTarget==null?"Выбрать карту для расширения":
                    CardTitle(eventTarget)+"   ·   Изменить выбор",()=>eventViewer=eventTarget??deal.Cards[0]);
            bool ready=offerings.Count==deal.Count && (deal.Cards.Length==0 || eventTarget!=null);
            Text(698,721,682,50,deal.Chance<100?"При неудаче цена тоже будет списана.":"Другие ответы закроются.",19,Dim);
            Button(696,780,320,60,"Передумать",CancelAnswer);
            Button(1040,780,342,60,"Подтвердить",ready?()=>
            {
                if (!run.Accept(deal,offerings.ToArray(),eventTarget))
                    Message("Не удалось провести сделку. Проверь выбор.");
            }:null,true);
        }

        void EventCard()
        {
            var card=eventViewer;
            int index=run.Cards.IndexOf(card);
            void Browse(int delta) => eventViewer=run.Cards[(index+delta+run.Cards.Count)%run.Cards.Count];
            int step=EventScroll();
            if (step!=0) { Browse(step); card=eventViewer; index=run.Cards.IndexOf(card); }
            Box(666,92,746,774,Ink,Edge);
            Button(694,114,62,52,"<",()=>Browse(-1));
            Button(1322,114,62,52,">",()=>Browse(1));
            Text(764,114,550,52,CardTitle(card)+"   ·   "+(index+1)+" / "+run.Cards.Count,24,Paper,true);
            float s=450f/card.Side;
            for (int row=0;row<card.Side;row++)
                for (int col=0;col<card.Side;col++)
                    Box(696+col*s,188+row*s,s-2,s-2,Panel,Edge,1,5);
            foreach (var piece in card.Gear)
            {
                float x=696+piece.X*s, y=188+piece.Y*s, w=piece.Width*s-2, h=piece.Height*s-2;
                Box(x,y,w,h,Panel,Grades[piece.Grade],2);
                IconItem(piece,x,y,w,h);
                if (Over(x,y,w,h)) EventDescription(piece);
            }
            CardArt(card,1170,188,208,158);
            Text(1160,354,228,58,card.Side+"×"+card.Side,23,Gold,true);
            Text(1160,420,228,106,card.Core==null?"Нет основы":CoreInfo(card.Core),18,Dim);
            if (card.Crystal!=null) EventItem(card.Crystal,1228,540,92);
            Text(694,650,690,60,Summary(card),21,Mint,true);
            bool pick=eventDeal!=null && eventDeal.Cards.Length>0;
            bool valid=pick && eventDeal.Cards.Contains(card);
            Text(694,712,690,50,!pick?"Только просмотр":valid?"Карту можно расширить":"Эта карта не подходит для сделки",19,valid?Mint:Dim);
            Button(694,780,pick?320:690,60,"Назад",()=>eventViewer=null);
            if (pick) Button(1040,780,344,60,"Выбрать карту",valid?()=>{eventTarget=card;eventViewer=null;}:null,true);
        }

        void EventItem(Item item,float x,float y,float size)
        {
            Box(x,y,size,size,Ink,Grades[item.Grade],2);
            IconItem(item,x+3,y+3,size-6,size-6);
            if (Over(x,y,size,size)) EventDescription(item);
        }

        // Обычная подсказка слева, без команд магазина и подсветки рабочей сетки.
        void EventDescription(Item item)
        {
            var previous=editing;
            var priorPreview=preview;
            try
            {
                editing=eventViewer??run.Cards[0];
                preview=null;
                var matrix=GUI.matrix;
                GUI.BeginGroup(new Rect(28,92,612,458));
                try
                {
                    GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(-664*612f/746,-92,0),
                        Quaternion.identity,new Vector3(612f/746,1,1));
                    Describe(item,false);
                }
                finally { GUI.matrix=matrix; GUI.EndGroup(); }
                if (!input.Terms)
                {
                    Fill(36,480,596,64,Ink);
                    Text(44,480,580,58,"Только просмотр     ·     Alt  эффекты",18,Dim);
                }
            }
            finally { editing=previous; preview=priorPreview; }
        }

        // Миниатюры в общей латунной оправе. Локальный ноль — центр медальона.
        void EventPicture(string id)
        {
            Box(28,92,612,458,Ink,Gold,2,20);
            GUI.DrawTexture(new Rect(36,100,596,442),garden,ScaleMode.ScaleAndCrop);
            Fill(36,100,596,442,Fade(Ink,0.43f));
            var saved=GUI.matrix;
            var center=saved*Matrix4x4.Translate(new Vector3(334,321,0));
            float time=Time.unscaledTime;
            Color bronze=Hex("976233"), jade=Hex("26695E"), amber=Hex("D59343");
            void Turn(float degrees) => GUI.matrix=center*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees));
            void Stroke(float x,float y,float u,float v,Color color,float width=3) =>
                Line(new Vector2(x,y),new Vector2(u,v),color,width);
            void Round(float x,float y,float r,Color color) => Fill(x-r,y-r,2*r,2*r,color,r);
            void Gem(float x,float y,float r)
            {
                Round(x,y,r+3,bronze);
                Round(x,y,r,Mint);
                Round(x-r/3,y-r/3,r/3,Paper);
            }
            Turn(0);
            Round(0,0,199,Fade(Ink,0.8f));
            Box(-188,-188,376,376,Fade(jade,0.25f),Gold,2,188);
            Box(-164,-164,328,328,Fade(Ink,0.55f),bronze,2,164);
            for (int i=0;i<48;i++)
            {
                Turn(i*7.5f);
                if (i%4==0) Gem(0,-176,5);
                else Fill(-1,-181,2,10,amber);
            }
            Turn(0);
            float drift=Mathf.Sin(time*1.5f);
            switch (id)
            {
                case "bell":
                    Turn(5*drift);
                    Box(-22,-120,44,52,Ink,Gold,7,22);
                    Box(-72,-92,144,162,amber,bronze,6,70);
                    Fill(-67,-20,134,84,amber);
                    Fill(-48,-60,16,114,Gold,8);
                    Fill(-70,12,140,8,bronze);
                    Box(-96,44,192,32,Gold,bronze,4,16);
                    for (int i=0;i<3;i++) Box(-8,73+14*i,16,20,Ink,Gold,3,8);
                    Gem(0,121,9);
                    Gem(0,-13,17);
                    break;
                case "mill":
                    for (int i=0;i<4;i++)
                    {
                        Turn(90*i+time*10);
                        Box(-42,-128,42,98,amber,Gold,3,5);
                        for (int n=0;n<5;n++) Fill(-40,-114+n*18,40,3,bronze);
                        Fill(-5,-139,10,140,Gold,4);
                    }
                    Gem(0,0,25);
                    break;
                case "binder":
                case "springwell": case "scrolls":
                    for (int sign=-1;sign<=1;sign+=2)
                    {
                        Turn(sign*(id=="binder"?5:14));
                        float x=sign<0?-110:0;
                        Box(x,-76,110,164,Paper,bronze,5);
                        for (int row=0;row<6;row++) Fill(x+16,-46+row*17,78-row%3*9,4,amber,2);
                        if (id=="scrolls") SampleItem(run.School.scroll,x+4,-51,102);
                    }
                    Turn(0);
                    Gem(0,0,16);
                    break;
                case "pharmacy":
                    Round(-46,-66,61,Paper);
                    Round(-21,-83,51,Panel);
                    Box(-34,-68,68,90,jade,Mint,4);
                    Box(-42,-82,84,28,amber,Gold,3);
                    Box(-83,-37,166,158,jade,Mint,5,79);
                    Round(0,50,58,Mint);
                    Fill(-32,41,64,18,jade,4);
                    Fill(-9,18,18,64,jade,4);
                    break;
                case "clock":
                    for (int k=0;k<12;k++)
                    {
                        Turn(30*k);
                        Fill(-13,-126,26,26,amber,4);
                    }
                    Box(-110,-110,220,220,Panel,Gold,8,110);
                    Turn(-62);
                    Fill(-6,-70,12,76,Gold,5);
                    Turn(6*time);
                    Fill(-3,-96,6,118,Mint,3);
                    Gem(0,0,12);
                    break;
                case "observatory": case "glass":
                    for (int i=0;i<8;i++)
                    {
                        Turn(45*i);
                        Box(-24,-138,48,112,i%2==0?jade:Hex("385E8A"),Gold,3,24);
                    }
                    Turn(0);
                    SampleItem("crystal_target",-84,-84,168);
                    break;
                case "market":
                    Stroke(-124,-36,124,-36,Gold,6);
                    Stroke(0,-98,0,100,Gold,6);
                    Fill(-60,94,120,10,amber,5);
                    Gem(0,-36,13);
                    SampleItem("sword",-136,-39,112);
                    SampleItem(run.School.scroll,24,-39,112);
                    break;
                case "tailor":
                    SampleItem("armor",-108,-108,216);
                    Turn(34);
                    Stroke(77,-94,77,92,Paper,6);
                    Box(69,-104,16,32,Ink,Gold,4,8);
                    break;
                case "nest":
                    SampleItem("bow",-116,-126,232);
                    for (int i=-2;i<=2;i++)
                    {
                        Turn(10*i);
                        Fill(-95,64,190,12,i%2==0?amber:Gold,6);
                    }
                    break;
                case "garden":
                case "graft":
                case "roots":
                    for (int sign=-1;sign<=1;sign+=2)
                    {
                        Stroke(72*sign,108,0,28,bronze,18);
                        Stroke(112*sign,68,0,28,amber,8);
                        Stroke(0,28,64*sign,-66,Gold,12);
                        Round(64*sign,-66,44,jade);
                        Round(95*sign,-30,22,jade);
                        Gem(64*sign,-66,12);
                    }
                    if (id=="garden") CoreArt(1,-74,-84,148);
                    else if (id=="graft") Box(-31,-10,62,49,Paper,bronze,4);
                    else Gem(0,28,19);
                    break;
            }
            Turn(0);
            for (int i=0;i<18;i++)
            {
                float x=(i%2==0?1:-1)*(198+i*37%86);
                float y=193-Mathf.Repeat(i*59+time*14,386);
                Round(x,y,2+i%3,Fade(Gold,0.55f+0.4f*Mathf.Sin(time+i)));
            }
            GUI.matrix=saved;
        }
    }
}
