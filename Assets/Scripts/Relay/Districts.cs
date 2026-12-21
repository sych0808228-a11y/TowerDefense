using UnityEngine;
using System.Collections.Generic;
namespace Relay
{
    public sealed partial class Command
    {
        static readonly int[] Floors={0x555963,0x80969e,0x996547,0x394550,0x465f67,0x766760};
        static readonly int[] Asphalt={0x888c89,0xc0caca,0xd39860,0x767474,0x839188,0xb6a389};
        readonly List<Transform> props=new();
        readonly List<Transform> cranes=new();
        readonly Vector4[] lights=new Vector4[5];
        int lampIndex;
        float storm;
        void Flash(Vector3 v,float size)
        {
            lights[lampIndex++%lights.Length]=new Vector4(v.x,v.z,size,1);
        }
        void District()
        {
            props.Clear();cranes.Clear();storm=0;
            System.Array.Clear(lights,0,lights.Length);
            if(op.map<0){Landmark();return;}
            int m=op.map;
            for(int side=-1;side<=1;side+=2)
            {
                if(m==4)
                {
                    Part(new Vector3(0,.045f,side*10),42,.05f,6,0x125167);
                    for(int j=0;j<20;j++)
                        Part(new Vector3(j*1.6f-16,.085f,side*(7.4f+j%4*.47f)),.9f,.015f,.05f,0x65b6c8);
                }
                if(m!=4)
                {
                    for(int i=-4;i<=4;i++)
                    {
                        var basePos=new Vector3(i*3.92f,0,side*(9.75f+(i%2)*.46f));
                        float h=m==0?3.6f+(i%3)*.65f:1.55f;
                        Hull(basePos+Vector3.up*h*.5f,3.8f,h,2.4f,0x354854);
                        for(int k=0;k<5;k++)
                            Part(basePos+new Vector3(k*.63f-1.3f,h-.28f,-side*1.21f),.32f,.11f,.05f,k%2==0?Amber:Steel,null,false,true);
                    }
                }
                for(int j=-3;j<=3;j++)
                {
                    var p=new Vector3(j*3.86f,0,side*(m==5||m==2?8.23f:7.64f));
                    if(m==0)
                    {
                        float h=1.3f+(j+3)%3*.69f;
                        Hull(p+Vector3.up*h*.5f,3.54f,h,2.4f,0x394653);
                        Hull(p+Vector3.up*h,3.6f,.2f,2.52f,Steel);
                        for(int k=0;k<4;k++)
                        {
                            Part(p+new Vector3(k*.72f-1.11f,h-.36f,-side*1.21f),.47f,.27f,.045f,k%3==0?Amber:Dark,null,false,true);
                            Part(p+new Vector3(k*.38f-.6f,h+.24f,.2f),.21f,.31f,1,Dark);
                        }
                    }
                    if(m==1)
                    {
                        var bunker=p-Vector3.forward*side*.48f;
                        Hull(bunker+Vector3.up*.62f,2.62f,1.35f,1.7f,Steel);
                        Hull(bunker+Vector3.up*1.28f,2.84f,.28f,1.9f,0xc3d1db);
                        Part(bunker+Vector3.up*1.48f,1.23f,.16f,.49f,Cyan,null,false,true);
                        if(j%2==0)
                        {
                            var hub=bunker+Vector3.up*1.95f;
                            Pipe(bunker,hub,.22f,Dark);
                            var radar=Group(hub);rotors.Add(radar);
                            Hull(Vector3.zero,1.9f,.66f,.22f,Alloy,radar);
                            Part(Vector3.forward*.14f,1.79f,.12f,.09f,Cyan,radar,false,true);
                        }
                    }
                    if(m==2)
                    {
                        for(int k=0;k<6;k++)Part(p+Vector3.up*(.2f+.4f*k),2.6f,.41f,2.6f,k==4?0xb4502a:0xb8a994,null,true);
                        Part(p+Vector3.up*2.4f,2.7f,.14f,2.7f,Dark,null,true);
                        Pipe(p+Vector3.up*2.52f,p+Vector3.up*2.52f+Vector3.right*3.86f,.23f,0xc67528);
                        Part(p+new Vector3(0,2.65f,.7f),.32f,.2f,.32f,Red,null,true,true);
                    }
                    if(m==3)
                    {
                        Part(p+Vector3.up*.7f,3.9f,1.5f,2.3f,Steel);
                        Part(p+Vector3.up*1.48f,2,.1f,2,Dark,null,true);
                        var fan=Group(p+Vector3.up*1.56f);rotors.Add(fan);
                        for(int k=0;k<4;k++)Part(Vector3.zero,1.84f,.08f,.22f,Alloy,fan).localRotation=Quaternion.Euler(0,45*k,0);
                        Part(p+new Vector3(0,1.55f,-side*1.04f),2.16f,.1f,.11f,Cyan,null,false,true);
                    }
                    if(m==4||m==5)
                    {
                        Part(p,3.8f,.42f,1.94f,Steel);
                        if(j%2==0)
                        {
                            Pipe(p,p+Vector3.up*2,.43f,Dark);
                            var crane=Group(p+Vector3.up*2);cranes.Add(crane);
                            Hull(Vector3.left*.5f,3.2f,.34f,.39f,0xe68c2c,crane);
                            Hull(Vector3.right*.62f,.72f,.96f,.86f,Steel,crane);
                            Pipe(Vector3.left*1.9f,Vector3.left*1.9f-Vector3.up*1.2f,.07f,Alloy,crane);
                            Part(new Vector3(-1.9f,-1.2f,0),.28f,.22f,.28f,Amber,crane);
                        }
                        else if(m==5)
                        {
                            for(int k=0;k<12;k++)
                            {
                                float radius=k<8?1.12f:(12-k)*.28f;
                                Part(p+Vector3.up*(.37f+k*.33f),radius,.35f,radius,k==3||k>=9?0xa73a29:0xe6e1d1,null,true);
                            }
                            for(int k=-1;k<=1;k+=2)Hull(p+Vector3.right*k*.74f+Vector3.up, .48f,1.9f,.55f,0xb74a27);
                        }
                    }
                }
            }
            foreach(var road in op.roads)
                for(int j=5;j<road.Length-6;j+=10)
                {
                    var p=road[j]+Vector3.Cross(Vector3.up,(road[j+1]-road[j]).normalized)*1.24f;
                    if(System.Array.Exists(op.ports,v=>(v-p).sqrMagnitude<2))continue;
                    var obj=Group(p);props.Add(obj);
                    Hull(Vector3.up*.21f,.43f,.42f,.44f,Dark,obj);
                    Part(Vector3.up*.44f,.42f,.09f,.43f,Amber,obj,false,true);
                }
        }
        void Impact(Vector3 p)
        {
            Flash(p,2.8f);
            for(int i=props.Count-1;i>=0;i--)
                if((props[i].position-p).sqrMagnitude<3.6f)
                {
                    Scatter(props[i].position,Steel,6);
                    Destroy(props[i].gameObject);props.RemoveAt(i);
                }
        }
        void DistrictTick(float dt)
        {
            for(int i=0;i<lights.Length;i++)lights[i].w=Mathf.Max(0,lights[i].w-5*dt);
            Shader.SetGlobalVectorArray("_BattleLights",lights);
            foreach(var crane in cranes)crane.localRotation=Quaternion.Euler(0,23*Mathf.Sin(Time.time*.6f+crane.position.x),0);
            storm-=dt;
            if(op.map==4&&!reduceMotion&&storm<=0)
            {
                storm=Random.Range(6f,12f);
                Flash(new Vector3(Random.Range(-12,12),0,3),13);
            }
            foreach(var e in op.units)
            {
                if(e.airborne||op.blackout>0||e.distance<e.track+.8f||e.kind<2)continue;
                e.track=e.distance;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    if(!bots.TryGetValue(e,out var body))continue;
                    var mark=Part(e.pos+body.right*sign*.46f+Vector3.up*.079f,.16f,.008f,.52f,0x514339);
                    mark.rotation=body.rotation;Destroy(mark.gameObject,2.8f);
                }
            }
        }
        void ClimatePuffs()
        {
            if(op.map==0||op.map==4)
                for(int i=0;i<20;i++)PuffAt(new Vector3(Random.Range(-18f,18f),7,Random.Range(-11f,11f)),new Vector3(-3,-14,0),.08f,.55f,0xaedeff);
            if(op.map==2||op.map==5)
                for(int i=0;i<3;i++)PuffAt(new Vector3(Random.Range(-19f,9f),.4f,Random.Range(-9f,9f)),new Vector3(5,0,.4f),1.2f,1.5f,0xc19561);
        }
    }
}
