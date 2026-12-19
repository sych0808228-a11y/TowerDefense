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
        Vector2 mouse;
        string message;
        float until;
        void Awake()
        {
            game=GetComponent<GameManager>();
            cover=Resources.Load<Texture2D>("UI/menu-background");
            mission=game.Unlocked;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-realmSmoke")>=0)
                StartCoroutine(Preview());
        }
        // Capture the real Windows player without completing a level or changing progress.
        System.Collections.IEnumerator Preview()
        {
            Application.runInBackground=true;
            var frame=new WaitForEndOfFrame();
            yield return frame;
            atlas=true;
            yield return frame;
            Capture("atlas");
            Enter(0);
            B.Buy(0,0);
            B.Buy(1,1);
            B.StartWave();
            for(int i=0;i<330;i++)B.Tick(1f/60);
            yield return frame;
            Capture("battle");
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
            bool hover=enabled&&r.Contains(mouse);
            Color fill=primary?Gold:new Color(.10f,.19f,.23f,.96f);
            if(hover)fill=Color.Lerp(fill,Color.white,.19f);
            if(!enabled)fill=Color.Lerp(fill,Ink,.7f);
            Box(r,fill,13);
            Text(r,text,size,!enabled?Color.gray:primary?Ink:Color.white);
            return enabled&&GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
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
            if(B==null){Menu();return;}
            Field();
            if(game.Paused||!B.Active){Overlay();return;}
            Hud();
            if(Event.current.type==EventType.KeyDown)Keys();
        }
        void Menu()
        {
            Box(new Rect(-width,-900,width*3,2700),new Color(.01f,.025f,.055f,atlas?.66f:.26f));
            if(help&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape)help=false;
            if(!atlas)
            {
                Text(new Rect(0,123,1600,130),"REALM GUARD",99,Ink);
                Text(new Rect(0,116,1600,130),"REALM GUARD",99,Gold);
                Text(new Rect(0,259,1600,44),"Ч Е Т Ы Р Е    М А Я К А",26,Color.white);
                GUI.enabled=!help;
                if(Button(new Rect(592,444,416,76),"КАРТА ПОХОДА",true,true,25))atlas=true;
                if(Button(new Rect(592,538,200,58),"Как играть"))help=true;
                if(Button(new Rect(808,538,200,58),"Выйти"))Application.Quit();
                if(Button(new Rect(686,617,228,48),game.Muted?"Звук выключен":"Звук включён"))game.ToggleAudio();
                GUI.enabled=true;
                if(help)
                {
                    Box(new Rect(430,257,740,442),Ink,28);
                    Text(new Rect(465,280,670,65),"Как удержать крепость",30,Gold);
                    Text(new Rect(481,357,638,205),"Нажми на площадку с плюсом и выбери башню.\nПробел запускает волну. F ускоряет время.\nЛёд усиливает взрыв мортиры на 50%.\nМолния пробивает броню. Q ускоряет все башни.\nU улучшает башню, T меняет цель, P ставит на паузу.",21,Pale);
                    if(Button(new Rect(610,592,380,62),"Понятно",true))help=false;
                }
                if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return&&!help)atlas=true;
                return;
            }
            var m=new Campaign(mission);
            int start=m.Chapter*6;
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
            if(key==KeyCode.P||key==KeyCode.Escape&&slot<0&&choice<0)game.Paused=true;
            else if(key==KeyCode.Escape)slot=choice=-1;
            else if(key==KeyCode.Space)B.StartWave();
            else if(key==KeyCode.F)game.Speed=3-game.Speed;
            else if(key==KeyCode.Q)B.Overdrive();
            else if(key==KeyCode.R)B.Repair();
            else if(key>=KeyCode.Alpha1&&key<=KeyCode.Alpha4)Pick(key-KeyCode.Alpha1);
            else if(slot>=0&&B.Towers[slot]!=null)
            {
                if(key==KeyCode.U)B.Upgrade(slot);
                if(key==KeyCode.Delete)Sell();
                if(key==KeyCode.T)Cycle(B.Towers[slot]);
            }
            Event.current.Use();
        }
        void Pick(int type)
        {
            if(slot>=0&&B.Towers[slot]==null)
            {
                if(!B.Buy(slot,type))Say("Не хватает золота");
                choice=-1;
            }
            else{slot=-1;choice=type;}
        }
        void Sell(){B.Sell(slot);slot=-1;}
        void Cycle(Tower t){if(t.Type!=2)t.Priority=(Aim)(((int)t.Priority+1)%3);}
        void Hud()
        {
            Box(new Rect(0,0,1600,88),Ink);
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
            else Text(new Rect(610,8,720,67),B.Mission.Title+"    /    Осталось врагов  "+B.Remaining,21,Color.white);
            if(Button(new Rect(1380,14,93,59),"×"+game.Speed))game.Speed=3-game.Speed;
            if(Button(new Rect(1485,14,100,59),"Пауза"))game.Paused=true;
            if(Event.current.type==EventType.MouseDown&&mouse.y>90&&mouse.y<760)
            {
                slot=-1;
                if(Event.current.button==0)
                {
                    for(int i=0;i<B.Towers.Length;i++)
                        if(Vector2.Distance(mouse,B.Map.Sites[i])<54){slot=i;break;}
                    if(slot>=0&&choice>=0&&B.Towers[slot]==null)Pick(choice);
                }
                choice=-1;
                Event.current.Use();
            }
            Box(new Rect(0,760,1600,140),Ink);
            var t=slot<0?null:B.Towers[slot];
            if(t==null)
            {
                for(int i=0;i<4;i++)
                {
                    float x=17+i*210;
                    if(Button(new Rect(x,780,198,100),Tower.Names[i]+"   "+Tower.Costs[i]+"\n"+Tower.Roles[i],choice==i,B.Gold>=Tower.Costs[i],18))Pick(i);
                    Box(new Rect(x+24,870,150,4),Tints[i],2);
                }
                Text(new Rect(862,779,306,105),choice>=0?"Нажми на площадку +":slot>=0?"Выбери башню  [1–4]":"Площадка +\nоткрывает стройку",19,Pale);
            }
            else
            {
                Text(new Rect(25,774,410,50),Tower.Names[t.Type]+"    "+t.Level+" / 3",25,Tints[t.Type],true);
                Text(new Rect(25,820,410,58),(t.Level==3?"Активно • ":"Ур. 3 • ")+Tower.Talents[t.Type],18,Pale,true);
                if(Button(new Rect(458,787,212,83),t.Type==2?"Все в радиусе":"Цель [T]\n"+new[]{"Первый","Сильный","Последний"}[(int)t.Priority],false,t.Type!=2))Cycle(t);
                if(Button(new Rect(684,787,230,83),t.Level==3?"Макс. уровень":"Улучшить [U]\n"+t.Price+" зол.",true,t.Level<3&&B.Gold>=t.Price))B.Upgrade(slot);
                if(Button(new Rect(929,787,220,83),"Продать [Del]\n+"+t.Refund))Sell();
            }
            if(Button(new Rect(1180,787,192,83),B.Boost>0?$"Форсаж {B.Boost:0.0} с":"Форсаж [Q]\nРаз за волну",false,B.Ready,17))B.Overdrive();
            if(Button(new Rect(1386,787,198,83),"Ремонт [R]\n+4 за 40 зол.",false,B.Lives<20&&B.Gold>=40,17))B.Repair();
            string banner=Time.unscaledTime<until?message:plan?B.Round==0?"Построй башни и запусти волну":B.Message:"";
            if(banner.Length>0){Box(new Rect(570,99,460,43),Ink,21);Text(new Rect(570,99,460,43),banner,18,Gold);}
        }
        void Overlay()
        {
            Box(new Rect(-width,-900,width*3,2700),new Color(0,0,0,.62f));
            Box(new Rect(445,199,710,502),Ink,30);
            bool win=B.State==Phase.Victory;
            Text(new Rect(470,241,660,76),game.Paused?"Пауза":win?"Победа":"Крепость пала",48,Gold);
            string caption=win&&mission==23?"Маяки зажглись. Над королевством снова рассвет.":B.Mission.Title;
            Text(new Rect(465,326,670,60),caption,22,Color.white);
            Text(new Rect(455,398,690,52),$"Убито {B.Kills}   ·   Без потерь {B.Perfect}   ·   Звёзд {B.Stars}/3",21,Pale);
            if(Button(new Rect(525,485,550,70),game.Paused?"Продолжить":win?"Карта похода":"Повторить",true))
            {
                if(game.Paused)game.Paused=false;else Enter(win?-1:mission);
                return;
            }
            if(Button(new Rect(525,573,265,54),"Заново"))Enter(mission);
            if(Button(new Rect(810,573,265,54),"Карта похода"))Enter(-1);
            if(game.Paused&&Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Escape||Event.current.keyCode==KeyCode.P))game.Paused=false;
        }
    }
}
