using UnityEngine;
namespace Relay
{
    [RequireComponent(typeof(Camera))]
    public sealed class Optics:MonoBehaviour
    {
        public Command source;
        Material filter;
        void Awake(){filter=new Material(Resources.Load<Shader>("Optics"));}
        void OnDestroy(){if(filter)Destroy(filter);}
        void OnRenderImage(RenderTexture src,RenderTexture dest)
        {
            if(!source||!source.enabled||!filter.shader.isSupported){Graphics.Blit(src,dest);return;}
            var a=RenderTexture.GetTemporary(Mathf.Max(1,src.width/4),Mathf.Max(1,src.height/4));
            var b=RenderTexture.GetTemporary(a.width,a.height);
            Graphics.Blit(src,a,filter,0);
            for(int j=0;j<2;j++)
            {
                filter.SetVector("_Axis",new Vector4((j+1f)/a.width,0,0,0));
                Graphics.Blit(a,b,filter,1);
                filter.SetVector("_Axis",new Vector4(0,(j+1f)/a.height,0,0));
                Graphics.Blit(b,a,filter,1);
            }
            filter.SetTexture("_Bloom",a);
            Graphics.Blit(src,dest,filter,2);
            RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
        }
    }
}
