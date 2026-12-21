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
        readonly Operation[] previews={new Operation(0),new Operation(1),new Operation(2)};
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
            front=Front.Load();mission=Mathf.Min(20,front.cleared);
            LoadSettings();
            cam.GetComponent<Optics>().enabled=PlayerPrefs.GetInt("RelayFX",1)==1;
            Open();
            testing=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-relayTest")>=0;
            if(testing)StartCoroutine(CheckPlayer());
        }
        public void Open()
        {
            enabled=true;classic.enabled=false;
            Begin(0);menu=true;
        }
        void Begin(int sector,int id=-1,int map=-1,Operation restored=null)
        {
            announced=0;radio.Stop();
            patrol=platform=null;ClosePanel();
            selected=sale=-1;rate=1;paused=menu=false;clock=0;
            page=0;earned=false;zoom=1;focus=Vector3.zero;
            stats=false;arrival=0;shownWave=-1;
            op=restored??new Operation(sector,id,id<0?null:front,map);
            Terrain();
        }
        void OnApplicationFocus(bool focus){if(!focus&&enabled&&!menu&&op.Active)paused=true;}
        void Update()
        {
            cam.orthographicSize=Mathf.Max(9.9f,16.3f/cam.aspect);
            if(menu)
            {
                MenuCamera();
                Weather(Time.unscaledDeltaTime);
                return;
            }
            cam.transform.rotation=Quaternion.Euler(49,-7,0);
            cam.transform.position=-cam.transform.forward*40;
            cam.orthographicSize/=zoom;
            cam.transform.position+=focus;
            Weather(Mathf.Min(.05f,Time.unscaledDeltaTime)*rate);
            if(paused||!op.Active)return;
            if(arrival>0)
            {
                arrival=Mathf.Max(0,arrival-Time.unscaledDeltaTime);
                var boss=op.units.Find(e=>e.kind==3);
                if(boss!=null&&!reduceMotion)
                {
                    float blend=Mathf.Sin(Mathf.PI*arrival/1.6f)*.38f;
                    cam.transform.position+=blend*(boss.pos-focus);
                    cam.orthographicSize*=1-blend;
                }
                return;
            }
            var before=op.stage;
            clock+=Mathf.Min(.1f,Time.unscaledDeltaTime)*rate;
            while(clock>=1f/60)
            {
                StepDebris(1f/60);op.Tick(1f/60);clock-=1f/60;
            }
            Sync();
            if(op.stage==Stage.Running&&shownWave!=op.wave&&op.units.Exists(e=>e.kind==3))
            {shownWave=op.wave;arrival=1.6f;}
            if(testing)return;
            if(before!=op.stage)
            {
                front.Award(op);front.Save();
                if(op.Active){selected=sale=-1;SavePosition();}
                else {PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.Save();}
            }
            if(op.Endless&&op.wave-(op.stage==Stage.Ready?0:1)>front.records[op.sector])
            {
                front.records[op.sector]=op.wave-(op.stage==Stage.Ready?0:1);front.record=Mathf.Max(front.record,front.records[op.sector]);front.Save();
            }
            if(op.stage==Stage.Won&&op.mission>=0)
            {
                earned=front.Win(op.mission);
                if(earned)front.Save();
            }
            else if(op.stage==Stage.Won&&op.map<0)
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
            if(!menu&&!paused&&op.Active&&arrival<=0&&op.options==null&&ev.type==EventType.ScrollWheel)
            {
                float old=zoom;zoom=Mathf.Clamp(zoom-ev.delta.y*.08f,1,1.8f);
                var pan=cam.transform.right*(cursor.x-800)+cam.transform.up*(450-cursor.y);
                focus+=pan*(2*scale*cam.orthographicSize/Screen.height)*(1-old/zoom);
                float limit=(1-1/zoom)*cam.orthographicSize*zoom;
                focus=cam.transform.right*Mathf.Clamp(Vector3.Dot(focus,cam.transform.right),-limit*cam.aspect,limit*cam.aspect)
                    +cam.transform.up*Mathf.Clamp(Vector3.Dot(focus,cam.transform.up),-limit,limit);
                selected=-1;ev.Use();
            }
            if(ev.type==EventType.KeyDown)
            {
                if(ev.keyCode==KeyCode.F11)Screen.fullScreen=!Screen.fullScreen;
                if(menu&&ev.keyCode==KeyCode.Escape){ClosePanel();page=0;}
                if(stats){if(ev.keyCode==KeyCode.Escape)stats=false;ev.Use();return;}
                if(!menu&&op.Active)
                {
                    if(ev.keyCode==KeyCode.Escape)
                    {
                        if(paused)paused=false;else if(selected>=0)selected=-1;else paused=true;
                    }
                    else if(ev.keyCode==KeyCode.P)paused=!paused;
                    else if(!paused&&op.options!=null)
                    {
                        if(ev.keyCode>=KeyCode.Alpha1&&ev.keyCode<=KeyCode.Alpha3)Choose(ev.keyCode-KeyCode.Alpha1);
                    }
                    else if(!paused&&arrival<=0)
                    {
                        if(ev.keyCode>=KeyCode.Alpha1&&ev.keyCode<=KeyCode.Alpha3)Buy(ev.keyCode-KeyCode.Alpha1);
                        if(ev.keyCode==KeyCode.Space)LaunchWave();
                        if(ev.keyCode==KeyCode.Home){zoom=1;focus=Vector3.zero;}
                        if(ev.keyCode==KeyCode.F)rate=3-rate;
                        if(ev.keyCode==KeyCode.Q)op.Power(true);
                        if(ev.keyCode==KeyCode.E)op.Power(false);
                        if(ev.keyCode==KeyCode.Tab)op.grid=(op.grid+1)%3;
                    }
                }
                ev.Use();
            }
            if(menu){if(hangar||options)ShowPanel();else if(page>=4)Desk();else if(page>0)Strategy();else Menu();return;}
            if(stats){Scores();return;}
            if(paused||!op.Active){Report();return;}
            if(op.options!=null){Draft();return;}
            if(arrival>0)
            {
                Panel(new Rect(0,0,1600,98),Dark);
                Panel(new Rect(0,790,1600,110),Dark);
                Label(new Rect(0,10,1600,78),"ТРЕВОГА    /    "+Operation.BossNames[op.BossType].ToUpper(),34,Amber);
                Label(new Rect(0,790,1600,106),Operation.Tactics[op.BossType],23);
                if(Event.current.type==EventType.MouseDown){arrival=0;Event.current.Use();}
                return;
            }
            Hud();
        }
        void Menu()
        {
            Dim();
            Panel(new Rect(104,120,7,179),Amber);
            Label(new Rect(141,109,900,50),"TOWER DEFENSE     /     ОПЕРАЦИЯ  01",22,Cyan,true);
            for(int k=0;k<3;k++)
            {
                Panel(new Rect(658+k*25,197-k*17,17,75+k*17),k==2?Amber:Cyan);
                Panel(new Rect(658+k*25,280,17,7),Alloy);
            }
            Label(new Rect(132,145,1200,155),"РУБЕЖ",116,0xeaf0f3,true);
            if(Button(new Rect(857,170,338,72),"КАМПАНИЯ   /   "+front.cleared+" из 21",true)){page=1;return;}
            if(Button(new Rect(1210,170,280,72),"Исследования")){page=2;return;}
            if(Button(new Rect(857,253,633,56),"Вооружение и выживание")){page=3;return;}
            if(Button(new Rect(108,342,440,59),"Новые карты    /    06")){page=4;return;}
            if(Button(new Rect(568,342,449,59),"Справочник и достижения")){page=5;return;}
            bool saved=PlayerPrefs.HasKey(SaveKey);
            if(Button(new Rect(1037,342,453,59),saved?"Продолжить с начала волны":"Нет сохранённого боя",saved,saved)){Resume();return;}
            for(int i=0;i<3;i++)
            {
                float x=108+i*469;
                Panel(new Rect(x,429,444,228),0x0f202c,.97f);
                int tint=i==0?Amber:i==1?Red:Cyan;
                Panel(new Rect(x,429,444,4),tint);
                for(int lane=0;lane<2;lane++)
                {
                    var route=previews[i].roads[lane];
                    for(int j=1;j<route.Length;j++)
                    {
                        var a=route[j-1];var b=route[j];
                        int steps=1+(int)(Vector3.Distance(a,b)*4);
                        for(int n=0;n<steps;n++)
                        {
                            var v=Vector3.Lerp(a,b,n/(float)steps);
                            Round(new Vector2(x+354+v.x*4.5f,508-v.z*6),1.6f,tint);
                        }
                    }
                }
                Label(new Rect(x+24,445,395,36),$"СЕКТОР   0{i+1}     /     "+(i==0?"БАЗОВЫЙ":i==1?"СЛОЖНЫЙ":"ШТУРМ"),17,Amber,true);
                Label(new Rect(x+23,479,265,64),Titles[i],26,0xffffff,true);
                int record=PlayerPrefs.GetInt("RelayScore"+i);
                Label(new Rect(x+24,540,395,35),record>0?$"Лучший результат    {record}/12":"Первый контакт    "+(i==1?"ЮГ":"СЕВЕР"),18,0xb6cbd3,true);
                if(Button(new Rect(x+23,586,398,51),"РАЗВЕРНУТЬ ОБОРОНУ",i==0)){Begin(i);return;}
            }
            if(Button(new Rect(108,741,365,58),"Классика   /   Четыре маяка"))
            {
                scene.gameObject.SetActive(false);enabled=false;classic.enabled=true;return;
            }
            if(Button(new Rect(496,741,225,58),host.Muted?"Звук выключен":"Звук включён"))host.ToggleAudio();
            if(Button(new Rect(744,741,225,58),"Ангар"))Showcase(0);
            if(Button(new Rect(992,741,251,58),"Настройки"))options=true;
            if(Button(new Rect(1267,741,222,58),"Выход"))Application.Quit();
        }
        void Hud()
        {
            if(op.stage==Stage.Ready)Approach();
            foreach(var e in op.units)
            {
                if(e.hp>=e.max&&e.kind!=3&&e!=op.Priority)continue;
                var p=Project(e.pos+Vector3.up*(e.kind==3?1.95f:e.airborne?1.95f:e.kind==1?.68f:1.26f));
                float w=e.kind==3?78:39;
                Panel(new Rect(p.x-w/2,p.y,w,6),Dark);
                Panel(new Rect(p.x-w/2,p.y,w*e.hp/e.max,5),e.slow>0?Cyan:Red);
            }
            var leader=op.units.Find(e=>e.kind==3);
            if(leader!=null)
            {
                Panel(new Rect(555,89,490,49),Dark,.95f);
                Label(new Rect(555,89,490,42),Operation.BossNames[op.BossType]+"    /    "+Mathf.CeilToInt(leader.hp)+" ОЗ"+(op.BossType==3?"    •    Фаза "+(leader.enraged?3:leader.hp>leader.max*2/3?1:2):""),20,Amber);
                Panel(new Rect(555,132,490*leader.hp/leader.max,6),Red);
            }
            if(Event.current.type==EventType.MouseDown&&Event.current.button==1){if(selected<0)op.Mark(null);selected=sale=-1;Event.current.Use();}
            int hover=HoverGun();
            bool choosing=selected>=0&&op.guns[selected]==null;
            for(int i=0;i<10;i++)
            {
                Vector2 p=Project(op.ports[i]+Vector3.up*.35f);
                if(p.y<114||p.y>750||p.x<40||p.x>1560)continue;
                var rect=new Rect(p.x-34,p.y-37,68,67);
                if(selected==i||!choosing&&rect.Contains(cursor))
                {
                    float reach=op.guns[i]?.Range??(hover<0?4.5f:Operation.Range(hover,1));
                    for(int j=0;j<90;j++)
                    {
                        float a=j*Mathf.PI/45;
                        var v=Project(op.ports[i]+new Vector3(Mathf.Sin(a),.2f,Mathf.Cos(a))*reach);
                        Panel(new Rect(v.x-2,v.y-2,4,4),Cyan,.85f);
                    }
                }
                if(op.guns[i]?.jam>0)Label(new Rect(p.x-55,p.y-22,110,44),"СБОЙ",20,Red);
                if(op.guns[i]==null)
                {
                    Panel(new Rect(p.x-17,p.y-17,34,34),selected==i?Cyan:Dark);
                    Label(new Rect(p.x-17,p.y-18,34,34),"+",21,selected==i?Dark:Cyan);
                }
                bool covered=false;
                if(choosing)for(int j=0;j<3;j++)
                {
                    Vector2 d=cursor-Choice(j);
                    if(Mathf.Abs(d.x)<52&&Mathf.Abs(d.y)<52)covered=true;
                }
                if(!covered&&GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    selected=selected==i?-1:i;sale=-1;return;
                }
            }
            if(choosing)Wheel();
            else if(op.stage==Stage.Running)Targeting();
            Panel(new Rect(16,6,1568,73),0x091823,.93f);
            Label(new Rect(24,12,212,61),$"РЕАКТОР   {op.integrity}/12"+(op.shield>0?" +"+op.shield:""),21,op.integrity<5?Red:Cyan);
            Label(new Rect(240,12,155,61),op.credits+" кр.",23,Amber);
            Label(new Rect(397,12,183,61),"ВОЛНА   "+op.wave+(op.Endless?"":"/"+op.Limit),21);
            string forecast=op.Endless&&op.wave>=2?op.Condition:op.wave<2?(op.Lane(op.wave+1,0)==0?"СЕВЕР":"ЮГ"):"ОБА ВХОДА";
            bool ready=op.stage==Stage.Ready;
            Label(new Rect(581,12,490,61),ready?$"{forecast}   /   {Operation.Vehicles(op.wave+1,op.Count)} целей"+(op.Boss(op.wave+1)?"   •   БОСС":""):$"Осталось   {Operation.Vehicles(op.wave,op.left)+op.units.Count}    /    Уничтожено   {op.kills}",20);
            if(Button(new Rect(1077,15,267,55),ready?"ПУСК   [ПРОБЕЛ]":"ИДЁТ АТАКА",true,ready))LaunchWave();
            if(Button(new Rect(1358,15,80,55),"×"+rate))rate=3-rate;
            if(Button(new Rect(1450,15,129,55),"Пауза"))paused=true;
            Dock();
        }
        void Report()
        {
            Dim();
            bool won=op.stage==Stage.Won;
            Label(new Rect(240,187,1120,120),paused?"ПАУЗА":won?"СЕКТОР УДЕРЖАН":"РЕАКТОР ПОТЕРЯН",57,paused||won?Cyan:Red);
            Label(new Rect(315,320,970,60),$"{Location}     /     ВОЛНА {op.wave}     /     УНИЧТОЖЕНО {op.kills}",24);
            bool campaign=op.mission>=0&&!op.Endless;
            if(won)Label(new Rect(300,120,1000,64),$"ЗВЁЗДЫ    {op.Stars} / 3",28,Amber);
            if(Button(new Rect(550,707,500,60),"Статистика башен")){stats=true;offsetRows=0;return;}
            if(earned)Label(new Rect(320,380,960,44),op.mission==20?"Сеть восстановлена. Конвой вернулся.  +1 очко исследований":"+1 очко исследований",19,Amber);
            if(Button(new Rect(550,435,500,70),paused?"Продолжить":campaign&&won?"К карте кампании":won&&op.map<0&&op.sector<2?"Следующий сектор":"Повторить",true))
            {
                if(paused)paused=false;
                else if(campaign&&won){mission=Mathf.Min(20,op.mission+1);Begin(op.sector);menu=true;page=1;}
                else Begin(won&&op.map<0&&op.sector<2?op.sector+1:op.sector,op.mission,op.map);
                return;
            }
            if(Button(new Rect(550,529,500,65),campaign&&!won?"К карте кампании":"В меню")){SavePosition();Begin(op.sector);menu=true;if(campaign&&!won)page=1;return;}
            if(Button(new Rect(550,619,500,65),host.Muted?"Включить звук":"Выключить звук"))host.ToggleAudio();
        }
        System.Collections.IEnumerator CheckPlayer()
        {
            Application.runInBackground=true;
            var frame=new WaitForEndOfFrame();
            for(int j=0;j<10;j++)yield return frame;
            Capture("menu");
            for(int i=1;i<=3;i++){page=i;yield return frame;Capture("front"+i);}page=0;
            Showcase(2);yield return frame;yield return frame;Capture("hangar");ClosePanel();
            options=true;yield return frame;Capture("options");ClosePanel();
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
            for(int i=0;i<675;i++){op.Tick(1f/60);StepDebris(1f/60);if(i%4==0)Weather(4f/60);}
            op.Mark(op.units.Find(e=>e.kind==3));
            Sync();yield return frame;Capture("intro");arrival=0;shownWave=4;yield return frame;Capture("assault");
            for(int s=1;s<=2;s++)
            {
                Begin(s);
                if(s==1)op.wave=3;else selected=2;
                for(int f=0;f<18;f++)yield return frame;
                Capture(s==1?"forge":"snow");
            }
            var sandbox=new Front{kit=new[]{3,4,7},tech=4095};
            Begin(2,16);
            op=new Operation(2,16,sandbox);Terrain();
            op.Build(0,3);Mount(0);op.Build(8,4);Mount(8);
            op.wave=3;op.Launch();
            for(int j=0;j<390;j++){op.Tick(1f/60);StepDebris(1f/60);if(j%4==0)Weather(4f/60);}
            Sync();yield return frame;Capture("night");
            page=4;menu=true;yield return frame;Capture("atlas");
            for(int i=0;i<6;i++)
            {
                Begin(i%3,-1,i);op.credits=1500;
                op.Build(0,0);op.Upgrade(0);op.Upgrade(0,1);Mount(0);
                op.Build(4,0);op.Upgrade(4);op.Upgrade(4,2);Mount(4);
                for(int j=0;j<5;j++)yield return frame;
                Capture("zone"+i);
            }
            op.wave=3;op.Offer();yield return frame;Capture("cards");
            var saved=op.SaveReady();
            LoadPosition(Operation.Restore(saved));
            if(op.options==null||op.guns[0]?.spec!=1||op.guns[4]?.spec!=2||op.map!=5)
                throw new System.Exception("Player checkpoint mismatch");
            Choose(0);LaunchWave();
            for(int j=0;j<650;j++){op.Tick(1f/60);StepDebris(1f/60);if(j%12==0)Sync();}
            paused=true;stats=true;yield return frame;Capture("report");
            Debug.Log("PLAYER CHECKPOINT PASS");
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
