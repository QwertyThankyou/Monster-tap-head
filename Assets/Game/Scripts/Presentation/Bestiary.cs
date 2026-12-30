using System.Linq;
using UnityEngine;

namespace Garden
{
    public partial class GardenGame
    {
        bool bestiary;
        General viewed;

        void OpenBestiary()
        {
            viewed=c.generals.FirstOrDefault(g=>profile.Defeated(g.id)>0 && !menu && g==F.Opponent)
                ?? c.generals.FirstOrDefault(g=>profile.Defeated(g.id)>0);
            bestiary=true;
        }

        static int GeneralIcon(string id)
        {
            switch(id)
            {
                case "raven": return 4;
                case "legionnaire": return 5;
                case "madMage": return 6;
                case "chad": return 7;
                case "vineLady": return 13;
                case "abraham": return 6;
                case "erik": return 12;
                case "banatu": return 9;
                default: return 15;
            }
        }

        string EnemyAbility(Enemy card)
        {
            switch(card.id)
            {
                case "feed": return "Одному зверю +"+card.damageBonus+" атаки и +"+card.healthBonus+" здоровья до конца боя, а также щит.";
                case "chains": return "Все бойцы на одной линии пропускают следующую атаку.";
                case "cage": return "На переднем ряду напротив бойца. При разрушении выпускает случайного узника.";
                case "rally": return "У живых союзников +"+card.damageBonus+" к атаке до конца боя.";
                case "weaken": return "Снижает атаку бойцов одной линии на "+c.combat.weaken+". Выбирает линию с наибольшей суммой атак.";
                case "guard": return "Даёт +"+c.combat.guardHealth+" к текущему и максимальному здоровью в самой заполненной союзной линии.";
                case "ice": return "Базовый урон "+c.combat.mediumDamage+". Заморозка заставляет бойца пропустить атаку.";
                case "wave": return "Урон всем бойцам одной линии. Базовый урон "+c.combat.lowDamage+".";
                case "vine": return "Опутывает бойца, и он пропускает следующую атаку.";
                case "cloud": return "Снижает атаку в одной линии на "+Mathf.RoundToInt(card.attackReduction*100)+"%.";
                default: return Ability(new Unit(card.name,card.kind,1,0){Type=card});
            }
        }

        void BestiaryScreen()
        {
            Fill(0,0,W,H,Fade(Ink,0.93f));
            int known=c.generals.Count(g=>profile.Defeated(g.id)>0);
            Text(74,38,800,72,"Бестиарий    /    "+known+" из "+c.generals.Length,36,Gold,true,true);
            Button(1134,47,226,55,menu?"В меню":"Вернуться в бой",()=>bestiary=false,true);
            for(int i=0;i<c.generals.Length;i++)
            {
                var general=c.generals[i];
                int wins=profile.Defeated(general.id);
                int y=119+i*85;
                Box(70,y,423,79,viewed==general?Hex("234245"):Panel,viewed==general?Gold:Edge,2);
                if (wins==0)
                {
                    Text(85,y,74,79,"?",34,Dim,true);
                    Text(172,y,299,79,"Не побеждён",20,Dim,false,true);
                    continue;
                }
                Tile(fighters,GeneralIcon(general.id),new Rect(79,y+4,70,70));
                Text(158,y,328,47,general.name,18,Paper,true,true);
                Text(158,y+46,328,29,"Побед   "+wins,19,Mint,true,true);
                Hit(70,y,423,79,()=>viewed=general);
            }
            Box(520,146,840,659,Panel,Edge,2);
            if(viewed==null)
            {
                Text(590,359,700,140,"Победи генерала, чтобы увидеть его способности и состав армии.",28,Paper,true);
                return;
            }
            Trait(viewed,out var title,out var rule,out var advice,out var color);
            Tile(fighters,GeneralIcon(viewed.id),new Rect(547,158,120,120));
            Text(685,162,634,42,viewed.name,27,color,true,true);
            Text(685,205,635,72,title+"   ·   "+rule,19,Paper,false,true);
            for(int i=0;i<viewed.deck.Length;i++)
            {
                var entry=viewed.deck[i];
                var card=c.enemyCards.First(a=>a.id==entry.card);
                var stats=c.enemyStats.FirstOrDefault(s=>s.id==entry.card);
                int y=295+i*99;
                Fill(549,y,782,1,Edge);
                Text(552,y+5,410,36,card.name+"   ×"+entry.copies,20,Gold,true,true);
                string info=stats==null?"Заклинание": "Атака / здоровье    "+stats.damage+" / "+stats.health;
                Text(964,y+5,357,36,info,17,Dim);
                Text(552,y+40,769,50,EnemyAbility(card),18,Paper,false,true);
            }
            if(viewed.id=="banatu")
            {
                Text(555,505,762,42,"Кто выйдет из клетки    ·    атака / здоровье",19,Gold,true,true);
                for(int i=0;i<c.prison.inmates.Length;i++)
                {
                    var id=c.prison.inmates[i];
                    var stats=c.enemyStats.First(a=>a.id==id);
                    Text(557,548+i*43,740,42,c.enemyCards.First(a=>a.id==id).name+"    "+stats.damage+" / "+stats.health,19,Paper,false,true);
                }
            }
            Box(544,702,790,80,Ink,color);
            Text(563,706,752,72,advice,19,Paper,false,true);
        }
    }
}
