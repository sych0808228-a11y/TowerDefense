using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        const string SaveKey="RelayCheckpoint_1";
        static readonly string[] Places={"Мегаполис","Горная база","Нефтезавод","Подземный комплекс","Морская платформа","Космодром"};
        static readonly string[] Climate={"Ливень   /   квартал 17","Метель   /   перевал","Песчаная буря   /   резервуары","Ночь   /   вентиляция","Гроза   /   грузовой причал","Сухой фронт   /   стартовая"};
        static readonly string[] Badges={"Охотник   /   уничтожить босса","Сотня   /   100 целей за бой","Защитник   /   победить","Без потерь   /   12 из 12","Финал   /   пройти кампанию"};
        readonly Operation[] atlas=new Operation[6];
        string Location=>op.map>=0?Places[op.map]:Titles[op.sector];
        bool stats,testing;
        int offsetRows;
        float arrival;
        int shownWave;
        void SavePosition()
        {
            if(testing||God||menu||op.stage!=Stage.Ready)return;
            PlayerPrefs.SetString(SaveKey,op.SaveReady());PlayerPrefs.Save();
        }
        void LaunchWave()
        {
            if(op.stage!=Stage.Ready||op.options!=null)return;
            SavePosition();op.Launch();
        }
        void Resume()
        {
            var restored=Operation.Restore(PlayerPrefs.GetString(SaveKey));
            if(restored==null){PlayerPrefs.DeleteKey(SaveKey);return;}
            LoadPosition(restored);
        }
        void LoadPosition(Operation restored)
        {
            Begin(restored.sector,restored.mission,restored.map,restored);
            for(int i=0;i<10;i++)if(op.guns[i]!=null)Mount(i);
        }
        void Desk()
        {
            Dim();
            Panel(new Rect(68,52,1464,796),0x071720,.97f);
            if(Button(new Rect(104,88,180,56),"В меню"))page=0;
            if(page==4)
            {
                Label(new Rect(330,88,750,56),"БЫСТРЫЙ БОЙ    /    8 ВОЛН",24,Amber,true);
                Label(new Rect(1100,88,390,56),God?"РЕЖИМ БОГА":"Выбери карту",19,Alloy);
                for(int i=0;i<9;i++)
                {
                    float x=105+i%3*469,y=172+i/3*217;
                    int map=i-3;
                    var field=map<0?previews[i]:(atlas[map]??=new Operation(i%3,-1,null,map));
                    int stars=front.stars[Front.Count+i];
                    var rect=new Rect(x,y,448,199);
                    bool hot=rect.Contains(cursor);
                    Panel(rect,hot?0x494b42:0x30332e);
                    Panel(new Rect(x,y,448,3),hot?Amber:Steel);
                    Label(new Rect(x+20,y+12,410,40),map<0?Titles[i]:Places[map].ToUpper(),21,0xffffff,true);
                    string note=map>=0?Climate[map]:i==0?"Базовый сектор":i==1?"Промышленная зона":"Снежный перевал";
                    Label(new Rect(x+20,y+50,410,29),note,16,Alloy,true);
                    if(Event.current.type==EventType.Repaint)
                        foreach(var road in field.roads)
                            for(int k=1;k<road.Length;k++)
                            {
                                int steps=Mathf.CeilToInt((road[k]-road[k-1]).magnitude*5);
                                for(int j=0;j<steps;j++)
                                {
                                    var p=Vector3.Lerp(road[k-1],road[k],j/(float)steps);
                                    Round(new Vector2(x+156+p.x*9,y+134-p.z*7),2.1f,hot?Amber:0xafa68f);
                                }
                            }
                    Label(new Rect(x+296,y+102,145,60),hot?"Начать  >":stars>0?$"{stars} из 3":"—",18,hot?Amber:Alloy);
                    if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){Tone(0);Begin(i%3,-1,map<0?-1:map);return;}
                }
                return;
            }
            if(Button(new Rect(302,88,375,56),"Противники",page==5))page=5;
            if(Button(new Rect(695,88,390,56),"Достижения",page==6))page=6;
            if(Button(new Rect(1103,88,390,56),"Ангар")){Showcase(0);return;}
            if(page==5)
            {
                string[] names={"Патруль","Разведчики","Бронетанк","Ремонтник","Дрон"};
                string[] notes={"Базовая машина. Прорыв отнимает 1 прочность.","Быстрая тройка. Замедли группу «Импульсом».","Прорыв отнимает 2 прочности. Используй «Рельс».","Лечит соседей. Отметь его щелчком мыши.","Летит над дорогой. Огнемёт его не достанет."};
                for(int i=0;i<9;i++)
                {
                    float y=171+i*70;
                    Panel(new Rect(108,y,1384,62),i<5?0x142935:0x302725);
                    Label(new Rect(136,y,310,62),i<5?names[i]:Operation.BossNames[i-5],22,i<5?Cyan:Amber,true);
                    Label(new Rect(450,y,1020,62),i<5?notes[i]:Operation.Tactics[i-5],20,0xdbe6e8,true);
                }
            }
            if(page==6)
            {
                int total=0;foreach(int score in front.stars)total+=score;
                Label(new Rect(109,186,1380,65),$"Звёзды   {total} / 90     •     За победу с 8+ прочности — две, с 12 — три",23,Amber);
                for(int i=0;i<5;i++)
                {
                    float y=278+i*99;bool done=(front.medals&(1<<i))!=0;
                    Panel(new Rect(109,y,1380,84),0x142935);
                    Label(new Rect(159,y,950,84),Badges[i],23,0xeaf0f3,true);
                    Label(new Rect(1100,y,340,84),done?"ПОЛУЧЕНО":"В ПРОЦЕССЕ",19,done?Cyan:Alloy);
                }
            }
        }
        void Draft()
        {
            Dim();
            Label(new Rect(100,135,1400,80),"ВОЛНА "+op.wave+" ПРОЙДЕНА",40,Cyan);
            Label(new Rect(100,215,1400,60),"Выбери усиление до конца боя",24);
            for(int i=0;i<3;i++)
            {
                int id=op.options[i];float x=145+i*446;
                var r=new Rect(x,310,418,342);
                bool hot=r.Contains(cursor);
                Panel(r,hot?0x204353:0x102632);
                Panel(new Rect(x,310,418,5),hot?Amber:Cyan);
                Round(new Vector2(x+209,377),34,Dark);
                Label(new Rect(x,347,418,60),"0"+(id+1),24,Amber);
                Label(new Rect(x,432,418,54),Operation.Cards[id],28);
                Label(new Rect(x+33,491,352,74),Operation.Benefits[id],20,0xc0d4db);
                Panel(new Rect(x+28,580,362,49),hot?Amber:Cyan);
                Label(new Rect(x+28,580,362,49),"Выбрать    ["+(i+1)+"]",19,Dark);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){Choose(i);return;}
            }
        }
        void Choose(int i){if(op.Pick(i)){Tone(0);SavePosition();}}
        void Scores()
        {
            Dim();
            var all=new System.Collections.Generic.List<Battery>();
            foreach(var gun in op.guns)if(gun!=null)all.Add(gun);
            all.AddRange(op.retired);
            Panel(new Rect(152,72,1296,756),0x071720,.97f);
            Label(new Rect(200,95,1200,54),"БОЕВОЙ ОТЧЁТ    /    "+Location,28,Cyan);
            string[] headings={"Позиция","Орудие","Уровень","Залпы","Урон","Цели"};
            for(int i=0;i<6;i++)Label(new Rect(198+i*200,163,200,40),headings[i],19,Amber);
            for(int j=0;j<10&&j+offsetRows<all.Count;j++)
            {
                var g=all[j+offsetRows];
                float y=211+j*49;
                Panel(new Rect(199,y,1202,45),0x142935);
                string[] row={(g.site+1)+(op.guns[g.site]!=g?"   продана":""),Operation.Names[g.type],g.tier.ToString(),g.shots.ToString(),Mathf.RoundToInt(g.damage).ToString(),g.kills.ToString()};
                for(int i=0;i<6;i++)Label(new Rect(198+i*200,y,200,45),row[i],18);
            }
            if(all.Count==0)Label(new Rect(200,350,1200,60),"Башни не построены",24);
            if(Button(new Rect(200,730,270,58),"Назад",false,offsetRows>0))offsetRows-=10;
            if(Button(new Rect(505,730,590,58),"Закрыть отчёт",true))stats=false;
            if(Button(new Rect(1130,730,270,58),"Далее",false,offsetRows+10<all.Count))offsetRows+=10;
        }
    }
}
