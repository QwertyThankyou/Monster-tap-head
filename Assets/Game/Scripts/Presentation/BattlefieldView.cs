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
            return u.Name+"   /   "+direct+"\n"+string.Join("\n",selected.Gear.Select(i=>i.Spell.id=="hex_copy" && F.Field.Adjacent(u)<0 ? "Нет места для копии" : i.Details));
        }

        string Hint()
        {
            if (current != null) return current.Text;
            if (Ready && !run.HasAssembly) return "Все карты пусты. Нажми «Завершить ход».";
            if (Ready && !F.Player.Hand.Any(F.Playable)) return "Нет доступных целей. Заверши ход, чтобы существа атаковали.";
            if (selected == null && F.Summoned) return "Теперь можно применить заклинание или завершить ход.";
            if (selected == null && F.CastSpell) return "Теперь можно выставить существо или завершить ход.";
            if (selected == null) return F.Round == 1 ? "Противник уже на поле. Сыграй существо и заклинание в любом порядке." :
                F.Round == 2 ? $"В руке до {c.hand.limit} карт. Добор до {c.hand.drawPerTurn} за ход. Неразыгранные карты остаются." :
                "Выбери карту   ·   Слева у бойца атака, справа здоровье   ·   Правый клик отменяет выбор";
            if (!F.Player.Hand.Contains(selected) || !F.Playable(selected)) return selected.Healing ? "Некого лечить. Выбери раненого бойца позже." : "Нет целей для этой карты. Выбери другую.";
            if (selected.Role=="wall") return "Выбери переднюю клетку. Без основы кукла только защищает.";
            if (!selected.Spell) return selected.Role == "support" ? "Поставь лекаря за союзником. Он лечит и усиливает атаку и здоровье на ход." :
                selected.Role == "ranged" ? "Выбери 2-й или 3-й ряд от центра." : "Ближний бой — 1-й или 2-й ряд от центра.";
            switch (selected.Targeting(c))
            {
                case "army": return "Выбери бойца. Заклинание затронет всю выбранную армию без генерала.";
                case "strongest": return "Выбери выделенного врага с наибольшей атакой в линии.";
                case "injured": return "Выбери союзника с наибольшей потерей здоровья в линии.";
                case "frontAllies": case "frontEnemies": return selected.Crystal.Details;
                case "wholeField": return "Нажми на цель. Эффект затронет ОБЕ армии и генералов.";
                case "singleTarget": return (selected.Healing?"Лечение  ":"Урон  ")+F.Power(selected)+"   ·   Точная цель. Генералу доступны только урон и лечение.";
                default:
                    return (selected.Healing ? "Лечение" : "Урон") + " " + F.Power(selected) +
                        (selected.Targeting(c)=="wholeLane"?"   •   Выбери линию любой стороны":
                        "   •   Нажми на переднего бойца любой стороны");
            }
        }

        void Hand()
        {
            var hand = F.Player.Hand;
            bool spell = selected?.Spell == true;
            if (spell)
            {
                CoreArt(CoreIcon(selected.Core),24,584,58);
                Text(90,585,198,62,selected.Core.Name,19,selected.Healing?Mint:Gold,true,true);
                Text(300, 584, 1106, 64, Hint(), 20, Gold, true);
            }
            else Text(20, 584, 1400, 64, Hint(), 22, Gold, true);
            Button(24, 679, 165, 61, "Добор   " + F.Player.Draw.Count, () => OpenPile("Добор"));
            Button(24, 755, 165, 61, "Сброс   " + F.Player.Discard.Count, () => OpenPile("Сброс"));
            Text(1242, 671, 180, 91, F.Busy ? "Розыгрыш" : (F.Summoned ? "Существо • сыграно" : "Существо • готово") + "\n" + (F.CastSpell ? "Магия • сыграна" : "Магия • готова"), 19, Dim);
            if (F.CanPass) Button(1244, 763, 174, 76, "Завершить ход", () => { selected = null; Act(false, 0, 0); }, true);
            else if (selected != null) Button(1244, 763, 174, 76, "Отмена", () => selected = null);
            if (hand.Count == 0) return;
            float width = Mathf.Min(200, 1024f / hand.Count);
            for (int i = 0; i < hand.Count; i++)
            {
                var card = hand[i];
                float x = 720 - width * hand.Count / 2 + i * width + 4;
                float w = width - 8;
                bool active = card == selected;
                bool hot = Ready && Over(x, 654, w, 232);
                float y = hot || active ? 649 : 664;
                Box(x, y, w, 219, Panel, active || hot ? Gold : card.Spell ? Hex("A599CA") : Edge, active ? 4 : 2);
                CardArt(card,x+7,y+7,w-14,113);
                Fill(x + 9, y + 9, 30, 30, Ink, 7);
                Text(x + 9, y + 9, 30, 30, (i + 1).ToString(), 17, Paper, true);
                Text(x + 4, y + 123, w - 8, 35, CardTitle(card), 18, Paper, true);
                if (!card.Assembled) Text(x+8,y+157,w-16,54,card.Blocked,16,Red,true);
                else if (card.Spell) Text(x+8,y+158,w-16,51,(card.Healing?"Лечение   ":"Урон   ")+F.Power(card),18,card.Healing?Mint:Gold);
                else
                {
                    var stats = card.Create(c);
                    Text(x + 6, y + 157, w / 2 - 8, 24, "Атака", 15, Dim);
                    Text(x + w / 2, y + 157, w / 2 - 6, 24, "Здоровье", 15, Dim);
                    Text(x + 6, y + 180, w / 2 - 8, 31, stats.Damage.ToString(), 22, Gold, true);
                    Text(x + w / 2, y + 180, w / 2 - 6, 31, stats.Max.ToString(), 22, Mint, true);
                }
                if (F.Used(card)) Fill(x, y, w, 219, Fade(Ink, 0.72f), 10);
                else if (!card.Assembled)
                {
                    Fill(x,y,w,156,Fade(Ink,0.42f),10);
                    if (hot) tip=card.Blocked;
                }
                else if (hot)
                {
                    string info=card.Core==null?"Без основы только защищает":card.Core.Name+"  ·  Ур. "+card.Core.Level;
                    if (card.Gear.Any()) info+="\n"+string.Join("\n",card.Gear.Select(a=>a.Name));
                    if (card.Crystal!=null) info+="\n"+card.Crystal.Name;
                    if (input.Terms)
                    {
                        var effects=card.Gear.SelectMany(item=>item.Spec==null ? new[]{ItemHelp(item)} :
                            item.Spec.perks.Take(card.Active(item)).Select(p=>Explain(p.type,p.amount,p.text)));
                        info=card.Name+"\n"+string.Join("\n",effects);
                        if(card.Crystal!=null) info+="\n"+card.Crystal.Details;
                    }
                    else if(card.Gear.Any()) info+="\nAlt — эффекты карты";
                    Hit(x,649,w,239,()=>SelectCard(card),active && !input.Terms?null:info);
                }
            }
        }
    }
}
