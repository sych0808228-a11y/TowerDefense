using UnityEngine;
using UnityEditor;
using Relay;
public static class RelayTests
{
    static void Check(bool good,string label){if(!good)throw new System.Exception(label);}
    [MenuItem("Tower Defense/Run relay tests")]
    public static void Run()
    {
        for(int i=0;i<7;i++)
        {
            var call=Resources.Load<AudioClip>("Radio/"+i);
            Check(call!=null&&call.length>1,"Radio "+i);
        }
        // Одна и та же расстановка. Меняем только оружие и проверяем,
        // кого оно выбрало и когда был нанесён урон.
        for(int type=0;type<8;type++)
        {
            var profileForTest=new Front{kit=new[]{type,0,1}};
            var battle=new Operation(0,0,profileForTest){stage=Stage.Running};
            Check(battle.Build(4,type),"Build "+type);
            var position=battle.ports[4]+Vector3.right;
            var first=new Contact{hp=100,pos=position,distance=8};
            var heavy=new Contact{hp=200,pos=position,distance=5};
            var drone=new Contact{hp=50,pos=position,distance=1,airborne=true};
            battle.units.AddRange(new[]{first,heavy,drone});
            battle.Tick(1f/60);
            Check(type switch {
                0=>first.hp==91&&heavy.hp==200,
                1 or 4=>battle.shells.Count==1&&battle.shells[0].missile==(type==4)
                    &&battle.shells[0].target==first&&first.hp==100,
                2=>heavy.hp==114&&first.hp==100,
                3=>first.burn>0&&heavy.burn>0&&drone.hp==50,
                5=>drone.hp==8&&first.hp==100,
                6=>first.hp==92.5f,
                _=>battle.guns[4].shots==0&&!battle.CanAim(4,drone)
            },"Weapon behavior "+type);
        }
        Debug.Log("WEAPON TESTS PASS");
        var fire=new Operation(0){stage=Stage.Running};
        fire.Build(0,0);
        var lead=new Contact{hp=100,pos=fire.ports[0],distance=8};
        var rear=new Contact{hp=100,pos=fire.ports[0],distance=6};
        fire.units.Add(lead);fire.units.Add(rear);
        fire.Mark(rear);
        fire.Tick(1f/60);
        Check(rear.hp==91&&lead.hp==100,"Priority overrides lead");
        fire.guns[0].delay=0;
        lead.pos=fire.ports[0];rear.pos=Vector3.one*40;
        fire.Tick(1f/60);
        Check(lead.hp==91&&rear.hp==91,"Fallback outside range");
        rear.airborne=true;rear.pos=fire.ports[0];fire.guns[0].type=3;
        Check(!fire.CanAim(0,rear),"Flame ignores marked drone");
        rear.hp=0;fire.Tick(1f/60);
        Check(fire.Priority==null,"Clear destroyed mark");
        fire.Mark(lead);lead.distance=100;
        fire.Tick(1f/60);
        Check(fire.Priority==null&&fire.integrity==11,"Clear escaped mark");
        for(int id=0;id<4;id++)
        {
            var bossTest=new Operation(0,-1,null,id){wave=4,stage=Stage.Running};
            var boss=new Contact{kind=3,max=100,hp=30,pos=bossTest.ports[0]};
            bossTest.units.Add(boss);
            bossTest.Build(0,0);
            bossTest.Tick(1f/60);
            Check(id switch{0=>boss.hp>21,1=>bossTest.units.Count==3,2=>bossTest.guns[0].jam>0,
                _=>boss.enraged&&bossTest.units.Count==3},"Boss "+id);
        }
        var shielded=new Operation(0){shield=1,stage=Stage.Running};
        shielded.units.Add(new Contact{kind=3,hp=1,max=1,distance=100});
        shielded.Tick(1f/60);
        Check(shielded.shield==0&&shielded.integrity==12,"Shield");
        var reward=new Front();
        reward.Award(new Operation(0,0){stage=Stage.Won,bossKills=1,kills=110});
        reward.Award(new Operation(0,0){stage=Stage.Won,integrity=1});
        Check(reward.stars[0]==3&&reward.medals==15,"Best stars and badges");
        var save=new Operation(1,3,new Front()){wave=3};
        save.Build(4,0);save.Offer();
        var loaded=Operation.Restore(save.SaveReady());
        Check(loaded.wave==3&&loaded.guns[4].type==0&&loaded.guns[0]==null&&loaded.credits==save.credits,"Checkpoint");
        Check(loaded.options[1]==save.options[1]&&loaded.Pick(1)&&!loaded.Pick(1),"Single choice");
        for(int map=0;map<6;map++)
        {
            var field=new Operation(map%3,-1,null,map){seed=map};
            for(int i=0;i<10;i++)
            {
                foreach(var path in field.roads)foreach(var p in path)
                    Check((p-field.ports[i]).magnitude>1.1f,$"New route {map} site {i}");
                for(int j=0;j<i;j++)Check((field.ports[i]-field.ports[j]).magnitude>1.86f,$"New spacing {map} {i} {j}");
            }
            int[] sites={8,9,2,6,0,4,3,7,1,5};
            for(int t=0;t<50000&&field.Active;t++)
            {
                if(field.stage==Stage.Ready)
                {
                    if(field.options!=null)field.Pick(0);
                    foreach(int i in sites)field.Build(i,i==8?2:i==2||i==6?1:0);
                    foreach(int i in sites)field.Upgrade(i);
                    field.Launch();
                }
                field.Tick(1f/60);
            }
            Debug.Log($"OUTPOST {map} {field.stage} hp={field.integrity}");
            Check(field.stage==Stage.Won&&field.bossKills==2,"Outpost "+map);
        }
        var profile=new Front();
        Check(!profile.Learn(0)&&!profile.Win(1),"Locked");
        var sandbox=profile.UnlockedCopy();
        Check(sandbox.CanPlay(20)&&!profile.CanPlay(20)&&!sandbox.CanPlay(21),"Access isolation");
        for(int i=0;i<12;i++)Check(sandbox.Has(i)&&!profile.Has(i),"Sandbox tech");
        sandbox.kit[0]=7;
        Check(profile.kit[0]==0&&new Operation(0,-1,sandbox).Build(0,7),"Sandbox loadout");
        int lost=0;
        for(int m=0;m<Front.Count;m++)
        {
            var sim=new Operation(m/7,m,new Front()){seed=m};
            for(int i=0;i<10;i++)
            {
                foreach(var path in sim.roads)foreach(var p in path)
                    Check((p-sim.ports[i]).magnitude>1.12f,$"Route {m} site {i}");
                for(int j=0;j<i;j++)Check((sim.ports[i]-sim.ports[j]).magnitude>1.86f,$"Spacing {m} {i} {j}");
            }
            int[] priority={8,9,2,6,0,4,3,7,1,5};
            int[] plan={2,0,1,1,0,0,2,2,0,0};
            for(int step=0;step<80000&&sim.Active;step++)
            {
                if(sim.stage==Stage.Ready)
                {
                    for(int i=0;i<10;i++)sim.Build(priority[i],plan[i]);
                    foreach(int i in priority)sim.Upgrade(i,i==8||i==9?2:1);
                    sim.Launch();
                }
                foreach(var unit in sim.units)if(unit.kind==3)Check(unit.lane==sim.BossLane(sim.wave),"Boss forecast");
                if(sim.units.Exists(u=>u.enraged)&&sim.blackout<=0)sim.Power(true);
                if(sim.units.Count>5||sim.left==0)sim.Power(false);
                sim.Tick(1f/60);
            }
            Debug.Log($"FRONT {m+1} {sim.stage} hp={sim.integrity}");
            if(sim.stage!=Stage.Won||sim.wave!=sim.Limit)lost++;
            Check(profile.Win(m)&&!profile.Win(m),"First victory");
        }
        Check(lost==0,"Failed missions "+lost);
        Check(!profile.Learn(1),"Prerequisite");
        for(int j=0;j<12;j++)Check(profile.Learn(j)&&!profile.Learn(j),"Research");
        Check(profile.Points==1,"Balance");
        for(int type=3;type<8;type++)
        {
            profile.kit[0]=type;
            var sim=new Operation(0,0,profile);
            Check(profile.Available(type)&&sim.Build(0,type),"Loadout");
            sim.wave=2;sim.Launch();
            for(int frame=0;frame<900;frame++)sim.Tick(1f/60);
            if(type!=7)Check(sim.kills>0,"Kills "+type);
        }
        var copy=JsonUtility.FromJson<Front>(JsonUtility.ToJson(profile));
        Check(copy.cleared==21&&copy.Points==1&&copy.kit[0]==7,"Progress round trip");
        var survival=new Operation(1,Front.Count,new Front());
        Check(survival.Endless&&survival.Limit>100,"Endless");
        survival.wave=8;survival.Launch();
        Check(survival.wave==9&&survival.stage==Stage.Running,"Ninth wave");
        for(int s=0;s<3;s++)
        {
            var b=new Operation(s);
            for(int i=0;i<10;i++)
            {
                foreach(var path in b.roads)foreach(var p in path)
                    Check((p-b.ports[i]).magnitude>1.22f,$"Road clearance {s} {i}");
                for(int j=0;j<i;j++)Check((b.ports[i]-b.ports[j]).magnitude>1.88f,$"Port spacing {s} {i} {j}");
            }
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
            b.wave=2;b.Launch();
            bool sawDrone=false;
            for(int j=0;j<390&&b.Active;j++)
            {
                b.Tick(1f/60);
                sawDrone|=b.units.Exists(u=>u.airborne);
                Check(b.units.Count+Operation.Vehicles(b.wave,b.left)==Operation.Vehicles(3,13+s),"Vehicle count");
            }
            Check(sawDrone,"Drone squad");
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
    [MenuItem("Tower Defense/Apply Windows icon")]
    public static void SetIcon()
    {
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Rubezh.png");
        Check(icon!=null,"Missing Windows icon");
        var target=UnityEditor.Build.NamedBuildTarget.Standalone;
        int[] sizes=PlayerSettings.GetIconSizes(target,IconKind.Application);
        Check(sizes.Length>0,"Icon sizes");
        PlayerSettings.SetIcons(target,System.Array.ConvertAll(sizes,_=>icon),IconKind.Application);
        AssetDatabase.SaveAssets();
        Debug.Log("WINDOWS ICON "+string.Join(",",sizes));
    }
    public static void Batch()
    {
        try{Run();Debug.Log("RELAY PASS");EditorApplication.Exit(0);}
        catch(System.Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
