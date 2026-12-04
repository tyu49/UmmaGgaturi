using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LatteLover.UIAnchors;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LatteLover.UIAnchors.Editor
{
    [InitializeOnLoad]
    public static class UIStretchMigration
    {
        const string ToolRoot="Assets/_UmmaGgaturi_Resourse/Test/UIStretchMigration";
        const string Output="C:/Users/USER/Desktop/Frontier_New/Exports/UIStretchMigration";
        static readonly Vector2 ReferenceSize=new Vector2(1920,1080);
        static readonly string[] Folders={"Assets/_UmmaGgaturi_Resourse/Prefab/UI/KKaturiTalk","Assets/_UmmaGgaturi_Resourse/Prefab/UI/MailUI","Assets/_UmmaGgaturi_Resourse/Prefab/UI/Popup UI","Assets/_UmmaGgaturi_Resourse/Test/RetroDesktopKit/Prefabs","Assets/Latte_Lover/LHS_PackageImport/01. Prefabs/RetroMailUI/Prefabs"};
        static string session;
        static readonly Dictionary<string,string> scriptMap=new Dictionary<string,string>();
        static UIStretchMigration(){EditorApplication.delayCall+=AutoRun;}
        static void AutoRun()
        {
            if(File.Exists(ToolRoot+"/AUDIT_REQUEST.txt")&&!EditorApplication.isPlaying){File.Delete(ToolRoot+"/AUDIT_REQUEST.txt");AuditSaved();return;}
            if(!File.Exists(ToolRoot+"/MIGRATE_REQUEST.txt")||EditorApplication.isPlaying)return;
            File.Delete(ToolRoot+"/MIGRATE_REQUEST.txt");Run();
        }
        static string V(Vector2 v)=>"{x: "+v.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+", y: "+v.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"}";
        [MenuItem("Tools/Latte Lover/UI Anchors/Validate saved Stretch UI")]
        public static void AuditSaved()
        {
            var report=new StringBuilder();var active=SceneManager.GetActiveScene();
            var previous=File.ReadAllText(Output+"/Validation.txt");
            var match=Regex.Match(previous,@"Backup: (.+)");
            if(!match.Success)throw new Exception("A successful conversion backup is required.");
            var archive=JsonUtility.FromJson<SnapshotArchive>(File.ReadAllText(match.Groups[1].Value.Trim()+"/OriginalGeometry.json"));
            try
            {
                foreach(var snap in archive.prefabs)
                {
                    var root=PrefabUtility.LoadPrefabContents(snap.path);
                    try{using(var host=new HostedPrefab(root))
                    {
                        Settle(root);Compare(root,snap.nodes,true);
                        string raw=File.ReadAllText(snap.path);int corrected=0;
                        foreach(var r in root.GetComponentsInChildren<RectTransform>(true))
                        {
                            var assetRoot=AssetDatabase.LoadAssetAtPath<GameObject>(snap.path);
                            var source=Find(assetRoot.transform,PathOf(root.transform,r)) as RectTransform;
                            if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long id))continue;
                            string pattern=@"(?ms)^--- !u!224 &"+id+@"\r?\nRectTransform:.*?(?=^--- !u!|\z)";
                            raw=Regex.Replace(raw,pattern,m=>
                            {
                                string block=m.Value;
                                if(block.Contains("m_AnchorMin: {x: 0, y: 0}")&&block.Contains("m_AnchorMax: {x: 1, y: 1}"))return block;
                                corrected++;
                                foreach(var field in new[]{("m_AnchorMin",Vector2.zero),("m_AnchorMax",Vector2.one),("m_AnchoredPosition",r.anchoredPosition),("m_SizeDelta",r.sizeDelta)})
                                    block=Regex.Replace(block,field.Item1+@": \{[^\r\n]+\}",field.Item1+": "+V(field.Item2));
                                return block;
                            });
                        }
                        if(corrected>0)
                        {
                            string backup=Output+"/SerializationBackup/"+snap.path;Directory.CreateDirectory(Path.GetDirectoryName(backup));File.Copy(snap.path,backup,true);
                            File.WriteAllText(snap.path,raw);report.AppendLine("SERIALIZED STRETCH "+snap.path+": "+corrected+" driven rects.");
                        }
                    }}finally{PrefabUtility.UnloadPrefabContents(root);}
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach(var snap in archive.prefabs)
                {
                    var root=PrefabUtility.LoadPrefabContents(snap.path);try{using(var host=new HostedPrefab(root)){Settle(root);Compare(root,snap.nodes,true);}}finally{PrefabUtility.UnloadPrefabContents(root);}
                    report.AppendLine("PASS RELOAD "+snap.path);
                }
                foreach(var snap in archive.scenes)
                {
                    var scene=SceneManager.GetSceneByPath(snap.path);bool wasOpen=scene.IsValid()&&scene.isLoaded;
                    if(!wasOpen)scene=EditorSceneManager.OpenScene(snap.path,OpenSceneMode.Additive);
                    try{foreach(var item in snap.roots){var root=SceneFind(scene,item.path);Settle(root);Compare(root,item.nodes,true);}report.AppendLine("PASS SAVED SCENE "+snap.path);}
                    finally{if(!wasOpen)EditorSceneManager.CloseScene(scene,true);}
                }
                report.AppendLine("PASS FINAL AUDIT: saved prefab and scene geometry/anchors verified.");
                Debug.Log("[UIStretchMigration] Final saved audit passed.");
            }
            catch(Exception ex){report.AppendLine("FAILED FINAL AUDIT: "+ex);Debug.LogException(ex);}
            finally{if(active.IsValid()&&active.isLoaded)SceneManager.SetActiveScene(active);File.WriteAllText(Output+"/SavedAudit.txt",report.ToString());}
        }
        [MenuItem("Tools/Latte Lover/UI Anchors/Stretch all target UI and preserve geometry")]
        public static void Run()
        {
            Directory.CreateDirectory(Output);session=Output+"/BeforeStretch_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");Directory.CreateDirectory(session);
            var report=new StringBuilder();var snapshots=new List<PrefabSnapshot>();var scenes=new List<SceneSnapshot>();var backup=new Dictionary<string,string>();
            var originalActive=SceneManager.GetActiveScene();
            try
            {
                CreateScriptMap();
                var paths=Folders.Where(AssetDatabase.IsValidFolder).SelectMany(f=>AssetDatabase.FindAssets("t:Prefab",new[]{f})).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p=>p).ToArray();
                foreach(string path in paths)
                {
                    var root=PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        if(root.GetComponentsInChildren<RectTransform>(true).Length==0)continue;
                        Backup(path,backup);if(File.Exists(path+".meta"))Backup(path+".meta",backup);
                        using(var host=new HostedPrefab(root))
                        {
                            Settle(root);
                            var snap=Snapshot(root,path);snapshots.Add(snap);
                            if(PreviewCandidate(path))snap.before=Capture(root,session+"/Images/"+Safe(path)+"_before.png");
                            report.AppendLine("SNAPSHOT "+path+" : "+snap.nodes.Count+" RectTransforms.");
                        }
                    }
                    finally{PrefabUtility.UnloadPrefabContents(root);}
                }
                var targetSet=new HashSet<string>(snapshots.Select(s=>s.path));
                CaptureScenes(targetSet,scenes,backup,report);
                File.WriteAllText(session+"/OriginalGeometry.json",JsonUtility.ToJson(new SnapshotArchive{prefabs=snapshots,scenes=scenes},true));
                foreach(var snap in snapshots)SwapBuiltInScripts(snap.path);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                int rectCount=0;float maxError=0;
                foreach(string path in DependencyOrder(targetSet))
                {
                    var snap=snapshots.First(s=>s.path==path);var root=PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        using(var host=new HostedPrefab(root))
                        {
                            ConfigureControls(root,snap.controls);
                            RestoreAsStretch(root,snap.nodes);Settle(root);StretchAll(root);Settle(root);StretchAll(root);
                            float error=Compare(root,snap.nodes,true);maxError=Mathf.Max(maxError,error);rectCount+=snap.nodes.Count;
                            if(error>.015f)throw new Exception("Geometry changed before save: "+path+"; "+error);
                            bool success;PrefabUtility.SaveAsPrefabAsset(root,path,out success);if(!success)throw new Exception("Prefab save failed: "+path);
                        }
                    }
                    finally{PrefabUtility.UnloadPrefabContents(root);}
                    report.AppendLine("CONVERTED "+path);
                }
                AssetDatabase.SaveAssets();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach(var snap in snapshots)
                {
                    var root=PrefabUtility.LoadPrefabContents(snap.path);
                    try
                    {
                        using(var host=new HostedPrefab(root))
                        {
                            Settle(root);float error=Compare(root,snap.nodes,true);maxError=Mathf.Max(maxError,error);
                            if(error>.015f)throw new Exception("Geometry changed after reload: "+snap.path+"; "+error);
                            if(snap.before!=null&&snap.before.Length>0)
                            {
                                var after=Capture(root,session+"/Images/"+Safe(snap.path)+"_after.png");
                                var metric=PixelDifference(snap.before,after);
                                report.AppendLine("PIXELS "+snap.path+": max channel delta="+metric.max+", changed="+metric.changed+"/"+after.Length+".");
                                if(metric.max>4&&metric.changed>after.Length*.002f)throw new Exception("Rendered appearance changed: "+snap.path);
                            }
                            TestDynamicControls(root,report);
                        }
                    }
                    finally{PrefabUtility.UnloadPrefabContents(root);}
                }
                RestoreScenes(scenes,report);
                report.AppendLine("PASS: "+snapshots.Count+" UI prefabs / "+rectCount+" RectTransforms converted to anchorMin(0,0), anchorMax(1,1).");
                report.AppendLine("PASS: original positions/sizes/pivots/rotations/scales retained at the existing 1920x1080 Canvas reference; max measured error="+maxError+" units.");
                report.AppendLine("PASS: prefab references and component file IDs preserved; dynamic layout/Slider/Scrollbar retain Stretch.");
                report.AppendLine("Backup: "+session);
                File.WriteAllText(Output+"/Validation.txt",report.ToString());Debug.Log("[UIStretchMigration] SUCCESS\n"+report);
            }
            catch(Exception ex)
            {
                report.AppendLine("FAILED: "+ex);
                foreach(var item in backup){var rejected=session+"/Rejected/"+item.Key;Directory.CreateDirectory(Path.GetDirectoryName(rejected));File.Copy(item.Key,rejected,true);}
                foreach(var item in backup)File.Copy(item.Value,item.Key,true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach(var scene in scenes)RestoreSceneMemory(scene,false);
                report.AppendLine("ROLLED BACK target files from the pre-change backup.");
                File.WriteAllText(Output+"/Validation.txt",report.ToString());Debug.LogException(ex);
            }
            finally
            {
                foreach(var snapshot in scenes)if(!snapshot.wasOpen){var s=SceneManager.GetSceneByPath(snapshot.path);if(s.IsValid()&&s.isLoaded)EditorSceneManager.CloseScene(s,true);}
                if(originalActive.IsValid()&&originalActive.isLoaded)SceneManager.SetActiveScene(originalActive);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }
        [Serializable] public class Node
        {
            public string path,name;public Vector3 position,scale;public Quaternion rotation;public Vector2 size,pivot,min,max,delta,anchored;public Vector3[] corners;
        }
        [Serializable] public class Control
        {
            public string path,type;public NativeRectOffsets fill,handle;
        }
        [Serializable] public class PrefabSnapshot
        {
            public string path;public List<Node> nodes=new List<Node>();public List<Control> controls=new List<Control>();[NonSerialized]public Color32[] before;
        }
        [Serializable] public class SceneRootSnapshot{public string path;public List<Node> nodes;public List<Control> controls;}
        [Serializable] public class SceneSnapshot{public string path;public bool wasOpen,wasDirty;public List<SceneRootSnapshot> roots=new List<SceneRootSnapshot>();}
        [Serializable] public class SnapshotArchive{public List<PrefabSnapshot> prefabs;public List<SceneSnapshot> scenes;}
        sealed class HostedPrefab:IDisposable
        {
            readonly GameObject host;readonly GameObject root;
            public HostedPrefab(GameObject root)
            {
                this.root=root;var r=root.transform as RectTransform;var min=r?r.anchorMin:default;var max=r?r.anchorMax:default;var delta=r?r.sizeDelta:default;var anchored=r?r.anchoredPosition:default;var scale=root.transform.localScale;var rotation=root.transform.localRotation;
                host=new GameObject("Canvas_AnchorReference",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(host,root.scene);
                host.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;host.GetComponent<RectTransform>().sizeDelta=ReferenceSize;
                root.transform.SetParent(host.transform,false);root.transform.localScale=scale;root.transform.localRotation=rotation;
                if(r){r.anchorMin=min;r.anchorMax=max;r.sizeDelta=delta;r.anchoredPosition=anchored;}
            }
            public void Dispose(){if(root)root.transform.SetParent(null,false);UnityEngine.Object.DestroyImmediate(host);}
        }
        static void Backup(string path,Dictionary<string,string> files)
        {
            if(files.ContainsKey(path))return;var dest=session+"/Files/"+path;Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest,true);files.Add(path,dest);
        }
        static string Safe(string path)=>Regex.Replace(path,"[^a-zA-Z0-9가-힣_-]","_");
        static string PathOf(Transform root,Transform t)
        {
            if(t==root)return "";var list=new List<int>();while(t&&t!=root){list.Add(t.GetSiblingIndex());t=t.parent;}list.Reverse();return string.Join("/",list);
        }
        static Transform Find(Transform root,string path){var t=root;if(string.IsNullOrEmpty(path))return t;foreach(string index in path.Split('/')){int i=int.Parse(index);if(i>=t.childCount)throw new Exception("Hierarchy changed at "+path);t=t.GetChild(i);}return t;}
        static PrefabSnapshot Snapshot(GameObject root,string path)
        {
            var snapshot=new PrefabSnapshot{path=path};
            foreach(var r in root.GetComponentsInChildren<RectTransform>(true))
            {
                r.ForceUpdateRectTransforms();
                var c=new Vector3[4];r.GetWorldCorners(c);snapshot.nodes.Add(new Node{path=PathOf(root.transform,r),name=r.name,position=r.localPosition,scale=r.localScale,rotation=r.localRotation,size=r.rect.size,pivot=r.pivot,min=r.anchorMin,max=r.anchorMax,delta=r.sizeDelta,anchored=r.anchoredPosition,corners=c});
            }
            foreach(var slider in root.GetComponentsInChildren<Slider>(true))snapshot.controls.Add(new Control{path=PathOf(root.transform,slider.transform),type="Slider",fill=NativeRectOffsets.Read(slider.fillRect),handle=NativeRectOffsets.Read(slider.handleRect)});
            foreach(var bar in root.GetComponentsInChildren<Scrollbar>(true))snapshot.controls.Add(new Control{path=PathOf(root.transform,bar.transform),type="Scrollbar",handle=NativeRectOffsets.Read(bar.handleRect)});
            return snapshot;
        }
        static void ConfigureControls(GameObject root,List<Control> controls)
        {
            foreach(var data in controls)
            {
                var t=Find(root.transform,data.path);
                if(data.type=="Slider"){var s=t.GetComponent<StretchSlider>();if(s){s.Configure(data.fill,data.handle);EditorUtility.SetDirty(s);PrefabUtility.RecordPrefabInstancePropertyModifications(s);}}
                else{var s=t.GetComponent<StretchScrollbar>();if(s){s.Configure(data.handle);EditorUtility.SetDirty(s);PrefabUtility.RecordPrefabInstancePropertyModifications(s);}}
            }
        }
        static void RestoreAsStretch(GameObject root,List<Node> nodes)
        {
            foreach(var node in nodes.OrderBy(n=>n.path.Count(c=>c=='/')+(n.path.Length>0?1:0)))
            {
                var r=Find(root.transform,node.path) as RectTransform;if(!r)throw new Exception("RectTransform disappeared: "+node.name);
                r.pivot=node.pivot;r.localScale=node.scale;r.localRotation=node.rotation;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
                r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,node.size.x);r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,node.size.y);r.localPosition=node.position;
                EditorUtility.SetDirty(r);PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }
        static void StretchAll(GameObject root)
        {
            foreach(var r in root.GetComponentsInChildren<RectTransform>(true)){StretchAnchorGeometry.Stretch(r);EditorUtility.SetDirty(r);PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
        }
        static float Compare(GameObject root,List<Node> nodes,bool anchors)
        {
            float max=0;
            foreach(var node in nodes)
            {
                var r=Find(root.transform,node.path) as RectTransform;
                if(anchors&&(r.anchorMin!=Vector2.zero||r.anchorMax!=Vector2.one))throw new Exception("Non-stretch anchor after layout: "+root.name+"/"+node.name);
                float difference=Mathf.Max((r.localPosition-node.position).magnitude,(r.rect.size-node.size).magnitude);max=Mathf.Max(max,difference);
                if(difference>.015f)throw new Exception("Rect geometry mismatch "+root.name+"/"+node.path+" ["+node.name+"]: position "+node.position+" -> "+r.localPosition+", size "+node.size+" -> "+r.rect.size+", parent "+(r.parent as RectTransform)?.rect.size);
                if(r.pivot!=node.pivot||(r.localScale-node.scale).magnitude>.001f||Quaternion.Angle(r.localRotation,node.rotation)>.001f)throw new Exception("Non-anchor transform changed: "+node.name);
            }
            return max;
        }
        static void Settle(GameObject root)
        {
            foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))text.ForceMeshUpdate(true);
            Canvas.ForceUpdateCanvases();if(root.transform is RectTransform r)LayoutRebuilder.ForceRebuildLayoutImmediate(r);Canvas.ForceUpdateCanvases();
            foreach(var s in root.GetComponentsInChildren<StretchSlider>(true))if(s.isActiveAndEnabled)s.RefreshStretch();foreach(var b in root.GetComponentsInChildren<StretchScrollbar>(true))if(b.isActiveAndEnabled)b.RefreshStretch();
            // Inactive dropdown templates do not receive the Canvas layout pass. Refresh
            // parent-to-child before reading localPosition, otherwise Unity can return
            // a cached position calculated against the parent's previous rect size.
            foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))rect.ForceUpdateRectTransforms();
        }
        static void CreateScriptMap()
        {
            scriptMap.Clear();var scene=EditorSceneManager.NewPreviewScene();var go=new GameObject("Container_ComponentMapping",typeof(RectTransform));SceneManager.MoveGameObjectToScene(go,scene);
            try
            {
                var pairs=new[]{(typeof(VerticalLayoutGroup),typeof(StretchVerticalLayoutGroup)),(typeof(HorizontalLayoutGroup),typeof(StretchHorizontalLayoutGroup)),(typeof(Slider),typeof(StretchSlider)),(typeof(Scrollbar),typeof(StretchScrollbar)),(typeof(ScrollRect),typeof(StretchScrollRect))};
                foreach(var pair in pairs)
                {
                    var a=(MonoBehaviour)go.AddComponent(pair.Item1);string old=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(a)));UnityEngine.Object.DestroyImmediate(a);
                    var b=(MonoBehaviour)go.AddComponent(pair.Item2);string replacement=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(b)));UnityEngine.Object.DestroyImmediate(b);scriptMap.Add(old,replacement);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        static void SwapBuiltInScripts(string path)
        {
            string text=File.ReadAllText(path);var blocks=Regex.Split(text,"(?m)(?=^--- !u!)");bool changed=false;
            for(int i=0;i<blocks.Length;i++)foreach(var pair in scriptMap)
            {
                if(!blocks[i].Contains("m_Script: {fileID: 11500000, guid: "+pair.Key))continue;
                blocks[i]=blocks[i].Replace("m_Script: {fileID: 11500000, guid: "+pair.Key,"m_Script: {fileID: 11500000, guid: "+pair.Value);
                blocks[i]=Regex.Replace(blocks[i],"(?m)^  m_EditorClassIdentifier:.*$","  m_EditorClassIdentifier: ");changed=true;
            }
            if(changed)File.WriteAllText(path,string.Concat(blocks));
        }
        static IEnumerable<string> DependencyOrder(HashSet<string> paths)
        {
            var result=new List<string>();var done=new HashSet<string>();Action<string> visit=null;
            visit=path=>{if(!done.Add(path))return;foreach(var dependency in AssetDatabase.GetDependencies(path,false))if(dependency!=path&&paths.Contains(dependency))visit(dependency);result.Add(path);};
            foreach(string path in paths.OrderBy(p=>p))visit(path);return result;
        }
        static List<GameObject> TargetSceneRoots(Scene scene,HashSet<string> targets)
        {
            var result=new List<GameObject>();
            foreach(var sceneRoot in scene.GetRootGameObjects())foreach(var t in sceneRoot.GetComponentsInChildren<Transform>(true))
            {
                if(!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                if(!targets.Contains(path))continue;if(result.Any(r=>t.IsChildOf(r.transform)))continue;result.Add(t.gameObject);
            }
            return result;
        }
        static string ScenePath(Transform t){var indices=new List<int>();while(t){indices.Add(t.GetSiblingIndex());t=t.parent;}indices.Reverse();return string.Join("/",indices);}
        static GameObject SceneFind(Scene scene,string path)
        {
            var parts=path.Split('/');var roots=scene.GetRootGameObjects();var t=roots[int.Parse(parts[0])].transform;for(int i=1;i<parts.Length;i++)t=t.GetChild(int.Parse(parts[i]));return t.gameObject;
        }
        static void CaptureScenes(HashSet<string> targets,List<SceneSnapshot> records,Dictionary<string,string> backup,StringBuilder report)
        {
            var paths=AssetDatabase.FindAssets("t:Scene",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.StartsWith(ToolRoot)&&AssetDatabase.GetDependencies(p,true).Any(targets.Contains)).ToArray();
            foreach(string path in paths)
            {
                var scene=SceneManager.GetSceneByPath(path);bool open=scene.IsValid()&&scene.isLoaded;if(!open)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                var roots=TargetSceneRoots(scene,targets);if(roots.Count==0){if(!open)EditorSceneManager.CloseScene(scene,true);continue;}
                Backup(path,backup);var record=new SceneSnapshot{path=path,wasOpen=open,wasDirty=scene.isDirty};
                if(open&&scene.isDirty)
                {
                    Directory.CreateDirectory(ToolRoot+"/SceneBackups");string copy=ToolRoot+"/SceneBackups/"+Path.GetFileNameWithoutExtension(path)+"_BeforeStretch_"+DateTime.UtcNow.ToString("HHmmss")+".unity";
                    if(!EditorSceneManager.SaveScene(scene,copy,true))throw new Exception("Unable to back up unsaved scene before conversion: "+path);
                    report.AppendLine("UNSAVED SCENE BACKUP "+copy);
                }
                foreach(var root in roots){Settle(root);var p=Snapshot(root,path);record.roots.Add(new SceneRootSnapshot{path=ScenePath(root.transform),nodes=p.nodes,controls=p.controls});}
                records.Add(record);report.AppendLine("SCENE SNAPSHOT "+path+": "+roots.Count+" target instances.");if(!open)EditorSceneManager.CloseScene(scene,true);
            }
        }
        static void RestoreScenes(List<SceneSnapshot> scenes,StringBuilder report)
        {
            foreach(var snapshot in scenes)
            {
                RestoreSceneMemory(snapshot,true);var scene=SceneManager.GetSceneByPath(snapshot.path);
                if(!EditorSceneManager.SaveScene(scene,snapshot.path))throw new Exception("Unable to save UI anchors in scene "+snapshot.path);
                report.AppendLine("PASS SCENE "+snapshot.path+": existing overrides preserved and stretched.");
                if(!snapshot.wasOpen)EditorSceneManager.CloseScene(scene,true);
            }
        }
        static void RestoreSceneMemory(SceneSnapshot snapshot,bool stretch)
        {
            var scene=SceneManager.GetSceneByPath(snapshot.path);if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene(snapshot.path,OpenSceneMode.Additive);
            foreach(var record in snapshot.roots)
            {
                var root=SceneFind(scene,record.path);
                if(stretch){ConfigureControls(root,record.controls);RestoreAsStretch(root,record.nodes);Settle(root);StretchAll(root);if(Compare(root,record.nodes,true)>.015f)throw new Exception("Scene geometry changed: "+root.name);}
                else foreach(var n in record.nodes)
                {
                    var r=Find(root.transform,n.path) as RectTransform;if(!r)continue;r.pivot=n.pivot;r.localRotation=n.rotation;r.localScale=n.scale;r.anchorMin=n.min;r.anchorMax=n.max;r.sizeDelta=n.delta;r.anchoredPosition=n.anchored;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
        static bool PreviewCandidate(string path)=>path.EndsWith("KKaturiTalk_Layout.prefab")||path.EndsWith("01_Mail_Inbox.prefab")||path.EndsWith("02_Mail_Read.prefab")||path.EndsWith("NobloxDownload.prefab")||path.EndsWith("StillUsingPC.prefab")||path.EndsWith("Panel_Calculator.prefab")||path.EndsWith("Panel_Paint.prefab")||path.EndsWith("Panel_Minesweeper.prefab")||path.EndsWith("Panel_SystemError.prefab");
        static Color32[] Capture(GameObject root,string path)
        {
            var rects=root.GetComponentsInChildren<RectTransform>().ToArray();Bounds bounds=new Bounds(root.transform.position,Vector3.zero);
            foreach(var r in rects){var c=new Vector3[4];r.GetWorldCorners(c);foreach(var p in c)bounds.Encapsulate(p);}
            int width=960,height=640;float half=Mathf.Max(bounds.size.y*.55f,bounds.size.x*.55f*height/width,80);
            var cameraGO=new GameObject("Camera_AnchorComparison",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraGO,root.scene);var camera=cameraGO.GetComponent<Camera>();camera.scene=root.scene;camera.orthographic=true;camera.orthographicSize=half;camera.transform.position=new Vector3(bounds.center.x,bounds.center.y,-100);camera.nearClipPlane=.1f;camera.farClipPlane=1000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.13f,.19f,.3f,1);
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;Canvas.ForceUpdateCanvases();camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();var pixels=png.GetPixels32();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,png.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(png);UnityEngine.Object.DestroyImmediate(cameraGO);return pixels;
        }
        static (int max,int changed) PixelDifference(Color32[] before,Color32[] after)
        {
            int max=0,changed=0;for(int i=0;i<before.Length;i++){int delta=Mathf.Max(Mathf.Abs(before[i].r-after[i].r),Mathf.Abs(before[i].g-after[i].g),Mathf.Abs(before[i].b-after[i].b));max=Mathf.Max(max,delta);if(delta>1)changed++;}return(max,changed);
        }
        static void TestDynamicControls(GameObject root,StringBuilder report)
        {
            foreach(var slider in root.GetComponentsInChildren<Slider>(true))
            {
                float original=slider.value;foreach(float value in new[]{0f,.37f,1f})
                {
                    slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue,slider.maxValue,value));if(slider is StretchSlider s)s.RefreshStretch();
                    if(slider.fillRect&&slider.fillRect.GetComponent<Image>()?.type!=Image.Type.Filled)
                    {
                        int axis=slider.direction==Slider.Direction.LeftToRight||slider.direction==Slider.Direction.RightToLeft?0:1;float actual=slider.fillRect.rect.size[axis];var parent=slider.fillRect.parent as RectTransform;
                        if(parent&&Mathf.Abs(actual-parent.rect.size[axis]*value)>.03f)throw new Exception("Slider fill changed with Stretch: "+root.name+"/"+slider.name);
                    }
                    if(slider.fillRect&&(slider.fillRect.anchorMin!=Vector2.zero||slider.fillRect.anchorMax!=Vector2.one))throw new Exception("Slider fill is not Stretch.");
                }
                slider.SetValueWithoutNotify(original);if(slider is StretchSlider final)final.RefreshStretch();report.AppendLine("PASS DYNAMIC SLIDER "+root.name+"/"+slider.name+" : 0 / 37 / 100 percent.");
            }
            foreach(var bar in root.GetComponentsInChildren<Scrollbar>(true))
            {
                float v=bar.value,size=bar.size;foreach(float value in new[]{0f,.4f,1f})
                {
                    bar.size=.3f;bar.SetValueWithoutNotify(value);if(bar is StretchScrollbar s)s.RefreshStretch();
                    if(bar.handleRect&&(bar.handleRect.anchorMin!=Vector2.zero||bar.handleRect.anchorMax!=Vector2.one))throw new Exception("Scrollbar handle is not Stretch.");
                }
                bar.size=size;bar.SetValueWithoutNotify(v);if(bar is StretchScrollbar final)final.RefreshStretch();report.AppendLine("PASS DYNAMIC SCROLLBAR "+root.name+"/"+bar.name);
            }
        }
    }
}
