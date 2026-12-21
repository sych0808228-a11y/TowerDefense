using UnityEngine;
namespace Realm
{
    public sealed class GameManager:MonoBehaviour
    {
        public Battle Fight {get;private set;}
        public bool Paused;
        public int Speed=1;
        public int Unlocked=>Mathf.Clamp(PlayerPrefs.GetInt("RealmFrontier"),0,Campaign.Count-1);
        public bool Muted=>PlayerPrefs.GetInt("RealmMute")==1;
        AudioSource audioOut;
        readonly AudioClip[] clips=new AudioClip[8];
        float lastShot, accumulator;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()=>new GameObject("Realm Guard").AddComponent<GameManager>();
        void Awake()
        {
            Application.targetFrameRate=60;
            if(Camera.main==null)new GameObject("Camera").AddComponent<Camera>();
            if(FindFirstObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            audioOut=gameObject.AddComponent<AudioSource>();
            int[] notes={660,330,160,92,523,840,68,784};
            for(int j=0;j<clips.Length;j++)
            {
                var samples=new float[j==2?1800:11025];
                var noise=new System.Random(47);
                for(int i=0;i<samples.Length;i++)
                {
                    float t=i/22050f;
                    float a=notes[j]*t*Mathf.PI*2;
                    if(j==5)a*=1-1.25f*t;
                    if(j==7&&t>.09f)a*=1.5f;
                    if(j==6)a*=1-.8f*t;
                    samples[i]=.13f*(Mathf.Sin(a)+.45f*Mathf.Sin(a*1.5f))*Mathf.Exp(-t*(j==2?64:11))*Mathf.Min(1,t*250);
                    if(j==6)samples[i]+=(.14f*(float)(noise.NextDouble()-.5)+.2f*Mathf.Sin(a))*Mathf.Exp(-9*t);
                }
                clips[j]=AudioClip.Create("Chime",samples.Length,1,22050,false);
                clips[j].SetData(samples,0);
            }
            gameObject.AddComponent<GameUI>();
        }
        public void ToggleAudio()
        {
            PlayerPrefs.SetInt("RealmMute",Muted?0:1);
            PlayerPrefs.Save();
            Play(0);
        }
        public void Play(int i)
        {
            if(Muted||i==2&&Time.unscaledTime-lastShot<.12f)return;
            if(i==2)lastShot=Time.unscaledTime;
            audioOut.PlayOneShot(clips[i]);
        }
        public void Enter(int index)
        {
            Fight=index<0?null:new Battle(index);
            if(Fight!=null)Fight.Sound=Play;
            Paused=false;
            Speed=1;
            accumulator=0;
            Play(0);
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused&&Fight!=null&&Fight.Active)Paused=true;
        }
        void Update()
        {
            if(Paused||Fight==null||!Fight.Active)return;
            accumulator+=Mathf.Min(.15f,Time.unscaledDeltaTime)*Speed;
            const float dt=1f/60;
            while(accumulator>=dt&&Fight.Active)
            {
                Fight.Tick(dt);
                accumulator-=dt;
            }
            if(Fight.State!=Phase.Victory)return;
            int id=Fight.Mission.Index;
            string key="Stars"+id;
            PlayerPrefs.SetInt(key,Mathf.Max(Fight.Stars,PlayerPrefs.GetInt(key)));
            PlayerPrefs.SetInt("RealmFrontier",Mathf.Max(Unlocked,id+1));
            PlayerPrefs.Save();
        }
    }
}
