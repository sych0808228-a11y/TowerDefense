using UnityEngine;
namespace Realm
{
    public sealed partial class GameUI
    {
        void Field()
        {
            if(B.Mission.Chapter==3)Box(new Rect(-width,-900,width*3,2700),new Color(.14f,.045f,.32f,.58f));
            GUI.DrawTexture(new Rect(0,0,1600,900),trail);
            var map=B.Map;
            var gate=map.Path[0];
            for(int j=0;j<6;j++)Dot(gate,49-j*6,j%2==0?Tints[3]:Ink);
            for(int i=0;i<8;i++)
            {
                float a=i*.7854f+Time.time;
                Dot(gate+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*41,4,Color.white);
            }
            if(B.Round==0)
            {
                for(float d=90+Time.time*80%150;d<map.Length-75;d+=150)
                {
                    Vector2 tip=map.At(d),v=(map.At(d-10)-tip).normalized;
                    Line(tip,tip+v*11+Vector2.Perpendicular(v)*8,4,Color.white);
                    Line(tip,tip+v*11-Vector2.Perpendicular(v)*8,4,Color.white);
                }
            }
            Castle(map.At(map.Length));
            for(int i=0;i<map.Sites.Length;i++)
            {
                var p=map.Sites[i];
                var t=B.Towers[i];
                bool hover=Vector2.Distance(p,mouse)<54;
                if(i==slot||hover&&choice>=0)
                {
                    float range=t?.Range??(choice>=0?Tower.Create(choice,p).Range:50);
                    Dot(p,range,new Color(.8f,1,1,.16f));
                    Dot(p,51,Gold);
                }
                Box(new Rect(p.x-43,p.y-25,86,62),new Color(.19f,.13f,.08f),30);
                Box(new Rect(p.x-43,p.y-33,86,62),new Color(.91f,.76f,.48f),30);
                Box(new Rect(p.x-39,p.y-29,78,56),new Color(.46f,.32f,.19f),27);
                Box(new Rect(p.x-36,p.y-24,72,50),new Color(.65f,.46f,.26f),25);
                if(t==null)
                {
                    Dot(p,21,hover?Gold:new Color(.24f,.15f,.08f,.86f));
                    Line(p-Vector2.right*12,p+Vector2.right*12,6,hover?Ink:Gold);
                    Line(p-Vector2.up*12,p+Vector2.up*12,6,hover?Ink:Gold);
                }
                else Turret(p,t);
            }
            foreach(var e in B.Enemies)Monster(e);
            foreach(var f in B.Effects)
            {
                if(f.Target!=null)
                {
                    Vector2 p=Vector2.Lerp(f.From,f.To,f.Progress);
                    p.y-=Mathf.Sin(f.Progress*Mathf.PI)*35;
                    Line(p,p+(f.From-f.To).normalized*18,5,Gold);
                    Dot(p,f.Type==1?10:5,f.Type==1?Ink:Color.white);
                }
                else if(f.Type==3)
                {
                    var mid=(f.From+f.To)/2+Vector2.up*13;
                    Line(f.From,mid,9,Tints[3]);Line(mid,f.To,9,Tints[3]);
                    Line(f.From,mid,3,Color.white);Line(mid,f.To,3,Color.white);
                }
                else
                {
                    Color tone=Tints[f.Type];tone.a=.6f*(1-f.Progress);
                    Dot(f.To,f.Radius*f.Progress,tone);
                }
            }
        }
        void Block(Vector2 p,float w,float h,Color c)=>Box(new Rect(p.x-w/2,p.y-h/2,w,h),c,3);
        void Spire(Vector2 p,Color c)
        {
            Block(p,39,58,Ink);
            Block(p,33,52,new Color(.84f,.77f,.63f));
            Block(p+Vector2.right*10,10,52,new Color(.56f,.45f,.37f));
            Block(p,9,20,Ink);
            for(int i=0;i<5;i++)
            {
                var roof=p-Vector2.up*(24+7*i);
                Block(roof,54-9*i,13,Ink);
                Block(roof-Vector2.up*2,48-9*i,9,c);
            }
            Dot(p-Vector2.up*61,5,Gold);
        }
        void Castle(Vector2 p)
        {
            Color blue=new Color(.14f,.48f,.88f);
            Spire(p-Vector2.up*24,blue);
            Block(p,112,58,Ink);
            Block(p,103,50,new Color(.87f,.78f,.6f));
            foreach(int side in new[]{-1,1})Spire(p+new Vector2(side*41,6),blue);
            Box(new Rect(p.x-15,p.y-5,30,36),Ink,12);
            Dot(p+Vector2.up*10,6,Gold);
        }
        void Turret(Vector2 p,Tower t)
        {
            Color color=Tints[t.Type];
            var top=p-Vector2.up*(9+t.Level*4-t.Recoil*35);
            if(t.Type==0)Spire(top,color);
            else if(t.Type==1)
            {
                Dot(top,31,Ink);Dot(top,24,color);
                Line(top,top+new Vector2(26,-29),31,Ink);
                Line(top,top+new Vector2(26,-29),23,Color.gray);
                Dot(top+new Vector2(26,-29),17,Ink);
                Dot(top+new Vector2(26,-29),9,color);
            }
            else
            {
                Block(top,40,52,Ink);
                Block(top,32,49,color*.7f+new Color(0,0,0,.3f));
                var gem=top-Vector2.up*(33+4*Mathf.Sin(Time.time*3+p.x));
                Dot(gem,30,Ink);Dot(gem,24,color);Dot(gem,13,Color.white);
                for(int j=0;j<3;j++)
                {
                    float a=Time.time*2+j*2.094f;
                    Dot(gem+new Vector2(Mathf.Cos(a)*35,Mathf.Sin(a)*13),6,color);
                }
            }
            for(int j=0;j<t.Level;j++)Dot(p+new Vector2((j-(t.Level-1)*.5f)*14,28),6,Gold);
        }
        void Monster(Enemy e)
        {
            bool boss=e.Kind==Breed.Ogre;
            float r=boss?35:e.Kind==Breed.Wolf?14:20;
            var p=e.Position-Vector2.up*Mathf.Abs(4*Mathf.Sin(e.Distance*.09f));
            var c=e.Flash>0?Color.white:e.Slow>0?Tints[2]:boss?Tints[3]:e.Kind==Breed.Knight?Color.gray:e.Kind==Breed.Wolf?Tints[1]:Tints[0];
            foreach(int side in new[]{-1,1})
            {
                Vector2 ear=p+new Vector2(r*side,-r*.4f);
                Line(ear,ear+new Vector2(side*r*.32f,-r*.76f),r*.45f,boss?Gold:Ink);
                Dot(p+new Vector2(side*r*.5f,r*.87f),r*.35f,Ink);
            }
            Dot(p,r+3,e.Mark>0?Gold:Ink);Dot(p,r,c*.65f+new Color(0,0,0,.35f));
            Dot(p-Vector2.up*r*.13f,r*.87f,c);
            Dot(p-new Vector2(r*.35f,r*.6f),r*.17f,new Color(1,1,1,.42f));
            Block(p,r*1.72f,r*.62f,Ink);
            foreach(int side in new[]{-1,1})Dot(p+Vector2.right*r*.39f*side,r*.16f,boss?Tints[1]:Gold);
            if(e.Kind==Breed.Knight)Block(p,6,34,Pale);
            Box(new Rect(p.x-r,p.y-r-15,2*r,6),Ink);
            Box(new Rect(p.x-r,p.y-r-15,2*r*e.Hp/e.MaxHp,6),Tints[0]);
            if(boss)
            {
                Box(new Rect(555,98,490,48),Ink,16);
                Text(new Rect(555,98,490,40),B.Mission.Boss+"   "+Mathf.CeilToInt(e.Hp),20,Gold);
                Box(new Rect(575,136,450*e.Hp/e.MaxHp,5),Tints[3]);
            }
        }
    }
}
