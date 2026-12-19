using UnityEngine;

namespace Realm
{
    public enum Aim { First, Strong, Last }
    public abstract class Tower
    {
        public static readonly string[] Names={"Лучник","Мортира","Лёд","Гроза"};
        public static readonly int[] Costs={55,100,80,120};
        public static readonly string[] Roles={"Быстрые стрелы","Урон по площади","Замедление","Цепная молния"};
        public static readonly string[] Talents={"Вторая стрела","Взрыв шире на 45%","Долгий мороз","Метка уязвимости"};
        public static Tower Create(int type,Vector2 pos)
        {
            Tower tower=type switch {0=>new Ranger(),1=>new Mortar(),2=>new Glacier(),3=>new Storm(),_=>throw new System.ArgumentOutOfRangeException()};
            tower.Position=pos;
            tower.Type=type;
            tower.Spent=Costs[type];
            return tower;
        }
        public Vector2 Position {get; private set;}
        public int Type {get; private set;}
        public int Level {get; private set;}=1;
        public int Spent {get; private set;}
        public int Price=>Costs[Type]*Level*4/5;
        public int Refund=>Spent*7/10;
        public Aim Priority;
        public float Recoil;
        float cooldown;
        internal float ExtraRange;
        public float Range=>BaseRange+ExtraRange+15*(Level-1);
        protected abstract float BaseRange {get;}
        protected abstract float Interval {get;}
        protected float Power=>1+.55f*(Level-1);
        internal void Upgrade()
        {
            Spent+=Price;
            Level++;
        }
        public void Tick(Battle battle,float dt)
        {
            Recoil=Mathf.Max(0,Recoil-dt);
            cooldown-=dt*(battle.Boost>0?1.7f:1);
            if(cooldown>0)return;
            var target=Choose(battle);
            if(target==null)return;
            Attack(battle,target);
            cooldown=Interval;
            Recoil=.16f;
        }
        protected Enemy Choose(Battle battle,Enemy except=null)
        {
            Enemy best=null;
            float score=float.NegativeInfinity;
            foreach(var e in battle.Enemies)
            {
                if(!e.Alive||e==except||(Position-e.Position).sqrMagnitude>Range*Range)continue;
                float value=Priority==Aim.Strong?e.Hp:Priority==Aim.Last?-e.Distance:e.Distance;
                if(value>score){best=e;score=value;}
            }
            return best;
        }
        protected abstract void Attack(Battle battle,Enemy target);
    }

    sealed class Ranger:Tower
    {
        protected override float BaseRange=>195;
        protected override float Interval=>.49f;
        protected override void Attack(Battle b,Enemy e)
        {
            b.Fire(this,e,14*Power);
            var second=Level==3?Choose(b,e):null;
            if(second!=null)b.Fire(this,second,10*Power);
        }
    }
    sealed class Mortar:Tower
    {
        protected override float BaseRange=>220;
        protected override float Interval=>1.85f;
        protected override void Attack(Battle b,Enemy e)=>b.Fire(this,e,39*Power,Level==3?116:80);
    }
    sealed class Glacier:Tower
    {
        protected override float BaseRange=>175;
        protected override float Interval=>1.4f;
        protected override void Attack(Battle b,Enemy target)
        {
            foreach(var e in b.Enemies)
                if(Vector2.Distance(Position,e.Position)<=Range)
                {
                    e.Slow=Level==3?3.5f:1.55f;
                    e.Hit(6*Power,true);
                }
            b.Pulse(Position,Type,Range);
        }
    }
    sealed class Storm:Tower
    {
        protected override float BaseRange=>235;
        protected override float Interval=>1.3f;
        public Storm(){Priority=Aim.Strong;}
        protected override void Attack(Battle b,Enemy e)
        {
            Vector2 origin=Position;
            Enemy first=e;
            for(int i=0;i<3 && e!=null;i++)
            {
                b.Bolt(origin,e.Position);
                e.Hit((34-i*9)*Power,true);
                if(Level==3)e.Mark=2;
                origin=e.Position;
                Enemy next=null;
                float nearest=135;
                foreach(var other in b.Enemies)
                {
                    if(!other.Alive||other==first||other==e)continue;
                    float distance=Vector2.Distance(origin,other.Position);
                    if(distance<nearest){nearest=distance;next=other;}
                }
                e=next;
            }
        }
    }
}
