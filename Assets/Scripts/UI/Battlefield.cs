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
                    float range=t?.Range??(choice>=0?Tower.Create(choice,p).Range+(B.First==Relic.Lens?25:0):50);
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
                else
                {
                    if(B.Boost>0)Dot(p,47+4*Mathf.Sin(Time.time*11),new Color(1,.63f,.08f,.42f));
                    Turret(p,t);
                }
            }
            foreach(var e in B.Enemies)Monster(e);
            foreach(var f in B.Effects)
            {
                float progress=f.Progress;
                if(f.Type==Effect.Coin)
                {
                    var pos=f.To-Vector2.up*(32+60*progress);
                    var rect=new Rect(pos.x-37,pos.y-16,74,32);
                    Box(rect,Ink,14);
                    Text(rect,"+"+(int)f.Radius,20,Gold);
                }
                else if(f.Type==Effect.Meteor)
                {
                    Dot(f.To,f.Radius,new Color(1,.2f,.02f,.22f));
                    for(int i=9;i>=0;i--)
                    {
                        var head=Vector2.LerpUnclamped(f.From,f.To,progress-i*.035f);
                        Dot(head,24-i*2,Tints[1]);
                        Dot(head,16-i*1.6f,Gold);
                    }
                }
                else if(f.Type==Effect.Blast)
                {
                    Dot(f.To,f.Radius,new Color(1,.31f,.04f,.42f*(1-progress)));
                    Dot(f.To,f.Radius*(1-progress)*.7f,new Color(1,.86f,.45f,.86f*(1-progress)));
                    Sparks(f.To,progress,f.Radius,24);
                }
                else if(f.Target!=null)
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
                    if(f.Type==1)Sparks(f.To,progress,f.Radius,9);
                }
            }
            if(aiming&&mouse.y>88+top&&mouse.y<760-top)
            {
                bool valid=B.Enemies.Exists(e=>Vector2.Distance(e.Position,mouse)<=Battle.ImpactRadius);
                Color tint=valid?Gold:Tints[1];
                Dot(mouse,Battle.ImpactRadius,new Color(tint.r,tint.g,tint.b,.23f));
                for(int i=0;i<36;i++)
                {
                    float a=Time.time+i*Mathf.PI/18;
                    Dot(mouse+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*Battle.ImpactRadius,4,tint);
                }
                Dot(mouse,10,Ink);Dot(mouse,6,tint);
            }
        }
        void Sparks(Vector2 p,float progress,float radius,int count)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*2.4f;
                Vector2 dir=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                var tip=p+dir*(radius*(.37f+progress*.85f)*(1-.11f*(i%4)));
                Line(tip,tip-dir*(1-progress)*34,6*(1-progress),i%2==0?Gold:Tints[1]);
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
        void Turret(Vector2 p,Tower t)=>DrawTower(p,t.Type,t.Level,t.Recoil);
        void DrawTower(Vector2 p,int type,int level,float recoil=0)
        {
            Color color=Tints[type];
            Color trim=level==3?Gold:level==2?Pale:new Color(.65f,.43f,.28f);
            var top=p-Vector2.up*(10+level*4-recoil*35);
            if(level==3)Dot(top,46,new Color(color.r,color.g,color.b,.19f));
            if(type==0)
            {
                if(level==3)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        var wing=p+new Vector2(side*27,-10);
                        Block(wing,26,52,Ink);
                        Block(wing,20,45,trim);
                        Block(wing,8,22,Ink);
                        for(int i=0;i<4;i++)Block(wing-Vector2.up*(25+i*6),34-i*8,8,color);
                    }
                }
                Spire(top,color);
                if(level>=2)
                {
                    Block(top-Vector2.up*11,66,16,Ink);
                    Block(top-Vector2.up*12,60,8,trim);
                    foreach(int side in new[]{-1,1})
                    {
                        var flag=top+new Vector2(side*25,-1);
                        Block(flag,13,22,Ink);
                        Block(flag,9,18,color);
                        Dot(flag,3,Gold);
                    }
                }
                if(level==3)
                {
                    Block(top-Vector2.up*27,54,5,Gold);
                    Dot(top-Vector2.up*61,9,Gold);
                    Dot(top-Vector2.up*61,5,Color.white);
                }
            }
            else if(type==1)
            {
                Dot(top,27+level*3,Ink);Dot(top,23+level*3,trim);
                Dot(top,19+level*3,color);
                if(level>=2)
                {
                    Block(top+Vector2.up*19,71,21,Ink);
                    Block(top+Vector2.up*19,64,13,trim);
                    for(int i=-1;i<=1;i++)Dot(top+new Vector2(i*21,19),5,Ink);
                }
                if(level<3)Barrel(top,new Vector2(23,-27)*(level==1?1:1.32f),level==1?15:21,trim,color);
                else
                {
                    Barrel(top-Vector2.right*15,new Vector2(10,-43),15,Gold,color);
                    Barrel(top+Vector2.right*15,new Vector2(10,-43),15,Gold,color);
                }
            }
            else
            {
                Block(top,40+6*level,48,Ink);
                Block(top,34+6*level,42,Color.Lerp(Ink,color,.47f));
                Block(top+Vector2.up*17,45+5*level,7,trim);
                Block(top-Vector2.up*12,45+5*level,6,trim);
                var gem=top-Vector2.up*(32+3*Mathf.Sin(Time.time*3+p.x));
                if(type==2)
                {
                    if(level>=2)
                        foreach(int side in new[]{-1,1})Crystal(gem+new Vector2(27*side,13),18,color);
                    Crystal(gem,22+level*4,color);
                    if(level==3)
                        for(int j=0;j<3;j++)Crystal(gem+new Vector2((j-1)*21,45),12,Pale);
                }
                else
                {
                    if(level>=2)
                        foreach(int side in new[]{-1,1})
                        {
                            var tip=gem+new Vector2(33*side,-6);
                            Line(top+Vector2.right*side*20,tip,13,Ink);
                            Line(top+Vector2.right*side*20,tip,7,trim);
                            Dot(tip,10,Ink);Dot(tip,6,color);
                            Line(tip,gem,3,Color.white);
                        }
                    Dot(gem,18+level*3,Ink);Dot(gem,15+level*3,color);Dot(gem,7+level*2,Color.white);
                    if(level==3)
                        for(int j=0;j<6;j++)
                        {
                            float angle=Time.time*1.6f+j*Mathf.PI/3;
                            var satellite=gem+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*34;
                            Dot(satellite,7,Gold);Dot(satellite,4,Color.white);
                        }
                }
            }
            for(int j=0;j<level;j++)
            {
                var mark=p+new Vector2((j-(level-1)*.5f)*14,28);
                Dot(mark,7,Ink);Dot(mark,5,Gold);
            }
        }
        void Barrel(Vector2 from,Vector2 delta,float r,Color trim,Color color)
        {
            var end=from+delta;
            Line(from,end,r*2,Ink);
            Line(from,end,r*2-6,Color.gray);
            Dot(end,r+2,Ink);Dot(end,r-1,trim);Dot(end,r-5,Ink);Dot(end,r-9,color);
        }
        void Crystal(Vector2 center,float size,Color color)
        {
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(center,Quaternion.identity,new Vector3(.62f,1,1))*Matrix4x4.Rotate(Quaternion.Euler(0,0,45));
            Block(Vector2.zero,size*1.5f,size*1.5f,Ink);
            Block(Vector2.zero,size*1.24f,size*1.24f,color);
            Block(Vector2.zero,size*.62f,size*.62f,Color.white);
            GUI.matrix=old;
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
