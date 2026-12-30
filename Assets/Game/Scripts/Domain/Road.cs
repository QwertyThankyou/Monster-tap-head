using System;
using System.Collections.Generic;
using System.Linq;

namespace Garden
{
    [Serializable]
    public sealed class RoadSpec
    {
        public int[] stretches,widths;
        public int changePercent,firstElite,minElites,maxElites,chests,events,maxNormals,sharedCamps;
        public int Length => 1+stretches.Sum()+stretches.Length;
    }

    public sealed class RoomNode
    {
        public readonly int Depth,Column;
        public string Kind { get; internal set; }
        public string Id => Depth+"."+Column;
        public string Encounter => Kind;
        public Meeting Meeting { get; internal set; }
        public Chest Treasure { get; internal set; }
        public bool Cleared { get; internal set; }
        public readonly List<RoomNode> Next=new List<RoomNode>();
        internal RoomNode(string kind,int depth,int column)
        {
            Kind=kind;
            Depth=depth;
            Column=column;
        }
    }

    public sealed class Road
    {
        public readonly RoomNode[][] Rows;
        public readonly bool Generated;
        public RoomNode Current { get; private set; }
        public IEnumerable<RoomNode> Choices => Current==null ? Rows[0].AsEnumerable() : Current.Next;
        public Road(Stage[] stages,int limit)
        {
            Rows=stages.Select((stage,d)=>stage.rooms.Select((kind,i)=>new RoomNode(kind,d,i)).ToArray()).ToArray();
            for(int d=1;d<Rows.Length;d++)
                foreach(var from in Rows[d-1]) from.Next.AddRange(Rows[d]);
            LimitNormals(limit);
        }

        public Road(RoadSpec rules,Random rng)
        {
            Generated=true;
            var rows=new List<string[]> { new[]{"normal"} };
            var blocks=new List<int[]>();
            var joins=new List<int>();
            foreach(int length in rules.stretches.OrderBy(_=>rng.Next()))
            {
                blocks.Add(Enumerable.Range(rows.Count,length).ToArray());
                int mode=rng.Next(rules.widths.Length);
                for(int i=0;i<length;i++)
                {
                    if(i>0 && rng.Next(100)<rules.changePercent) mode=1-mode;
                    rows.Add(Enumerable.Repeat("normal",rules.widths[mode]).ToArray());
                }
                joins.Add(rows.Count);
                rows.Add(new[]{"normal"});
            }
            rows.Last()[0]="boss";
            foreach(int d in joins.Take(joins.Count-1).OrderBy(_=>rng.Next()).Take(rules.sharedCamps))
                rows[d][0]="camp";

            // Одно особое место на ряд. Сундуки разделены слиянием, так что можно собрать оба.
            // Оставляем на крайней дороге альтернативу сундукам.
            var reserved=new int[rows.Count];
            foreach(var block in blocks)
            {
                bool left=rng.Next(2)==0;
                foreach(int d in block) reserved[d]=left?0:rows[d].Length-1;
            }
            var free=blocks.SelectMany(b=>b).ToList();
            Place(rows,free,reserved,free.Last(),"camp",rng);
            foreach(var block in blocks.OrderBy(_=>rng.Next()).Take(rules.chests))
                Place(rows,free,reserved,block.Where(free.Contains).OrderBy(_=>rng.Next()).First(),"chest",rng);
            int elites=rng.Next(rules.minElites,rules.maxElites+1);
            foreach(int d in free.Where(i=>i+1>=rules.firstElite).OrderBy(_=>rng.Next()).Take(elites).ToArray())
                Place(rows,free,reserved,d,"elite",rng);
            foreach(int d in free.OrderBy(_=>rng.Next()).Take(rules.events).ToArray())
                Place(rows,free,reserved,d,"event",rng);

            Rows=rows.Select((row,d)=>row.Select((kind,i)=>new RoomNode(kind,d,i)).ToArray()).ToArray();
            for(int d=1;d<Rows.Length;d++) Connect(Rows[d-1],Rows[d],rng);
            LimitNormals(rules.maxNormals);
        }

        // На слиянии учитываем самую длинную серию со всех входящих дорог.
        void LimitNormals(int limit)
        {
            var streak=new Dictionary<RoomNode,int>();
            foreach(var node in Rows.SelectMany(row=>row))
            {
                streak.TryGetValue(node,out int count);
                if (node.Kind!="normal") continue;
                if (Generated && count>=limit)
                {
                    node.Kind=node.Next.Any(n=>n.Kind=="event")?"camp":"event";
                    continue;
                }
                // На короткой карте оставляем развилку после элиты, после двух боёв ведём на привал.
                if (!Generated && count+1>=limit && node.Next.Any(n=>n.Kind!="normal"))
                    node.Next.RemoveAll(n=>n.Kind=="normal");
                foreach(var next in node.Next)
                    streak[next]=Math.Max(count+1,streak.TryGetValue(next,out int prior)?prior:0);
            }
        }

        static void Place(List<string[]> rows,List<int> free,int[] reserved,int depth,string kind,Random rng)
        {
            int column=rng.Next(rows[depth].Length-(kind=="elite"?0:1));
            if(kind!="elite" && column>=reserved[depth]) column++;
            rows[depth][column]=kind;
            free.Remove(depth);
        }

        // При изменении ширины раздваивается или сливается одна соседняя пара.
        static void Connect(RoomNode[] from,RoomNode[] to,Random rng)
        {
            if(from.Length==1 || to.Length==1)
            {
                foreach(var node in from) node.Next.AddRange(to);
                return;
            }
            int pivot=rng.Next(Math.Min(from.Length,to.Length));
            for(int i=0;i<Math.Max(from.Length,to.Length);i++)
            {
                int left=from.Length<to.Length && i>pivot?i-1:i;
                int right=from.Length>to.Length && i>pivot?i-1:i;
                from[left].Next.Add(to[right]);
            }
        }

        internal void Complete(RoomNode node)
        {
            node.Cleared=true;
            Current=node;
        }

        // Обход только по настоящим рёбрам, включая обе ветви до слияния.
        public HashSet<RoomNode> Reachable()
        {
            var result=new HashSet<RoomNode>(Choices);
            for(int d=Current==null?0:Current.Depth+1;d<Rows.Length;d++)
                foreach(var node in Rows[d])
                    if (result.Contains(node)) result.UnionWith(node.Next);
            return result;
        }

        public HashSet<RoomNode> PathsTo(RoomNode goal,HashSet<RoomNode> reachable)
        {
            var path=new HashSet<RoomNode>();
            if (goal==null || !reachable.Contains(goal)) return path;
            path.Add(goal);
            for(int d=goal.Depth-1;d>=0;d--)
                foreach(var node in Rows[d])
                    if (reachable.Contains(node) && node.Next.Any(path.Contains)) path.Add(node);
            return path;
        }

        public IEnumerable<RoomNode> Branch(RoomNode start)
        {
            yield return start;
            while(start.Next.Count==1 && Rows[start.Depth+1].Length>1 &&
                Rows[start.Depth].Count(n=>n.Next.Contains(start.Next[0]))==1)
            {
                start=start.Next[0];
                yield return start;
            }
        }
    }
}
