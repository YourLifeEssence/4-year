using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_STANDALONE_WIN
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEditor.XR.Management;
#endif

public static class FittingBuild
{
    const string ScenePath = "Assets/Northlight.unity";

    [MenuItem("Northlight/Prepare fitting scene")]
    public static void Prepare()
    {
        PlayerSettings.productName="Northlight";
        PlayerSettings.companyName="Atelier";
        PlayerSettings.runInBackground=true;
#if UNITY_ANDROID
        var scene=EditorSceneManager.OpenScene("Assets/Lab3/Scenes/GestureAR.unity");
        var fitting=UnityEngine.Object.FindFirstObjectByType<ImageTracker>().gameObject.AddComponent<FittingAR>();
        Mesh Detail(PrimitiveType type)
        {
            var obj=GameObject.CreatePrimitive(type);
            var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(obj);
            return mesh;
        }
        fitting.cubeMesh=Detail(PrimitiveType.Cube);
        fitting.sphereMesh=Detail(PrimitiveType.Sphere);
        PlayerSettings.bundleVersion="1.1.0";
        PlayerSettings.Android.bundleVersionCode=2;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.minor.northlight.fitting");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        EditorUserBuildSettings.buildAppBundle=false;
#else
        var scene=EditorSceneManager.OpenScene(VrLabSetup.ScenePath(6));
        var room=new GameObject("Northlight showroom").AddComponent<FittingRoom>();
        room.model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab2/Prefabs/Mannequin.prefab");
        if(!room.model) throw new Exception("Mannequin missing");
        foreach(var root in scene.GetRootGameObjects())
        {
            if(root.GetComponent<XRDeviceSimulator>()) room.simulator=root;
            else if(root.name=="XR Origin (VR)") room.origin=root;
            else if(root.name=="XR Interaction Manager" || root.name=="Event System" || root==room.gameObject) continue;
            else { UnityEngine.Object.DestroyImmediate(root); continue; }
            root.SetActive(false);
        }
        if(!room.origin || !room.simulator) throw new Exception("XR setup incomplete");
        var settings=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
        if(settings){ settings.InitManagerOnStart=false; EditorUtility.SetDirty(settings); }
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.minor.northlight.room");
#endif
        if(!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets","Resources");
        const string matPath="Assets/Resources/Accent.mat";
        if(!AssetDatabase.LoadAssetAtPath<Material>(matPath))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Unlit")),matPath);
        if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Scene save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Northlight/Build")]
    public static void Run()
    {
        Prepare();
#if UNITY_ANDROID
        VerifyFitting.Run();
        const string output="Builds/Northlight.apk";
#else
        const string output="Builds/Windows/Northlight.exe";
#endif
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{ScenePath}, target=EditorUserBuildSettings.activeBuildTarget, locationPathName=output });
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Build failed: "+report.summary.result);
        Debug.Log("NORTHLIGHT OK "+output);
    }
}

