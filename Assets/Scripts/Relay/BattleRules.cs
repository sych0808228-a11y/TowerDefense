using UnityEngine;
namespace Relay
{
    public sealed partial class Operation
    {
        public readonly int map;
        public static readonly string[] BossNames={"Бастион","Улей","Глушитель","Колосс"};
        public static readonly string[] Tactics={"Броня ослабевает с каждым разрушенным щитком.","Выпускает две пары дронов. ПВО прикроет тыл.","Глушит ближайшее орудие на 1,4 с. Держи резерв.","Три фазы. Сначала броня, затем дроны и рывок."};
        public static readonly string[] Cards={"Рикошет","Перегрузка","Напалм","Магнит","Последний рубеж","Двойной залп","Снабжение","Ремонт"};
        public static readonly string[] Benefits={"Половина урона по соседней цели","Скорострельность +30%","Попадания поджигают на 1,6 с","+2 кредита за уничтожение","Щит поглощает один прорыв","Каждый четвёртый выстрел наносит двойной урон","+80 кредитов","+3 прочности реактора"};
        public int BossType=>wave==10||wave==8&&sector==2?3:((map>=0?map:mission<0?sector:mission)+wave/4-1)%4;
        public int perks,shield,seed=System.Guid.NewGuid().GetHashCode(),bossKills;
        public int[] options;
        public readonly System.Collections.Generic.List<Battery> retired=new();
        public bool HasCard(int id)=>(perks&(1<<id))!=0;
        public int Stars=>stage!=Stage.Won?0:integrity>=12?3:integrity>=8?2:1;
        public void Offer()
        {
            var pool=new System.Collections.Generic.List<int>();
            for(int i=0;i<6;i++)if(!HasCard(i)||i==4)pool.Add(i);
            var rng=new System.Random(seed^wave);
            options=new int[3];
            for(int i=0;i<3;i++)
            {
                if(pool.Count==0)options[i]=i==1?6:7;
                else {int k=rng.Next(pool.Count);options[i]=pool[k];pool.RemoveAt(k);}
            }
        }
        public bool Pick(int slot)
        {
            if(options==null||slot<0||slot>=3)return false;
            int id=options[slot];
            if(id==6)credits+=80;
            else if(id==7)integrity=Mathf.Min(12,integrity+3);
            else {perks|=1<<id;if(id==4)shield++;}
            options=null;
            return true;
        }
        // Единая точка расчёта урона. Рикошет вызывает Hit с bounce=false,
        // иначе две соседние цели могли бы бесконечно передавать выстрел друг другу.
        void Hit(Battery g,Contact e,float amount,bool bounce=true)
        {
            if(e.hp<=0)return;
            if(e.kind==3)
            {
                if(BossType==0)amount*=1-.025f*Mathf.Ceil(8*e.hp/e.max);
                if(BossType==3&&e.hp>e.max*2/3)amount*=.8f;
            }
            var weapon=weapons[g.type];
            amount*=weapon.ArmorMultiplier(g,e);
            g.damage+=Mathf.Min(amount,e.hp);
            e.hp-=amount;
            if(e.hp<=0)g.kills++;
            if(HasCard(2)||weapon.Incendiary){e.burn=1.6f;e.source=g;}
            if(bounce&&HasCard(0))
                foreach(var other in units)
                    if(other!=e&&other.hp>0&&weapon.Accepts(other)&&(other.pos-e.pos).sqrMagnitude<5)
                    {
                        Hit(g,other,amount*.5f,false);other.flash=.08f;
                        Shot?.Invoke(e.pos+Vector3.up*.6f,other.pos+Vector3.up*.6f,6);
                        break;
                    }
        }
        void BossStep(Contact e,float dt)
        {
            if(blackout>0)return;
            int id=BossType;
            if((id==1||id==3)&&e.pulses<(id==1?2:1)&&e.hp/e.max<.67f-e.pulses*.34f)
            {
                e.pulses++;
                for(int sign=-1;sign<=1;sign+=2)
                    units.Add(new Contact{lane=e.lane,pos=e.pos,kind=1,airborne=true,offset=.46f*sign,
                        distance=e.distance,hp=18,max=18});
            }
            if(id==2&&(e.healTimer-=dt)<=0)
            {
                int best=-1;float d=25;
                for(int i=0;i<guns.Length;i++)
                {
                    if(guns[i]==null||guns[i].type==7)continue;
                    float dist=(ports[i]-e.pos).sqrMagnitude;
                    if(dist<d){best=i;d=dist;}
                }
                if(best>=0)
                {
                    guns[best].jam=1.4f;e.healTimer=4;
                    Shot?.Invoke(e.pos+Vector3.up,ports[best]+Vector3.up,6);
                }
            }
            if(id==3&&e.hp<e.max/3)e.enraged=true;
        }
    }
}
