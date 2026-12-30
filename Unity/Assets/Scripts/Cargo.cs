using UnityEngine;
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;

// The standalone APK is a single archive. Keep its directory in memory and
// inflate just the requested model into a seekable buffer. All of the loaders
// can keep their ordinary random-access readers. No external storage access.
public static class Cargo {
    static FileStream file;
    static ZipArchive content;
    static readonly Dictionary<string,string> aliases=new Dictionary<string,string>(StringComparer.Ordinal);
    public static string TextureKey(string path){
        if(aliases.Count==0)return null;
        var name=Path.GetFileName(path);
        return aliases.TryGetValue(name,out string entry)?entry:name;
    }
    static string Entry(string path){
        string name=Path.GetFileName(path);
        if(name==""||name.Contains("..")||name.Contains("\\")||name.Contains("/"))throw new InvalidDataException("Asset path");
        return "assets/"+(aliases.TryGetValue(name,out var mapped)?mapped:name);
    }
    public static void OpenPackage(string package){
        Close();file=new FileStream(package,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.RandomAccess);
        content=new ZipArchive(file,ZipArchiveMode.Read,true);
        if(Has("MobileAliases.txt")){
            foreach(string pair in ReadText("MobileAliases.txt").Split('\n')){
                if(string.IsNullOrWhiteSpace(pair))continue;
                var col=pair.Trim().Split('\t');
                if(col.Length!=2||!col[0].EndsWith(".png")||!col[1].EndsWith(".png")||Path.GetFileName(col[0])!=col[0]||Path.GetFileName(col[1])!=col[1]||!Has(col[1]))throw new InvalidDataException("Texture reference");
                aliases.Add(col[0],col[1]);
            }
        }
    }
    public static void Init(){
#if UNITY_ANDROID && !UNITY_EDITOR
        OpenPackage(Application.dataPath);
#else
        string test=Sortie.Switch("apktest");
        if(!string.IsNullOrEmpty(test))OpenPackage(test);
#endif
        if(content!=null){
            Debug.Log("APK CHECK "+content.Entries.Count+" packaged files");
            if(!Has("yamato.json")||!Has("f4u.bin")||!Has("Coast.bin"))throw new InvalidDataException("Incomplete flight assets");
        }
    }
    public static void Close(){aliases.Clear();content?.Dispose();content=null;file?.Dispose();file=null;}
    public static bool Has(string path)=>content==null?File.Exists(path):content.GetEntry(Entry(path))!=null;
    public static byte[] Bytes(string path){
        if(content==null)return File.ReadAllBytes(path);
        var e=content.GetEntry(Entry(path))??throw new FileNotFoundException(Entry(path));
        if(e.Length<1||e.Length>128L*1024*1024)throw new InvalidDataException(Entry(path));
        byte[] data=new byte[checked((int)e.Length)];
        using(var src=e.Open()){
            int offset=0;
            while(offset<data.Length){
                int n=src.Read(data,offset,data.Length-offset);
                if(n<=0)throw new EndOfStreamException(Entry(path));
                offset+=n;
            }
        }
        return data;
    }
    public static Stream Open(string path)=>content==null?(Stream)File.OpenRead(path):BufferOf(Bytes(path));
    static MemoryStream BufferOf(byte[] data)=>new MemoryStream(data,0,data.Length,false,true);
    public static string ReadText(string path){
        if(content==null)return File.ReadAllText(path);
        using(var rd=new StreamReader(Open(path),Encoding.UTF8,true))return rd.ReadToEnd();
    }
}
