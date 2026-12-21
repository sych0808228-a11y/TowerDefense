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
            if(testing||menu||op.stage!=Stage.Ready)return;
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
            if(Button(new Rect(302,88,325,56),"Новые карты",page==4))page=4;
            if(Button(new Rect(645,88,390,56),"Справочник противника",page==5))page=5;
            if(Button(new Rect(1053,88,440,56),"Достижения",page==6))page=6;
            if(page==4)
            {
                for(int i=0;i<6;i++)
                {
                    float x=105+i%3*469,y=180+i/3*323;
                    var field=atlas[i]??=new Operation(i%3,-1,null,i);
                    Panel(new Rect(x,y,448,301),0x142935);
                    Label(new Rect(x+18,y+12,410,40),Places[i],26,0xffffff,true);
                    Label(new Rect(x+18,y+53,410,29),Climate[i],17,Alloy,true);
                    foreach(var road in field.roads)
                        for(int k=1;k<road.Length;k++)
                        {
                            int steps=Mathf.CeilToInt((road[k]-road[k-1]).magnitude*5);
                            for(int j=0;j<steps;j++)
                            {
                                var p=Vector3.Lerp(road[k-1],road[k],j/(float)steps);
                                Round(new Vector2(x+216+p.x*12,y+151-p.z*10),2.7f,i%2==0?Cyan:Amber);
                            }
                        }
                    int stars=front.stars[Front.Count+3+i];
                    if(Button(new Rect(x+18,y+226,412,57),stars>0?$"Повторить    /    Звёзды   {stars} из 3":"Развернуть оборону",i==0))
                    {Begin(i%3,-1,i);return;}
                }
            }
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
