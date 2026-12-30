using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    [Serializable]
    public sealed class Progression
    {
        public int step,maxLevel;
        public int Threshold(int level) => step*level*(level+1)/2;
        public int Level(int xp)
        {
            int n=0;
            while(n<maxLevel && xp>=Threshold(n+1)) n++;
            return n;
        }
    }

    // Не сериализуется. У забега один итог, даже если игрок вернулся к экрану наград.
    public sealed class RunScore
    {
        readonly Dictionary<int,Encounter> cleared=new Dictionary<int,Encounter>();
        readonly PrestigeSpec mode;
        internal RunScore(PrestigeSpec mode) { this.mode=mode; }
        public int Experience { get; private set; }
        public int Dust => cleared.Values.Sum(room=>room.dust);
        public int Wins(string kind) => cleared.Values.Count(room=>room.room==kind);
        public int Before { get; internal set; }
        public int After { get; internal set; }
        public bool Saved { get; internal set; }
        internal int lastVictory=-1;
        public bool NewDruid { get; internal set; }
        public PrestigeSpec NewPrestige { get; internal set; }
        internal void Record(int depth,Encounter room)
        {
            if (cleared.ContainsKey(depth)) return;
            cleared.Add(depth,room);
            Experience+=mode.Experience(room);
        }
    }

    [Serializable]
    public sealed class Profile
    {
        [Serializable] public class Victory { public string id; public int count; }
        public List<Victory> victories=new List<Victory>();
        public int Defeated(string id) => victories?.FirstOrDefault(v=>v.id==id)?.count??0;

        // Учитываем победу сразу при входе в лавку, даже если забег затем прервут.
        public bool RecordVictory(Expedition run)
        {
            if (run.Phase!=Phase.Reward || run.Score.lastVictory==run.Progress) return false;
            run.Score.lastVictory=run.Progress;
            if (victories==null) victories=new List<Victory>();
            string id=run.Fight.Opponent.id;
            var entry=victories.FirstOrDefault(v=>v.id==id);
            if (entry==null) victories.Add(new Victory{id=id,count=1});
            else entry.count++;
            return true;
        }

        public int keeperXp,druidXp;
        public bool druidUnlocked;
        public int maxPrestige;
        public string selected;
        public int Experience(SchoolSpec school) => school.healing?druidXp:keeperXp;
        public bool CanPlay(SchoolSpec school) => !school.healing || druidUnlocked;

        public bool Complete(Expedition run)
        {
            var score=run.Score;
            bool won=run.Phase==Phase.Victory ||
                run.SecondFloor && run.Phase==Phase.Reward && run.Depth+1==run.Length;
            if (score.Saved || !won && run.Phase!=Phase.Defeat) return false;
            var rules=run.C.progression;
            score.Before=Experience(run.School);
            score.After=Math.Min(rules.Threshold(rules.maxLevel),score.Before+score.Experience);
            if (run.School.healing) druidXp=score.After;
            else keeperXp=score.After;
            score.NewDruid=won && !run.School.healing && !druidUnlocked;
            druidUnlocked|=score.NewDruid;
            if (won && run.LongRoute && run.Prestige==maxPrestige && maxPrestige+1<run.C.prestige.Length)
            {
                maxPrestige++;
                score.NewPrestige=run.C.prestige[maxPrestige];
            }
            score.Saved=true;
            return true;
        }

        public static Item[] Collection(Config c,SchoolSpec school)
        {
            var loot=new Loot(c,new Random(0),school);
            return Enumerable.Range(1,c.progression.maxLevel).Select(n=>{
                var gear=c.equipment.FirstOrDefault(g=>g.school==school.id && g.level==n);
                return gear!=null?loot.Named(gear.id):loot.Make(c.artifacts.First(a=>a.school==school.id && a.level==n).id,0);
            }).ToArray();
        }
    }
}
