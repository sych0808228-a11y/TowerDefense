using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        Front front;
        int page,mission,slot;
        bool earned;
        float zoom=1;
        Vector3 focus;
        static readonly string[] Branch={"Снабжение","Энергия","Артиллерия","Поддержка"};
        void Strategy()
        {
            Dim();
            Panel(new Rect(68,52,1464,796),0x071720,.96f);
            if(Button(new Rect(100,85,170,54),"В меню"))page=0;
            if(Button(new Rect(312,85,243,54),"Кампания",page==1))page=1;
            if(Button(new Rect(568,85,243,54),"Исследования",page==2))page=2;
            if(Button(new Rect(824,85,243,54),"Вооружение",page==3))page=3;
            Label(new Rect(1080,85,415,54),$"Очки   {front.Points}     /     Пройдено   {front.cleared}/21",20,Amber);
            if(page==1)Route();
            if(page==2)Lab();
            if(page==3)Kit();
        }
        void Route()
        {
            int chapter=mission/7;
            for(int i=0;i<3;i++)
                if(Button(new Rect(107+466*i,175,450,50),$"0{i+1}     {Titles[i]}",chapter==i))
                    mission=i*7+Mathf.Clamp(front.cleared-i*7,0,6);
            Vector2 Node(int i)=>new Vector2(192+i*201,355+58*Mathf.Sin(1.71f*i+chapter));
            for(int i=0;i<7;i++)
            {
                int id=chapter*7+i;
                Vector2 p=Node(i);
                if(i!=6)for(int j=4;j<19;j++)
                    Round(Vector2.Lerp(p,Node(i+1),j/22f),2.6f,id<front.cleared?Cyan:Steel);
                int color=id==mission?Amber:id<=front.cleared?Cyan:Steel;
                Round(p,40,color);Round(p,36,Dark);
                Label(new Rect(p.x-40,p.y-40,80,80),(id+1).ToString("00"),25,color);
                if(id<front.cleared)Label(new Rect(p.x-70,p.y+42,140,26),front.stars[id]>0?"ЗВЁЗДЫ   "+front.stars[id]+"/3":"ПРОЙДЕНО",14,Cyan);
                if(GUI.Button(new Rect(p.x-40,p.y-40,80,80),GUIContent.none,GUIStyle.none))mission=id;
            }
            Panel(new Rect(106,509,1382,293),0x142935);
            Label(new Rect(142,534,860,55),$"{mission+1:00}    /    "+Front.Names[mission],32,0xffffff,true);
            Label(new Rect(142,601,830,85),Front.Brief[mission],22,0xc0d4db,true);
            Label(new Rect(142,707,876,54),Front.Rule(mission),20,Amber,true);
            Label(new Rect(1009,552,444,42),string.Join("    ",System.Array.ConvertAll(front.kit,t=>Operation.Names[t])),18,Cyan);
            if(Button(new Rect(1025,613,411,58),"Изменить комплект"))page=3;
            if(Button(new Rect(1025,690,411,70),mission<=front.cleared?"НАЧАТЬ МИССИЮ":"Сначала пройди миссию "+mission,true,mission<=front.cleared))Begin(mission/7,mission);
        }
        void Lab()
        {
            Label(new Rect(102,164,1390,57),"За первую победу в миссии ты получаешь одно очко. Открывай технологии в каждой ветке сверху вниз.",20,Alloy);
            for(int b=0;b<4;b++)
            {
                float x=108+350*b;
                Label(new Rect(x,237,329,46),Branch[b],23,Amber);
                for(int j=0;j<3;j++)
                {
                    int i=b*3+j;
                    float y=306+j*161;
                    bool done=front.Has(i),open=j==0||front.Has(i-1);
                    Panel(new Rect(x,y,330,145),done?0x194643:0x142935);
                    Label(new Rect(x+6,y+6,318,37),Front.Research[i],22,done?Cyan:0xffffff);
                    Label(new Rect(x+10,y+44,310,39),Front.Notes[i],17,0xc4d8e2);
                    if(Button(new Rect(x+18,y+92,294,39),done?"Изучено":!open?"Закрыто":"Изучить    /    "+Front.Cost(i)+" очк.",true,!done&&open&&front.Points>=Front.Cost(i),17)&&front.Learn(i))front.Save();
                }
            }
        }
        void Kit()
        {
            Label(new Rect(110,165,1380,54),"Выбери место, затем орудие. Рекорды выживания    •    Карьер "+front.records[0]+"    /    Литейная "+front.records[1]+"    /    Полярный узел "+front.records[2],21,Alloy);
            for(int i=0;i<3;i++)
                if(Button(new Rect(110+467*i,233,448,65),$"{i+1}    /    "+Operation.Names[front.kit[i]],slot==i))slot=i;
            for(int i=0;i<8;i++)
            {
                float x=109+i%4*350,y=338+i/4*185;
                bool ready=front.Available(i);
                int current=System.Array.IndexOf(front.kit,i);
                Panel(new Rect(x,y,330,169),0x142935);
                Label(new Rect(x,y+5,330,39),Operation.Names[i]+"   /   "+Operation.Price[i],20,colors[i]);
                Label(new Rect(x+12,y+43,306,65),Role[i],17,0xc3d1db);
                if(Button(new Rect(x+15,y+113,300,43),!ready?"Нужно исследование":current>=0?"Место "+(current+1):"Установить",current==slot,ready,17))
                {
                    if(current>=0)front.kit[current]=front.kit[slot];
                    front.kit[slot]=i;front.Save();slot=(slot+1)%3;
                }
            }
            if(Button(new Rect(110,734,680,66),"Вернуться к карте",true))page=1;
            if(Button(new Rect(807,734,680,66),"Выживание    /    "+Titles[mission/7]+"    /    "+front.records[mission/7]+" волн"))Begin(mission/7,Front.Count);
        }
    }
}
