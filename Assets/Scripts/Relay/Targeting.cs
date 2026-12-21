using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        void Approach()
        {
            if(Event.current.type!=EventType.Repaint)return;
            int round=op.wave+1;
            for(int lane=0;lane<2;lane++)
            {
                if(round<3&&op.Lane(round,0)!=lane)continue;
                bool boss=op.BossLane(round)==lane;
                var road=op.roads[lane];
                var start=Project(road[0]+Vector3.up*.15f);
                var end=Project(road[1]+Vector3.up*.15f);
                var along=(end-start).normalized;
                var across=new Vector2(-along.y,along.x);
                for(int i=0;i<3;i++)
                {
                    var p=Vector2.Lerp(start,end,.54f+i*.21f);
                    if(p.y<100||p.y>765)continue;
                    float glow=.72f+.28f*Mathf.Cos(Time.unscaledTime*5-i*1.25f);
                    for(int pass=0;pass<2;pass++)
                        for(int k=-5;k<=5;k++)
                        {
                            var v=p+across*(k*2)-along*(Mathf.Abs(k)*2.4f);
                            Round(v,pass==0?4:2.5f,pass==0?Dark:boss?Amber:Cyan,pass==0?.85f:glow);
                        }
                }
            }
        }
        Vector2 CenterOf(Contact e)=>Project(e.pos+Vector3.up*(e.airborne?1.38f:e.kind==3?.78f:.45f));
        void Targeting()
        {
            var ev=Event.current;
            if(ev.type==EventType.MouseDown&&ev.button==0&&cursor.y>80&&cursor.y<780)
            {
                Contact hit=null;
                float best=float.MaxValue;
                foreach(var e in op.units)
                {
                    float d=(CenterOf(e)-cursor).sqrMagnitude;
                    float r=(e.kind==3?43:e.kind==1?21:30)*zoom;
                    if(d<=r*r&&d<best){best=d;hit=e;}
                }
                if(hit!=null)
                {
                    op.Mark(hit==op.Priority?null:hit);
                    selected=sale=-1;
                    ev.Use();
                }
            }
            var mark=op.Priority;
            if(mark==null||ev.type!=EventType.Repaint)return;
            var p=CenterOf(mark);
            if(p.y<87||p.y>778)return;
            float radius=(mark.kind==3?45:26)*zoom+2*Mathf.Sin(Time.unscaledTime*6);
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                {
                    float x=p.x+i*radius,y=p.y+j*radius*.72f;
                    Panel(new Rect(x-(i>0?12:2),y-2,14,4),Amber);
                    Panel(new Rect(x-2,y-(j>0?12:2),4,14),Amber);
                }
        }
        string Orders()
        {
            if(op.stage==Stage.Ready)return op.Boss(op.wave+1)?
                "Босс пойдёт с "+(op.BossLane(op.wave+1)==0?"севера":"юга")+". Золотые стрелки отмечают его путь.":
                "Нажми на + для постройки. Стрелки показывают вход противника.";
            var e=op.Priority;
            if(e==null)return "Клик по врагу задаёт приоритет огня. ПКМ снимает метку.";
            int count=0;
            for(int i=0;i<op.guns.Length;i++)if(op.CanAim(i,e))count++;
            string name=e.medic?"Ремонтник":e.airborne?"Дрон":e.kind==3?"Босс":e.kind==2?"Танк":"Машина";
            return $"{name}   •   {Mathf.CeilToInt(e.hp)} / {Mathf.CeilToInt(e.max)} ОЗ   •   Орудий в радиусе   {count}   •   ПКМ снять";
        }
    }
}
