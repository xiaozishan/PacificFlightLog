using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using UnityEngine.Rendering;
public static class ShipBuild {
 [MenuItem("TenGo/Build Windows")]
 public static void Run(){
    PlayerSettings.bundleVersion="1.3.0";
    PlayerSettings.companyName="Sea Log";
    PlayerSettings.SplashScreen.show=false;
    PlayerSettings.productName="TEN-GO 1945";
    PlayerSettings.colorSpace=ColorSpace.Linear;
    PlayerSettings.runInBackground=true;
    PlayerSettings.allowFullscreenSwitch=true;
    PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
    PlayerSettings.resizableWindow=true;
    PlayerSettings.defaultScreenWidth=1600;
    PlayerSettings.defaultScreenHeight=900;
    PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
    PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
    PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.Disabled);
    const string path="Assets/Strait.unity";
    if(!File.Exists(path)){
       var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
       new GameObject("Ten-Go • East China Sea",typeof(Sortie));
       EditorSceneManager.SaveScene(sc,path);
    }
    EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
    AssetDatabase.SaveAssets();
    var destination=Path.GetFullPath("../dist/TenGo/TenGo.exe");
    var report=BuildPipeline.BuildPlayer(new[]{path},destination,BuildTarget.StandaloneWindows64,BuildOptions.None);
    Debug.Log("WINDOWS BUILD "+report.summary.result+" / "+report.summary.totalSize+" bytes");
    if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Player build failed");
 }
}
