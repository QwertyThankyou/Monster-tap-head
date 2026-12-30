using System;
using System.Linq;

namespace Garden
{
    [Serializable] public class ChestSpec
    {
        public int compensation;
        public ChestOption[] options;
    }

    [Serializable] public class ChestOption
    {
        public string grade;
        public int chance;
    }

    // Состояние хранится в узле карты до конца забега, независимо от экрана.
    public sealed class Chest
    {
        readonly ChestSpec rules;
        public readonly Item[] Items;
        public Item Selected { get; private set; }
        public int Roll { get; private set; }
        public bool Resolved => Selected!=null;
        public bool Won => Resolved && Roll<=Chance(Selected);

        internal Chest(ChestSpec spec,Loot loot,Random rng,int level)
        {
            rules=spec;
            Items=new Item[spec.options.Length];
            int equipment=rng.Next(Items.Length);
            int magic=(equipment+1+rng.Next(Items.Length-1))%Items.Length;
            for(int i=0;i<Items.Length;i++)
            {
                bool spell=i==magic || i!=equipment && rng.Next(2)==0;
                var pool=loot.Available(spec.options[i].grade,spell,level).ToArray();
                Items[i]=loot.Make(pool[rng.Next(pool.Length)],0);
            }
        }

        public int Chance(Item item) => rules.options[Array.IndexOf(Items,item)].chance;

        internal bool TryRoll(Item item,Random rng)
        {
            if (Resolved || item==null || !Items.Contains(item)) return false;
            Roll=rng.Next(1,101);
            Selected=item;
            return true;
        }
    }
}
