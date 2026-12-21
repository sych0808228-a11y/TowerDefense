using UnityEngine;
using System.Collections.Generic;

namespace Relay
{
    public enum Stage { Ready, Running, Lost, Won }
    public sealed class Contact
    {
        public int lane, kind;
        public float offset,burn,track;
        public int pulses;
        public Battery source;
        public bool airborne,medic,enraged;
        public float healTimer;
        public float distance, hp, max, slow, flash;
        public Vector3 pos;
    }
    [System.Serializable]
    public sealed class Battery
    {
        public int shots,kills,site;
        public float damage,jam;
        public int type, tier=1, spent,spec;
        public float delay,recoil;
        public Vector3 aim=Vector3.forward;
        public float Range=>Operation.Range(type,tier)+(spec==2?1.4f:0);
    }
    public sealed partial class Operation
    {
        public static readonly int[] Price={55,85,110,75,125,70,105,95};
        public static readonly string[] Names={"ВУЛКАН","ИМПУЛЬС","РЕЛЬС","ПЛАМЯ","РАКЕТА","ПВО","ЛАЗЕР","РЕМОНТ"};
        static readonly float[] ranges={4.5f,4.1f,7.3f,3.8f,6.6f,6,5.6f,4};
        public static float Range(int type,int tier)=>ranges[type]+.45f*(tier-1);
        public readonly Vector3[][] roads=new Vector3[2][];
        public readonly Vector3[] ports=new Vector3[10];
        public readonly Battery[] guns=new Battery[10];
        public readonly List<Contact> units=new List<Contact>();
        public sealed class Shell
        {
            public Battery owner;
            public Contact target;
            public Vector3 start,position;
            public float duration,age,power;
            public bool missile;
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
        public readonly int mission;
        public readonly Front profile;
        public readonly int[] kit;
        public int Rule=>mission<0?-1:mission%7;
        public bool Endless=>mission==Front.Count;
        readonly System.Random weather=new System.Random();
        public int modifier {get;private set;}
        public string Condition=>modifier==1?"Ускорение +20%":modifier==2?"Броня +20%":modifier==3?"Энергия +20":"Без помех";
        public int Limit=>Endless?int.MaxValue:Rule==0?6:Rule==6?10:Waves;
        public bool Boss(int n)=>n%4==0||n==10&&Rule==6;
        public int Count=>7+2*Mathf.Min(15,wave+1)+sector+(Rule==2?4:0);
        public bool Full=>Rule==3&&System.Array.FindAll(guns,g=>g!=null).Length>=6;
        public bool Active=>stage==Stage.Ready||stage==Stage.Running;
        public Operation(int sector,int mission=-1,Front profile=null,int map=-1)
        {
            this.map=map;this.sector=sector;
            this.mission=mission;this.profile=profile;
            kit=profile==null?new[]{0,1,2}:(int[])profile.kit.Clone();
            if(profile!=null)
            {
                if(profile.Has(0))credits+=20;
                if(profile.Has(2))credits+=25;
                if(profile.Has(3))energy+=25;
            }
            if(Rule==1)energy=0;
            if(Rule==2)credits+=40;
            if(Rule==5)integrity=6;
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
                if(map>=0)
                {
                    // Each pair describes the bends of one supply road in world units.
                    float[][] bends={
                        new float[]{2,2,5,5, 5,5,2,2},new float[]{5,2,5,2, 2,5,2,5},
                        new float[]{5,5,2,2, 2,2,5,5},new float[]{2,5,5,2, 5,2,2,5},
                        new float[]{5,2,2,5, 5,5,2,5},new float[]{2,5,2,5, 5,2,5,2}};
                    for(int j=0;j<4;j++)a[j+2]=P(-6+j*3.35f+(lane==1?-.55f:0),bends[map][4*lane+j]);
                }
                if(mission>=0)
                {
                    var random=new System.Random(1123+mission*241+lane);
                    for(int j=1;j<=6;j++)
                    {
                        a[j].x+=(float)(random.NextDouble()-.5)*.8f;
                        a[j].z+=side*(float)(random.NextDouble()-.5)*.72f;
                    }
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
            if(!Active||i<0||i>=guns.Length||type<0||type>=Price.Length||System.Array.IndexOf(kit,type)<0||Full||guns[i]!=null||credits<Price[type])return false;
            credits-=Price[type];
            guns[i]=new Battery{site=i,type=type,spent=Price[type]};
            return true;
        }
        public bool Upgrade(int i,int spec=1)
        {
            if(!Active||i<0||i>=guns.Length||guns[i]==null)return false;
            var g=guns[i];
            int price=Price[g.type]*g.tier;
            if(spec<1||spec>2||g.tier>=3||credits<price)return false;
            credits-=price;g.spent+=price;g.tier++;if(g.tier==3)g.spec=spec;
            return true;
        }
        public void Sell(int i)
        {
            if(!Active||i<0||i>=guns.Length||guns[i]==null)return;
            retired.Add(guns[i]);credits+=guns[i].spent*3/4;guns[i]=null;
        }
        public void Launch()
        {
            if(stage!=Stage.Ready)return;
            if(options!=null)Pick(0);
            if(Endless)
            {
                if(modifier==3)energy=Mathf.Min(100,energy+20);
            }
            left=Count;
            wave++;timer=0;stage=Stage.Running;
        }
        public bool Power(bool freeze)
        {
            if(stage!=Stage.Running||energy<50||(freeze?blackout:boost)>0)return false;
            energy-=50;
            if(freeze)blackout=profile?.Has(11)==true?3.5f:2.5f;else boost=profile?.Has(5)==true?7:5;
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
            int kind=Boss(wave)&&left==1?3:wave>=3&&left%4==0?2:wave>=2&&left%3==0?1:0;
            float hp=(kind==3?720:kind==2?115:kind==1?31:47)*(1+.17f*(wave-1)+sector*.13f);
            if(modifier==2)hp*=1.2f;
            if(kind==2&&Rule==4)hp*=1.35f;
            if(mission>=0)hp*=1+mission*.019f;
            if(mission>=7&&kind==3)hp*=Rule==3?.76f:.94f;
            if(Endless)hp*=1+Mathf.Max(0,wave-8)*.16f;
            int squad=kind==1?3:1;
            hp/=squad;
            for(int j=0;j<squad;j++)
                units.Add(new Contact{lane=lane,kind=kind,medic=mission>=7&&kind==0&&left%5==0,airborne=wave>=3&&kind==1,pos=roads[lane][0],hp=hp,max=hp,
                    offset=j==0?0:j==1?.46f:-.46f,distance=j==0?.62f:0});
            left--;
            timer+=(wave<3?.88f:.64f)*(mission>=14?.90f:1);
        }
        public Contact Priority {get; private set;}
        public void Mark(Contact enemy)
        {
            Priority=stage==Stage.Running&&enemy!=null&&enemy.hp>0&&units.Contains(enemy)?enemy:null;
        }
        public int BossLane(int round)=>Boss(round)?Lane(round,1):-1;
        public bool CanAim(int site,Contact enemy)
        {
            var gun=guns[site];
            return gun!=null&&gun.type!=7&&gun.jam<=0&&enemy.hp>0&&(gun.type!=3||!enemy.airborne)
                &&(ports[site]-enemy.pos).sqrMagnitude<=gun.Range*gun.Range;
        }
        void Fire(int i,float dt)
        {
            var g=guns[i];
            if(g==null||g.type==7)return;
            if(g.jam>0){g.jam-=dt;return;}
            float speed=grid==0||i>=8?1:(i/4+1==grid?1.55f:.6f);
            foreach(var support in guns)
                if(support!=null&&support.type==7&&Vector3.Distance(ports[System.Array.IndexOf(guns,support)],ports[i])<=support.Range)
                {speed*=1.16f+.08f*support.tier+(support.spec==1?.12f:0);break;}
            if(g.spec==1)speed*=1.25f;
            if(HasCard(1))speed*=1.3f;
            g.recoil=Mathf.Max(0,g.recoil-dt*5);
            g.delay-=dt*speed*(boost>0?1.85f:1);
            if(g.delay>0)return;
            Contact target=null;
            float range=g.Range;
            foreach(var e in units)
            {
                if(!CanAim(i,e))continue;
                if(e==Priority){target=e;break;}
                if(target==null||(g.type==5&&e.airborne!=target.airborne?e.airborne:
                    g.type==2?e.hp>target.hp:e.distance>target.distance))target=e;
            }
            if(target==null)return;
            var delta=target.pos-ports[i];
            g.aim=delta.normalized;
            g.recoil=1;
            if(g.type!=1&&g.type!=4)Shot?.Invoke(ports[i]+Vector3.up*1.35f,target.pos+Vector3.up*(target.airborne?1.38f:.45f),g.type);
            float power=1+.64f*(g.tier-1);
            g.shots++;
            if(HasCard(5)&&g.shots%4==0)power*=2;
            if(profile?.Has(1)==true)power*=1.08f;
            if(target.kind==3&&profile?.Has(4)==true)power*=1.1f;
            if(g.type==3)
            {
                foreach(var e in units)
                {
                    var v=e.pos-ports[i];
                    if(!e.airborne&&v.magnitude<=range&&Vector3.Dot(v.normalized,g.aim)>.77f)
                    {Hit(g,e,11*power);e.flash=.07f;}
                }
                g.delay=.32f;return;
            }
            if(g.type==5||g.type==6)
            {
                Hit(g,target,power*(g.type==5?(target.airborne?42:7):7.5f)*(target.slow>0?1.35f:1));
                g.delay=g.type==5?.23f:.115f;target.flash=.05f;return;
            }
            if(g.type==1||g.type==4)
            {
                var start=ports[i]+Vector3.up*1.7f;
                shells.Add(new Shell{owner=g,missile=g.type==4,start=start,position=start,target=target,power=power,duration=.24f+.05f*delta.magnitude});
                g.delay=g.type==4?1.57f:1.12f;
            }
            else
            {
                Hit(g,target,(g.type==2?86:9)*(target.slow>0?1.35f:1)*power);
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
                    if((center-e.pos).sqrMagnitude<5){if(!shell.missile)e.slow=1.65f;Hit(shell.owner,e,(shell.missile?55:15)*shell.power);e.flash=.1f;}
                Shot?.Invoke(center,center,shell.missile?4:1);
                shells.RemoveAt(i);
            }
        }
        bool Move(Contact e,float dt)
        {
            if(e.medic&&(e.healTimer-=dt)<=0)
            {
                e.healTimer=1.5f;
                foreach(var ally in units)
                {
                    if(ally==e||ally.hp<=0||ally.hp>=ally.max||(ally.pos-e.pos).sqrMagnitude>9)continue;
                    ally.hp=Mathf.Min(ally.max,ally.hp+Mathf.Min(45,.12f*ally.max));
                    Shot?.Invoke(e.pos+Vector3.up,ally.pos+Vector3.up,7);
                }
            }
            if(e.kind==3)BossStep(e,dt);
            e.distance+=dt*(e.enraged?1.65f:1)*(modifier==1?1.2f:1)*(e.kind==1?3.5f:e.kind==3?1.05f:e.kind==2?1.4f:2.05f)*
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
                if(e.burn>0){e.burn-=dt;
                    if(e.source!=null&&e.hp>0){e.source.damage+=Mathf.Min(e.hp,dt*11);if(e.hp<=dt*11)e.source.kills++;}
                    e.hp-=dt*11;}
                if(e.hp<=0)
                {
                    if(e.kind==3)bossKills++;
                    if(HasCard(3))credits+=2;
                    credits+=e.kind==3?35:e.kind==1?(e.offset==0?2:1):4;kills++;
                    energy=Mathf.Min(100,energy+(e.kind==1?1:3));
                    Burst?.Invoke(e.pos,false);
                }
                else if(Move(e,dt))
                {
                    if(shield>0)shield--;else integrity=Mathf.Max(0,integrity-(e.kind==3?12:e.kind==2?2:1));
                    Burst?.Invoke(e.pos,true);
                }
                else continue;
                if(Priority==e)Priority=null;
                units.RemoveAt(i);
                if(integrity==0){stage=Stage.Lost;return;}
            }
            if(left==0&&units.Count==0)
            {
                if(System.Array.Exists(guns,g=>g!=null&&g.type==7))integrity=Mathf.Min(12,integrity+1);
                stage=wave==Limit?Stage.Won:Stage.Ready;
                if(Endless)modifier=weather.Next(4);
                shells.Clear();
                foreach(var g in guns)if(g!=null){g.recoil=0;g.jam=0;}
                credits+=42;boost=blackout=0;
                if(stage==Stage.Ready&&wave%3==0)Offer();
            }
        }
    }
}
