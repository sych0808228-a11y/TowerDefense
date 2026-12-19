using System.Collections.Generic;
using UnityEngine;

namespace Realm
{
    // Координаты в логическом окне 1600×900. Дорога и движение используют одну кривую.
    public sealed class LevelMap
    {
        public readonly string Name, Art;
        public readonly Vector2[] Sites;
        public readonly List<Vector2> Path = new List<Vector2>();
        public float Length => (Path.Count - 1) * Step;
        const float Step = 4;

        // Высоты перевалов вдоль пути. Соседние участки связаны сплайном.
        static readonly int[][] Routes={
            new[]{420,270,315,590,640,420,245,295,515,620,450},
            new[]{315,510,640,445,255,360,600,545,280,340,545},
            new[]{610,380,250,450,640,545,305,245,475,630,485},
            new[]{280,305,590,630,390,235,505,635,370,260,460},
            new[]{440,635,420,230,485,640,345,250,540,580,315},
            new[]{620,480,220,440,645,330,225,465,650,365,230},
            new[]{265,440,620,365,245,550,630,385,230,445,640},
            new[]{550,645,335,240,545,450,220,340,630,535,305},
            new[]{370,235,515,645,285,375,630,415,215,500,630},
            new[]{225,540,600,345,220,525,650,325,270,600,440},
            new[]{645,315,225,565,595,285,450,645,340,235,490},
            new[]{325,650,380,225,545,635,270,345,650,430,245},
            new[]{520,295,260,600,415,225,510,630,350,265,580},
            new[]{250,445,650,340,240,560,380,220,475,650,330},
            new[]{460,610,255,360,645,355,225,570,620,315,440},
            new[]{635,345,245,575,395,225,595,505,260,380,655},
            new[]{310,610,430,220,555,475,240,600,490,235,555},
            new[]{620,235,365,640,270,460,655,245,425,630,260},
            new[]{260,600,410,220,630,475,250,550,370,220,535},
            new[]{645,420,230,610,355,235,640,390,245,625,455},
            new[]{365,245,635,455,225,560,355,645,430,235,615},
            new[]{420,630,245,530,360,220,605,275,640,455,240},
            new[]{255,605,330,650,445,225,625,315,470,655,320},
            new[]{630,295,570,225,650,390,245,650,225,535,375}
        };
        public LevelMap(Campaign mission)
        {
            Name=mission.Title;
            Art=new[]{"forest-clearing","autumn-ruins","frozen-valley","forest-clearing"}[mission.Chapter];
            var y=Routes[mission.Index];
            var p=new Vector2[y.Length];
            for(int i=0;i<p.Length;i++)p[i]=new Vector2(125+135*i,y[i]);
            Path.Add(p[0]);
            for(int i=0;i<p.Length-1;i++)
            {
                Vector2 a=p[Mathf.Max(0,i-1)], b=p[i], c=p[i+1], d=p[Mathf.Min(i+2,p.Length-1)];
                for(int j=1;j<=120;j++)
                {
                    float t=j/120f;
                    Vector2 next=.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
                    while(Vector2.Distance(Path[Path.Count-1],next)>=Step)
                        Path.Add(Vector2.MoveTowards(Path[Path.Count-1],next,Step));
                }
            }
            // Подбираем площадки у изгибов, исключая дорогу и соседние фундаменты.
            var sites=new List<Vector2>();
            for(int n=0;n<12;n++)
            {
                float best=float.MaxValue;
                Vector2 site=default;
                for(int x=175;x<=1425;x+=25)
                for(int h=175;h<=700;h+=25)
                {
                    var q=new Vector2(x,h);
                    float score=Mathf.Abs(x-(240+n*100))+Mathf.Abs(h-(n%2==0?325:550))*.55f;
                    if(score>=best||sites.Exists(v=>(v-q).sqrMagnitude<155*155))continue;
                    float dist=float.MaxValue;
                    foreach(var v in Path)dist=Mathf.Min(dist,(v-q).sqrMagnitude);
                    if(dist<95*95||dist>150*150)continue;
                    best=score;site=q;
                }
                if(best==float.MaxValue)throw new System.Exception("No site on "+Name);
                sites.Add(site);
            }
            Sites=sites.ToArray();
        }

        public Vector2 At(float distance)
        {
            float index=Mathf.Clamp(distance/Step,0,Path.Count-1);
            int i=(int)index;
            return Vector2.Lerp(Path[i],Path[Mathf.Min(i+1,Path.Count-1)],index-i);
        }
    }
}
