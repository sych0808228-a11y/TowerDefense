using UnityEngine;
using System.Collections.Generic;
namespace Relay
{
    public sealed partial class Operation
    {
        [System.Serializable]
        sealed class Snapshot
        {
            public int sector,mission,map,wave,credits,integrity,kills,bossKills,perks,shield,seed,grid,modifier;
            public float energy;
            public int[] options;
            public Front loadout;
            public List<Battery> built=new(),sold;
        }
        // Сохраняем между волнами. Список built содержит только занятые площадки.
        // Индекс site нужен для возврата каждой башни на своё место.
        public string SaveReady()
        {
            if(stage!=Stage.Ready)return null;
            var data=new Snapshot{sector=sector,mission=mission,map=map,wave=wave,credits=credits,
                integrity=integrity,kills=kills,bossKills=bossKills,perks=perks,shield=shield,
                seed=seed,grid=grid,modifier=modifier,energy=energy,options=options,loadout=profile,sold=retired};
            foreach(var gun in guns)if(gun!=null)data.built.Add(gun);
            return JsonUtility.ToJson(data);
        }
        // Дороги воспроизводятся по номеру миссии. Модели создаст Command.LoadPosition.
        public static Operation Restore(string json)
        {
            if(string.IsNullOrEmpty(json))return null;
            Snapshot d;
            try{d=JsonUtility.FromJson<Snapshot>(json);}catch(System.ArgumentException){return null;}
            if(d==null||d.integrity<1||d.sector<0||d.sector>2||d.map< -1||d.map>5||
                d.mission< -1||d.mission>Front.Count||d.built==null||d.sold==null)return null;
            var o=new Operation(d.sector,d.mission,d.mission<0?null:d.loadout,d.map){
                wave=d.wave,credits=d.credits,integrity=d.integrity,kills=d.kills,bossKills=d.bossKills,
                perks=d.perks,shield=d.shield,seed=d.seed,grid=d.grid,modifier=d.modifier,energy=d.energy,
                options=d.options?.Length==3?d.options:null};
            foreach(var gun in d.built)
            {
                if(gun.site<0||gun.site>=10||gun.type<0||gun.type>=8)return null;
                o.guns[gun.site]=gun;
            }
            o.retired.AddRange(d.sold);
            return o;
        }
    }
}
