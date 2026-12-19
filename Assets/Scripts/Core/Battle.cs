using System.Collections.Generic;
using UnityEngine;

namespace Realm
{
    public enum Relic { None, Lens, Comet, Treasury, Hunt, Fury, Guardian }
    public enum Phase { Planning, Combat, Victory, Defeat }
    public sealed class Battle
    {
        public readonly Campaign Mission;
        public readonly LevelMap Map;
        public readonly Tower[] Towers;
        public readonly List<Enemy> Enemies=new List<Enemy>();
        public readonly List<Effect> Effects=new List<Effect>();
        public Phase State {get;private set;}
        public Wave Pending {get;private set;}
        public int Gold {get;private set;}=180;
        public int Lives {get;private set;}=20;
        public int Round {get;private set;}
        public int Kills {get;private set;}
        public int Perfect {get;private set;}
        public int Remaining=>State==Phase.Combat?Enemies.Count+Pending.Order.Length-spawned:0;
        public float Boost {get;private set;}
        public float Wait {get;private set;}
        public int Early=>Round==0?0:Mathf.CeilToInt(Wait);
        public string Message {get;private set;}="";
        public int Stars=>State!=Phase.Victory?0:Lives==20?3:Lives>=10?2:1;
        public System.Action<int> Sound;
        readonly int mapIndex;
        int spawned, leaks;
        float timer;
        bool usedBoost;
        public Relic First {get;private set;}
        public Relic Second {get;private set;}
        public bool GuardianSpent {get;private set;}
        public bool Choosing=>State==Phase.Planning&&(Round==2&&First==Relic.None||Round==4&&Second==Relic.None);
        public bool Choose(int index)
        {
            if(!Choosing||index<0||index>2)return false;
            if(Round==2)
            {
                First=(Relic)(index+1);
                if(First==Relic.Lens)
                    foreach(var tower in Towers)if(tower!=null)tower.ExtraRange=25;
                if(First==Relic.Treasury)Gold+=60;
            }
            else Second=(Relic)(index+4);
            Sound?.Invoke(4);
            return true;
        }
        public const int ChargeMax=10;
        public const float ImpactRadius=135;
        public int Charge {get;private set;}=ChargeMax;
        public int Chain {get;private set;}
        public int BestChain {get;private set;}
        public float ChainTime {get;private set;}
        public bool CanStrike=>State==Phase.Combat&&Charge==ChargeMax&&Enemies.Count>0;
        public bool Strike(Vector2 point)
        {
            if(!CanStrike||!Enemies.Exists(e=>e.Alive&&Vector2.Distance(e.Position,point)<=ImpactRadius))return false;
            Charge=0;
            Effects.Add(new Effect(point+new Vector2(-190,-440),point,Effect.Meteor,.32f,ImpactRadius));
            Sound?.Invoke(5);
            return true;
        }
        void Reward(Enemy enemy)
        {
            Gold+=enemy.Reward;
            Kills++;
            Chain++;
            BestChain=Mathf.Max(BestChain,Chain);
            ChainTime=2;
            Charge=Mathf.Min(ChargeMax,Charge+(Chain%4==0?2:1));
            if(Chain%4==0)Sound?.Invoke(7);
            Effects.Add(new Effect(enemy.Position,enemy.Position,Effect.Coin,.53f,enemy.Reward));
        }
        public bool Ready=>State==Phase.Combat&&!usedBoost;
        public bool Active=>State==Phase.Planning||State==Phase.Combat;

        public Battle(int map)
        {
            mapIndex=map;
            Mission=new Campaign(map);
            Map=new LevelMap(Mission);
            Towers=new Tower[Map.Sites.Length];
            Pending=new Wave(1,map);
        }
        public bool Buy(int slot,int type)
        {
            if(!Active||slot<0||slot>=Towers.Length||Towers[slot]!=null||type<0||type>=Tower.Costs.Length||Gold<Tower.Costs[type])return false;
            Towers[slot]=Tower.Create(type,Map.Sites[slot]);
            if(First==Relic.Lens)Towers[slot].ExtraRange=25;
            Gold-=Tower.Costs[type];
            Sound?.Invoke(0);
            return true;
        }
        public bool Upgrade(int slot)
        {
            var t=Towers[slot];
            if(!Active||t==null||t.Level>=3||Gold<t.Price)return false;
            Gold-=t.Price;
            t.Upgrade();
            Sound?.Invoke(0);
            return true;
        }
        public void Sell(int slot)
        {
            if(!Active||Towers[slot]==null)return;
            Gold+=Towers[slot].Refund;
            Towers[slot]=null;
            Sound?.Invoke(0);
        }
        public void Overdrive()
        {
            if(!Ready)return;
            usedBoost=true;
            Boost=Second==Relic.Fury?9:5;
            Sound?.Invoke(1);
        }
        public void Repair()
        {
            if(!Active||Lives>=20||Gold<40)return;
            Lives=Mathf.Min(20,Lives+4);
            Gold-=40;
            Sound?.Invoke(0);
        }
        public void StartWave()
        {
            if(State!=Phase.Planning||Choosing)return;
            if(First==Relic.Comet)Charge=Mathf.Min(ChargeMax,Charge+5);
            Gold+=Early;
            Round++;
            spawned=leaks=Chain=0;
            ChainTime=0;
            timer=Wait=0;
            usedBoost=false;
            State=Phase.Combat;
            Sound?.Invoke(1);
        }
        public void Fire(Tower t,Enemy target,float damage,float radius=0)
        {
            Effects.Add(new Effect(t.Position,target.Position,t.Type,radius>0?.31f:.14f,radius,target,damage));
            Sound?.Invoke(2);
        }
        public void Bolt(Vector2 a,Vector2 b)=>Effects.Add(new Effect(a,b,3,.18f));
        public void Pulse(Vector2 p,int kind,float radius)=>Effects.Add(new Effect(p,p,kind,.36f,radius));

        public void Tick(float dt)
        {
            if(!Active)return;
            if(State==Phase.Planning)
            {
                if(Round==0||Choosing)return;
                Wait=Mathf.Max(0,Wait-dt);
                if(Wait<=0)StartWave();
                return;
            }
            ChainTime=Mathf.Max(0,ChainTime-dt);
            if(ChainTime==0)Chain=0;
            Boost=Mathf.Max(0,Boost-dt);
            timer-=dt;
            if(spawned<Pending.Order.Length&&timer<=0)
            {
                Breed kind=Pending.Order[spawned++];
                float scale=(1+.19f*(Round-1))*(1+.033f*mapIndex);
                if(kind==Breed.Ogre)scale*=Round==5?.45f:.80f;
                Enemies.Add(new Enemy(kind,scale,Map.Path[0],Mission.Chapter));
                timer+=kind==Breed.Wolf?Pending.Gap*.68f:Pending.Gap;
            }
            if(Second==Relic.Hunt)
                foreach(var enemy in Enemies)
                    if(enemy.Distance>=Map.Length*.5f)enemy.Mark=Mathf.Max(enemy.Mark,.1f);
            foreach(var tower in Towers)tower?.Tick(this,dt);
            for(int i=Effects.Count-1;i>=0;i--)
                if(Effects[i].Tick(this,dt))Effects.RemoveAt(i);
            for(int i=Enemies.Count-1;i>=0;i--)
            {
                var e=Enemies[i];
                if(!e.Alive){Reward(e);Enemies.RemoveAt(i);continue;}
                e.Advance(Map,dt);
                if(e.Distance<Map.Length)continue;
                Enemies.RemoveAt(i);
                leaks++;
                Chain=0;
                ChainTime=0;
                if(Second==Relic.Guardian&&!GuardianSpent&&e.Kind!=Breed.Ogre&&Lives<=e.Breach)
                {
                    GuardianSpent=true;
                    Lives=8;
                    Sound?.Invoke(4);
                    continue;
                }
                Lives=e.Kind==Breed.Ogre&&Round==Mission.Waves?0:Mathf.Max(0,Lives-e.Breach);
                Sound?.Invoke(3);
                if(Lives==0){State=Phase.Defeat;return;}
            }
            if(Remaining>0)return;
            if(leaks==0)Perfect++;
            int reward=20+Round*3+(leaks==0?10:0);
            Gold+=reward;
            Message=(leaks==0?"Без потерь":"Волна отражена")+$"   +{reward} зол.";
            Effects.Clear();
            Boost=0;
            Sound?.Invoke(4);
            if(Round==Mission.Waves){State=Phase.Victory;return;}
            State=Phase.Planning;
            Pending=new Wave(Round+1,mapIndex);
            Wait=10;
        }
    }
}
