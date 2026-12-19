using UnityEngine;
namespace Realm
{
    public sealed class Effect
    {
        public const int Meteor=4, Blast=5, Coin=6;
        public readonly Vector2 From;
        public Vector2 To;
        public readonly int Type;
        public readonly float Radius;
        public float Progress=>1-left/duration;
        public readonly Enemy Target;
        readonly float damage,duration;
        float left;
        public Effect(Vector2 from,Vector2 to,int type,float seconds,float radius=0,Enemy target=null,float power=0)
        {
            From=from;To=to;Type=type;duration=left=seconds;Radius=radius;Target=target;damage=power;
        }
        public bool Tick(Battle b,float dt)
        {
            if(Target!=null&&Target.Alive)To=Target.Position;
            left-=dt;
            if(left>0)return false;
            if(Type==Meteor)
            {
                foreach(var e in b.Enemies)
                    if(e.Alive&&Vector2.Distance(e.Position,To)<=Radius)
                        e.Hit(65+9*b.Round+2*b.Mission.Index,true);
                b.Pulse(To,Blast,Radius);
                b.Sound?.Invoke(6);
            }
            if(Target==null)return true;
            if(Radius==0){if(Target.Alive)Target.Hit(damage);}
            else
            {
                foreach(var e in b.Enemies)
                    if(Vector2.Distance(e.Position,To)<=Radius)e.Hit(damage*(e.Slow>0?1.5f:1));
                b.Pulse(To,1,Radius);
            }
            return true;
        }
    }
}
