using System;
using System.Linq;
using System.Reflection;
using SunfallHaven.Environment;
using SunfallHaven.Interaction;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

// Local scene Play Mode test, triggered explicitly from the editor.
[InitializeOnLoad]
public static class PredatorBiteCheck
{
    const string Prefix = "Local.BiteCheck.";
    const string Asset = "Assets/SunfallUI/Editor/PredatorBiteCheck.cs";
    static BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
    static string[] stringKeys = { "Sunfall_LastScene", "Sunfall_CollectedItems" };
    static string completedKey = "Sunfall_JourneyCompleted";
    static JunglePredator animal;
    static JungleHunt hunt;
    static CharacterController pc;
    static int species, phase;
    static bool placed, done;
    static Vector3 retreat;
    static double deadline, nextLog;
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, fields).GetValue(obj);
    static void Log(string message) => Debug.Log("[SunfallBiteTest] " + message);
    static PredatorBiteCheck() { EditorApplication.playModeStateChanged += OnMode; }

    [MenuItem("Tools/Test Predator Bite Contact")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetString(Prefix+"original",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        foreach(var key in stringKeys) {
            SessionState.SetBool(Prefix+"exists"+key,PlayerPrefs.HasKey(key));
            SessionState.SetString(Prefix+key,PlayerPrefs.GetString(key));
        }
        SessionState.SetBool(Prefix+"exists"+completedKey,PlayerPrefs.HasKey(completedKey));
        SessionState.SetInt(Prefix+completedKey,PlayerPrefs.GetInt(completedKey));
        SessionState.SetBool(Prefix+"active",true);
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Jungle_Work.unity");
        Log("Starting gameplay check");
        EditorApplication.EnterPlaymode();
    }
    [MenuItem("Tools/Remove Temporary Bite Check")]
    static void Remove() { if (!EditorApplication.isPlayingOrWillChangePlaymode) AssetDatabase.DeleteAsset(Asset); }
    static void OnMode(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(Prefix+"active",false)) return;
        if (change==PlayModeStateChange.EnteredEditMode) {
            string path=SessionState.GetString(Prefix+"original", "");
            EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            foreach(var key in stringKeys) {
                if (SessionState.GetBool(Prefix+"exists"+key,false)) PlayerPrefs.SetString(key,SessionState.GetString(Prefix+key,""));
                else PlayerPrefs.DeleteKey(key);
            }
            if (SessionState.GetBool(Prefix+"exists"+completedKey,false)) PlayerPrefs.SetInt(completedKey,SessionState.GetInt(Prefix+completedKey,0));
            else PlayerPrefs.DeleteKey(completedKey);
            PlayerPrefs.Save();
            SessionState.SetBool(Prefix+"active",false);
            EditorApplication.update -= Tick;
        }
        if (change==PlayModeStateChange.EnteredPlayMode) {
            phase=species=0; placed=done=false; deadline=EditorApplication.timeSinceStartup+85;
            EditorApplication.update+=Tick;
        }
    }
    static void MovePlayer(Vector3 target) {
        pc.enabled=false; pc.transform.position=target+Vector3.up*0.06f; pc.enabled=true;
        Physics.SyncTransforms();
    }
    static bool Okay(Vector3 p) {
        MovePlayer(p);
        return !TrapWhiteTree.Shelters(pc.transform) && !hunt.OnCrate() &&
            !hunt.Hideouts.Any(t=>Vector3.ProjectOnPlane(t.transform.position-p,Vector3.up).sqrMagnitude < 85);
    }
    static void Place()
    {
        hunt=Object.FindFirstObjectByType<JungleHunt>();
        if (!hunt || !hunt.Player) return;
        var animals=Object.FindObjectsByType<JunglePredator>(FindObjectsSortMode.None);
        if (animals.Length!=2) return;
        animal=animals.Single(a=>Field<bool>(a,"wolf")==(species==0));
        pc=hunt.Player;
        var ai=animal.GetComponent<NavMeshAgent>();
        if (!ai.isOnNavMesh) return;
        var other=animals.Single(a=>a!=animal);
        other.enabled=false;
        if (other.GetComponent<NavMeshAgent>().isOnNavMesh) other.GetComponent<NavMeshAgent>().isStopped=true;
        foreach(var c in pc.GetComponents<MonoBehaviour>()) if (c.GetType().Name=="PlayerController") c.enabled=false;
        other.GetComponent<NavMeshAgent>().enabled=false;
        other.gameObject.SetActive(false);
        other.transform.position=animal.transform.position+Vector3.right*500;
        var start=animal.transform.position;
        for (int ring=0; ring<4; ring++)
        for (int i=0; i<24; i++) {
            Vector3 dir=Quaternion.Euler(0,15*i,0)*Vector3.forward;
            Vector3 origin=start+Vector3.Cross(Vector3.up,dir)*ring*9;
            if(!NavMesh.SamplePosition(origin,out var a,3,1) || !NavMesh.SamplePosition(a.position+dir*16,out var b,2,1)
                || !NavMesh.SamplePosition(a.position+dir*26,out var c,2,1) || NavMesh.Raycast(a.position,c.position,out var _,1)
                || !Okay(c.position) || !Okay(b.position) || hunt.TrunkBlocks(a.position,c.position)
                || Vector3.Distance(other.transform.position,a.position)<17) continue;
            ai.Warp(a.position); animal.transform.SetPositionAndRotation(a.position,Quaternion.LookRotation(dir));
            retreat=c.position; placed=true;
            Log("Testing "+animal.name+" starting at "+Vector3.Distance(pc.transform.position,animal.transform.position).ToString("F2")+" units.");
            return;
        }
        throw new Exception("No clear test lane near "+animal.name);
    }
    static float SurfaceGap()
    {
        Bounds bounds=pc.bounds; Vector3 center=bounds.center;
        float r=Mathf.Min(bounds.extents.x,bounds.extents.z);
        var hip=Field<Transform>(animal,"hips"); var left=Field<Transform>(animal,"leftShoulder"); var right=Field<Transform>(animal,"rightShoulder");
        if(hip && left && right){center.x=hip.position.x;center.z=hip.position.z;r=Mathf.Min(r,(left.position-right.position).magnitude/2);}
        Vector3 toward=Vector3.ProjectOnPlane(center-animal.transform.position,Vector3.up).normalized;
        return (float)typeof(JunglePredator).GetMethod("PoseGap",fields).Invoke(animal,new object[]{center,r,bounds.extents.y,toward});
    }
    static void Tick()
    {
        if(done || !EditorApplication.isPlaying) return;
        try {
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Timed out at "+species+"/"+phase);
            if(!placed){Place();return;}
            if(!animal) {
                if(phase!=3) throw new Exception("Scene restarted without a verified contact");
                Log("Jungle reloaded after "+(species==0?"wolf":"bear")+" hit");
                if(++species==2){End("PASS both hunters, dodge/contact/restart");return;}
                phase=0;placed=false;deadline=EditorApplication.timeSinceStartup+70;return;
            }
            string state=Field<object>(animal,"state").ToString();
            bool defeat=Field<bool>(hunt,"restarting");
            if (EditorApplication.timeSinceStartup>=nextLog) {
                nextLog=EditorApplication.timeSinceStartup+4;
                var ai=animal.GetComponent<NavMeshAgent>();
                var head=animal.GetComponentsInChildren<Transform>().First(t=>t.name=="Bip01 Head" || t.name=="JawEnd_M");
                var skin=animal.GetComponentInChildren<SkinnedMeshRenderer>();
                var hip=Field<Transform>(animal,"hips");
                var pinfo=" cc="+pc.bounds.extents.ToString("F2")+" hipOffset="+(hip? (hip.position-pc.transform.position).ToString("F2") : "none")+" headOffset="+(head.position-animal.transform.position).ToString("F2")+" renderSize="+skin.bounds.size.ToString("F2")+" skinScale="+skin.transform.lossyScale.ToString("F2")+" footprint="+Field<float>(animal,"footprint")+" visualShift="+Field<Transform>(animal,"visual").localPosition.ToString("F2")+" path="+ai.pathStatus+" remaining="+ai.remainingDistance+" blocked="+hunt.TrunkBlocks(animal.transform.position,pc.bounds.center)+" onCrate="+hunt.OnCrate()+" clear="+typeof(JunglePredator).GetMethod("HasClearBitePath",fields).Invoke(animal,new object[]{pc.bounds.center})+" direction="+Vector3.Dot(animal.transform.forward,(pc.transform.position-animal.transform.position).normalized);
                Log(pinfo);
                Log(animal.name+" phase="+phase+" "+state+" surfaceGap="+SurfaceGap()+" distance="+Vector3.Distance(pc.transform.position,animal.transform.position)+" timeScale="+Time.timeScale);
            }
            if (phase<2 && defeat) throw new Exception("Unexpected defeat before actual contact after dodge; phase "+phase);
            if (phase==0 && state=="Attacking") {
                MovePlayer(retreat); float gap=SurfaceGap(); if(gap<4f) throw new Exception("Test dodge too short: "+gap);
                phase=1;Log("Dodged "+animal.name+" during wind-up, visible gap "+gap.ToString("F2"));return;
            }
            if(phase==1 && state=="Hunting"){phase=2;Log("PASS escaped attack");return;}
            if(phase==2 && defeat){
                float gap=SurfaceGap();
                if(!float.IsFinite(gap) || gap>0.085f) throw new Exception("Defeat with mesh gap "+gap);
                Log("PASS real hit gap="+gap.ToString("F3")+" attackAudio="+animal.AttackPlaying);
                phase=3;
            }
        } catch(Exception e) {End("FAIL "+e);}
    }
    static void End(string message) { done=true; Log(message); EditorApplication.ExitPlaymode(); }
}
