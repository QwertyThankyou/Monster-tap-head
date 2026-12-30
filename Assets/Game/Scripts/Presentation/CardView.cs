using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        bool showPaths, spellPaths;
        Item[][] pathItems;

        void OpenPaths(bool spells)
        {
            spellPaths=spells;
            showPaths=true;
            var loot=new Loot(c,new System.Random(0),menu?c.schools[schoolIndex]:run.School,!menu && run.SecondFloor);
            var ids=spells ? c.artifacts.Where(a=>!string.IsNullOrEmpty(a.path)).Select(a=>a.id) :
                c.equipment.Where(a=>!string.IsNullOrEmpty(a.path)).Select(a=>a.id);
            pathItems=ids.Select(id=>loot.Make(id,0)).GroupBy(PathName).Select(g=>g.ToArray()).ToArray();
        }

        string PathName(Item item) => item.Spell?.path ?? item.Spec?.path;

        string PathHint(string path)
        {
            switch(path)
            {
                case "Яд": return "Каждое попадание добавляет яд. Двойной удар отравляет дважды.";
                case "Двойной удар": return "Ещё одна атака может попасть по следующему врагу на линии.";
                case "Вампиризм": return "Сочетай с рассечением, чтобы лечиться от урона нескольким врагам.";
                case "Маг": return "Выставь бойца до заклинания. Сила магии растёт, пока он жив.";
                case "Рассечение": return "За основной целью достанется и остальным врагам на линии.";
                case "Отравление": return "Сначала сложи заряды свитков. Бомба удвоит весь яд цели.";
                case "Ледяная линия": return "Поставь кристалл в гнездо. Заморозка подействует на всю линию.";
                case "Молния": return "Разряд перескакивает на ближайших врагов за пределами выбранной области.";
                case "Цветение": return "Усиль союзника перед атакой. Лекарь добавит свой бонус.";
                default: return "Поставь бойца под удар. Шипы вернут урон, а кора смягчит попадание.";
            }
        }

        void Paths()
        {
            Fill(0,0,W,H,Fade(Ink,0.93f));
            Button(74,49,188,56,"‹  Назад",()=>showPaths=false);
            Button(482,42,225,65,"Существа",()=>OpenPaths(false),!spellPaths);
            Button(724,42,225,65,"Заклинания",()=>OpenPaths(true),spellPaths);
            Text(75,117,1290,51,"Смешивай свойства разных направлений. Каждый предмет работает отдельно.",21,Dim);
            var owned=new HashSet<string>();
            if(!menu) foreach(var item in run.Bag.Concat(run.Cards.SelectMany(a=>a.Gear.Concat(new[]{a.Crystal}))))
                if(item!=null) owned.Add(item.Shape.id);
            for(int i=0;i<pathItems.Length;i++)
            {
                var group=pathItems[i];
                float y=182+i*135;
                string path=PathName(group[0]);
                var school=spellPaths?c.schools.First(s=>s.id==group[0].Spell.school):null;
                Box(70,y,1300,123,Panel,Edge,1,13);
                Text(93,y+6,482,37,path+(school!=null?"   ·   "+school.name:""),23,Gold,true,true);
                Text(93,y+43,467,74,PathHint(path),18,Paper,false,true);
                for(int j=0;j<group.Length;j++)
                {
                    var item=group[j];
                    float x=596+j*256;
                    bool have=owned.Contains(item.Shape.id);
                    bool hot=Over(x,y+9,247,105);
                    var tone=Grades[item.Grade];
                    Box(x,y+9,247,105,hot?Hex("234245"):Ink,have?Mint:hot?Gold:Edge,have?3:1,10);
                    IconItem(item,x+10,y+28,65,65);
                    Text(x+83,y+17,154,50,item.Name,18,tone,true,true);
                    Text(x+83,y+68,154,35,have?"В отряде":c.rarities[item.Grade].n,16,have?Mint:Dim,false,true);
                    if(hot) tip=item.Name+"\n"+(item.Spell!=null?item.Details:item.Spec.perks[0].text);
                }
            }
        }

        bool InFight => run!=null && run.Phase==Phase.Battle && !menu;
        static int Sigil(string type)
        {
            switch(type)
            {
                case "addDamage": case "burn": return 0;
                case "poison": case "venom": return 1;
                case "lowerAttack": case "lowerHealth": case "wither": case "noHeal": return 2;
                case "addHealing": case "dew": case "regen": return 3;
                case "blockAttacks": case "protect": case "moss": return 4;
                case "mark": case "raiseAttack": case "bloom": return 5;
                case "freeze": return 6;
                case "chain": return 7;
                case "lifesteal": return 8;
                case "doubleHit": case "copyUnit": return 9;
                case "focus": case "magic": case "incomingDamageMultiplier": return 10;
                case "splash": return 11;
                case "thorns": case "seed": case "raiseHealth": return 12;
                case "multiplyPoison": case "bomb": return 13;
                case "wholeLane": case "army": case "wholeField": return 14;
                default: return 15;
            }
        }

        void Emblem(int index,Rect r)
        {
            float w=0.242f*Mathf.Min(1,r.width/r.height);
            float h=0.242f*Mathf.Min(1,r.height/r.width);
            GUI.DrawTextureWithTexCoords(r,sigils,new Rect((index%4+0.5f)/4-w/2,(3-index/4+0.5f)/4-h/2,w,h));
        }

        string SpellTheme(Card card)
        {
            var types=card.Effects.Select(e=>e.type).ToArray();
            foreach(var key in new[]{"multiplyPoison","freeze","chain","poison","thorns","blockAttacks"})
                if(types.Contains(key)) return key;
            return types.FirstOrDefault(t=>t!="addDamage" && t!="addHealing") ?? (card.Healing?"addHealing":"addDamage");
        }

        string Area(Card card)
        {
            switch(card.Targeting(c))
            {
                case "wholeLane": return "Вся линия";
                case "singleTarget": return "Любая цель";
                case "strongest": return "Сильнейший в линии";
                case "injured": return "Самый раненый в линии";
                case "frontAllies": return "Передние союзники";
                case "frontEnemies": return "Передние враги";
                case "army": return "Все бойцы стороны";
                case "wholeField": return "Обе армии и генералы";
                default: return "Первый в линии";
            }
        }

        string ActionName(Card card)
        {
            if(!card.Spell || !card.Assembled) return card.Name;
            switch(SpellTheme(card))
            {
                case "poison": return "Отравление";
                case "multiplyPoison": return "Ядовитая бомба";
                case "freeze": return "Заморозка";
                case "chain": return "Молния";
                case "burn": return "Поджог";
                case "thorns": return "Шипы";
                case "lowerAttack": case "wither": return "Ослабление";
                case "lowerHealth": return "Рана";
                case "mark": return "Метка";
                case "blockAttacks": return "Щит";
                case "raiseAttack": case "bloom": return "Усиление";
                case "raiseHealth": return "Живучесть";
                case "moss": case "protect": return "Защита";
                default: return card.Name;
            }
        }

        string Direct(Card card)
        {
            int value=InFight?F.Power(card):card.Power(c);
            return (card.Healing?"Лечение ":"Урон ")+value;
        }

        // Показываем результат на цели, без перечисления названий свитков.
        IEnumerable<string> EffectsText(Card card,bool shortForm,Unit target=null)
        {
            var effects=InFight?F.SpellEffects(card):card.Effects.ToArray();
            foreach(var group in effects.OrderBy(e=>e.type=="multiplyPoison").GroupBy(e=>e.type))
            {
                var e=group.First();
                int n=group.Sum(a=>a.amount);
                bool ally=new[]{"raiseHealth","raiseAttack","bloom","seed","thorns","protect","moss","dew"}.Contains(e.type);
                if(target!=null && e.type!="copyUnit" && e.type!="blockAttacks" && target.Hostile==ally) continue;
                string turn=shortForm?"":" на ход";
                switch(e.type)
                {
                    case "addDamage": case "addHealing": break;
                    case "lowerAttack": yield return "Атака −"+n+turn; break;
                    case "lowerHealth": yield return "Здоровье −"+n+turn; break;
                    case "raiseAttack": yield return "Атака +"+n+turn; break;
                    case "raiseHealth": yield return "Здоровье +"+n+turn; break;
                    case "wither": yield return "Атака и здоровье −"+n+turn; break;
                    case "bloom": yield return "Атака и здоровье +"+n+turn; break;
                    case "poison": yield return "Яд +"+n; break;
                    case "multiplyPoison":
                        yield return "Яд ×"+group.Aggregate(1,(a,b)=>a*b.amount)+(shortForm?"":" после свитков. Без яда даёт "+c.combat.poisonSeed+".");
                        break;
                    case "chain": yield return shortForm?"Цепь "+n:"Ещё до "+c.combat.chainTargets+" ближайших врагов вне области получают по "+n+" урона."; break;
                    case "blockAttacks": yield return shortForm?"Щит":"Щит блокирует следующую атаку."; break;
                    case "mark": yield return shortForm?"Метка +"+n:"Следующий удар нанесёт ещё "+n+" урона."; break;
                    case "moss": yield return shortForm?"Защита "+n:"Следующий удар слабее на "+n+"."; break;
                    case "burn": yield return shortForm?"Горение "+n:"Ещё "+n+" урона в конце хода врага."; break;
                    case "dew": yield return shortForm?"Роса "+n:"В конце хода восстанавливает "+n+" здоровья."; break;
                    case "thorns": yield return shortForm?"Шипы "+group.Max(a=>a.amount):"Возвращает "+group.Max(a=>a.amount)+" урона за удар до следующего хода."; break;
                    case "freeze": yield return "Пропуск атак · "+group.Max(a=>a.amount); break;
                    case "noHeal": yield return "Запрет лечения"; break;
                    case "copyUnit": yield return target!=null && F.Field.Adjacent(target)<0?"Нет места для копии":"Копия рядом ×"+group.Count(); break;
                    case "incomingDamageMultiplier": yield return "Входящий урон ×"+e.multiplier+turn; break;
                    case "seed": yield return "Спасение от гибели · "+e.amount+" здоровья"; break;
                    case "bomb": yield return "Взрыв при гибели · "+e.amount+" урона"; break;
                    case "protect": yield return "Перехват удара"; break;
                    default: yield return e.text??e.type; break;
                }
            }
            if(card.Targeting(c)=="frontAllies" || card.Targeting(c)=="frontEnemies")
                yield return card.Crystal.Details;
        }

        string CardInfo(Card card)
        {
            if(!card.Assembled) return card.Blocked;
            if(card.Spell)
            {
                string extra=string.Join("\n",EffectsText(card,false));
                string text=Area(card)+"   ·   "+Direct(card)+(extra.Length==0?"":"\n"+extra);
                if(card.Targeting(c)=="singleTarget" || card.Targeting(c)=="wholeField")
                    text+="\nГенерал получает только прямой урон или лечение.";
                return ExtraHelp(text);
            }
            var u=card.Create(c);
            var effects=card.Gear.Where(g=>g.Spec!=null).SelectMany(g=>g.Spec.perks.Take(card.Active(g)))
                .GroupBy(p=>p.type).Select(g=>Explain(g.Key,g.Sum(p=>p.amount),string.Join("\n",g.Select(p=>p.text))));
            string range=u.Role=="wall"?"Передний ряд":u.Role=="melee"?"Ряды 1 и 2":"Ряды 2 и 3";
            return ExtraHelp(string.Join("\n",new[]{u.Role=="support"?"Здоровье "+u.Max:Summary(card),range,u.Role=="wall"?"":Ability(u)}.Concat(effects)));
        }

        void HandCard(Card card,int index,float x,float width)
        {
            bool active=selected==card;
            bool hot=Ready && Over(x,645,width,242);
            bool used=F.Used(card);
            float y=hot || active?642:655;
            var tone=card.Spell?(card.Healing?Mint:Hex("CFADFF")):Gold;
            if(hot || active) Fill(x-4,y-4,width+8,241,Fade(tone,0.28f),17);
            Box(x,y,width,233,Hex("10212A"),active?Paper:tone,active?3:2,13);
            CardArt(card,x+7,y+7,width-14,99);
            Box(x+11,y+11,30,30,Ink,tone,1,8);
            Text(x+11,y+11,30,30,(index+1).ToString(),17,Paper,true);
            Fill(x+5,y+106,width-10,32,Fade(tone,0.13f));
            Text(x+6,y+105,width-12,34,ActionName(card),20,tone,true);
            if(!card.Assembled) Text(x+9,y+149,width-18,68,card.Blocked,18,Red,true);
            else if(card.Spell)
            {
                Text(x+6,y+141,width-12,26,Area(card),16,Dim);
                var parts=EffectsText(card,true).ToList();
                Text(x+7,y+167,width-14,29,Direct(card),20,Paper,true);
                string effects=string.Join(" · ",parts.Take(2))+(parts.Count>2?"   +"+(parts.Count-2):"");
                Text(x+7,y+196,width-14,29,effects,17,Mint,true);
            }
            else
            {
                var u=card.Create(c);
                bool staff=u.Role=="support";
                Text(x+6,y+143,width-12,25,u.Role=="wall"?"Ряд 1":u.Role=="melee"?"Ближний бой  ·  1–2":staff?"Поддержка  ·  2–3":"Дальний бой  ·  2–3",16,Dim);
                Text(x+4,y+171,width-8,28,(staff?"Лечение "+u.SupportPower(c):"Атака "+u.Attack)+"   ·   HP "+u.Max,18,Paper,true);
                var traits=card.Gear.Where(a=>a.Spec!=null).SelectMany(a=>a.Spec.perks.Take(card.Active(a))).Select(a=>a.type).Distinct().Take(5).ToArray();
                if(staff) Text(x+4,y+197,width-8,28,"+"+u.InspirationPower(c)+" к атаке и HP на ход",16,Mint);
                else for(int i=0;i<traits.Length;i++) Emblem(Sigil(traits[i]),new Rect(x+width/2-14*traits.Length+i*28,y+199,25,25));
            }
            if(used)
            {
                Fill(x,y,width,233,Fade(Ink,0.69f),13);
                Text(x,y+87,width,46,"Сыграно",20,Dim,true);
            }
            if(hot) Hit(x,642,width,245,used?null:(Action)(()=>SelectCard(card)),ActionName(card)+"\n"+CardInfo(card));
        }
    }
}
