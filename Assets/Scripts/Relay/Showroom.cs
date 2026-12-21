using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        bool hangar,options,reduceMotion;
        AudioSource radio;
        int announced;
        bool silentRadio;
        readonly AudioClip[] calls=new AudioClip[7];
        void Call(int code)
        {
            if(host.Muted||silentRadio||!calls[code])return;
            radio.clip=calls[code];radio.Play();
        }
        void Communication()
        {
            radio.mute=host.Muted||silentRadio||paused;
            if(menu)return;
            if(op.stage==Stage.Won||op.stage==Stage.Lost)
            {
                if(announced!=-1)Call(op.stage==Stage.Won?5:6);
                announced=-1;
            }
            else if(op.wave>announced)
            {
                announced=op.wave;
                Call(op.Boss(op.wave)?3:op.wave>2?2:op.Lane(op.wave,0));
            }
        }
        int model;
        Transform exhibit,patrol,platform;
        AudioSource soundtrack,drums;
        float musicLevel;
        void LoadSettings()
        {
            radio=gameObject.AddComponent<AudioSource>();radio.volume=.52f;
            silentRadio=PlayerPrefs.GetInt("RelaySilent")==1;
            for(int j=0;j<calls.Length;j++)calls[j]=Resources.Load<AudioClip>("Radio/"+j);
            reduceMotion=PlayerPrefs.GetInt("RelayStable")==1;
            musicLevel=PlayerPrefs.GetFloat("RelayMusic",.28f);
            soundtrack=gameObject.AddComponent<AudioSource>();
            const int hz=22050;
            var samples=new float[hz*16];
            var percussion=new float[samples.Length];
            int[] bass={55,55,41,49,55,65,41,49};
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)hz,beat=t%.5f,bar=t%2;
                float a=2*Mathf.PI*bass[(int)(t/2)]*bar;
                float drone=(Mathf.Sin(a)+.43f*Mathf.Sin(a*1.5f)+.29f*Mathf.Sin(a*3.01f))*Mathf.Sin(Mathf.PI*.5f*bar);
                float kick=Mathf.Sin(418*beat+7*(1-Mathf.Exp(-35*beat)))*Mathf.Exp(-11*beat);
                float pulse=Mathf.Sin(a*(1+(int)(bar*2))*4)*Mathf.Exp(-9*beat)*Mathf.Min(1,beat*80);
                float step=t%.25f;
                percussion[i]=.43f*kick+.14f*Mathf.Sin(5100*t+Mathf.Sin(t*907)*11)*Mathf.Exp(-38*step);
                samples[i]=.22f*drone+.27f*kick+.09f*pulse;
            }
            var music=AudioClip.Create("Signal",samples.Length,1,hz,false);
            music.SetData(samples,0);
            drums=gameObject.AddComponent<AudioSource>();drums.loop=true;drums.volume=0;
            drums.clip=AudioClip.Create("Siege",percussion.Length,1,hz,false);drums.clip.SetData(percussion,0);
            soundtrack.clip=music;soundtrack.loop=true;soundtrack.volume=0;
        }
        void Showcase(int index)
        {
            model=index;hangar=true;
            if(exhibit)Destroy(exhibit.gameObject);
            exhibit=Group(new Vector3(0,51.05f,0));
            if(!platform)
            {
                platform=Group(Vector3.up*50);
                Part(Vector3.zero,40,.25f,40,Dark,platform);
                for(int j=0;j<4;j++)Part(Vector3.up*(.2f+.21f*j),6-j*.32f,.22f,6-j*.32f,j==2?Cyan:Steel,platform,true,j==2);
                for(int i=-5;i<=5;i++)
                {
                    Hull(new Vector3(i*1.52f,2,5),1.45f,6,.63f,Steel,platform);
                    Part(new Vector3(i*1.52f,2,4.6f),.054f,6,.07f,i%3==0?Amber:Dark,platform,false,true);
                }
            }
            platform.gameObject.SetActive(true);
            Tank(exhibit,index==0?0:index==1?2:3);
            exhibit.localScale=Vector3.one*1.75f;
            exhibit.localRotation=Quaternion.Euler(0,136,0);
        }
        void MenuCamera()
        {
            if(hangar)
            {
                cam.orthographicSize=Mathf.Max(2.8f,5/cam.aspect);
                cam.transform.rotation=Quaternion.Euler(24,0,0);
                cam.transform.position=new Vector3(-1.32f,51.95f,0)-cam.transform.forward*40;
                if(!reduceMotion)exhibit.Rotate(0,Time.unscaledDeltaTime*18,0);
            }
            else
            {
                cam.orthographicSize=Mathf.Max(6,10/cam.aspect);
                cam.transform.rotation=Quaternion.Euler(32,-37+(reduceMotion?0:3*Mathf.Sin(Time.unscaledTime*.16f)),0);
                cam.transform.position=new Vector3(8,0,0)-cam.transform.forward*40;
                if(!patrol)
                {
                    patrol=Group(Vector3.zero);Tank(patrol,2);
                    patrol.localScale=Vector3.one*1.3f;
                }
                float t=reduceMotion?.48f:Mathf.Repeat(Time.unscaledTime*.074f,1);
                var path=op.roads[0];
                float d=t*26;
                for(int j=1;j<path.Length;j++)
                {
                    var delta=path[j]-path[j-1];
                    if(d<delta.magnitude)
                    {
                        patrol.position=path[j-1]+delta.normalized*d;
                        patrol.forward=delta.normalized;break;
                    }
                    d-=delta.magnitude;
                }
            }
        }
        void ClosePanel()
        {
            if(exhibit)Destroy(exhibit.gameObject);
            if(platform)platform.gameObject.SetActive(false);
            hangar=options=false;
        }
        void ShowPanel()
        {
            if(hangar)
            {
                Panel(new Rect(68,84,504,730),0x071723,.95f);
                Label(new Rect(106,122,426,54),"АНГАР    /    0"+(model+1),22,Cyan,true);
                string name=model==0?"РАЗВЕДЧИК":model==1?"ШТУРМОВИК":"ОСАДНЫЙ ТАНК";
                Label(new Rect(104,191,453,80),name,37,0xffffff,true);
                string note=model==0?"Базовая машина. Ставь «Вулкан» у поворотов, где цель дольше остаётся под огнём.":model==1?"Броня выдерживает длинную очередь. Сначала замедли группу «Импульсом», затем пробей её «Рельсом».":"Выходит на 4-й и 8-й волнах. Один прорыв уничтожает реактор. Сохрани 50 энергии для остановки.";
                Label(new Rect(106,293,420,176),note,23,0xc0cfd6,true);
                Label(new Rect(106,482,431,72),"УРОН РЕАКТОРУ     "+(model==0?1:model==1?2:12)+" / 12",21,Amber,true);
                if(Button(new Rect(106,581,197,58),"Назад"))Showcase((model+2)%3);
                if(Button(new Rect(316,581,209,58),"Далее"))Showcase((model+1)%3);
                if(Button(new Rect(106,682,419,62),"Закрыть ангар",true))ClosePanel();
                if(Event.current.type==EventType.MouseDrag&&cursor.x>575)exhibit.Rotate(0,-Event.current.delta.x*.53f,0);
                return;
            }
            Dim();
            Panel(new Rect(430,90,740,720),0x071723,.97f);
            Label(new Rect(475,116,650,80),"НАСТРОЙКИ",35,Cyan);
            if(Button(new Rect(480,224,310,64),host.Muted?"Включить звук":"Выключить звук"))host.ToggleAudio();
            if(Button(new Rect(810,224,310,64),Screen.fullScreen?"В окно   F11":"На весь экран   F11"))Screen.fullScreen=!Screen.fullScreen;
            Label(new Rect(482,314,620,48),"Музыка    "+Mathf.RoundToInt(musicLevel*100)+"%",20,Alloy,true);
            float value=GUI.HorizontalSlider(new Rect(485,383,630,31),musicLevel,0,1);
            if(value!=musicLevel){musicLevel=value;PlayerPrefs.SetFloat("RelayMusic",value);}
            if(Button(new Rect(480,425,640,58),reduceMotion?"Тряска камеры выключена":"Тряска камеры включена"))
            {reduceMotion=!reduceMotion;PlayerPrefs.SetInt("RelayStable",reduceMotion?1:0);}
            var fx=cam.GetComponent<Optics>();
            if(Button(new Rect(480,500,640,58),fx.enabled?"Свечение включено":"Свечение выключено"))
            {fx.enabled=!fx.enabled;PlayerPrefs.SetInt("RelayFX",fx.enabled?1:0);}
            for(int i=0;i<3;i++)
            {
                int w=i==0?1280:i==1?1600:1920;
                if(Button(new Rect(480+i*217,575,206,55),w+" × "+w*9/16,Screen.width==w))
                    Screen.SetResolution(w,w*9/16,Screen.fullScreenMode);
            }
            if(Button(new Rect(480,676,310,70),silentRadio?"Включить рацию":"Выключить рацию"))
            {silentRadio=!silentRadio;PlayerPrefs.SetInt("RelaySilent",silentRadio?1:0);}
            if(Button(new Rect(810,676,310,70),"Готово",true)){PlayerPrefs.Save();ClosePanel();}
        }
    }
}
