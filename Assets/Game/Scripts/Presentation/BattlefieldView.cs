using System;
using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        string Status(Unit u)
        {
            string s = u.Inspiration>0 ? "Атака +"+u.Inspiration+"  Врем. HP "+u.Ward+" " : "";
            if (u.Poison > 0) s += "Яд " + u.Poison + " ";
            if (u.Sleep > 0 || u.Digest > 0 || u.Silencer!=null || u.Skip) s += "Пропуск ";
            if (u.Shield > 0) s += "Щит ";
            if (u.Vulnerable > 0) s += "×" + u.Multiplier + " ";
            if (u.WeakTime > 0 || u.CloudTime > 0 || u.Penalty>0) s += "Слабость ";
            if (u.Type?.magicImmune == true) s += "Иммунитет ";
            if (u.Seed>0) s+="Семя ";
            if (u.Mark>0) s+="Метка ";
            if (u.Moss>0) s+="Мох ";
            if (u.Bomb>0) s+="Кукла ";
            if (u.Protect) s+="Перехват ";
            if (u.Thorns>0) s+="Шипы ";
            if (u.NoHeal || u.Deny) s+="Без лечения ";
            if (u.Rally > 0) s += "Клич +" + u.Rally + " ";
            if (u.Growth > 0) s += "Магия +" + u.Growth;
            return s;
        }

        string UnitHelp(Unit u)
        {
            string text=u.Name+"\n"+Ability(u);
            if(u.Inspiration>0) text+="\nДо конца хода атака +"+u.Inspiration+", временное здоровье "+u.Ward+".";
            if(u.Bonus("venom")>0) text+="\nКаждое попадание накладывает яд +"+u.Bonus("venom")+".";
            if(u.Bonus("focus")>0) text+="\nСила магии +"+u.Bonus("focus")+".";
            if(u.Splash>0) text+="\n"+Explain("splash",u.Splash,"");
            if(u.DoubleHit>0) text+="\n"+Explain("doubleHit",u.DoubleHit,"");
            if(u.Lifesteal>0) text+="\n"+Explain("lifesteal",u.Lifesteal,"");
            if(u.Magic>0) text+="\n"+Explain("magic",u.Magic,"");
            if(u.Regen>0) text+="\n"+Explain("regen",u.Regen,"");
            if(u.Shield>0) text+="\nАктивен щит.";
            if(u.Poison>0) text+="\nЯд — "+u.Poison+" зарядов.";
            if(u.Vulnerable>0) text+="\nУязвимость умножает входящий урон на "+u.Multiplier+".";
            if(u.Mark>0) text+="\nМетка добавит "+u.Mark+" урона при следующем ударе.";
            if(u.Moss>0) text+="\nМох снизит следующий урон на "+u.Moss+".";
            if(u.Seed>0) text+="\nСемя спасёт от гибели и оставит "+u.Seed+" здоровья.";
            if(u.Thorns>0) text+="\nШипы вернут атакующему "+u.Thorns+" урона.";
            if(u.Bomb>0) text+="\nПри гибели кукла взорвётся и нанесёт "+u.Bomb+" урона.";
            if(u.Rally>0) text+="\nКлич повышает атаку на "+u.Rally+".";
            if(u.Growth>0) text+="\nНакоплено усиление магии на "+u.Growth+".";
            if(u.NoHeal || u.Deny) text+="\nБоец не может восстановить здоровье.";
            if(u.Sleep>0 || u.Skip || u.Digest>0 || u.Silencer!=null) text+="\nБоец пропускает атаку.";
            if(u.WeakTime>0 || u.CloudTime>0 || u.Penalty>0) text+="\nСлабость временно снижает атаку до "+u.Attack+".";
            if(u.Protect) text+="\nПерехват защищает союзника от удара.";
            return ExtraHelp(text);
        }

        string Ability(Unit u)
        {
            if(u.Type?.id=="cage") return "Не атакует. При разрушении выпустит одного из трёх узников.";
            if(u.Type!=null && c.prison.inmates.Contains(u.Type.id)) return "При гибели наносит Банату "+c.prison.backlash+" урона.";
            if (u.Role=="wall") return "Без основы только защищает. Лечение и защита работают.";
            switch (u.Type?.id)
            {
                case "lion": return "Лев прикрывает линию большим запасом здоровья.";
                case "camel": return "Плюётся в первого бойца на линии из дальнего ряда.";
                case "boar": return "Кабан атакует в ближнем бою.";
                case "sheep": case "rabbit": return "Авраам может обменять зверя на твоего бойца в этой линии.";
                case "archer": return "Призывает лучника в соседнюю свободную клетку.";
                case "golem": return "Заклинания на него не действуют.";
                case "mage": return "Каждый ход усиливает урон заклинаний своей стороны.";
                case "knight": return "Снижает атаку цели на " + c.combat.weaken + ".";
                case "bard": return "Усиливает переднего союзника и ослабляет противника.";
                case "maw": return "Съедает бойца и пропускает следующую атаку.";
                case "thorn":
                case "spear": return "За попадание накладывает яд: +" + c.combat.poisonStacks;
                case "rose": return "Отравляет атакующего в ответ на удар.";
                case "collector": return "Снимает яд, нанося урон за каждый стак: ×" + u.Type.damagePerConsumedStack;
            }
            if (u.Role == "support") return "Лечит ближайшего впереди на "+u.SupportPower(c)+" и даёт +"+u.InspirationPower(c)+" к атаке и здоровью до конца хода. Не суммируется.";
            return u.Role == "ranged" ? "Дальний бой" : "Ближний бой";
        }

        bool Ready => !practice && run.Phase == Phase.Battle && !F.Busy;
        bool Lit(bool enemy, int row, int col) => Ready && selected != null && F.Legal(selected, enemy, row, col);

        void Battlefield()
        {
            DrawArena();
            Fill(0, 575, W, 325, Fade(Ink, 0.93f));
            Fill(0, 575, W, 1, Edge);
            if (practice)
            {
                Text(70,600,1300,65,current?.Text ?? history.FirstOrDefault(),30,Paper,true);
                if (!F.Busy)
                {
                    var ally = F.Field.First(false,c.bastion.trialRow);
                    var archer = F.Field.Side(false).First(u=>u.Role=="ranged");
                    Text(90,669,1260,54,"Защитник " + (ally.Shield>0?"со щитом":"без щита") +
                        "     /     Лучница " + (archer.Shield>0?"со щитом":"без щита") +
                        "     /     Двойной удар " + archer.DoubleHit + "%",23,Mint,true);
                    Text(80,727,1280,40,"Проверяем только первое попадание. Сдвинь плащ на клетку вправо и сравни результат.",20,Dim);
                    Button(500,785,440,64,"Переставить предметы",()=>{run.PreparePractice(); ShowBag();},true);
                }
                return;
            }
            Hand();
        }

        string SpellTip(Unit u)
        {
            int amount=F.Power(selected,u);
            if (selected.Healing) amount=u.NoHeal || u.Deny ? 0 : amount+u.FirstRecovery;
            else amount=Math.Max(0,amount-u.Bonus("guardDamage"));
            string direct=selected.Healing ? "Лечение +"+Math.Min(amount,u.Max-u.Hp) :
                "Урон −"+Math.Min(u.Hp,amount*(u.Vulnerable>0?u.Multiplier:1));
            if (u.General) return u.Name+"   /   "+direct+"\nНа генерала действуют только урон и лечение.";
            string warning=u.Hostile==selected.Healing?(u.Hostile?"Лечение врага! ":"Урон союзнику! "):"";
            return warning+u.Name+"   ·   "+direct+"\n"+Area(selected)+"\n"+string.Join("\n",EffectsText(selected,false,u));
        }

        string Hint()
        {
            if (current != null) return current.Text;
            if (Ready && !run.HasAssembly) return "Все карты пусты. Нажми «Завершить ход».";
            if (Ready && !F.Player.Hand.Any(F.Playable)) return "Нет доступных целей. Заверши ход, чтобы существа атаковали.";
            if (selected == null && F.Summoned) return "Теперь можно применить заклинание или завершить ход.";
            if (selected == null && F.CastSpell) return "Теперь можно выставить существо или завершить ход.";
            if (selected == null) return F.Round == 1 ? "Победи генерала справа. Выбери карту и нажми на подсвеченную цель." :
                F.Round == 2 ? $"В руке до {c.hand.limit} карт. Добор до {c.hand.drawPerTurn} за ход. Неразыгранные карты остаются." :
                "Сыграй бойца и заклинание или заверши ход.";
            if (!F.Player.Hand.Contains(selected) || !F.Playable(selected)) return selected.Healing ? "Некого лечить. Выбери раненого бойца позже." : "Нет целей для этой карты. Выбери другую.";
            if (selected.Role=="wall") return "Выбери переднюю клетку. Без основы кукла только защищает.";
            if (!selected.Spell) return selected.Role == "support" ? "Поставь лекаря за союзником. Он лечит и усиливает атаку и здоровье на ход." :
                selected.Role == "ranged" ? "Выбери 2-й или 3-й ряд от центра." : "Ближний бой — 1-й или 2-й ряд от центра.";
            return ActionName(selected)+"   ·   "+Area(selected)+"   ·   "+Direct(selected)+"   ·   Нажми на подсвеченную цель";
        }

        void Hand()
        {
            var hand = F.Player.Hand;
            Fill(0,576,W,62,Fade(Panel,0.95f));
            Text(30,577,1380,60,Hint(),20,Gold,true);
            Button(24, 679, 165, 61, "Добор   " + F.Player.Draw.Count, () => OpenPile("Добор"));
            Button(24, 755, 165, 61, "Сброс   " + F.Player.Discard.Count, () => OpenPile("Сброс"));
            Text(1242, 671, 180, 91, F.Busy ? "Розыгрыш" : (F.Summoned ? "Существо • сыграно" : "Существо • готово") + "\n" + (F.CastSpell ? "Магия • сыграна" : "Магия • готова"), 19, Dim);
            if (F.CanPass) Button(1244, 763, 174, 76, "Завершить ход", () => { selected = null; Act(false, 0, 0); }, true);
            else if (selected != null) Button(1244, 763, 174, 76, "Отмена", () => selected = null);
            if (hand.Count == 0) return;
            float width=Mathf.Min(236,1024f/hand.Count);
            for(int i=0;i<hand.Count;i++)
                HandCard(hand[i],i,720-width*hand.Count/2+i*width+6,width-12);
        }
    }
}
