using UnityEngine;
using System.Collections.Generic;

namespace Relay
{
    public enum Stage { Ready, Running, Lost, Won }
    public sealed class Contact
    {
        public int lane, kind;
        public float offset;
        public bool airborne;
        public float distance, hp, max, slow, flash;
        public Vector3 pos;
    }
    public sealed class Battery
    {
        public int type, tier=1, spent;
        public float delay,recoil;
        public Vector3 aim=Vector3.forward;
        public float Range=>Operation.Range(type,tier);
    }
    public sealed class Operation
    {
        public static readonly int[] Price={55,85,110};
        public static readonly string[] Names={"ВУЛКАН","ИМПУЛЬС","РЕЛЬС"};
        static readonly float[] ranges={4.5f,4.1f,7.3f};
        public static float Range(int type,int tier)=>ranges[type]+.45f*(tier-1);
        public readonly Vector3[][] roads=new Vector3[2][];
        public readonly Vector3[] ports=new Vector3[10];
        public readonly Battery[] guns=new Battery[10];
        public readonly List<Contact> units=new List<Contact>();
        public sealed class Shell
        {
            public Contact target;
            public Vector3 start,position;
            public float duration,age,power;
        }
        public readonly List<Shell> shells=new List<Shell>();
        public System.Action<Vector3,Vector3,int> Shot;
        public System.Action<Vector3,bool> Burst;
        public Stage stage;
        public int credits=185, integrity=12, wave, left, kills, sector;
        public int grid;
        public float energy=65, blackout, boost;
        float timer;
        public const int Waves=8;
        public int Count=>7+2*(wave+1)+sector;
        public bool Active=>stage==Stage.Ready||stage==Stage.Running;
        public Operation(int sector)
        {
            this.sector=sector;
            for(int lane=0;lane<2;lane++)
            {
                float side=lane==0?1:-1;
                Vector3 P(float x,float z)=>new Vector3(x,0,z*side);
                var a=new[]{P(-13,4),P(-9,4),P(-6,sector==1?2:5),P(-3,sector==2?5:2),
                    P(0,sector==1?2:4),P(4,sector==2?3:5),P(7,2),P(9,0),P(12,0)};
                if(lane==1)
                {
                    a[1]=P(-10,sector==1?5:3);
                    a[2]=P(-7,sector==2?2:4.7f);
                    a[3]=P(-4,sector==1?4.8f:2.5f);
                    a[4]=P(.6f,sector==0?5:2.2f);
                    a[5]=P(4.5f,sector==2?5:2.4f);
                    a[6]=P(7.5f,sector==1?4:1.75f);
                }
                var points=new List<Vector3>{a[0]};
                for(int i=1;i<a.Length-1;i++)
                {
                    Vector3 start=Vector3.Lerp(a[i],a[i-1],.36f),end=Vector3.Lerp(a[i],a[i+1],.36f);
                    for(int j=0;j<=8;j++)
                    {
                        float t=j/8f;
                        points.Add(Vector3.Lerp(Vector3.Lerp(start,a[i],t),Vector3.Lerp(a[i],end,t),t));
                    }
                }
                points.Add(a[a.Length-1]);
                roads[lane]=points.ToArray();
                for(int i=0;i<4;i++)
                {
                    var q=a[i+2];
                    ports[lane*4+i]=q+P(0,Mathf.Abs(q.z)>3?-2:2);
                }
            }
            ports[8]=new Vector3(-3,0,0);
            ports[9]=new Vector3(6,0,0);
        }
        public bool Build(int i,int type)
        {
            if(!Active||i<0||i>=guns.Length||type<0||type>2||guns[i]!=null||credits<Price[type])return false;
            credits-=Price[type];
            guns[i]=new Battery{type=type,spent=Price[type]};
            return true;
        }
        public bool Upgrade(int i)
        {
            if(!Active||i<0||i>=guns.Length||guns[i]==null)return false;
            var g=guns[i];
            int price=Price[g.type]*g.tier;
            if(g.tier>=3||credits<price)return false;
            credits-=price;g.spent+=price;g.tier++;
            return true;
        }
        public void Sell(int i)
        {
            if(!Active||i<0||i>=guns.Length||guns[i]==null)return;
            credits+=guns[i].spent*3/4;guns[i]=null;
        }
        public void Launch()
        {
            if(stage!=Stage.Ready)return;
            left=Count;
            wave++;timer=0;stage=Stage.Running;
        }
        public bool Power(bool freeze)
        {
            if(stage!=Stage.Running||energy<50||(freeze?blackout:boost)>0)return false;
            energy-=50;
            if(freeze)blackout=2.5f;else boost=5;
            return true;
        }
        public int Lane(int n,int index)=>n==1?sector%2:n==2?1-sector%2:(index+n+sector)%2;
        public static int Vehicles(int round,int groups)
        {
            int total=groups;
            if(round>=2)for(int n=3;n<=groups;n+=3)
                if(round<3||n%4!=0)total+=2;
            return total;
        }
        void Spawn()
        {
            int lane=Lane(wave,left);
            int kind=wave%4==0&&left==1?3:wave>=3&&left%4==0?2:wave>=2&&left%3==0?1:0;
            float hp=(kind==3?720:kind==2?115:kind==1?31:47)*(1+.17f*(wave-1)+sector*.13f);
            int squad=kind==1?3:1;
            hp/=squad;
            for(int j=0;j<squad;j++)
                units.Add(new Contact{lane=lane,kind=kind,airborne=wave>=3&&kind==1,pos=roads[lane][0],hp=hp,max=hp,
                    offset=j==0?0:j==1?.46f:-.46f,distance=j==0?.62f:0});
            left--;
            timer+=wave<3?.88f:.64f;
        }
        void Fire(int i,float dt)
        {
            var g=guns[i];
            if(g==null)return;
            float speed=grid==0||i>=8?1:(i/4+1==grid?1.55f:.6f);
            g.recoil=Mathf.Max(0,g.recoil-dt*5);
            g.delay-=dt*speed*(boost>0?1.85f:1);
            if(g.delay>0)return;
            Contact target=null;
            float range=g.Range;
            foreach(var e in units)
                if(e.hp>0&&(ports[i]-e.pos).sqrMagnitude<=range*range&&(target==null||
                    (g.type==2?e.hp>target.hp:e.distance>target.distance)))target=e;
            if(target==null)return;
            var delta=target.pos-ports[i];
            g.aim=delta.normalized;
            g.recoil=1;
            if(g.type!=1)Shot?.Invoke(ports[i]+Vector3.up*1.35f,target.pos+Vector3.up*(target.airborne?1.38f:.45f),g.type);
            float power=1+.64f*(g.tier-1);
            if(g.type==1)
            {
                var start=ports[i]+Vector3.up*1.7f;
                shells.Add(new Shell{start=start,position=start,target=target,power=power,duration=.24f+.05f*delta.magnitude});
                g.delay=1.12f;
            }
            else
            {
                target.hp-=(g.type==2?86:9)*(target.slow>0?1.35f:1)*power;
                target.flash=.08f;
                g.delay=g.type==2?1.52f:.19f;
            }
        }
        void AdvanceShells(float dt)
        {
            for(int i=shells.Count-1;i>=0;i--)
            {
                var shell=shells[i];
                shell.age+=dt;
                float t=Mathf.Min(1,shell.age/shell.duration);
                var center=shell.target.pos;
                shell.position=Vector3.Lerp(shell.start,center+Vector3.up*(shell.target.airborne?1.38f:0),t)+Vector3.up*(18*shell.duration*shell.duration*t*(1-t));
                if(t<1)continue;
                foreach(var e in units)
                    if((center-e.pos).sqrMagnitude<5){e.slow=1.65f;e.hp-=15*shell.power;e.flash=.1f;}
                Shot?.Invoke(center,center,1);
                shells.RemoveAt(i);
            }
        }
        bool Move(Contact e,float dt)
        {
            e.distance+=dt*(e.kind==1?3.5f:e.kind==3?1.05f:e.kind==2?1.4f:2.05f)*
                (blackout>0?0:e.slow>0?.48f:1);
            e.slow-=dt;e.flash-=dt;
            var path=roads[e.lane];
            float d=e.distance;
            for(int j=1;j<path.Length;j++)
            {
                float len=Vector3.Distance(path[j-1],path[j]);
                if(d<len){e.pos=Vector3.Lerp(path[j-1],path[j],d/len)+Vector3.Cross(Vector3.up,(path[j]-path[j-1]).normalized)*e.offset;return false;}
                d-=len;
            }
            return true;
        }
        public void Tick(float dt)
        {
            if(stage!=Stage.Running)return;
            blackout=Mathf.Max(0,blackout-dt);boost=Mathf.Max(0,boost-dt);
            if(left>0&&(timer-=dt)<=0)Spawn();
            AdvanceShells(dt);
            for(int i=0;i<guns.Length;i++)Fire(i,dt);
            for(int i=units.Count-1;i>=0;i--)
            {
                var e=units[i];
                if(e.hp<=0)
                {
                    credits+=e.kind==3?35:e.kind==1?(e.offset==0?2:1):4;kills++;
                    energy=Mathf.Min(100,energy+(e.kind==1?1:3));
                    Burst?.Invoke(e.pos,false);
                }
                else if(Move(e,dt))
                {
                    integrity=Mathf.Max(0,integrity-(e.kind==3?12:e.kind==2?2:1));
                    Burst?.Invoke(e.pos,true);
                }
                else continue;
                units.RemoveAt(i);
                if(integrity==0){stage=Stage.Lost;return;}
            }
            if(left==0&&units.Count==0)
            {
                stage=wave==Waves?Stage.Won:Stage.Ready;
                shells.Clear();
                foreach(var g in guns)if(g!=null)g.recoil=0;
                credits+=42;boost=blackout=0;
            }
        }
    }
}
