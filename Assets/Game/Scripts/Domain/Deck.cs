using System;
using System.Collections.Generic;

namespace Garden
{
    public partial class Card
    {
        public readonly bool Spell;
        public int Side { get; internal set; }
        public int Slots => Side * Side;
        public int MaxSide { get; private set; }
        public Card(Config c, bool spell, SchoolSpec school = null)
        {
            Spell = spell;
            Side = spell?c.inventory.spellSize:c.inventory.size;
            MaxSide = spell?c.inventory.spellUpgraded:c.inventory.upgraded;
            if (school != null) Core = new Foundation(c.foundations,school,spell);
        }
    }

    public class Deck<T> where T : class
    {
        public readonly List<T> Draw, Hand = new List<T>(), Discard = new List<T>(), Removed = new List<T>();
        readonly Random rng;
        readonly HandSpec rules;

        public Deck(IEnumerable<T> source, HandSpec rules, Random random)
        {
            this.rules = rules;
            rng = random;
            Draw = new List<T>(source);
            Shuffle();
        }

        void Shuffle()
        {
            for (int i = Draw.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = Draw[i];
                Draw[i] = Draw[j];
                Draw[j] = temp;
            }
        }

        public void Opening(Predicate<T> matches,int count)
        {
            for(int i=Draw.Count-1;i>=0 && count>0 && Hand.Count<rules.limit;i--)
            {
                if (!matches(Draw[i])) continue;
                Hand.Add(Draw[i]);
                Draw.RemoveAt(i);
                count--;
            }
        }

        public void Deal()
        {
            for (int i = 0; i < rules.drawPerTurn && Hand.Count < rules.limit; i++)
            {
                if (Draw.Count == 0 && rules.reshuffleOnDemand && Discard.Count > 0)
                {
                    Draw.AddRange(Discard);
                    Discard.Clear();
                    Shuffle();
                }
                if (Draw.Count == 0) break;
                Hand.Add(Draw[Draw.Count - 1]);
                Draw.RemoveAt(Draw.Count - 1);
            }
        }

        public void End(T used)
        {
            if (used != null && Hand.Remove(used)) Discard.Add(used);
            if (!rules.discardAtEnd) return;
            Discard.AddRange(Hand);
            Hand.Clear();
        }
    }
}
