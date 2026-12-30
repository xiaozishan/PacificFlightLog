using UnityEngine;
public class Sounding:MonoBehaviour {
 AudioSource surf,motor,combat,voice,gun,bang,shaft,subDrive,storm,actions;
 public int music=2;
 static readonly string[] scores={"MusicLog","MusicCruise","MusicAlert","MusicDepth","MusicHomecoming","MusicDocument"};
 readonly AudioSource[] tracks=new AudioSource[scores.Length];
 static readonly string[] movement={"FlipUp","FlipDown","Telegraph","Selector","Echo","Salvo","DeckShot","FloodTube"};
 readonly AudioClip[] mechanical=new AudioClip[movement.Length];
 int lastMode=-1;
 float duck=1,volume=1;
 public void Event(int index,float amount=1){
    if(index>=0&&index<mechanical.Length&&mechanical[index])actions.PlayOneShot(mechanical[index],amount);
 }
 public void Volume(int setting){
    music=Mathf.Clamp(setting,0,2);PlayerPrefs.SetInt("music",music);
 }
 static void Timed(AudioSource a,float cursor,float level,bool paused,bool started){
    if(!a||!a.clip)return;
    a.volume=level;float q=Mathf.Clamp(cursor,0,a.clip.length-.012f);
    if(paused)return;
    if(!a.isPlaying||started||Mathf.Abs(a.time-q)>.11f){
       if(cursor>=a.clip.length-.039f){a.Stop();return;}
       a.time=q;if(!a.isPlaying)a.Play();
    }
 }
 public void Score(int state,float time,bool pause,bool action,bool submerged,bool call,bool chart,float dt){
    if(pause)return;
    float wanted=music==2?1:music==1?.43f:0;
    volume=Mathf.MoveTowards(volume,wanted,dt*2.5f);
    duck=Mathf.Lerp(duck,(call?.42f:1)*(chart?.56f:1),1-Mathf.Exp(-dt*(call?14f:2.6f)));
    int n=state==5?4:state==3?5:state==1||state==6?(submerged?3:action?2:1):0;
    for(int j=0;j<tracks.Length;j++){
       var a=tracks[j];if(!a||!a.clip)continue;
       if(j>=4){
          if(n==j)Timed(a,time,volume*(j==5?.94f:.85f),pause,lastMode!=n);
          else if(a.isPlaying)a.Stop();
          continue;
       }
       float gain=j==0?.55f:j==1?.37f:j==2?.49f:.45f;
       float target=n==j?volume*gain*duck:0;
       if(target>0&&!a.isPlaying){a.volume=0;a.Play();}
       float delta=(n>=4||music==0?2.7f:n==j?(call?1.85f:.37f):.44f)*dt;
       a.volume=Mathf.MoveTowards(a.volume,target,delta);
       if(a.volume<=.0001f&&target<=0&&a.isPlaying)a.Stop();
    }
    if(n==4)Timed(storm,time,.71f,pause,lastMode!=4);
    else if(storm.isPlaying)storm.Stop();
    lastMode=n;
 }
 public void Bridge(float drive,bool diving,bool inCabin,bool alert){
    drive=Mathf.Abs(drive);
    motor.volume=0;combat.volume=alert&&!diving?.15f:0;
    surf.volume=diving?.023f:inCabin?.17f:.45f;
    shaft.volume=diving?0:(.13f+.28f*drive)*(inCabin?1:.88f);
    shaft.pitch=.61f+.48f*drive;subDrive.volume=diving?.34f+.31f*drive:0;
    subDrive.pitch=.78f+.31f*drive;
 }
 public void Check(){
    foreach(var a in tracks)Debug.Log("SCORE TEST "+(a.clip?a.clip.name+" "+a.clip.length+"s "+a.clip.channels+" tracks "+a.clip.loadState:"Missing music"));
    foreach(var a in mechanical)if(!a)Debug.LogError("Missing mechanical audio");
    Debug.Log("SCORE TEST main="+music+" active="+lastMode+" mix="+volume+" duck="+duck+" assets="+mechanical.Length);
 }
 AudioSource Make(string id,bool loop=true){
   var a=gameObject.AddComponent<AudioSource>();a.spatialBlend=0;a.clip=Resources.Load<AudioClip>(id);a.loop=loop;a.playOnAwake=false;a.volume=0;if(loop&&a.clip)a.Play();return a;
 }
 public void Init(){surf=Make("Sea");motor=Make("Piston");combat=Make("Fire");voice=Make("Voice",false);gun=Make("Gun",false);bang=Make("Boom",false);
   shaft=Make("Shafts");subDrive=Make("Motors");storm=Make("Gale",false);
   actions=gameObject.AddComponent<AudioSource>();actions.playOnAwake=false;actions.spatialBlend=0;actions.volume=.79f;
   for(int j=0;j<movement.Length;j++)mechanical[j]=Resources.Load<AudioClip>(movement[j]);
   for(int j=0;j<scores.Length;j++){tracks[j]=Make(scores[j],false);tracks[j].loop=j<4;tracks[j].priority=56;}
   voice.priority=32;music=Mathf.Clamp(PlayerPrefs.GetInt("music",2),0,2);volume=music==2?1:music==1?.43f:0;
 }
 public void Gun(){if(!gun.clip)return;gun.volume=.38f;gun.pitch=Random.Range(.94f,1.1f);gun.Play();}
 public void Boom(float v){if(!bang.clip)return;bang.volume=v;bang.pitch=Random.Range(.76f,1.065f);bang.Play();}
 public void Film(bool b){if(b&&voice.clip)voice.Play();else voice.Stop();}
 public void Storm(float power,float time){
    if(time<28.6f){motor.volume=.26f+power*.25f;motor.pitch=.83f+.19f*power+.014f*Mathf.Sin(9*time);
      surf.volume=.34f+power*.59f;combat.volume=0;}
    else{motor.volume=.18f;motor.pitch=.65f;surf.volume=.29f;}
 }
 public void Mix(bool mute,bool pause,int state,float r,float battle,float m){
    AudioListener.volume=mute?0:.78f;AudioListener.pause=pause;shaft.volume=subDrive.volume=0;
    if(state==3&&voice.clip){
       Timed(voice,m,.94f,pause,false);surf.volume=motor.volume=combat.volume=0;return;
    }else if(voice.isPlaying)voice.Stop();
    surf.volume=state==0?.73f:state==1?.25f:state==3?.31f:.035f;
    motor.volume=state==1?.49f:state==3&&m>=40&&m<58?.28f:state==0?.14f:0;
    motor.pitch=state==1?Mathf.Clamp(.42f+r/4500,.47f,1.1f):.94f;
    combat.volume=state==1&&battle>7?.45f:state==3&&m>=58&&m<119?.22f:0;
 }
}
