using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public partial class Battle
    {
        public int EnemyMagic => Field.Side(true).Sum(u => u.Growth);
        public Strategy Plan => c.strategies.First(s => s.id == Opponent.strategy);
        public string[] Priorities => Boss.Hp * 100 < Boss.Max * Plan.belowHpPercent ? Plan.defensive : Plan.priorities;

        class Move
        {
            public Enemy Card;
            public Unit Victim;
            public int Row, Col;
        }

        IEnumerable<Move> Moves(Enemy card)
        {
            if (card.kind == "spell")
            {
                if (card.target == "singleEnemy")
                {
                    foreach (var u in Army(false))
                        if (!u.General || card.damage != null && card.damage.Length > 0)
                            yield return new Move { Card = card, Victim = u, Row = u.Row };
                }
                else if (card.target == "enemyLane")
                {
                    foreach (var row in Field.Side(false).Select(u => u.Row).Distinct())
                        yield return new Move { Card = card, Row = row };
                }
                else if (Field.Side(card.target == "alliedUnits").Any())
                    yield return new Move { Card = card, Row = -1 };
                yield break;
            }
            for (int row = 0; row < Field.Size.height; row++)
                for (int col = 0; col < Field.Size.length; col++)
                    if (Field.Free(true, row, col, card.kind))
                        yield return new Move { Card = card, Row = row, Col = col };
        }

        // Приоритеты сравниваются по очереди. Нулевой результат пропускается.
        int Score(string priority, Move m)
        {
            var id = m.Card.id;
            var allies = Field.Line(true, m.Row);
            var foes = Field.Line(false, m.Row);
            var front = foes.FirstOrDefault();
            bool fighter = m.Card.kind == "melee" || m.Card.kind == "ranged";
            var target = front ?? Hero;
            switch (priority)
            {
                case "hitGeneral": return m.Victim == Hero ? 1 : 0;
                case "openLane": return fighter && front == null && !allies.Any() ? 1 : 0;
                case "buffAttack": return id == "rally" ? Field.Side(true).Count() : 0;
                case "breakThrough": return fighter ? 1 : 0;
                case "blockLane": return fighter && front != null && !allies.Any() ? 1 + foes.Sum(u => u.Attack) : 0;
                case "disableThreat": return id == "bard" && front != null && allies.Any() ? front.Attack : 0;
                case "protect": return id == "guard" ? Field.Side(true).Count() : fighter && front != null ? front.Attack : 0;
                case "screenArchers": return id == "turtle" && allies.Any(u => u.Type?.id == "archer") ? 1 : 0;
                case "deployPair": return id == "archer" && m.Col > 0 && Field.Free(true, m.Row, m.Col + 1, "ranged") ? 1 : 0;
                case "weakenStrongest": return id == "weaken" ? Field.Side(false).Sum(u => u.Attack) : 0;
                case "protectMage": return id == "golem" && allies.Any(u => u.Type?.id == "mage") ? 1 : 0;
                case "growMagic": return id == "mage" && m.Col > 0 && !Field.Side(true).Any(u => u.Type?.id == "mage") ? m.Col : 0;
                case "freezeThreat": return id == "ice" && m.Victim != Hero ? m.Victim.Attack : 0;
                case "hitCrowdedLane": return id == "wave" ? foes.Count() : 0;
                case "devourStrongest": return id == "maw" && front != null ? front.Attack + front.Hp : 0;
                case "stunThreat": return id == "vine" && m.Victim.Sleep == 0 ? m.Victim.Attack : 0;
                case "poisonHealthy": return id == "thorn" ? target.Hp : 0;
                case "weakenLane": return id == "cloud" ? foes.Sum(u => u.Attack) : 0;
                case "lethalPoisonBurst": return id == "collector" && target.Poison * m.Card.damagePerConsumedStack >= target.Hp ? 1 : 0;
                case "guardWithRose": return id == "rose" && front != null ? front.Attack : 0;
                case "stackPoison": return id == "spear" && target.Poison == 0 ? 1 : 0;
                case "burstMostPoisoned": return id == "collector" ? target.Poison : 0;
                default: return 0;
            }
        }

        Unit EnemyUnit(Enemy card)
        {
            var stats = c.enemyStats.First(s => s.id == card.id);
            return new Unit(card.name, card.kind, ScaleStat(stats.health), ScaleStat(stats.damage, true)) { Type = card };
        }

        IEnumerable<Beat> EnemyActions()
        {
            bool summoned = false, cast = false;
            while (!Finished && (!summoned || !cast))
            {
                // Первая карта меняет допустимые цели и приоритеты второй.
                var options = FoeDeck.Hand.Distinct()
                    .Where(card => card.kind == "spell" ? !cast : !summoned)
                    .SelectMany(Moves).ToList();
                if (options.Count == 0) break;
                var choice = PickMove(options);
                FoeDeck.Hand.Remove(choice.Card);
                FoeDeck.Discard.Add(choice.Card);
                if (choice.Card.kind == "spell") cast = true;
                else summoned = true;
                yield return ResolveMove(choice);
            }
            FoeDeck.End(null);
            if (!summoned && !cast) yield return new Beat("Противник пропускает розыгрыш");
        }

        Move PickMove(List<Move> options)
        {
            foreach (var key in Priorities)
            {
                var best = options.GroupBy(m => Score(key, m)).OrderByDescending(g => g.Key).First();
                if (best.Key <= 0) continue;
                options = best.ToList();
                break;
            }
            return options[rng.Next(options.Count)];
        }

        bool deployedEnemy;
        Beat ResolveMove(Move choice)
        {
            var card = choice.Card;
            if (card.kind != "spell")
            {
                var u = EnemyUnit(card);
                if (!deployedEnemy && mode.Shield(Opponent.room)>0)
                {
                    u.Shield=mode.firstShield;
                    u.PrestigeShield=true;
                }
                deployedEnemy=true;
                Field.Add(u, true, choice.Row, choice.Col);
                int next = Field.Adjacent(u);
                if (next >= 0 && !string.IsNullOrEmpty(card.summon))
                    Field.Add(EnemyUnit(c.enemyCards.First(a => a.id == card.summon)), true, u.Row, next, true);
                return new Beat("Противник выставляет бойца: " + card.name + (u.Shield>0?"   •   Щит":""), Boss, u);
            }

            var target = choice.Victim;
            int extra = EnemyMagic;
            string cast = Opponent.name + " применяет «" + card.name + "»";
            int damage = ScaleStat(card.damage == "medium" ? c.combat.mediumDamage : c.combat.lowDamage, true) + extra;
            switch (card.id)
            {
                case "rally":
                    foreach (var u in Field.Side(true)) u.Rally += card.damageBonus;
                    return new Beat(cast + "   •   +" + card.damageBonus + " к атаке всей стаи", Boss, signal: BattleSignal.Rally);
                case "guard":
                    foreach (var u in Field.Side(true))
                    {
                        u.Max += c.combat.guardHealth;
                        u.Hp += c.combat.guardHealth;
                    }
                    return new Beat(cast + "   •   +" + c.combat.guardHealth + " здоровья всем бойцам", Boss, signal: BattleSignal.Guard);
                case "weaken":
                    foreach (var u in Field.Side(false)) Weaken(u, c.combat.weakenTurns);
                    return new Beat(cast + "   •   −" + c.combat.weaken + " к атаке ваших бойцов", Boss, signal: BattleSignal.Weaken);
                case "wave":
                    foreach (var u in Field.Line(false, choice.Row).ToArray()) MagicHurt(u, damage);
                    break;
                case "cloud":
                    foreach (var u in Field.Line(false, choice.Row))
                    {
                        u.Cloud = card.attackReduction;
                        u.CloudTime = c.combat.cloudTurns;
                    }
                    break;
                case "ice":
                    MagicHurt(target, damage);
                    if (!target.General) { target.Frozen=true; target.Sleep = Math.Max(target.Sleep, card.freezeTurns); }
                    break;
                case "vine": target.Sleep = Math.Max(target.Sleep, card.stunTurns); break;
            }
            if (!string.IsNullOrEmpty(card.damage))
                cast += "   •   Урон " + damage + (extra > 0 ? " (от магов +" + extra + ")" : "");
            return new Beat(cast, Boss, target);
        }
    }
}
