using System;
using UnityEditor;
using UnityEngine;
namespace Realm
{
    public static class ProjectTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception(message);
        }
        public static void RunBatchTests()
        {
            try{Run();EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        [MenuItem("Realm/Run campaign tests")]
        public static void Run()
        {
            var test=new Battle(0);
            Check(!test.Strike(Vector2.zero),"No meteor before combat");
            test.StartWave();
            test.Tick(1f/60);
            var gate=test.Map.Path[0];
            Check(!test.Strike(new Vector2(1500,800))&&test.CanStrike,"Miss preserves charge");
            for(int i=0;i<3;i++)test.Enemies.Add(new Enemy(Breed.Goblin,1,gate,0));
            Check(test.Strike(gate)&&!test.Strike(gate),"No double cast");
            for(int i=0;i<22;i++)test.Tick(1f/60);
            Check(test.Kills==4&&test.Chain==4&&test.Charge==5,"Combo bonus");
            for(int i=0;i<130;i++)test.Tick(1f/60);
            Check(test.Chain==0&&test.BestChain==4,"Combo timeout");
            var boss=new Enemy(Breed.Ogre,1,Vector2.zero,0);
            boss.Hit(100);
            boss.Advance(new LevelMap(new Campaign(0)),4);
            Check(boss.Hp>boss.MaxHp-100,"Regeneration");
            var knight=new Enemy(Breed.Ogre,1,Vector2.zero,1);
            knight.Hit(20);
            Check(knight.Hp==knight.MaxHp-10,"Armor");
            var frost=new Enemy(Breed.Ogre,1,Vector2.zero,2){Slow=5};
            frost.Advance(new LevelMap(new Campaign(12)),1);
            Check(frost.Distance==49,"Immunity");
            var shadow=new Enemy(Breed.Ogre,1,Vector2.zero,3);
            shadow.Hit(500);
            shadow.Advance(new LevelMap(new Campaign(23)),1);
            Check(shadow.Distance>80,"Enrage");
            for(int m=0;m<Campaign.Count;m++)
            {
                var b=new Battle(m);
                for(int i=0;i<1800;i++)b.Tick(1f/60);
                Check(b.Round==0&&b.Gold==180,"Planning");
                for(int i=0;i<b.Map.Sites.Length;i++)
                {
                    float d=float.MaxValue;
                    foreach(var p in b.Map.Path)d=Mathf.Min(d,Vector2.Distance(p,b.Map.Sites[i]));
                    Check(d>=94&&d<=151,$"SITE {m} {i} distance {d}");
                }
                Check(b.Buy(0,0)&&!b.Buy(0,1)&&b.Upgrade(0)&&!b.Upgrade(0),"Economy");
                b.Sell(0); b.Sell(0);
                Check(b.Gold==150,"Refund");
                for(int step=0;b.Active&&step<50000;step++)
                {
                    if(b.Choosing)b.Choose(0);
                    if(b.State==Phase.Planning)b.StartWave();
                    b.Tick(1f/60);
                }
                Check(b.State==Phase.Defeat,"Empty defense");
                b=new Battle(m);
                int[] order={0,1,3,2,4,6,7,5,8,9,10,11};
                int[] types={0,1,3,2,0,1,3,0,2,1,0,3};
                int expected=0, picks=0;
                for(int step=0;b.Active&&step<60000;step++)
                {
                    if(b.State==Phase.Planning)
                    {
                        if(b.Choosing)
                        {
                            int wave=b.Round, gold=b.Gold;
                            float wait=b.Wait, range=b.Towers[0].Range;
                            b.StartWave();b.Tick(15);
                            Check(b.Choosing&&b.Round==wave&&b.Wait==wait&&!b.Choose(3),"Choice blocks countdown");
                            int option=wave==2?m%3:m/3%3;
                            Check(b.Choose(option)&&!b.Choose(0),"One relic per tier");
                            if(wave==2)
                            {
                                Check(b.Towers[0].Range==range+(option==0?25:0),"Lens");
                                Check(b.Gold==gold+(option==2?60:0),"Treasury");
                            }
                            picks++;
                        }
                        for(int i=0;i<order.Length;i++)b.Buy(order[i],types[i]);
                        for(int j=0;j<2;j++)foreach(int site in order)b.Upgrade(site);
                        expected+=b.Pending.Order.Length;
                        b.StartWave();b.StartWave();
                    }
                    if(b.Enemies.Count>=4)b.Overdrive();
                    b.Tick(1f/60);
                }
                Debug.Log($"RUN {m} {b.State} round={b.Round} hp={b.Lives} kills={b.Kills}/{expected}");

                Check(picks==2&&b.State==Phase.Victory&&b.Round==b.Mission.Waves&&b.Remaining==0,"Campaign");
            }
            Debug.Log("REALM PASS");
        }
    }
}
