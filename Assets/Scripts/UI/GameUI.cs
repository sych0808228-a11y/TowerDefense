using UnityEngine;
using System.Collections.Generic;
namespace Realm
{
    public sealed partial class GameUI:MonoBehaviour
    {
        GameManager game;
        Battle B=>game.Fight;
        Texture2D cover,terrain,trail;
        readonly Dictionary<int,GUIStyle> fonts=new Dictionary<int,GUIStyle>();
        static readonly Color Ink=new Color(.033f,.066f,.094f,.95f), Gold=new Color(1,.79f,.34f), Pale=new Color(.76f,.86f,.88f);
        static readonly Color[] Tints={new Color(.44f,.85f,.53f),new Color(1,.46f,.23f),new Color(.37f,.85f,1),new Color(.78f,.51f,1)};
        int mission,slot=-1,choice=-1;
        bool atlas,help;
        float width,scale;
        float left,top;
        int confirmation;
        bool smoke,aiming;
        void AimStrike()
        {
            if(!B.CanStrike){Say("Дождись врагов и полного заряда");return;}
            aiming=!aiming;
            slot=choice=-1;
            until=0;
        }
        static void SetDisplay(bool full)
        {
            if(Application.isEditor)return;
            var display=Screen.mainWindowDisplayInfo;
            if(full)Screen.SetResolution(display.width,display.height,FullScreenMode.FullScreenWindow);
            else
            {
                int unit=Mathf.Max(1,Mathf.Min(display.width/20,display.height/12));
                Screen.SetResolution(16*unit,9*unit,FullScreenMode.Windowed);
            }
        }
        void Preferences(float y)
        {
            if(Button(new Rect(525,y,265,54),game.Muted?"Звук выключен":"Звук включён"))game.ToggleAudio();
            if(Button(new Rect(810,y,265,54),Screen.fullScreen?"В окно   F11":"На весь экран   F11",false,!Application.isEditor))SetDisplay(!Screen.fullScreen);
        }
        Vector2 mouse;
        string message;
        float until;
        void Awake()
        {
            game=GetComponent<GameManager>();
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-realmSmoke")<0)
                gameObject.AddComponent<Relay.Command>();
            cover=Resources.Load<Texture2D>("UI/menu-background");
            mission=game.Unlocked;
            smoke=System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-realmSmoke")>=0;
            if(!smoke)SetDisplay(true);
            else StartCoroutine(Preview());
        }
        // Capture the real Windows player without completing a level or changing progress.
        System.Collections.IEnumerator Preview()
        {
            Application.runInBackground=true;
            var frame=new WaitForEndOfFrame();
            for(int i=0;i<8;i++)yield return frame;
            Capture("menu");
            help=true;
            yield return frame;
            Capture("towers");
            help=false;
            atlas=true;
            yield return frame;
            Capture("atlas");
            Enter(0);
            yield return frame;
            Capture("planning");
            B.Buy(0,0);
            B.Buy(1,1);
            B.StartWave();
            for(int i=0;i<330;i++)B.Tick(1f/60);
            yield return frame;
            Capture("battle");
            if(B.CanStrike)
            {
                B.Strike(B.Enemies[B.Enemies.Count-1].Position);
                for(int i=0;i<23;i++)B.Tick(1f/60);
                yield return frame;
                Capture("strike");
            }
            game.Paused=true;
            yield return frame;
            Capture("pause");
            SetDisplay(true);
            for(int i=0;i<18;i++)yield return frame;
            game.Paused=false;
            yield return frame;
            Capture("fullscreen");
            Debug.Log($"DISPLAY {Screen.width}x{Screen.height} {Screen.fullScreenMode} desktop={Screen.mainWindowDisplayInfo.width}x{Screen.mainWindowDisplayInfo.height}");
            for(int i=0;i<6000&&B.Active&&!B.Choosing;i++)
            {
                if(B.State==Phase.Planning)B.StartWave();
                B.Tick(1f/60);
            }
            yield return frame;
            if(B.Choosing)Capture("relics");
            Application.Quit();
        }
        static void Capture(string name)
        {
            var shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            System.IO.File.WriteAllBytes(Application.dataPath+"/../../unity-"+name+".png",shot.EncodeToPNG());
            Destroy(shot);
        }
        void Enter(int id)
        {
            confirmation=0;
            aiming=false;
            game.Enter(id);
            slot=choice=-1;
            until=0;
            if(trail!=null)Destroy(trail);
            if(id<0){atlas=true;mission=game.Unlocked;return;}
            mission=id;
            terrain=Resources.Load<Texture2D>("Map/"+B.Map.Art);
            trail=Trail.Paint(B.Map,B.Mission.Chapter);
        }
        void Say(string text){message=text;until=Time.unscaledTime+2;}
        void Box(Rect r,Color color,float radius=0)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Dot(Vector2 p,float r,Color color)=>Box(new Rect(p.x-r,p.y-r,2*r,2*r),color,r);
        void Line(Vector2 a,Vector2 b,float thick,Color c)
        {
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,b-a)),Vector3.one);
            Box(new Rect(0,-thick/2,(b-a).magnitude,thick),c,thick/2);
            GUI.matrix=old;
        }
        void Text(Rect rect,string text,int size,Color color,bool left=false)
        {
            if(!fonts.TryGetValue(size,out var style))
            {
                style=new GUIStyle(GUI.skin.label){fontSize=size,wordWrap=true,fontStyle=FontStyle.Bold,padding=new RectOffset()};
                fonts[size]=style;
            }
            style.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            style.normal.textColor=color;
            GUI.Label(rect,text,style);
        }
        bool Button(Rect r,string text,bool primary=false,bool enabled=true,int size=19)
        {
            enabled&=GUI.enabled;
            bool hover=enabled&&r.Contains(mouse);
            Color fill=primary?Gold:new Color(.10f,.19f,.23f,.96f);
            if(hover)fill=Color.Lerp(fill,Color.white,.16f);
            if(!enabled)fill=new Color(.082f,.135f,.16f,.98f);
            var face=r;
            bool click=enabled&&GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(hover)face.y+=GUIUtility.hotControl!=0?2:-2;
            Box(new Rect(r.x,r.y+4,r.width,r.height),primary&&enabled?new Color(.57f,.30f,.09f):new Color(.016f,.035f,.055f),14);
            Box(face,primary&&enabled?new Color(1,.9f,.61f):new Color(.22f,.33f,.36f),14);
            Box(new Rect(face.x+1,face.y+1,face.width-2,face.height-2),fill,13);
            Text(face,text,size,!enabled?new Color(.63f,.71f,.73f):primary?Ink:Color.white);
            return click;
        }
        void OnGUI()
        {
            if(Screen.width<1||Screen.height<1)return;
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.F11)
            {
                SetDisplay(!Screen.fullScreen);
                Event.current.Use();
            }
            scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            width=Screen.width/scale;
            float offset=(Screen.height-900*scale)/2;
            mouse=(Event.current.mousePosition-Vector2.up*offset)/scale;
            GUI.matrix=Matrix4x4.TRS(new Vector3(0,offset),Quaternion.identity,new Vector3(scale,scale,1));
            Rect full=new Rect(0,-offset/scale,width,Screen.height/scale);
            GUI.DrawTexture(full,B==null?cover:terrain,ScaleMode.ScaleAndCrop);
            float x=(width-1600)/2;
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(x,0));
            mouse.x-=x;
            left=-x;
            top=-offset/scale;
            if(B==null){Menu();return;}
            if(!B.CanStrike||game.Paused)aiming=false;
            Field();
            if(game.Paused||!B.Active){Overlay();return;}
            if(B.Choosing){RelicMenu();return;}
            Hud();
            if(Event.current.type==EventType.KeyDown)Keys();
        }
        static readonly string[] RelicNames={"","Зоркий глаз","Звёздный дождь","Казна","Охота","Ярость","Страж"};
        static readonly string[] RelicInfo={"","Радиус всех башен растёт на 25. Действует и на новые башни.","В начале каждой волны метеорит получает 5 делений заряда.","Сразу получи 60 золота на строительство или улучшения.","На второй половине пути враги получают метку и на 35% больше урона.","Форсаж длится 9 секунд вместо 5. Доступен раз за волну.","Один раз спасает от смертельного прорыва и оставляет 8 прочности. Боссов не остановит."};
        void RelicMenu()
        {
            Box(new Rect(left,top,width,900-2*top),new Color(.01f,.025f,.045f,.8f));
            Text(new Rect(0,83,1600,55),$"ВОЛНА {B.Round} ОТРАЖЕНА     /     {B.Gold} ЗОЛОТА",21,Gold);
            Text(new Rect(0,141,1600,80),"Выбери дар маяка",49,Color.white);
            Text(new Rect(0,212,1600,47),"Выбор действует до конца миссии. Время остановлено.",21,Pale);
            int pick=-1;
            var ev=Event.current;
            if(ev.type==EventType.KeyDown)
            {
                if(ev.keyCode>=KeyCode.Alpha1&&ev.keyCode<=KeyCode.Alpha3)pick=ev.keyCode-KeyCode.Alpha1;
                if(ev.keyCode==KeyCode.Escape||ev.keyCode==KeyCode.P)game.Paused=true;
                ev.Use();
            }
            for(int i=0;i<3;i++)
            {
                int id=(B.Round==2?1:4)+i;
                float x=210+400*i;
                var card=new Rect(x,294,380,453);
                bool hot=card.Contains(mouse);
                Color color=i==0?Tints[0]:i==1?Tints[3]:Gold;
                Box(card,hot?Gold:color,26);
                Box(new Rect(x+3,297,374,447),Color.Lerp(Ink,color,hot?.19f:.065f),24);
                Vector2 center=new Vector2(x+190,393);
                Dot(center,64,Ink);
                Dot(center,55,new Color(color.r,color.g,color.b,.14f));
                if(id==1||id==4)
                {
                    Dot(center,35,color);Dot(center,29,Ink);Dot(center,13,color);
                    if(id==4)for(int j=0;j<4;j++)
                    {
                        Vector2 d=new Vector2(Mathf.Sin(j*Mathf.PI/2),Mathf.Cos(j*Mathf.PI/2));
                        Line(center+d*22,center+d*47,6,color);
                    }
                }
                else if(id==2||id==5)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        Vector2 a=center+new Vector2(18*j-12,16-15*Mathf.Abs(j));
                        Line(a,a+new Vector2(23,-36),8,color);
                        Dot(a,10,Color.white);
                    }
                }
                else if(id==3)
                {
                    for(int j=0;j<4;j++)Box(new Rect(center.x-31,center.y+22-j*16,62,12),color,6);
                }
                else Crystal(center,36,color);
                Text(new Rect(x,474,380,46),RelicNames[id],29,color);
                Text(new Rect(x+28,522,324,113),RelicInfo[id],20,Color.white);
                Box(new Rect(x+45,659,290,58),hot?Gold:Ink,13);
                Text(new Rect(x+45,659,290,58),$"Взять   [{i+1}]",21,hot?Ink:Pale);
                if(GUI.Button(card,GUIContent.none,GUIStyle.none))pick=i;
            }
            if(pick>=0&&B.Choose(pick))
            {
                slot=choice=-1;
                Say("Дар получен   •   "+RelicNames[(int)(B.Round==2?B.First:B.Second)]);
            }
        }
        void Menu()
        {
            Box(new Rect(-width,-900,width*3,2700),new Color(.01f,.025f,.055f,atlas?.66f:.26f));
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape)
            {
                help=atlas=false;
                Event.current.Use();
            }
            if(!atlas)
            {
                Box(new Rect(480,104,640,692),new Color(.024f,.062f,.092f,.9f),36);
                Box(new Rect(752,148,96,4),Gold,2);
                Text(new Rect(490,176,620,105),"REALM GUARD",72,Gold);
                Text(new Rect(500,278,600,46),"Ч Е Т Ы Р Е    М А Я К А",24,Pale);
                Text(new Rect(500,351,600,49),$"Миссия {game.Unlocked+1:00}    /    "+new Campaign(game.Unlocked).Title,22,Color.white);
                GUI.enabled=!help;
                if(Button(new Rect(525,420,550,74),game.Unlocked==0?"Начать поход":"Продолжить поход",true,true,26)){Enter(game.Unlocked);return;}
                if(Button(new Rect(525,514,265,54),"Карта похода"))atlas=true;
                if(Button(new Rect(810,514,265,54),"Как играть"))help=true;
                Preferences(588);
                if(Button(new Rect(525,662,265,54),"Режим «Рубеж»"))GetComponent<Relay.Command>().Open();
                if(Button(new Rect(810,662,265,54),"Выйти из игры"))Application.Quit();
                GUI.enabled=true;
                if(help)
                {
                    Box(new Rect(170,42,1260,816),new Color(.02f,.045f,.06f),31);
                    Text(new Rect(200,68,1200,54),"Как удержать крепость",35,Gold);
                    Text(new Rect(210,133,1180,70),"Нажми на плюс и выбери башню. Пробел — начать волну. U — улучшить выбранную башню.\nЛёд усиливает взрыв мортиры на 50%. Гроза пробивает броню.",21,Pale);
                    for(int i=0;i<4;i++)
                    {
                        float x=452+i*254;
                        Text(new Rect(x-120,219,240,40),Tower.Names[i],25,Tints[i]);
                        for(int level=1;level<=3;level++)
                        {
                            float y=334+(level-1)*142;
                            if(i==0)Text(new Rect(189,y-42,158,42),"Уровень "+level,21,level==3?Gold:Pale);
                            DrawTower(new Vector2(x,y),i,level);
                        }
                        Text(new Rect(x-125,663,250,42),Tower.Talents[i],19,Gold);
                    }
                    Text(new Rect(200,710,1200,40),"E   Метеорит      •      F   Скорость      •      T   Цель      •      Q   Форсаж      •      P   Пауза",19,Pale);
                    if(Button(new Rect(610,769,380,58),"Понятно",true))help=false;
                }
                if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return&&!Event.current.alt&&!help)Enter(game.Unlocked);
                return;
            }
            var m=new Campaign(mission);
            int start=m.Chapter*6;
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return&&!Event.current.alt&&mission<=game.Unlocked){Enter(mission);return;}
            if(Button(new Rect(65,58,170,54),"В меню"))atlas=false;
            Text(new Rect(310,44,980,76),$"Глава {m.Chapter+1}   /   {m.Region}",43,Gold);
            if(Button(new Rect(300,144,135,49),"Назад",false,start>0))mission=start-6;
            if(Button(new Rect(1165,144,135,49),"Далее",false,start<18))mission=start+6;
            Text(new Rect(442,145,716,48),"ПОХОД    /    24 МИССИИ",19,Pale);
            Vector2 Point(float i)=>new Vector2(220+i*232,350+75*Mathf.Sin(i*1.72f+m.Chapter));
            for(int j=0;j<=100;j++)Dot(Point(j*.05f),3,j*.05f+start<=game.Unlocked?Gold:Pale);
            for(int i=0;i<6;i++)
            {
                var p=Point(i);
                int id=start+i;
                bool open=id<=game.Unlocked;
                Dot(p,mission==id?51:42,mission==id?Gold:open?Pale:Color.gray);
                Dot(p,37,Ink);
                Text(new Rect(p.x-40,p.y-31,80,62),(id+1).ToString("00"),28,open?Gold:Pale);
                int stars=PlayerPrefs.GetInt("Stars"+id);
                for(int k=0;k<stars;k++)Dot(p+new Vector2(15*k-7.5f*(stars-1),60),5,Gold);
                if(GUI.Button(new Rect(p.x-55,p.y-55,110,110),GUIContent.none,GUIStyle.none))mission=id;
            }
            Box(new Rect(190,524,1220,278),Ink,28);
            Text(new Rect(244,551,735,52),m.Title,35,Color.white,true);
            Text(new Rect(244,615,735,84),m.Story,22,Pale,true);
            Text(new Rect(244,707,1075,60),m.Finale?m.Boss+"   /   "+m.Power+"   •   Прорыв босса означает поражение":$"{m.Waves} волн    ·    12 позиций    ·    20 прочности",20,Gold,true);
            bool unlocked=mission<=game.Unlocked;
            if(Button(new Rect(1025,607,330,74),unlocked?"Начать бой":"Пройди миссию "+mission,true,unlocked,22))Enter(mission);
        }

        void Keys()
        {
            var key=Event.current.keyCode;
            if(key==KeyCode.E)AimStrike();
            else if(key==KeyCode.Escape&&aiming)aiming=false;
            else if(key==KeyCode.P||key==KeyCode.Escape&&slot<0&&choice<0)game.Paused=true;
            else if(key==KeyCode.Escape)slot=choice=-1;
            else if(key==KeyCode.Space)B.StartWave();
            else if(key==KeyCode.F)game.Speed=3-game.Speed;
            else if(key==KeyCode.Q)B.Overdrive();
            else if(key==KeyCode.R)B.Repair();
            else if(key>=KeyCode.Alpha1&&key<=KeyCode.Alpha4)Pick(key-KeyCode.Alpha1);
            else if(slot>=0&&B.Towers[slot]!=null)
            {
                if(key==KeyCode.U)B.Upgrade(slot);
                if(key==KeyCode.Delete)Ask(3);
                if(key==KeyCode.T)Cycle(B.Towers[slot]);
            }
            Event.current.Use();
        }
        void Pick(int type)
        {
            aiming=false;
            if(B.Gold<Tower.Costs[type]){Say("Не хватает золота");return;}
            if(slot>=0&&B.Towers[slot]==null)
            {
                if(B.Buy(slot,type))slot=-1;
                choice=-1;
            }
            else{slot=-1;choice=type;}
        }
        void Ask(int action){confirmation=action;game.Paused=true;}
        void Cycle(Tower t){if(t.Type!=2)t.Priority=(Aim)(((int)t.Priority+1)%3);}
        void Hud()
        {
            // Keep both control bars at the physical edges on taller displays.
            var fieldMatrix=GUI.matrix;
            GUI.matrix=fieldMatrix*Matrix4x4.Translate(new Vector3(0,top));
            mouse.y-=top;
            Box(new Rect(left,0,width,88),Ink);
            Text(new Rect(22,9,175,65),B.Gold+" зол.",26,Gold);
            Text(new Rect(205,9,185,65),"Замок  "+B.Lives+"/20",21,new Color(1,.55f,.46f));
            Text(new Rect(405,9,190,65),$"Волна  {B.Round}/{B.Mission.Waves}",21,Pale);
            bool plan=B.State==Phase.Planning;
            if(plan)
            {
                Text(new Rect(585,8,537,67),B.Pending.Intel,17,Color.white);
                string call=B.Round==0?"Начать  [Space]":$"В бой   {B.Wait:0} с   +{B.Early}";
                if(Button(new Rect(1125,14,240,59),call,true))B.StartWave();
            }
            else
            {
                Text(new Rect(590,8,255,67),"Врагов  "+B.Remaining,21,Color.white);
                if(B.Chain>=2)
                {
                    Text(new Rect(853,10,242,48),"СЕРИЯ  ×"+B.Chain,24,Gold);
                    Box(new Rect(876,60,195*B.ChainTime/2,5),Gold,2);
                }
                string title=aiming?"Отмена  [E]":B.Charge==Battle.ChargeMax?"Метеорит  [E]":$"Метеорит  {B.Charge}/{Battle.ChargeMax}";
                if(Button(new Rect(1125,14,240,59),title,B.CanStrike,B.CanStrike))AimStrike();
                Box(new Rect(1139,68,212f*B.Charge/Battle.ChargeMax,4),Tints[1],2);
            }
            if(Button(new Rect(1380,14,93,59),"×"+game.Speed))game.Speed=3-game.Speed;
            if(Button(new Rect(1485,14,100,59),"Пауза"))game.Paused=true;
            GUI.matrix=fieldMatrix;
            mouse.y+=top;
            if(Event.current.type==EventType.MouseDown&&Event.current.button==1){aiming=false;slot=choice=-1;Event.current.Use();}
            if(Event.current.type==EventType.MouseDown&&mouse.y>88+top&&mouse.y<760-top)
            {
                if(aiming&&Event.current.button==0)
                {
                    if(B.Strike(mouse))aiming=false;
                    else Say("В круге нет врагов");
                    Event.current.Use();
                }
                slot=-1;
                if(Event.current.type==EventType.MouseDown&&Event.current.button==0)
                {
                    for(int i=0;i<B.Towers.Length;i++)
                        if(Vector2.Distance(mouse,B.Map.Sites[i])<54){slot=i;break;}
                    if(slot>=0&&choice>=0&&B.Towers[slot]==null)Pick(choice);
                }
                choice=-1;
                if(Event.current.type!=EventType.Used)Event.current.Use();
            }
            GUI.matrix=fieldMatrix*Matrix4x4.Translate(new Vector3(0,-top));
            mouse.y+=top;
            Box(new Rect(left,760,width,140),Ink);
            var t=slot<0?null:B.Towers[slot];
            if(t==null)
            {
                for(int i=0;i<4;i++)
                {
                    float x=17+i*210;
                    bool canBuy=B.Gold>=Tower.Costs[i];
                    var card=new Rect(x,780,198,100);
                    if(Button(card,"",choice==i,canBuy))Pick(i);
                    Color title=choice==i?Ink:canBuy?Color.white:Pale;
                    Dot(new Vector2(x+24,808),13,Ink);
                    Text(new Rect(x+10,794,28,28),(i+1).ToString(),16,Tints[i]);
                    Text(new Rect(x+46,790,146,36),Tower.Names[i],21,title,true);
                    Text(new Rect(x,824,198,25),Tower.Roles[i],16,title);
                    Text(new Rect(x,850,198,25),Tower.Costs[i]+" зол.",17,choice==i?Ink:canBuy?Gold:Pale);
                    Box(new Rect(x+28,879,142,3),Tints[i],1);
                }
                Text(new Rect(862,779,306,105),aiming?"Укажи цель на дороге":choice>=0?"Нажми на площадку +":slot>=0?"Выбери башню  [1–4]":"Площадка +\nоткрывает стройку",19,Pale);
            }
            else
            {
                Text(new Rect(25,774,410,50),Tower.Names[t.Type]+"    "+t.Level+" / 3",25,Tints[t.Type],true);
                Text(new Rect(25,820,410,58),(t.Level==3?"Активно • ":"Ур. 3 • ")+Tower.Talents[t.Type],18,Pale,true);
                if(Button(new Rect(458,787,212,83),t.Type==2?"Все в радиусе":"Цель [T]\n"+new[]{"Первый","Сильный","Последний"}[(int)t.Priority],false,t.Type!=2))Cycle(t);
                if(Button(new Rect(684,787,230,83),t.Level==3?"Макс. уровень":"Улучшить [U]\n"+t.Price+" зол.",true,t.Level<3&&B.Gold>=t.Price))B.Upgrade(slot);
                if(Button(new Rect(929,787,220,83),"Продать [Del]\n+"+t.Refund))Ask(3);
            }
            if(Button(new Rect(1180,787,192,83),B.Boost>0?$"Форсаж {B.Boost:0.0} с":"Форсаж [Q]\nРаз за волну",false,B.Ready,17))B.Overdrive();
            if(Button(new Rect(1386,787,198,83),"Ремонт [R]\n+4 за 40 зол.",false,B.Lives<20&&B.Gold>=40,17))B.Repair();
            GUI.matrix=fieldMatrix;
            mouse.y-=top;
            string banner=Time.unscaledTime<until?message:plan?B.Round==0?"Построй башни и запусти волну":B.Message:"";
            if(banner.Length>0){Box(new Rect(570,99+top,460,43),Ink,21);Text(new Rect(570,99+top,460,43),banner,18,Gold);}
        }
        void Overlay()
        {
            Box(new Rect(-width,-900,width*3,2700),new Color(0,0,0,.62f));
            bool escape=Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Escape||Event.current.keyCode==KeyCode.P);
            if(confirmation!=0)
            {
                bool sale=confirmation==3;
                Box(new Rect(445,311,710,278),Ink,28);
                string question=sale?"Продать башню за "+B.Towers[slot].Refund+" зол.?":confirmation==1?"Начать бой заново?":"Вернуться на карту?";
                Text(new Rect(470,347,660,64),question,32,Gold);
                Text(new Rect(470,410,660,49),sale?"Вернётся 70% вложенного золота.":"Текущий бой не сохранится.",21,Pale);
                if(Button(new Rect(525,485,265,54),"Отмена")||escape)
                {
                    confirmation=0;
                    game.Paused=!sale;
                    return;
                }
                if(Button(new Rect(810,485,265,54),sale?"Продать":"Подтвердить",true))
                {
                    if(sale){B.Sell(slot);slot=-1;confirmation=0;game.Paused=false;}
                    else Enter(confirmation==1?mission:-1);
                }
                return;
            }
            Box(new Rect(445,155,710,590),Ink,30);
            bool win=B.State==Phase.Victory;
            bool next=win&&mission+1<Campaign.Count;
            Text(new Rect(470,192,660,76),game.Paused?"Пауза":win?"Победа":"Крепость пала",48,Gold);
            string caption=win&&!next?"Маяки зажглись. Над королевством снова рассвет.":B.Mission.Title;
            Text(new Rect(465,274,670,60),caption,22,Color.white);
            Text(new Rect(455,342,690,52),game.Paused?$"Волна {B.Round}/{B.Mission.Waves}    ·    Замок {B.Lives}/20    ·    {B.Gold} зол.":$"Побеждено {B.Kills}   ·   Лучшая серия ×{B.BestChain}   ·   Звёзд {B.Stars}/3",21,Pale);
            string action=game.Paused?"Продолжить":next?"Следующая миссия":win?"Карта похода":"Повторить";
            if(Button(new Rect(525,428,550,70),action,true)||escape&&game.Paused)
            {
                if(game.Paused)game.Paused=false;else Enter(next?mission+1:win?-1:mission);
                return;
            }
            if(game.Paused)
            {
                Preferences(522);
                if(Button(new Rect(525,599,265,54),"Заново"))Ask(1);
                if(Button(new Rect(810,599,265,54),"Карта похода"))Ask(2);
                string gifts=B.First==Relic.None?"Esc   •   вернуться в бой":"Дары   /   "+RelicNames[(int)B.First]+(B.Second==Relic.None?"":"   +   "+RelicNames[(int)B.Second])+(B.GuardianSpent?" (использован)":"");
                Text(new Rect(490,670,620,43),gifts,18,Pale);
            }
            else
            {
                if(Button(new Rect(525,522,550,54),next||!win?"Карта похода":"Повторить")){Enter(next||!win?-1:mission);return;}
                if(Button(new Rect(525,599,550,54),"Главное меню")){Enter(-1);atlas=false;}
            }
        }
    }
}
