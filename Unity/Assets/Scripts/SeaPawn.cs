using System;
using UnityEngine;
using static UnityEngine.Mathf;

// A station change affects control ownership, never the simulated unit.
// Hull numbers index the same set as NavalDrive and GunBattery. Aircraft
// keep a single Flight object even when we swap in a detailed cockpit.
public sealed class SeaPawn {
    public int number,hull=-1;
    public string id,label;
    public Transform tr;
    public bool japanese;
    public Vector3 velocity;
    public NavalDrive drive;
    public GunBattery battery;
    public Flight pilot;
    public Rig body;
    public Rig exterior,interior;
    public ScoutCockpit instruments;
    public bool detailed,mobile,moored,neutral,sailing;
    public float hp=1,water,fire;
    public bool Alive=>hp>0 && water<1 && tr && tr.gameObject.activeSelf;
    public bool Air=>hull<0;
    public bool Sub=>hull==25||hull==26;
    public bool Carrier=>hull>=10&&hull<=21||hull==29||hull==30;
    public float Length=>Air?(id=="b25b"||id=="b25d"?16.13f:id=="mariner"?24.33f:id=="jake"?11.3f:id=="kate"?10.3f:id=="tbm"?12.48f:id=="sb2c"?11.18f:10.21f):drive!=null?drive.length:100;
    public float Beam=>Air?(id=="mariner"?35.97f:id=="jake"?14.5f:pilot!=null?pilot.span:12.5f):drive!=null?drive.beam:12;
    public int ready=1023,selectedTube,reloadIndex,side,count,mode,flightNo;
    public readonly float[] tubeTimes=new float[10];
    public Transform[] tubes;
    public Transform scope,bridge;
    public float clock,wait,nextGoal,nextAttack,dropTimer,guns,rocketTime,deadAt,oldCourse,heading,homeSpeed,depthHold;
    public float gear=1,flaps,turnLimit=1,attackTime,torpCD,load,hitShake;
    public bool gearDown,hasRadar,armed,away,coasting;
    public Vector3 goal,origin,anchor,lossVector,offset,airAim;
    public Quaternion lossPose;
    public SeaPawn target,watch;
    public float[] mountDelays;
    public Transform[] screws;
    public Vector3 Pos=>tr.position;
    public void Orders(float value){
        if(drive==null)return;
        drive.port=drive.starboard=Clamp(value,-1,1);
    }
    public void Hide(){
        if(tr)tr.gameObject.SetActive(false);
        if(interior!=null)interior.obj.SetActive(false);
        if(exterior!=null)exterior.obj.SetActive(false);
    }
}
