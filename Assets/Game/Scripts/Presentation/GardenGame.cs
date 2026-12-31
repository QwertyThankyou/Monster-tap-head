using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace Garden
{
    public partial class GardenGame : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (SceneManager.GetActiveScene().name == "SampleScene")
                new GameObject("Терновый сад").AddComponent<GardenGame>();
        }

        Config c;
        Expedition run;
        Battle F => run.Fight;
        readonly Controls input = new Controls();
        Texture2D portraits, garden, sigils;
        Font uiFont;
        float clickStart=-1;
        Vector2 clickPoint;
        RenderTexture cores;
        int schoolIndex;
        bool shelf, sample;
        Card selected, editing;
        bool practice, warnEmpty, menu, inventory, quit;
        string pile, tip, notice;
        float noticeUntil, stepStart, duration;
        Beat current;
        readonly List<string> history = new List<string>();
        int deckPage, bagPage, pilePage;
        Item salvage;
        Action pending;
        GUIStyle style;
        const float W = 1440, H = 900;
        float Scale => Mathf.Min(Screen.width / W, Screen.height / H);
        Vector2 Offset => new Vector2((Screen.width - W * Scale) / 2, (Screen.height - H * Scale) / 2);
        static readonly Color Ink = Hex("0A171D"), Panel = Hex("10242A"), Edge = Hex("426068"),
            Gold = Hex("F3CB80"), Paper = Hex("FFF4D9"), Dim = Hex("D0E0E2"), Mint = Hex("94EDD1"), Red = Hex("FFA492");
        static readonly Color[] Grades = { Dim, Mint, Hex("86C6FF"), Hex("DBA3FF"), Gold };
        static Color Hex(string code) { ColorUtility.TryParseHtmlString("#" + code, out var value); return value; }
        static Color Fade(Color color, float a) { color.a = a; return color; }

        void Awake()
        {
            c = JsonUtility.FromJson<Config>(Resources.Load<TextAsset>("GameConfig").text);
            var atlas = Resources.Load<Texture2D>("Cores");
            cores = new RenderTexture(atlas.width,atlas.height,0) { useMipMap=true, autoGenerateMips=true };
            var opacity = new Material(Resources.Load<Shader>("CoreOpacity"));
            var previous = RenderTexture.active;
            Graphics.Blit(atlas,cores,opacity);
            RenderTexture.active = previous;
            Destroy(opacity);
            portraits = Resources.Load<Texture2D>("Portraits");
            garden = Resources.Load<Texture2D>("ThornGate");
            sigils=Resources.Load<Texture2D>("Sigils");
            items = Resources.Load<Texture2D>("Items");
            arena = Resources.Load<Texture2D>("Courtyard");
            fighters = Resources.Load<Texture2D>("Fighters");
            shelves = Resources.Load<Texture2D>("Shop");
            parchment=Resources.Load<Texture2D>("Parchment");
            uiFont=Resources.Load<Font>("UiFont");
            LoadGuide();
            LoadProfile();
            menu = true;
        }

        void OnDestroy()
        {
            if (cores) cores.Release();
            if (chestBoard) Destroy(chestBoard);
            foreach(var icon in chanceIcons.Values) if(icon) Destroy(icon);
        }

        void NewGame(bool tutorial, bool training = false,bool preview=false,bool shortRoute=false)
        {
            if (!training && !preview && !profile.CanPlay(c.schools[schoolIndex])) return;
            resultItems=null;
            ResetChest();
            ResetEvent();
            selecting=false;
            run = new Expedition(c, tutorial, Environment.GetCommandLineArgs().Contains("-garden-smoke") ? new Random(11) : new Random(),c.schools[training ? 0 : schoolIndex],profile,shortRoute || preview || training,selectedPrestige);
            mapDepth=-1;
            cue = tutorial?(Lesson?)null:Lesson.Map;
            shelf=sample=false;
            selected = null;
            editing = run.Cards.First();
            warnEmpty = practice = menu = inventory = quit = false;
            pile = notice = null;
            salvage = null;
            deckPage = bagPage = 0;
            CancelDrag();
            if (tutorial) EnterRoom(run.Path.Choices.First());
        }

        void Update()
        {
            if (Scale <= 0) return;
            input.Read(Offset, Scale);
            if (showPaths) { if(input.Cancel) showPaths=false; return; }
            if (bestiary)
            {
                if (input.Cancel) bestiary=false;
                return;
            }
            if (GuideInput()) { mapDrag=false; return; }
            if (!menu && !inventory && !quit && run.Phase==Phase.Map) RoadInput();
            if (menu) { if(input.Cancel) { shelf=selecting=false; if (!profile.CanPlay(c.schools[schoolIndex])) schoolIndex=0; } return; }
            if (run.Phase==Phase.Victory || run.Phase==Phase.Defeat) return;
            if (input.Cancel)
            {
                if (warnEmpty) warnEmpty=false;
                else if (quit) quit = false;
                else if (held != null || rotateNext) CancelDrag();
                else if (salvage != null) salvage = null;
                else if (run.Phase==Phase.Chest && chestItem!=null) ResetChest();
                else if (run.Phase==Phase.Event && CancelEvent()) return;
                else if (practice && current == null) menu = true;
                else if (inventory && run.Phase!=Phase.Prepare) inventory = false;
                else if (pile != null) pile = null;
                else if (selected != null) selected = null;
                else if (current == null) quit = true;
            }
            if (!practice && !inventory && pile == null && !quit && run.Phase == Phase.Battle && !F.Busy &&
                input.Number >= 0 && input.Number < F.Player.Hand.Count) SelectCard(F.Player.Hand[input.Number]);
        }

        void StartPractice()
        {
            NewGame(false,true);
            practice = true;
            run.PreparePractice();
            var loot = new Loot(c, new Random());
            foreach(var piece in editing.Gear.ToArray()) run.Remove(editing,piece);
            foreach (var spec in c.bastion.items)
            {
                var item = loot.Named(spec.id);
                run.Bag.Add(item);
                run.Place(editing,item,spec.x,spec.y);
            }
            ShowBag();
        }

        void TryPreset(Preset preset)
        {
            NewGame(false,preview:true);
            sample=true;
            run.PreparePreset(preset);
            ShowBag();
        }

        void Shoot()
        {
            inventory = false;
            Begin();
            StartCoroutine(Animate(F.Practice(editing)));
        }

        void SelectCard(Card card)
        {
            if (F.Used(card)) return;
            if (!card.Assembled) { Message(card.Blocked); return; }
            selected = selected == card ? null : card;
        }

        void Message(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + 3;
        }

        void EnterRoom(RoomNode room)
        {
            run.Enter(room);
            if (run.Phase==Phase.Prepare) ShowBag();
        }

        void StartFight()
        {
            CancelDrag();
            notice=null;
            if (run.HasAssembly) Begin();
            else warnEmpty=true;
        }

        void ShowBag()
        {
            salvage = null;
            inventory = true;
        }

        void Begin()
        {
            inventory=false;
            selected = null;
            warnEmpty = false;
            history.Clear();
            run.Begin();
        }

        void Act(bool enemy, int row, int col)
        {
            var steps = F.Play(selected, enemy, row, col);
            if (!F.Busy) return;
            selected = null;
            StartCoroutine(Animate(steps));
        }

        IEnumerator Animate(IEnumerable<Beat> beats)
        {
            using (var iterator = beats.GetEnumerator())
            while (true)
            {
                snapshot.Clear();
                foreach (var u in F.Field.Side(false).Concat(F.Field.Side(true))) snapshot.Add(u, u.Hp);
                snapshot[F.Hero] = F.Hero.Hp;
                snapshot[F.Boss] = F.Boss.Hp;
                if (!iterator.MoveNext()) break;
                var b = iterator.Current;
                current = b;
                history.Insert(0, practice ? b.Text : F.Round + "   " + b.Text);
                stepStart = Time.unscaledTime;
                duration = b.Signal != BattleSignal.None ? c.combat.abilitySeconds :
                    b.Source?.Arc == true ? c.combat.swordArc : c.combat.actionSeconds;
                yield return new WaitForSecondsRealtime(duration);
            }
            current = null;
            if (F.Finished)
            {
                if (sample)
                {
                    menu=shelf=true;
                    Message(F.Won?"Победа в пробном бою":"Поражение в пробном бою");
                    yield break;
                }
                run.Finish();
                SaveResult();
                bagPage = 0;
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Scale <= 0) return;
            if (uiFont != null) GUI.skin.font = uiFont;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = true, richText = false };
                if (uiFont != null) style.font = uiFont;
            }
            var old = GUI.matrix;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), garden, ScaleMode.ScaleAndCrop);
            GUI.matrix = Matrix4x4.TRS(Offset, Quaternion.identity, Vector3.one * Scale);
            Fill(-W, -H, 3 * W, 3 * H, Fade(Ink, menu ? 0.04f : 0.54f));
            tip = null;
            pending = null;
            if (!bestiary && !showPaths) CheckGuide();
            if (Reading) input.Consume();
            if(showPaths) Paths();
            else if (bestiary) BestiaryScreen();
            else if (menu) Title();
            else if (run.Phase==Phase.Victory || run.Phase==Phase.Defeat) End();
            else if (warnEmpty)
            {
                Box(303,285,834,330,Ink,Gold,2);
                Text(346,319,748,64,"Нет доступных карт",34,Gold,true);
                Text(345,391,750,92,"В бою останется только завершать ход. Верни основу в карту или добавь кукле здоровье.",23,Paper);
                Button(360,505,340,66,"К снаряжению",()=>{warnEmpty=false; ShowBag();},true);
                Button(740,505,340,66,"Всё равно начать",Begin);
            }
            else if (quit) Confirm();
            else if (run.Phase==Phase.Chest) ChestScreen();
            else if (run.MagicPending) MagicReward();
            else if (run.Phase==Phase.Event) EventScreen();
            else if (inventory || run.Phase == Phase.Reward) Inventory();
            else if (pile != null) Pile();
            else
            {
                if (run.Phase!=Phase.Map) Header();
                switch (run.Phase)
                {
                    case Phase.Map: Map(); break;
                    case Phase.Prepare:
                    case Phase.Battle: Battlefield(); break;
                    case Phase.Camp: Camp(); break;
                    

                }
            }
            if (tip != null)
            {
                float x = Mathf.Clamp(input.Position.x - 180, 8, W - 408);
                style.fontSize=18;
                style.fontStyle=FontStyle.Normal;
                float height=Mathf.Clamp(style.CalcHeight(new GUIContent(tip),372)+28,56,InFight || input.Terms?485:300);
                float y = input.Position.y > H/2 ? input.Position.y-height-22 : input.Position.y+24;
                if (!menu && !showPaths && (inventory || Market))
                {
                    if (input.Position.y<154) { x=700; y=306; }
                    else if (input.Position.y>700) { x=680; y=550-height; }
                }
                else if (!menu && run.Phase==Phase.Battle && input.Position.y>645) y=564-height;
                y=Mathf.Clamp(y,4,H-height-4);
                Box(x,y,400,height,Ink,Gold);
                Text(x+14,y+6,372,height-12,tip,18,Paper,false,true);
            }
            if (notice != null && Time.unscaledTime < noticeUntil)
            {
                Box(340, 16, 760, 56, Ink, Mint);
                Text(346, 16, 748, 56, notice, 20, Mint);
            }
            if (Reading)
            {
                pending = null;
                DrawGuide();
            }
            else if (!bestiary && !showPaths) DrawCue();
            float ripple=(Time.unscaledTime-clickStart)/0.24f;
            if(ripple<1 && ripple>=0)
            {
                float radius=8+35*ripple;
                Color light=Fade(Gold,0.8f*(1-ripple));
                GUI.DrawTexture(new Rect(clickPoint.x-radius,clickPoint.y-radius,2*radius,2*radius),
                    Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,light,2,radius);
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    var dir=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                    Line(clickPoint+dir*radius,clickPoint+dir*(radius+6),light,2);
                }
            }
            GUI.matrix = old;
            input.Consume();
            pending?.Invoke();
        }

        void Fill(float x, float y, float w, float h, Color color, float radius = 0)
        {
            if (w <= 0 || h <= 0) return;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        void Box(float x, float y, float w, float h, Color color, Color border, float thickness = 1, float radius = 10)
        {
            if (color.a < 1)
            {
                GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, border, thickness, radius);
                Fill(x + thickness, y + thickness, w - thickness * 2, h - thickness * 2, color, radius);
                return;
            }
            Fill(x, y, w, h, border, radius);
            Fill(x + thickness, y + thickness, w - thickness * 2, h - thickness * 2, color, radius - thickness);
        }

        void Text(float x, float y, float w, float h, string label, int size, Color color, bool bold = false, bool left = false)
        {
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            style.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            style.normal.textColor = color;
            style.fontSize = size;
            var content = new GUIContent(label);
            while (style.fontSize > 12 && style.CalcHeight(content, w) > h) style.fontSize--;
            GUI.Label(new Rect(x, y, w, h), content, style);
        }

        // Два ряда атласа. Границы указаны в пикселях исходного рисунка.
        void CoreArt(int icon,float x,float y,float size)
        {
            float left=(icon%4)*444f;
            var uv=new Rect(left/1774f,icon<4 ? 488f/887 : 0f,442f/1774,(icon<4?399f:488f)/887);
            float w=icon<4 ? size : size*0.91f, h=icon<4 ? size*0.90f : size;
            GUI.DrawTextureWithTexCoords(new Rect(x+(size-w)/2,y+(size-h)/2,w,h),cores,uv);
        }

        void Art(float x, float y, float w, float h, int index)
        {
            float u = index % 4, v = 3 - index / 4;
            float a = Mathf.Min(1, w / h) * 0.238f, b = Mathf.Min(1, h / w) * 0.238f;
            // На широких карточках смещаем кадр к глазам персонажа.
            float bias = index == 1 || index == 4 || index == 7 || index == 8 ? 0.36f : 0f;
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), portraits,
                new Rect((u + 0.5f) / 4 - a / 2, (v + 0.5f) / 4 - b / 2 + bias * (0.238f - b), a, b));
        }

        void Line(Vector2 from, Vector2 to, Color color, float width = 2)
        {
            var saved = GUI.matrix;
            // Сначала работаем в координатах макета, затем применяем масштаб и поля окна.
            float angle = Vector2.SignedAngle(Vector2.right, to - from);
            GUI.matrix = saved * Matrix4x4.TRS(from, Quaternion.Euler(0,0,angle), Vector3.one);
            Fill(0, -width / 2, (to - from).magnitude, width, color);
            GUI.matrix = saved;
        }

        bool Over(float x, float y, float w, float h) => !Reading && new Rect(x, y, w, h).Contains(input.Position);
        void Hit(float x, float y, float w, float h, Action action, string help = null)
        {
            if (!Over(x, y, w, h)) return;
            if (input.Pressed && action != null)
            {
                clickPoint=input.Position;
                clickStart=Time.unscaledTime;
                pending=action;
            }
            if (!string.IsNullOrEmpty(help)) tip = help;
        }

        void Button(float x, float y, float w, float h, string label, Action action, bool prime = false, string help = null)
        {
            bool hot = Over(x, y, w, h) && action != null;
            Hit(x,y,w,h,action,help);
            bool enabled=action!=null;
            bool pressed=hot && Time.unscaledTime-clickStart<0.11f && new Rect(x,y,w,h).Contains(clickPoint);
            float top=y+(pressed?3:hot?-2:0);
            Color border=!enabled?Edge:prime || hot?Gold:Hex("507473");
            Color fill=!enabled?Ink:prime?(pressed?Hex("D99F53"):hot?Paper:Gold):hot?Hex("275450"):Hex("142E32");
            if(enabled) Fill(x,y+4,w,h,Hex("061014"),10);
            if(hot && !pressed) Fill(x-3,top-3,w+6,h+6,Fade(Gold,0.16f),13);
            Box(x,top,w,h,fill,border,hot?2:1,10);
            if(enabled) Fill(x+9,top+2,w-18,2,Fade(Paper,hot?0.46f:0.14f));
            Text(x+6,top,w-12,h,label,prime && h>=70?23:20,!enabled?Hex("839B9E"):prime?Ink:Paper,true);
        }
    }
}
