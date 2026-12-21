using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        static readonly string[] Role={"Беглый огонь по передним целям","Замедление группы и +35% к урону союзных орудий","Тяжёлый выстрел по самой прочной цели","Поджигает наземные цели в секторе","Взрыв по группе без замедления","Приоритет дронов, усиленный урон по воздуху","Частые точные импульсы по одной цели","Ускоряет соседей, +1 прочности после волны"};
        int sale=-1;
        float saleUntil;
        void Round(Vector2 p,float r,int rgb,float opacity=1)
        {
            GUI.DrawTexture(new Rect(p.x-r,p.y-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,C(Ink(rgb),opacity),0,r);
        }
        void Glyph(Vector2 p,int type,int ink)
        {
            if(type==1)
            {
                Round(p,15,ink);Round(p,11,Dark);Round(p,6,ink);
                return;
            }
            int bars=type==0?3:2;
            for(int j=0;j<bars;j++)
            {
                float x=p.x+(j-(bars-1)*.5f)*10;
                Panel(new Rect(x-3,p.y-14,6,24),ink);
                Panel(new Rect(x-4,p.y-16,8,6),ink);
            }
            Panel(new Rect(p.x-16,p.y+6,32,8),ink);
        }
        Vector2 Choice(int i)
        {
            var p=Project(op.ports[selected]+Vector3.up*.35f);
            p.x=Mathf.Clamp(p.x,172,1428);
            return p+new Vector2(114*(i-1),i==1?(p.y<250?108:-108):(p.y<250?-18:18));
        }
        int HoverGun()
        {
            if(selected<0||op.guns[selected]!=null)return -1;
            for(int i=0;i<3;i++)if(Vector2.Distance(Choice(i),cursor)<53)return op.kit[i];
            return -1;
        }
        void Buy(int i)
        {
            if(selected>=0&&op.Build(selected,op.kit[i]))
            {
                Mount(selected);selected=-1;Tone(0);
            }
        }
        void Wheel()
        {
            int hover=HoverGun();
            for(int i=0;i<3;i++)
            {
                var p=Choice(i);
                int type=op.kit[i];
                bool ok=!op.Full&&op.credits>=Operation.Price[type];
                int ink=ok?colors[type]:0x82919c;
                Round(p,54,0x07121b,.89f);
                Round(p,50,ink);
                Round(p,hover==type?46:48,Dark);
                Glyph(p+new Vector2(0,-20),type,ink);
                Label(new Rect(p.x-50,p.y-2,100,21),Operation.Names[type],14,ink);
                Label(new Rect(p.x-50,p.y+17,100,23),Operation.Price[type]+" кр.",16,ok?0xffffff:Alloy);
                if(GUI.Button(new Rect(p.x-48,p.y-48,96,96),GUIContent.none,GUIStyle.none)&&ok){Buy(i);return;}
            }
        }
        void Dock()
        {
            Panel(new Rect(16,785,713,100),0x071520,.95f);
            var g=selected>=0?op.guns[selected]:null;
            if(g==null)
            {
                int type=HoverGun();
                string title=op.Full&&selected>=0?"Лимит в шесть башен":selected<0?(op.Endless?"ВЫЖИВАНИЕ":op.mission>=0?Front.Names[op.mission]:Location)+"    /    "+(op.stage==Stage.Ready?"ПОДГОТОВКА":"ОБОРОНА"):
                    type<0?"УСТАНОВИТЬ ОРУДИЕ   [1–3]":Operation.Names[type]+"   /   "+Operation.Price[type]+" кр.";
                string note=selected<0?Orders():type<0?"Наведи на орудие для просмотра радиуса. ПКМ отменяет выбор.":Role[type];
                Label(new Rect(38,795,665,38),title,21,Cyan,true);
                Label(new Rect(38,833,669,40),note,17,0xc0d1d8,true);
            }
            else
            {
                Label(new Rect(23,798,220,75),Operation.Names[g.type]+"   /   "+g.tier+"\nРадиус  "+g.Range.ToString("0.0"),18,Cyan);
                int cost=g.tier*Operation.Price[g.type];
                if(g.tier==2)
                {
                    if(Button(new Rect(250,794,238,37),(g.type==0?"Миниган +25%":g.type==7?"Поддержка +12%":"Темп +25%")+"   "+cost,true,op.credits>=cost,16)&&op.Upgrade(selected,1))Mount(selected);
                    if(Button(new Rect(250,839,238,37),(g.type==0?"Бронебойная   ":"Радиус +1,4   ")+cost,false,op.credits>=cost,16)&&op.Upgrade(selected,2))Mount(selected);
                }
                else if(Button(new Rect(250,803,238,64),g.tier==3?(g.type==0?(g.spec==1?"Миниган":"Бронебойная"):g.spec==1?"Усиление":g.spec==2?"Дальность":"Максимум"):"Улучшить   "+cost,true,g.tier<3&&op.credits>=cost)&&op.Upgrade(selected))Mount(selected);
                bool asking=sale==selected&&Time.unscaledTime<saleUntil;
                if(Button(new Rect(501,803,210,64),asking?"Подтвердить":"Продать   +"+g.spent*3/4))
                {
                    if(asking){op.Sell(selected);Mount(selected);selected=sale=-1;}
                    else{sale=selected;saleUntil=Time.unscaledTime+3;}
                }
            }
            Panel(new Rect(741,785,320,100),0x071520,.95f);
            Label(new Rect(748,788,306,35),"МОЩНОСТЬ    [TAB]",15,Alloy);
            if(Button(new Rect(754,825,294,49),op.grid==0?"Баланс":op.grid==1?"Север   +55%":"Юг   +55%",op.grid!=0))op.grid=(op.grid+1)%3;
            Panel(new Rect(1073,785,511,100),0x071520,.95f);
            Label(new Rect(1088,790,480,28),$"ЭНЕРГИЯ   {(int)op.energy}/100     •     Расход   50",16,Cyan);
            Panel(new Rect(1086,818,484*op.energy/100,3),Cyan);
            for(int i=0;i<2;i++)
            {
                float time=i==0?op.blackout:op.boost;
                if(Button(new Rect(1086+248*i,827,236,47),time>0?$"{time:0.0} с":i==0?"Стоп   [Q]":"Разгон   [E]",false,op.stage==Stage.Running&&op.energy>=50&&time<=0))op.Power(i==0);
            }
        }
    }
}
