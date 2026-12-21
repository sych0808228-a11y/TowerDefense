using System.Collections.Generic;
using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        struct Puff
        {
            public Vector3 pos,velocity;
            public float age,life,radius;
            public int color;
        }
        readonly List<Puff> clouds=new List<Puff>();
        readonly List<Vector3> corners=new List<Vector3>();
        readonly List<Color32> tones=new List<Color32>();
        readonly List<Vector2> coords=new List<Vector2>();
        readonly List<int> tris=new List<int>();
        readonly List<Transform> rotors=new List<Transform>();
        Mesh particles;
        Material haze;
        float airTime,shake,lastBang;
        AudioSource effects;
        AudioClip engine,detonation,cannon;
        void InitWeather()
        {
            clouds.Clear();rotors.Clear();shake=airTime=0;
            if(!haze)haze=new Material(Resources.Load<Shader>("Plume"));
            particles=new Mesh();particles.MarkDynamic();meshes.Add(particles);
            var obj=Group(Vector3.zero).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=particles;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=haze;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            if(!effects)
            {
                effects=gameObject.AddComponent<AudioSource>();
                engine=Sound(0,2);detonation=Sound(1,.82f);cannon=Sound(2,.19f);
                effects.loop=true;effects.clip=engine;effects.volume=0;effects.Play();
            }
        }
        static AudioClip Sound(int kind,float seconds)
        {
            var data=new float[(int)(22050*seconds)];
            var random=new System.Random(35);
            float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/22050f;
                float white=(float)random.NextDouble()*2-1;
                low+=.11f*(white-low);
                float tone=kind==0?Mathf.Sin(t*314.159f)*(.23f+.09f*Mathf.Sin(25.133f*t))+Mathf.Sin(t*647.168f)*.1f+low*.5f:
                    kind==1?(.53f*Mathf.Sin(475*t-216*t*t)+low*1.5f)*Mathf.Exp(-6*t)+white*.33f*Mathf.Exp(-31*t):
                    (.35f*Mathf.Sin(1100*t-2200*t*t)+white*.5f)*Mathf.Exp(-25*t);
                data[i]=Mathf.Clamp(tone,-1,1)*Mathf.Min(1,t*900,(seconds-t)*200);
            }
            var clip=AudioClip.Create("Perimeter",data.Length,1,22050,false);clip.SetData(data,0);return clip;
        }
        void OnDisable(){if(radio)radio.Stop();if(effects)effects.Stop();if(soundtrack)soundtrack.Stop();if(drums)drums.Stop();}
        void PuffAt(Vector3 p,Vector3 velocity,float radius,float life,int color)
        {
            if(clouds.Count<520)clouds.Add(new Puff{pos=p,velocity=velocity,radius=radius,life=life,color=color});
        }
        void Detonate(Vector3 p,bool breach)
        {
            if(!host.Muted&&Time.unscaledTime-lastBang>.085f)
            {
                effects.PlayOneShot(detonation,.58f);lastBang=Time.unscaledTime;
            }
            if(breach&&!radio.isPlaying)Call(4);
            shake=Mathf.Max(shake,breach?.19f:.069f);
            for(int i=0;i<16;i++)
            {
                var d=Random.insideUnitSphere;
                PuffAt(p+Vector3.up*.39f+d*.42f,d*.86f+Vector3.up*(i<9?1:1.55f),
                    i<9?1.27f:1.86f,i<9?.36f:1.57f,i<4?0xffef99:i<9?0xff6717:0x28272a);
            }
            var scorch=Part(p+Vector3.up*.085f,1.15f,.015f,.81f,0x362b25,null,true);
            Destroy(scorch.gameObject,5);
        }
        void Weather(float dt)
        {
            Communication();
            if(!soundtrack.isPlaying)soundtrack.Play();
            soundtrack.mute=host.Muted;
            soundtrack.volume=musicLevel*(paused?.24f:op.stage==Stage.Running?1:.54f);
            soundtrack.pitch=Mathf.MoveTowards(soundtrack.pitch,op.stage==Stage.Running&&op.Boss(op.wave)?1.18f:1,dt*.22f);
            if(!drums.isPlaying)drums.Play();
            drums.mute=host.Muted;
            drums.pitch=soundtrack.pitch;
            float intensity=paused||menu||op.stage!=Stage.Running?0:op.Boss(op.wave)?1:Mathf.Min(.85f,.22f+op.units.Count*.08f);
            drums.volume=Mathf.MoveTowards(drums.volume,musicLevel*intensity,dt*.35f);
            if(!effects.isPlaying)effects.Play();
            effects.mute=host.Muted;
            effects.volume=paused?0:menu?.11f:Mathf.Min(.49f,.12f+op.units.Count*.032f);
            if(paused)return;
            DistrictTick(dt);
            shake=Mathf.MoveTowards(shake,0,dt*.57f);
            if(!reduceMotion&&shake>0)cam.transform.position+=Random.insideUnitSphere*shake;
            foreach(var rotor in rotors)rotor.Rotate(0,dt*62,0);
            airTime-=dt;
            if(airTime<=0)
            {
                airTime=.065f;ClimatePuffs();
                foreach(var e in op.units)
                {
                    if(e.hp<e.max*.45f)PuffAt(e.pos+Vector3.up*1.1f,new Vector3(.35f,1.65f,.2f),.88f,1.2f,0x352e2c);
                    if(!e.airborne&&op.blackout<=0&&op.sector==0)PuffAt(e.pos,new Vector3(-.25f,.42f,0),.55f,.52f,0xb39373);
                }
                if(op.map==2||op.map<0&&op.sector==1)
                    foreach(int side in new[]{-1,1})
                        PuffAt(new Vector3(side*9,2,side*6.6f),new Vector3(.54f,1.12f,0),1.9f,2.4f,0x544e49);
                if(op.map==1||op.map<0&&op.sector==2)
                    for(int i=0;i<9;i++)PuffAt(new Vector3(Random.Range(-18f,18f),Random.Range(2f,7f),Random.Range(-11f,11f)),new Vector3(1.7f,-2.1f,-.5f),.092f,2.1f,0xe3fbff);
            }
            corners.Clear();tones.Clear();coords.Clear();tris.Clear();
            for(int j=clouds.Count-1;j>=0;j--)
            {
                var puff=clouds[j];puff.age+=dt;
                if(puff.age>=puff.life||puff.pos.y<-.3f){clouds.RemoveAt(j);continue;}
                puff.pos+=dt*puff.velocity;clouds[j]=puff;
                float t=puff.age/puff.life;
                float size=puff.radius*(.32f+t);
                Vector3 x=cam.transform.right*size,y=cam.transform.up*size;
                if(puff.velocity.y< -10)y=y*5+x;
                int v=corners.Count;
                corners.Add(puff.pos-x-y);corners.Add(puff.pos+x-y);corners.Add(puff.pos+x+y);corners.Add(puff.pos-x+y);
                coords.Add(Vector2.zero);coords.Add(Vector2.right);coords.Add(Vector2.one);coords.Add(Vector2.up);
                Color32 col=C(puff.color,(1-t)*(puff.life>.8f?.59f:.92f));
                for(int k=0;k<4;k++)tones.Add(col);
                tris.Add(v);tris.Add(v+1);tris.Add(v+2);tris.Add(v);tris.Add(v+2);tris.Add(v+3);
            }
            particles.Clear();particles.SetVertices(corners);particles.SetUVs(0,coords);particles.SetColors(tones);particles.SetTriangles(tris,0);
        }
        void Landmark()
        {
            foreach(int side in new[]{-1,1})
            {
                var p=new Vector3(9*side,0,6.6f*side);
                if(op.sector==0)
                {
                    for(int i=0;i<3;i++)
                    {
                        var crate=Group(p+new Vector3(i*.93f,0,0));
                        crate.Rotate(0,i*6,0);
                        Hull(Vector3.up*.49f,.9f,.98f,1.62f,i==0?0x9c5e28:0x535f55,crate);
                        for(int k=-1;k<=1;k++)Part(new Vector3(0,1,k*.46f),.83f,.055f,.078f,Dark,crate);
                    }
                }
                else if(op.sector==1)
                {
                    for(int i=0;i<8;i++)Part(p+Vector3.up*(.15f+i*.29f),i%2==0?1.42f:1.22f,.3f,i%2==0?1.42f:1.22f,i%2==0?Dark:0xb76a34,null,true);
                    Part(p+Vector3.up*2.35f,.83f,.16f,.83f,0xff8c32,null,true,true);
                    for(int k=1;k<=3;k++)
                    {
                        var a=p+Vector3.right*(k*1.17f);
                        Pipe(a,a+Vector3.up*(1+k*.35f),.69f,Steel);
                        Part(a+Vector3.up*(1+k*.35f),.72f,.13f,.72f,Amber,null,true,true);
                    }
                }
                else
                {
                    var hub=p+Vector3.up*2.55f;
                    Pipe(p,hub,.23f,Alloy);
                    var rotor=Group(hub);rotors.Add(rotor);
                    for(int j=0;j<3;j++)
                    {
                        var blade=Hull(Vector3.zero,.27f,.1f,1.55f,0xbfcdda,rotor);
                        blade.localRotation=Quaternion.Euler(0,120*j,0);
                        blade.localPosition=blade.localRotation*Vector3.forward*.78f;
                    }
                    Part(hub,.37f,.33f,.37f,Red,null,true,true);
                }
            }
        }
    }
}
