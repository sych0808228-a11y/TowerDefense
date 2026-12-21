using UnityEngine;
using System.Collections.Generic;
namespace Relay
{
    public sealed partial class Command
    {
        Camera cam;
        Transform scene;
        Shader shader;
        readonly Dictionary<int,Material> mats=new Dictionary<int,Material>();
        readonly Dictionary<Contact,Transform> bots=new Dictionary<Contact,Transform>();
        readonly Transform[] heads=new Transform[10];
        const int Steel=0x465964,Dark=0x14202b,Alloy=0x94a9ae,Amber=0xffac42,Cyan=0x47e8db,Red=0xff533a;
        static readonly int[] colors={Amber,Cyan,0xc0adff,0xff7048,0xffca74,0x88ceff,0xf785cd,0x80e49d};
        static Color C(int rgb,float alpha=1)=>new Color((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f,alpha);
        Material Paint(int rgb,bool glow=false)
        {
            int id=glow?rgb+0x1000000:rgb;
            if(!mats.TryGetValue(id,out var m))
            {
                m=new Material(shader){color=C(rgb)};
                m.SetFloat("_Glow",glow?1:0);
                mats[id]=m;
            }
            return m;
        }
        Transform Group(Vector3 pos)
        {
            var t=new GameObject("Assembly").transform;
            t.SetParent(scene,false);t.localPosition=pos;return t;
        }
        Transform Part(Vector3 p,float x,float y,float z,int color,Transform root=null,bool round=false,bool lit=false)
        {
            var obj=GameObject.CreatePrimitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube);
            Destroy(obj.GetComponent<Collider>());
            var t=obj.transform;
            t.SetParent(root==null?scene:root,false);
            t.localPosition=p;t.localScale=new Vector3(x,round?y*.5f:y,z);
            obj.GetComponent<Renderer>().sharedMaterial=Paint(color,lit);
            return t;
        }
        Transform Beam(Vector3 a,Vector3 b,float w,float h,int color,bool lit=false)
        {
            var t=Part((a+b)*.5f,w,h,(b-a).magnitude+.015f,color,null,false,lit);
            t.rotation=Quaternion.LookRotation(b-a);return t;
        }
        void Road(Vector3[] path,float width,float height,int color)
        {
            var mesh=new Mesh();
            var vertices=new Vector3[path.Length*2];
            var uv=new Vector2[vertices.Length];
            float length=0;
            var indices=new int[(path.Length-1)*6];
            for(int j=0;j<path.Length;j++)
            {
                var tangent=(path[Mathf.Min(j+1,path.Length-1)]-path[Mathf.Max(0,j-1)]).normalized;
                var side=Vector3.Cross(Vector3.up,tangent)*width;
                int v=j*2;
                if(j>0)length+=Vector3.Distance(path[j],path[j-1]);
                uv[v]=new Vector2(-1,length);uv[v+1]=new Vector2(1,length);
                vertices[v]=path[j]+side+Vector3.up*height;
                vertices[v+1]=path[j]-side+Vector3.up*height;
                if(j==0)continue;
                int k=(j-1)*6;
                indices[k]=v-2;indices[k+1]=v-1;indices[k+2]=v;
                indices[k+3]=v;indices[k+4]=v-1;indices[k+5]=v+1;
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();
            var obj=Group(Vector3.zero).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=Paint(color);
            Paint(color).SetFloat("_Surface",3);
            meshes.Add(mesh);
        }
        readonly List<Mesh> meshes=new List<Mesh>();
        // В сцене нет заранее расставленных объектов. Обе дороги строятся по точкам
        // из Operation.roads, по которым потом движется техника.
        void Terrain()
        {
            Shader.SetGlobalFloat("_RelayNight",op.map==3||op.Rule==2?1:0);
            if(scene)Destroy(scene.gameObject);
            foreach(var mesh in meshes)Destroy(mesh);
            meshes.Clear();
            bots.Clear();
            scene=new GameObject("Perimeter").transform;
            var rand=new System.Random(op.sector+45);
            int[] rock={0x866042,0x644539,0x566879};
            int baseColor=op.map>=0?Floors[op.map]:rock[op.sector];
            Part(Vector3.down*.4f,90,.7f,75,baseColor);
            Part(Vector3.zero,op.map>=0?70:32,.035f,op.map>=0?50:16,baseColor-0x050505);
            Paint(baseColor-0x050505).SetFloat("_Surface",1);
            Surroundings(rand);
            InitWeather();District();
            for(int lane=0;lane<2;lane++)
            {
                var path=op.roads[lane];
                Road(path,1.04f,.046f,0x4c382a);
                Road(path,.99f,.058f,0x98633e);
                Road(path,.92f,.069f,op.map>=0?Asphalt[op.map]:op.sector==2?0xa9aea9:0xc29969);
                for(int j=1;j<path.Length;j++)
                {
                    Vector3 side=Vector3.Cross(Vector3.up,(path[j]-path[j-1]).normalized);
                    for(int k=-1;k<=1;k+=2)
                    {
                        float r=.05f+.16f*(float)rand.NextDouble();
                        var pebble=Hull(path[j]+side*k*(.94f+r*.22f),r*1.5f,r,r,0x795742);
                        pebble.Rotate(0,rand.Next(180),0);
                    }
                }
                var gate=path[0];
                Part(gate-Vector3.right*.45f,1.5f,3.8f,3,Dark);
                for(int j=-1;j<=1;j+=2)
                {
                    Part(gate+Vector3.forward*j*1.17f+Vector3.up,1.5f,2, .48f,Steel);
                    Part(gate+Vector3.forward*j*.92f+Vector3.up,.5f,2,.1f,Red,null,false,true);
                }
                Part(gate+Vector3.up*2,1.5f,.32f,2.9f,Steel);
                for(int j=-4;j<=4;j++)Part(gate+new Vector3(0,2.2f,j*.27f),1.1f,.12f,.14f,Dark);
                for(int j=-1;j<=1;j+=2)
                {
                    Part(gate+new Vector3(.69f,2.22f,j*.9f),.14f,.13f,.64f,Red,null,false,true);
                    Part(gate+new Vector3(-1.3f,.6f,j*1.25f),1,1.2f,.6f,Steel);
                }
            }
            Vector3 core=Vector3.right*12;
            Part(core,4,.28f,4,Dark,null,true);
            for(int j=0;j<8;j++)
            {
                float a=j*Mathf.PI/4;
                var column=core+new Vector3(Mathf.Cos(a)*1.46f,1.28f,Mathf.Sin(a)*1.46f);
                Part(column,.33f,2.55f,.34f,Dark);
                Part(column+Vector3.up*1.28f,.34f,.1f,.34f,Amber,null,false,true);
            }
            for(int j=0;j<7;j++)
                Part(core+Vector3.up*(.2f+j*.42f),j%2==0?2.9f:2.4f,.42f,j%2==0?2.9f:2.4f,j%2==0?Steel:Cyan,null,true,j%2==1);
            Part(core+Vector3.up*2.97f,2,.1f,2,Dark,null,true);
            for(int i=0;i<16;i++)
            {
                var blade=Part(core+Vector3.up*3.06f,1.95f,.055f,.054f,Steel);
                blade.rotation=Quaternion.Euler(0,11.25f*i,0);
            }
            Part(core+Vector3.up*3.13f,.91f,.1f,.91f,Cyan,null,true,true);
            Part(core+Vector3.up*3.19f,.65f,.1f,.65f,0xcfffff,null,true,true);
            for(int i=0;i<10;i++)
            {
                var p=op.ports[i];
                Part(p,2,.28f,2,Dark,null,true);
                Part(p+Vector3.up*.18f,1.8f,.14f,1.8f,Alloy,null,true);
                Part(p+Vector3.up*.25f,1.6f,.1f,1.6f,Steel,null,true);
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI/4;
                    Part(p+new Vector3(Mathf.Cos(a)*.74f,.312f,Mathf.Sin(a)*.74f),.095f,.04f,.095f,j%2==0?Amber:Dark,null,true,true);
                }
                heads[i]=null;
            }
            debris.Clear();
            shells.Clear();
            // Обратный вызов связывает логику с картинкой. При тестах без сцены
            // Shot может быть пустым, и урон всё равно будет рассчитан.
            op.Shot=(a,b,k)=>{
                Flash(a,k==4?2.3f:1.28f);
                if(k==4||k==1)Impact(b);
                if(k==4)Scatter(b,Amber,18);
                else if(k==3)PuffAt(b,Vector3.up*1.6f,1.3f,.54f,0xff6515);
                else if(k==1)Scatter(b,Cyan,16);
                else Destroy(Beam(a,b,k==2?.048f:.023f,.025f,colors[k],true).gameObject,.065f);
                if(!Muted)effects.PlayOneShot(cannon,.37f);
            };
            op.Burst=(p,hit)=>{Impact(p);if(hit)Tone(3);Scatter(p,Amber,9);Detonate(p,hit);};
        }
        // При улучшении пересоздаём только модель. Статистика остаётся в Battery.
        void Mount(int i)
        {
            if(heads[i])Destroy(heads[i].gameObject);
            Battery gun=op.guns[i];
            if(gun==null)return;
            var t=heads[i]=Group(op.ports[i]);
            int c=colors[gun.type];
            Part(Vector3.up*.59f,1.37f,.59f,1.37f,Dark,t,true);
            for(int j=0;j<gun.tier;j++)Part(Vector3.up*(.43f+j*.15f),1.4f,.065f,1.4f,c,t,true,true);
            Hull(Vector3.up*1.1f,1.32f,.73f,1.38f,0x939789,t);
            Part(new Vector3(0,1.47f,-.27f),.68f,.12f,.56f,Dark,t);
            for(int j=-2;j<=2;j++)Part(new Vector3(j*.125f,1.54f,-.27f),.065f,.05f,.43f,Steel,t);
            Part(new Vector3(0,1.16f,-.65f),.74f,.11f,.07f,c,t,false,true);
            for(int j=1;j<gun.tier;j++)
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Hull(new Vector3(sign*.76f,1.1f,-.5f+.55f*(j-1)),.42f,.84f,.47f,Dark,t);
                    Part(new Vector3(sign*.76f,1.53f,-.5f+.55f*(j-1)),.24f,.08f,.24f,c,t,true,true);
                }
            }
            if(gun.spec!=0)
            {
                if(gun.spec==1)
                {
                    for(int j=-1;j<=1;j+=2)
                    {
                        var v=new Vector3(j*.87f,1.5f,-.5f);
                        Pipe(v,v+Vector3.forward*.78f,.48f,Steel,t);
                        Pipe(v,v-Vector3.forward*.08f,.36f,c,t);
                    }
                }
                else
                {
                    Hull(new Vector3(0,1.84f,-.45f),1.35f,.34f,.45f,Dark,t);
                    Part(new Vector3(0,1.9f,-.22f),1.12f,.09f,.07f,Cyan,t,false,true);
                }
            }
            if(gun.type==0&&gun.spec>0)
            {
                var origin=Vector3.up*1.35f+Vector3.forward*.4f;
                Pipe(origin,origin+Vector3.forward*.44f,.83f,Steel,t);
                if(gun.spec==1)
                {
                    for(int j=0;j<6;j++)
                    {
                        var p=origin+Quaternion.AngleAxis(j*60,Vector3.forward)*Vector3.up*.27f;
                        Pipe(p,p+Vector3.forward*1.47f,.15f,Alloy,t);
                    }
                    Pipe(origin+Vector3.forward*1.13f,origin+Vector3.forward*1.28f,.8f,Dark,t);
                }
                else
                {
                    Pipe(origin,origin+Vector3.forward*2.15f,.34f,Alloy,t);
                    Hull(origin+Vector3.forward*2,.53f,.52f,.61f,Dark,t);
                    Part(origin+Vector3.forward*2.32f,.33f,.21f,.04f,Amber,t,false,true);
                }
            }
            else if(gun.type==7)
            {
                Part(Vector3.up*1.62f,.34f,.13f,1.16f,c,t,false,true);
                Part(Vector3.up*1.62f,1.16f,.13f,.34f,c,t,false,true);
            }
            else if(gun.type==4||gun.type==5)
            {
                for(int j=-1;j<=1;j++)
                {
                    Vector3 a=new Vector3(j*.42f,1.47f,-.58f);
                    Vector3 b=a+new Vector3(0,gun.type==5?1:.52f,1.29f);
                    Pipe(a,b,.36f,Dark,t);
                    Pipe(b,b+new Vector3(0,.05f,.06f),.27f,c,t);
                }
            }
            else if(gun.type==6||gun.type==3)
            {
                Part(Vector3.up*1.59f,.86f,.45f,.86f,Dark,t,true);
                Pipe(Vector3.up*1.6f,new Vector3(0,1.6f,1.54f),.43f,Steel,t);
                Pipe(new Vector3(0,1.6f,1.32f),new Vector3(0,1.6f,1.64f),.46f,c,t);
                if(gun.type==6)Part(Vector3.up*1.88f,.64f,.1f,.64f,c,t,true,true);
            }
            else if(gun.type==1)
            {
                Part(Vector3.up*1.6f,.74f,.85f,.74f,Cyan,t,true,true);
                Part(Vector3.up*2.02f,.95f,.16f,.95f,Dark,t,true);
            }
            else for(int side=-1;side<=1;side+=2)
            {
                Hull(new Vector3(side*.54f,1.24f,-.05f),.42f,.66f,1.48f,0x606d68,t);
                Part(new Vector3(side*.55f,1.59f,-.14f),.2f,.04f,.46f,c,t,false,true);
                Vector3 a=new Vector3(side*.26f,1.27f,.48f);
                float length=gun.type==2?1.66f:1.04f;
                Pipe(a,a+Vector3.forward*length,.17f,Alloy,t);
                Pipe(a,a+Vector3.forward*.49f,.31f,Dark,t);
                Pipe(a+Vector3.forward*(length-.24f),a+Vector3.forward*length,.235f,Dark,t);
                for(int j=0;j<gun.tier;j++)Pipe(a+Vector3.forward*(.13f*j),a+Vector3.forward*(.13f*j+.06f),.33f,c,t);
            }
        }
        void Sync()
        {
            foreach(var pair in bots)
            {
                if(op.units.Contains(pair.Key))continue;
                var wreck=pair.Value;
                if(pair.Key.hp<=0&&!pair.Key.airborne)
                {
                    for(int j=0;j<2&&wreck.childCount>1;j++)
                    {
                        var chunk=wreck.GetChild(wreck.childCount-1);
                        chunk.SetParent(scene,true);
                        debris.Add(new Fragment{body=chunk,velocity=new Vector3(Random.Range(-3f,3f),4,Random.Range(-2f,2f)),remaining=1.5f});
                    }
                    PuffAt(wreck.position+Vector3.up*.6f,Vector3.up*1.2f,1.45f,2,0x35312d);
                    wreck.localScale*=.77f;
                    wreck.Rotate(0,22,12);
                    wreck.position-=Vector3.up*.19f;
                    foreach(var part in wreck.GetComponentsInChildren<Renderer>())part.sharedMaterial=Paint(0x302a26);
                    Destroy(wreck.gameObject,1.7f);
                }
                else Destroy(wreck.gameObject);
            }
            foreach(var key in new List<Contact>(bots.Keys))if(!op.units.Contains(key))bots.Remove(key);
            foreach(var e in op.units)
            {
                if(!bots.TryGetValue(e,out var t))
                {
                    bots[e]=t=Group(e.pos);
                    t.localScale=Vector3.one*(e.kind==3?1.62f:e.kind==1?.68f:e.kind==2?1.15f:.87f);
                    if(e.airborne)
                    {
                        Hull(Vector3.zero,1.3f,.6f,2.1f,0x842f22,t);
                        Hull(Vector3.up*.29f,.95f,.48f,1.09f,Dark,t);
                        for(int j=0;j<4;j++)
                        {
                            var v=new Vector3(j%2==0?1:-1,0,j<2?.83f:-.83f);
                            Pipe(Vector3.zero,v,.24f,Steel,t);
                            Part(v,1.05f,.24f,1.05f,Dark,t,true);
                            Part(v+Vector3.up*.14f,.72f,.06f,.72f,Amber,t,true,true);
                        }
                    }
                    else Tank(t,e.kind);
                    if(e.kind==3)
                    {
                        int id=op.BossType;
                        if(id==1)for(int j=-1;j<=1;j+=2)
                        {
                            Hull(new Vector3(j*.74f,1.11f,0),.61f,.48f,1.77f,Steel,t);
                            for(int k=-1;k<=1;k++)Part(new Vector3(j*.74f,1.38f,k*.47f),.39f,.08f,.38f,Cyan,t,true,true);
                        }
                        if(id==2)
                        {
                            Pipe(Vector3.up,Vector3.up*1.8f,.14f,Alloy,t);
                            for(int j=0;j<3;j++)Part(Vector3.up*(1.34f+j*.19f),1-j*.2f,.07f,1-j*.2f,0xd78aff,t,true,true);
                        }
                        if(id==3)for(int j=-1;j<=1;j+=2)
                            Pipe(new Vector3(j*.49f,1.21f,-.4f),new Vector3(j*.49f,1.21f,1.86f),.29f,Red,t);
                    }
                    if(e.medic)
                    {
                        Part(Vector3.up*1.14f,.22f,.13f,.87f,Cyan,t,false,true);
                        Part(Vector3.up*1.14f,.87f,.13f,.22f,Cyan,t,false,true);
                    }
                    if(e.kind==1)t.localScale=Vector3.one*.36f;
                }
                if(e.kind==3)
                {
                    int plates=Mathf.Clamp(Mathf.CeilToInt(8*e.hp/e.max),1,8);
                    for(int j=plates;j<8;j++)
                    {
                        var plate=t.GetChild(1+j*2);
                        if(!plate.gameObject.activeSelf)continue;
                        Scatter(plate.position,Amber,4);
                        plate.gameObject.SetActive(false);
                        t.GetChild(2+j*2).gameObject.SetActive(false);
                    }
                }
                Vector3 dir=e.pos-t.position;dir.y=0;
                if(dir.sqrMagnitude>.000001f)t.forward=dir;
                t.position=e.pos+(e.airborne?Vector3.up*(1.38f+.1f*Mathf.Sin(6*Time.time+e.distance)):Vector3.zero);
                t.GetChild(0).GetComponent<Renderer>().sharedMaterial=Paint(e.flash>0?0xffffff:e.slow>0?Cyan:e.enraged?Red:e.kind==3?0xaca288:e.kind==2?0x766c56:0x885742);
            }
            for(int i=0;i<10;i++)if(heads[i])
            {
                var g=op.guns[i];
                heads[i].forward=g.aim;
                heads[i].position=op.ports[i]-g.aim*(.18f*g.recoil*g.recoil);
            }
            SyncShells();
        }
    }
}
