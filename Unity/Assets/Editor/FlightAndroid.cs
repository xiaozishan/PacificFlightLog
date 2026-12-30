using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
using System.IO;
using System;

public static class FlightAndroid {
    static void SoundBudget(){
        foreach(var file in Directory.GetFiles("Assets/Resources","*.ogg")){
            string id=Path.GetFileNameWithoutExtension(file);
            if(!(id=="Voice"||id=="Homecoming"||id.StartsWith("Music")))continue;
            var clip=AssetImporter.GetAtPath(file.Replace('\\','/')) as AudioImporter;
            if(!clip)continue;
            var current=clip.GetOverrideSampleSettings("Android");
            var format=(id=="Voice"||id=="MusicDocument")?AudioClipLoadType.Streaming:AudioClipLoadType.CompressedInMemory;
            if(clip.ContainsSampleSettingsOverride("Android")&&current.loadType==format)continue;
            var options=clip.defaultSampleSettings;
            options.compressionFormat=AudioCompressionFormat.Vorbis;
            options.quality=.78f;
            options.loadType=format;
            clip.SetOverrideSampleSettings("Android",options);
            clip.SaveAndReimport();
        }
    }
    [MenuItem("TenGo/Build Android")]
    public static void Run(){
        const string scene="Assets/Strait.unity";
        if(!File.Exists(scene))throw new FileNotFoundException(scene);
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))throw new Exception("Android playback engine unavailable");
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)throw new Exception("Launch the build editor with -buildTarget Android");
        var named=NamedBuildTarget.Android;
        PlayerSettings.companyName="Sea Log";
        PlayerSettings.productName="太平洋飞行日志";
        PlayerSettings.SetApplicationIdentifier(named,"com.sealog.pacific.ten1945");
        PlayerSettings.bundleVersion="1.3.0";
        PlayerSettings.Android.bundleVersionCode=130;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=true;
        PlayerSettings.allowedAutorotateToLandscapeRight=true;
        PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)28;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(named,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCompilerConfiguration(named,Il2CppCompilerConfiguration.Release);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(named,ManagedStrippingLevel.Minimal);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3});
        PlayerSettings.Android.useAPKExpansionFiles=false;
        PlayerSettings.Android.forceInternetPermission=false;
        PlayerSettings.Android.forceSDCardPermission=false;
        EditorUserBuildSettings.androidBuildSystem=AndroidBuildSystem.Gradle;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.development=false;
        EditorUserBuildSettings.connectProfiler=false;
        SoundBudget();
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene,true)};
        AssetDatabase.SaveAssets();
        string target=Environment.GetEnvironmentVariable("TENGO_APK")??Path.GetFullPath("../dist/PacificFlightLog_Android.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{scene},locationPathName=target,target=BuildTarget.Android,options=BuildOptions.CompressWithLz4HC
        });
        Debug.Log("ANDROID BUILD "+result.summary.result+" / "+result.summary.totalSize+" bytes");
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Android build not completed");
    }
}
