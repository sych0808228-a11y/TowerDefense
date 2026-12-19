using UnityEngine;
namespace Realm
{
    // Один мягкий край для всей тропы. Карта расстояний исключает швы на поворотах.
    public static class Trail
    {
        public static Texture2D Paint(LevelMap map,int chapter)
        {
            const int w=1600,h=900,r=44;
            var pixels=new Color32[w*h];
            var distances=new float[w*h];
            for(int i=0;i<distances.Length;i++)distances[i]=r*r;
            foreach(var p in map.Path)
            {
                for(int y=(int)p.y-r;y<=(int)p.y+r;y++)
                for(int x=(int)p.x-r;x<=(int)p.x+r;x++)
                {
                    int i=(h-y-1)*w+x;
                    float d=(p.x-x)*(p.x-x)+(p.y-y)*(p.y-y);
                    if(d<distances[i])distances[i]=d;
                }
            }
            Color sand=new[]{new Color(.83f,.63f,.38f),new Color(.88f,.66f,.43f),new Color(.62f,.80f,.91f),new Color(.58f,.48f,.63f)}[chapter];
            var rng=new System.Random(35);
            for(int i=0;i<pixels.Length;i++)
            {
                if(distances[i]>=r*r)continue;
                int x=i%w,y=i/w;
                float grain=(float)rng.NextDouble();
                float noise=Mathf.PerlinNoise(x*.046f,y*.046f);
                float d=Mathf.Sqrt(distances[i])+noise*12-6+grain*5;
                Color c=sand*(.79f+.29f*noise+.15f*grain+.07f*Mathf.Sin(d*.38f)-.15f*Mathf.SmoothStep(0,1,d/32));
                c.a=.95f*Mathf.Clamp01((38-d)/13);
                pixels[i]=c;
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }
    }
}
