using UnityEngine;
using System.Collections.Generic;
namespace Relay
{
    public sealed partial class Command
    {
        sealed class Fragment
        {
            public Transform body;
            public Vector3 velocity;
            public float remaining;
        }
        readonly List<Fragment> debris=new List<Fragment>();
        readonly List<Transform> shells=new List<Transform>();
        void Scatter(Vector3 p,int color,int count)
        {
            for(int j=0;j<count;j++)
            {
                float r=Random.Range(.055f,.14f);
                var t=Part(p+Vector3.up*.39f,r,r,r*1.9f,j%3==0?Dark:color,null,false,j%3!=0);
                var v=Random.insideUnitSphere*4;
                v.y=Mathf.Abs(v.y)+1.2f;
                debris.Add(new Fragment{body=t,velocity=v,remaining=Random.Range(.35f,.86f)});
            }
        }
        void StepDebris(float dt)
        {
            for(int i=debris.Count-1;i>=0;i--)
            {
                var f=debris[i];
                f.velocity.y-=17*dt;
                var p=f.body.position+f.velocity*dt;
                if(p.y<.12f)
                {
                    p.y=.12f;f.velocity=Vector3.Scale(f.velocity,new Vector3(.65f,-.41f,.65f));
                }
                f.body.position=p;
                f.body.Rotate(350*dt,600*dt,0);
                if((f.remaining-=dt)<=0){Destroy(f.body.gameObject);debris.RemoveAt(i);}
            }
        }
        void SyncShells()
        {
            while(shells.Count>op.shells.Count)
            {
                Destroy(shells[0].gameObject);shells.RemoveAt(0);
            }
            while(shells.Count<op.shells.Count)
            {
                var t=Group(Vector3.zero);
                Hull(Vector3.zero,.27f,.27f,.42f,Dark,t);
                Part(Vector3.zero,.21f,.31f,.23f,Cyan,t,false,true);
                shells.Add(t);
            }
            for(int i=0;i<shells.Count;i++)shells[i].position=op.shells[i].position;
        }
        Mesh bevel;
        static Mesh ArmorMesh()
        {
            var points=new List<Vector3>();
            var indices=new List<int>();
            float[] height={-.5f,-.41f,.25f,.5f};
            float[] radius={.88f,1,1,.77f};
            Vector2[] rim={new(-.32f,-.5f),new(.32f,-.5f),new(.5f,-.31f),new(.5f,.31f),new(.32f,.5f),new(-.32f,.5f),new(-.5f,.31f),new(-.5f,-.31f)};
            Vector3 V(int i,int h)=>new Vector3(rim[i%8].x*radius[h],height[h],rim[i%8].y*radius[h]);
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                int i=points.Count;points.Add(a);points.Add(b);points.Add(c);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            }
            for(int i=0;i<8;i++)
            {
                for(int h=0;h<3;h++)
                {
                    Face(V(i,h),V(i,h+1),V(i+1,h));
                    Face(V(i+1,h),V(i,h+1),V(i+1,h+1));
                }
                Face(Vector3.up*.5f,V(i+1,3),V(i,3));
                Face(Vector3.down*.5f,V(i,0),V(i+1,0));
            }
            var m=new Mesh();m.SetVertices(points);m.SetTriangles(indices,0);m.RecalculateNormals();
            return m;
        }
        Transform Hull(Vector3 p,float x,float y,float z,int color,Transform root=null)
        {
            var t=Part(p,x,y,z,color,root);
            if(!bevel)bevel=ArmorMesh();
            t.GetComponent<MeshFilter>().sharedMesh=bevel;
            return t;
        }
        void Pipe(Vector3 a,Vector3 b,float diameter,int color,Transform parent=null)
        {
            Vector3 d=b-a;
            var t=Part((a+b)*.5f,diameter,d.magnitude,diameter,color,parent,true);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,d);
        }
        void Surroundings(System.Random rng)
        {
            var sun=Group(Vector3.zero).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(op.sector==1?21:op.sector==2?43:32,op.sector==2?-115:124,0);
            sun.shadows=LightShadows.Soft;sun.shadowStrength=.91f;
            sun.shadowBias=.035f;sun.shadowNormalBias=.21f;
            sun.shadowCustomResolution=4096;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=80;
            QualitySettings.antiAliasing=4;
            if(op.map>=0&&op.map!=1)return;
            int[] rock={0x635948,0x714734,0x768895};
            float R()=>(float)rng.NextDouble();
            for(int k=0;k<8;k++)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var mesh=Instantiate(obj.GetComponent<MeshFilter>().sharedMesh);
                Destroy(obj);
                var vertices=mesh.vertices;
                var seed=R()*50;
                for(int j=0;j<vertices.Length;j++)
                {
                    var v=vertices[j];
                    float detail=Mathf.PerlinNoise(seed+v.x*3+v.y,v.z*3+v.y*2);
                    v*=.72f+detail*.67f;
                    v.y=Mathf.Min(v.y,.34f+v.x*.23f);
                    v.x+=v.y*.33f;
                    vertices[j]=v;
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
                var mat=Paint(rock[op.sector]-k*0x050505);
                mat.SetFloat("_Surface",2);
                for(int i=0;i<46;i++)
                {
                    int sign=i%2==0?1:-1;
                    float size=.35f+R()*3.8f;
                    var p=i<30?new Vector3(R()*40-20,-.34f,sign*(7.2f+R()*5+size*.28f)):
                        new Vector3(sign*(14.8f+R()*3+size*.24f),-.23f,R()*20-10);
                    var t=Group(p);
                    t.localScale=new Vector3(size,size*(.58f+.4f*R()),size*.86f);
                    t.rotation=Quaternion.Euler(0,R()*360,0);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                }
            }
            foreach(int side in new[]{-1,1})
            {
                for(int j=0;j<(op.sector==2?0:3);j++)
                {
                    Vector3 a=new Vector3(-15,.4f,side*(6.85f+j*.29f));
                    Pipe(a,a+Vector3.right*30,.24f,j==0?0x9a6340:Steel);
                    for(int i=0;i<15;i++)Pipe(a+Vector3.right*(2*i),a+Vector3.right*(2*i+.14f),.31f,Dark);
                }
                for(int i=-2;i<=2;i++)
                {
                    if(op.sector==2&&i%2!=0)continue;
                    var p=new Vector3(i*6,0,side*7.2f);
                    Hull(p+Vector3.up*.37f,1.55f,.81f,1.32f,Steel);
                    Part(p+Vector3.up*.84f,.84f,.075f,.28f,Amber,null,false,true);
                    for(int j=-1;j<=1;j+=2)Part(p+new Vector3(j*.59f,.86f,0),.15f,.14f,.89f,Dark);
                }
                for(int j=0;j<5;j++)
                {
                    var p=new Vector3(side*14.75f,.36f,j*2.35f-4.6f);
                    Hull(p,1.18f,.82f,2.25f,Steel);
                    for(int l=-5;l<=5;l++)Part(p+new Vector3(0,.41f,l*.15f),.76f,.06f,.078f,Dark);
                }
            }
        }
        void Tank(Transform t,int kind)
        {
            int paint=kind==3?0xaca288:kind==2?0x766c56:0x885742;
            Hull(Vector3.up*.46f,.94f,.49f,1.62f,paint,t);
            if(kind==3)
            {
                for(int side=-1;side<=1;side+=2)
                for(int j=0;j<4;j++)
                {
                    var p=new Vector3(side*.66f,.66f,-.58f+.38f*j);
                    Hull(p,.33f,.54f,.35f,0x514b44,t);
                    Part(p+Vector3.up*.28f,.22f,.04f,.16f,Amber,t,false,true);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                Hull(new Vector3(side*.48f,.33f,0),.29f,.51f,1.59f,0x212324,t);
                if(t==exhibit)
                    for(int k=-3;k<=3;k++)
                    {
                        Vector3 axle=new Vector3(side*.61f,.28f,k*.195f);
                        Pipe(axle,axle+Vector3.right*side*.043f,.18f,Steel,t);
                        Pipe(axle,axle+Vector3.right*side*.054f,.09f,Dark,t);
                    }
                for(int j=-4;j<=4;j++)Part(new Vector3(side*.49f,.59f,j*.16f),.27f,.048f,.098f,Steel,t);
                Hull(new Vector3(side*.39f,.66f,-.14f),.24f,.21f,1.11f,paint,t);
                Part(new Vector3(side*.29f,.6f,.78f),.12f,.09f,.065f,0xffcb82,t,false,true);
                Part(new Vector3(side*.35f,.61f,-.74f),.17f,.09f,.07f,Red,t,false,true);
            }
            Hull(Vector3.up*.85f,.86f,.36f,.96f,paint,t);
            Part(Vector3.up*1.04f,.46f,.07f,.46f,Dark,t,true);
            Part(Vector3.up*1.09f,.36f,.06f,.36f,Steel,t,true);
            for(int i=0;i<4;i++)Part(new Vector3(0,.72f,-.49f-.07f*i),.51f,.065f,.035f,Dark,t);
            for(int i=0;i<(kind==3?2:1);i++)
            {
                var a=new Vector3(kind==3?i*.36f-.18f:0,.88f,.31f);
                Pipe(a,a+Vector3.forward*.47f,.21f,Dark,t);
                Pipe(a,a+Vector3.forward*1.08f,.116f,Steel,t);
                Pipe(a+Vector3.forward*.92f,a+Vector3.forward*1.16f,.165f,Dark,t);
            }
            Part(new Vector3(.26f,1.05f,.19f),.2f,.09f,.12f,Red,t,false,true);
            Pipe(new Vector3(-.32f,.95f,-.26f),new Vector3(-.35f,1.6f,-.33f),.023f,Dark,t);
        }
    }
}
