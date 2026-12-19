using UnityEngine;

namespace Realm
{
    public enum Breed { Goblin, Wolf, Knight, Ogre }

    public sealed class Enemy
    {
        public readonly Breed Kind;
        readonly int chapter;
        float regeneration=4;
        public readonly float MaxHp;
        public float Hp, Distance, Slow, Flash, Mark;
        public Vector2 Position;
        public bool Alive => Hp>0;
        public int Reward => Kind==Breed.Ogre?60:Kind==Breed.Knight?12:5;
        public int Breach => Kind==Breed.Ogre?10:Kind==Breed.Knight?2:1;
        public Enemy(Breed kind,float scale,Vector2 start,int chapter)
        {
            Kind=kind;
            this.chapter=chapter;
            Position=start;
            Hp=MaxHp=scale*(kind==Breed.Ogre?730:kind==Breed.Knight?120:kind==Breed.Wolf?27:44);
        }
        public void Advance(LevelMap map,float dt)
        {
            float speed=Kind==Breed.Wolf?151:Kind==Breed.Knight?66:Kind==Breed.Ogre?49:95;
            if(Kind==Breed.Ogre)
            {
                if(chapter==0&&(regeneration-=dt)<=0){Hp=Mathf.Min(MaxHp,Hp+MaxHp*.04f);regeneration=4;}
                if(chapter==2)Slow=0;
                if(chapter==3&&Hp<MaxHp*.5f)speed*=1.8f;
            }
            Distance+=dt*speed*(Slow>0?(Kind==Breed.Ogre?.78f:.48f):1);
            Position=map.At(Distance);
            Slow-=dt;
            Mark-=dt;
            Flash-=dt;
        }
        public void Hit(float amount,bool magic=false)
        {
            float armor=Kind==Breed.Knight&&!magic?6:0;
            if(Kind==Breed.Ogre&&chapter==1&&!magic)armor=10;
            Hp-=Mathf.Max(1,amount-armor)*(Mark>0?1.35f:1);
            Flash=.09f;
        }
    }
}
