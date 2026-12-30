using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    public partial class Battle
    {
        public Deck<Card> Player { get; private set; }
        public Deck<Enemy> FoeDeck { get; private set; }
        public bool EnemyTurn { get; private set; }
        public bool Summoned { get; private set; }
        public bool CastSpell { get; private set; }
        public bool CanPass => !Finished && !Busy;
        public bool Used(Card card) => card.Spell ? CastSpell : Summoned;

        public void Start(IEnumerable<Card> cards,bool openingEnemy=false)
        {
            if (Player != null) throw new InvalidOperationException();
            Player = new Deck<Card>(cards, c.hand, rng);
            FoeDeck = new Deck<Enemy>(Opponent.deck.SelectMany(entry =>
                Enumerable.Repeat(c.enemyCards.First(e => e.id == entry.card), entry.copies)), c.enemyHand, rng);
            if (openingEnemy) OpeningEnemy();
            int pairs=c.hand.limit/2;
            Player.Opening(card=>!card.Spell,pairs);
            Player.Opening(card=>card.Spell,pairs);
            Player.Opening(card=>true,c.hand.limit-Player.Hand.Count);
        }

        // Блокировка ввода вступает в силу до первого шага анимации.
        public IEnumerable<Beat> Play(Card card, bool enemy = false, int row = 0, int col = 0)
        {
            if (card == null ? !CanPass : !Player.Hand.Contains(card) || !Legal(card, enemy, row, col))
                return Array.Empty<Beat>();
            Busy = true;
            return WithReactions(Resolve(card, enemy, row, col));
        }

        readonly Queue<Beat> reactions=new Queue<Beat>();
        IEnumerable<Beat> WithReactions(IEnumerable<Beat> actions)
        {
            foreach(var step in actions)
            {
                yield return step;
                while(reactions.Count>0) yield return reactions.Dequeue();
            }
            while(reactions.Count>0) yield return reactions.Dequeue();
        }

        IEnumerable<Beat> Resolve(Card card, bool enemy, int row, int col)
        {
            if (card != null)
            {
                Player.Hand.Remove(card);
                Player.Discard.Add(card);
                if (card.Spell)
                {
                    CastSpell = true;
                    var target = row < 0 ? (enemy ? Boss : Hero) : Field.At(enemy, row, col);
                    yield return Cast(card, target);
                }
                else
                {
                    Summoned = true;
                    var unit = card.Create(c);
                    Deploy(unit,row,col);
                    yield return new Beat("На поле выходит " + unit.Name, Hero, unit);
                }
            }
            // Если второй тип карты ещё можно сыграть, возвращаем управление.
            if (card != null && !Finished && Player.Hand.Any(HasTarget))
            {
                Busy = false;
                yield break;
            }
            Player.End(null);
            foreach (var beat in AttackPhase(false)) yield return beat;
            if (!Finished)
            {
                EnemyTurn = true;
                FoeDeck.Deal();
                foreach (var beat in EnemyActions()) yield return beat;
                if (!Finished)
                    foreach (var beat in AttackPhase(true)) yield return beat;
            }
            if (!Finished)
            {
                Round++;
                CastSpell = Summoned = false;
                Player.Deal();
            }
            EnemyTurn = Busy = false;
        }
    }
}
