using UnityEngine;
namespace Relay
{
    public sealed partial class Command:MonoBehaviour
    {
        Operation op;
        Realm.GameUI classic;
        Realm.GameManager host;
        int selected=-1,rate=1;
        bool menu=true,paused;
        float clock,scale;
        Vector2 cursor;
        GUIStyle font;
        static readonly string[] Titles={"КАРЬЕР","ЛИТЕЙНАЯ","ПОЛЯРНЫЙ УЗЕЛ"};
        void Tone(int i)=>host.Play(i);
        void Awake()
        {
            host=GetComponent<Realm.GameManager>();
            classic=GetComponent<Realm.GameUI>();
            shader=Resources.Load<Shader>("Relay");
            cam=FindFirstObjectByType<Camera>();
            cam.orthographic=true;
            cam.transform.rotation=Quaternion.Euler(49,-7,0);
            cam.transform.position=-cam.transform.forward*40;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=C(Dark);
            cam.gameObject.AddComponent<Optics>().source=this;
            Open();
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-relayTest")>=0)StartCoroutine(CheckPlayer());
        }
        public void Open()
        {
            enabled=true;classic.enabled=false;
            Begin(0);menu=true;
        }
        void Begin(int sector)
        {
            selected=-1;rate=1;paused=menu=false;clock=0;
            op=new Operation(sector);
            Terrain();
        }
        void OnApplicationFocus(bool focus){if(!focus&&enabled&&!menu&&op.Active)paused=true;}
        void Update()
        {
            cam.orthographicSize=Mathf.Max(9.9f,16.3f/cam.aspect);
            if(menu)
            {
                cam.orthographicSize=Mathf.Max(6,10/cam.aspect);
                cam.transform.rotation=Quaternion.Euler(32,-37+3*Mathf.Sin(Time.unscaledTime*.16f),0);
                cam.transform.position=new Vector3(8,0,0)-cam.transform.forward*40;
                return;
            }
            cam.transform.rotation=Quaternion.Euler(49,-7,0);
            cam.transform.position=-cam.transform.forward*40;
            if(paused||!op.Active)return;
            clock+=Mathf.Min(.1f,Time.unscaledDeltaTime)*rate;
            while(clock>=1f/60)
            {
                StepDebris(1f/60);op.Tick(1f/60);clock-=1f/60;
            }
            Sync();
            if(op.stage==Stage.Won)
            {
                string key="RelayScore"+op.sector;
                PlayerPrefs.SetInt(key,Mathf.Max(op.integrity,PlayerPrefs.GetInt(key)));
                PlayerPrefs.Save();
            }
        }
        void Panel(Rect r,int color,float opacity=1)=>GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,C(color,opacity),0,3);
        void Label(Rect r,string value,int size,int color=0xe7f0f3,bool left=false)
        {
            font??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,wordWrap=true};
            font.fontSize=size;font.normal.textColor=C(color);
            font.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            GUI.Label(r,value,font);
        }
        bool Button(Rect r,string value,bool accent=false,bool active=true,int size=19)
        {
            bool hover=active&&r.Contains(cursor);
            Panel(r,!active?0x1b2b35:hover?0xe1faf6:accent?Cyan:0x263e4d);
            Label(r,value,size,!active?0x889ba4:hover||accent?Dark:0xe9f3f5);
            if(!active||!GUI.Button(r,GUIContent.none,GUIStyle.none))return false;
            Tone(0);return true;
        }
        Vector2 Project(Vector3 p)
        {
            var v=cam.WorldToScreenPoint(p);
            return new Vector2((v.x-Screen.width*.5f)/scale+800,(Screen.height*.5f-v.y)/scale+450);
        }
        void Dim()=>Panel(new Rect(-3000,-3000,7600,6900),0x07121b,menu?.49f:.76f);
        void OnGUI()
        {
            if(Screen.height<1||Screen.width<1)return;
            scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var origin=new Vector2((Screen.width-1600*scale)/2,(Screen.height-900*scale)/2);
            cursor=(Event.current.mousePosition-origin)/scale;
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one*scale);
            var ev=Event.current;
            if(ev.type==EventType.KeyDown)
            {
                if(ev.keyCode==KeyCode.F11)Screen.fullScreen=!Screen.fullScreen;
                if(!menu&&op.Active)
                {
                    if(ev.keyCode==KeyCode.Escape)
                    {
                        if(selected>=0)selected=-1;else paused=!paused;
                    }
                    else if(ev.keyCode==KeyCode.P)paused=!paused;
                    else if(!paused)
                    {
                        if(ev.keyCode==KeyCode.Space)op.Launch();
                        if(ev.keyCode==KeyCode.F)rate=3-rate;
                        if(ev.keyCode==KeyCode.Q)op.Power(true);
                        if(ev.keyCode==KeyCode.E)op.Power(false);
                        if(ev.keyCode==KeyCode.Tab)op.grid=(op.grid+1)%3;
                    }
                }
                ev.Use();
            }
            if(menu){Menu();return;}
            if(paused||!op.Active){Report();return;}
            Hud();
        }
        void Menu()
        {
            Dim();
            Panel(new Rect(104,120,7,179),Amber);
            Label(new Rect(141,109,900,50),"TOWER DEFENSE     /     ОПЕРАЦИЯ  01",22,Cyan,true);
            Label(new Rect(132,145,1200,155),"РУБЕЖ",116,0xeaf0f3,true);
            Label(new Rect(108,335,1400,66),"Защити реактор. Два маршрута снабжения, восемь волн. Тяжёлые машины идут на 4-й и 8-й.",24,0xdbe6e8,true);
            for(int i=0;i<3;i++)
            {
                float x=108+i*469;
                Panel(new Rect(x,429,444,228),0x0f202c,.97f);
                Label(new Rect(x+24,445,395,36),$"СЕКТОР   0{i+1}     /     "+(i==0?"БАЗОВЫЙ":i==1?"СЛОЖНЫЙ":"ШТУРМ"),17,Amber,true);
                Label(new Rect(x+23,479,395,64),Titles[i],32,0xffffff,true);
                int record=PlayerPrefs.GetInt("RelayScore"+i);
                Label(new Rect(x+24,540,395,35),record>0?$"Лучший результат    {record}/12":"Первый контакт    "+(i==1?"ЮГ":"СЕВЕР"),18,0xb6cbd3,true);
                if(Button(new Rect(x+23,586,398,51),"РАЗВЕРНУТЬ ОБОРОНУ",i==0)){Begin(i);return;}
            }
            if(Button(new Rect(108,741,365,58),"Классика   /   Четыре маяка"))
            {
                scene.gameObject.SetActive(false);enabled=false;classic.enabled=true;return;
            }
            if(Button(new Rect(496,741,225,58),host.Muted?"Звук выключен":"Звук включён"))host.ToggleAudio();
            if(Button(new Rect(1267,741,222,58),"Выход"))Application.Quit();
        }
        void Hud()
        {
            foreach(var e in op.units)
            {
                if(e.hp>=e.max&&e.kind!=3)continue;
                var p=Project(e.pos+Vector3.up*(e.kind==3?1.95f:e.kind==1?.68f:1.26f));
                float w=e.kind==3?78:39;
                Panel(new Rect(p.x-w/2,p.y,w,6),Dark);
                Panel(new Rect(p.x-w/2,p.y,w*e.hp/e.max,5),e.slow>0?Cyan:Red);
            }
            if(Event.current.type==EventType.MouseDown&&Event.current.button==1)selected=-1;
            for(int i=0;i<10;i++)
            {
                Vector2 p=Project(op.ports[i]+Vector3.up*.35f);
                var rect=new Rect(p.x-34,p.y-37,68,67);
                if(selected==i||rect.Contains(cursor))
                {
                    float reach=op.guns[i]?.Range??4.5f;
                    for(int j=0;j<90;j++)
                    {
                        float a=j*Mathf.PI/45;
                        var v=Project(op.ports[i]+new Vector3(Mathf.Sin(a),.2f,Mathf.Cos(a))*reach);
                        Panel(new Rect(v.x-2,v.y-2,4,4),Cyan,.85f);
                    }
                }
                if(op.guns[i]==null)
                {
                    Panel(new Rect(p.x-17,p.y-17,34,34),selected==i?Cyan:Dark);
                    Label(new Rect(p.x-17,p.y-18,34,34),"+",21,selected==i?Dark:Cyan);
                }
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))selected=selected==i?-1:i;
            }
            Panel(new Rect(0,0,1600,88),0x091823,.98f);
            Label(new Rect(24,12,212,61),$"РЕАКТОР   {op.integrity}/12",21,op.integrity<5?Red:Cyan);
            Label(new Rect(240,12,155,61),op.credits+" кр.",23,Amber);
            Label(new Rect(397,12,183,61),"ВОЛНА   "+op.wave+"/8",21);
            string forecast=op.wave<2?(op.Lane(op.wave+1,0)==0?"СЕВЕР":"ЮГ"):"ОБА ВХОДА";
            bool ready=op.stage==Stage.Ready;
            Label(new Rect(581,12,490,61),ready?$"{forecast}   /   {Operation.Vehicles(op.wave+1,op.Count)} целей"+((op.wave+1)%4==0?"   •   БОСС":""):$"Осталось   {Operation.Vehicles(op.wave,op.left)+op.units.Count}    /    Уничтожено   {op.kills}",20);
            if(Button(new Rect(1077,15,267,55),ready?"ПУСК   [ПРОБЕЛ]":"ИДЁТ АТАКА",true,ready))op.Launch();
            if(Button(new Rect(1358,15,80,55),"×"+rate))rate=3-rate;
            if(Button(new Rect(1450,15,129,55),"Пауза"))paused=true;
            Panel(new Rect(0,754,1600,146),0x091823,.98f);
            var g=selected>=0?op.guns[selected]:null;
            if(selected<0)
            {
                Label(new Rect(29,769,730,45),"Выбери площадку +  и установи орудие",23,Cyan,true);
                Label(new Rect(29,817,733,60),"Север сверху, юг снизу. Усиление одного фланга ослабляет другой.\nИмпульс замедляет цели и усиливает попадания по ним на 35%.",17,0xb3cad5,true);
            }
            else if(g==null)
            {
                for(int i=0;i<3;i++)
                {
                    var r=new Rect(22+i*240,780,225,91);
                    if(Button(r,Operation.Names[i]+"   "+Operation.Price[i]+" кр.\n"+(i==0?"Скорострельный":i==1?"Замедление":"Против брони"),false,op.credits>=Operation.Price[i],17)&&op.Build(selected,i))
                    {Mount(selected);selected=-1;break;}
                }
            }
            else
            {
                Label(new Rect(20,778,220,88),Operation.Names[g.type]+"   /   "+g.tier+"\nРадиус  "+g.Range.ToString("0.0"),19,Cyan);
                int cost=g.tier*Operation.Price[g.type];
                if(Button(new Rect(250,780,238,91),g.tier==3?"Максимум":"Улучшить   "+cost,true,g.tier<3&&op.credits>=cost)&&op.Upgrade(selected))Mount(selected);
                if(Button(new Rect(506,780,209,91),"Продать   +"+g.spent*3/4)){op.Sell(selected);Mount(selected);selected=-1;}
            }
            Label(new Rect(765,766,300,42),"МОЩНОСТЬ    [TAB]",16,Alloy);
            if(Button(new Rect(765,811,300,59),op.grid==0?"Баланс":op.grid==1?"Север   +55%":"Юг   +55%",op.grid!=0))op.grid=(op.grid+1)%3;
            Label(new Rect(1085,765,480,42),$"ЭНЕРГИЯ   {(int)op.energy}/100     •     Расход   50",17,Cyan);
            for(int i=0;i<2;i++)
            {
                float time=i==0?op.blackout:op.boost;
                if(Button(new Rect(1087+248*i,811,232,59),time>0?$"{time:0.0} с":i==0?"Стоп   [Q]":"Разгон   [E]",false,!ready&&op.energy>=50&&time<=0))op.Power(i==0);
            }
        }
        void Report()
        {
            Dim();
            bool won=op.stage==Stage.Won;
            Label(new Rect(240,187,1120,120),paused?"ПАУЗА":won?"СЕКТОР УДЕРЖАН":"РЕАКТОР ПОТЕРЯН",57,paused||won?Cyan:Red);
            Label(new Rect(315,320,970,60),$"{Titles[op.sector]}     /     ВОЛНА {op.wave}     /     УНИЧТОЖЕНО {op.kills}",24);
            if(Button(new Rect(550,435,500,70),paused?"Продолжить":won&&op.sector<2?"Следующий сектор":"Повторить",true))
            {if(paused)paused=false;else Begin(won&&op.sector<2?op.sector+1:op.sector);return;}
            if(Button(new Rect(550,529,500,65),"К выбору сектора"))menu=true;
            if(Button(new Rect(550,619,500,65),host.Muted?"Включить звук":"Выключить звук"))host.ToggleAudio();
        }
        System.Collections.IEnumerator CheckPlayer()
        {
            Application.runInBackground=true;
            var frame=new WaitForEndOfFrame();
            for(int j=0;j<10;j++)yield return frame;
            Capture("menu");
            Begin(0);
            op.Build(8,2);Mount(8);op.Build(0,0);Mount(0);
            op.Launch();
            for(int i=0;i<370;i++){op.Tick(1f/60);StepDebris(1f/60);}
            Sync();yield return frame;
            Capture("battle");
            cam.GetComponent<Optics>().enabled=false;
            yield return frame;
            Capture("raw");
            cam.GetComponent<Optics>().enabled=true;
            Begin(0);
            op.Build(0,0);Mount(0);op.Build(6,1);Mount(6);
            op.wave=3;op.Launch();
            for(int i=0;i<675;i++){op.Tick(1f/60);StepDebris(1f/60);}
            Sync();yield return frame;Capture("assault");
            Application.Quit();
        }
        void Capture(string name)
        {
            var shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            System.IO.File.WriteAllBytes(Application.dataPath+"/../../relay-"+name+".png",shot.EncodeToPNG());
            Destroy(shot);
        }
    }
}
