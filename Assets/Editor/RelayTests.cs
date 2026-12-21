using UnityEngine;
using UnityEditor;
using Relay;
public static class RelayTests
{
    static void Check(bool good,string label){if(!good)throw new System.Exception(label);}
    [MenuItem("Realm/Run relay tests")]
    public static void Run()
    {
        for(int s=0;s<3;s++)
        {
            var b=new Operation(s);
            Check(b.Build(0,0)&&!b.Build(0,1)&&b.Upgrade(0)&&!b.Upgrade(0),"Economy");
            b.Sell(0);b.Sell(0);
            Check(b.credits==157,"Sell");
            for(int j=0;j<60000&&b.Active;j++){b.Launch();b.Tick(1f/60);}
            Check(b.stage==Stage.Lost,"Empty");
            b=new Operation(s);
            b.Launch();b.Tick(.05f);
            float pos=b.units[0].distance;
            Check(b.Power(true)&&!b.Power(false),"Energy budget");
            b.Tick(.1f);Check(b.units[0].distance==pos,"EMP");
            b=new Operation(s);
            int[] order={8,9,2,6,0,4,3,7,1,5};
            int[] types={2,0,1,1,0,0,2,2,0,0};
            for(int j=0;j<60000&&b.Active;j++)
            {
                if(b.stage==Stage.Ready)
                {
                    for(int i=0;i<10;i++)b.Build(order[i],types[i]);
                    foreach(int i in order)b.Upgrade(i);
                    b.Launch();
                }
                if(b.units.Count>5||b.left==0)b.Power(false);
                b.Tick(1f/60);
            }
            Debug.Log($"RELAY {s} {b.stage} wave={b.wave} integrity={b.integrity}");
            Check(b.stage==Stage.Won,"Sector "+s);
        }
    }
    public static void Batch()
    {
        try{Run();Realm.ProjectTests.Run();EditorApplication.Exit(0);}
        catch(System.Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
