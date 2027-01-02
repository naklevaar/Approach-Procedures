using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>Tools > Cloud Watch > Airport Swap Wizard: replace the whole airport, then light it and rebuild the city round it.</summary>
    public class AirportSwapWizard : EditorWindow
    {
        public enum Place { CentreOnOldAirport, SamePivotAsOld, PrefabPosition }
        public enum OldAirport { SwitchOffAndKeep, Delete }

        GameObject source;
        Place place = Place.CentreOnOldAirport;
        float yaw, height;
        OldAirport old = OldAirport.SwitchOffAndKeep;
        bool regenerate = true, lamps = true, showLamps;
        AirportSetup.Report report;
        Vector2 scroll;

        [MenuItem("Tools/Cloud Watch/Airport Swap Wizard", false, 0)]
        public static void Open() => GetWindow<AirportSwapWizard>("Airport Swap").minSize = new Vector2(430, 520);

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var current = AirportSetup.Current();
            EditorGUILayout.LabelField("1 · New airport", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Airport now", current, typeof(GameObject), true);
            EditorGUI.BeginChangeCheck();
            source = (GameObject)EditorGUILayout.ObjectField("New airport (prefab)", source, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck()) report = source != null ? AirportSetup.Analyse(source) : null;
            if (source == null) EditorGUILayout.HelpBox("Drop the new airport prefab (or an airport that is already in the scene) here.", MessageType.Info);
            else
            {
                if (GUILayout.Button("Check again")) report = AirportSetup.Analyse(source);
                DrawReport();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("2 · Placement", EditorStyles.boldLabel);
            place = (Place)EditorGUILayout.EnumPopup("Position", place);
            yaw = EditorGUILayout.FloatField(new GUIContent("Turn (degrees)", "The city keeps the approaches along world X free: turn the airport so its runways run along X."), yaw);
            height = EditorGUILayout.FloatField(new GUIContent("Raise (m)", "The city ground lies at -0.6 m; pavements should be near 0."), height);
            old = (OldAirport)EditorGUILayout.EnumPopup("Old airport", old);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("3 · After the swap", EditorStyles.boldLabel);
            lamps = EditorGUILayout.Toggle(new GUIContent("Set up lamp emission", "Gives the lamps found above working emissive materials (copies; originals stay untouched)."), lamps);
            regenerate = EditorGUILayout.Toggle(new GUIContent("Regenerate the city", "Reads the new outline and rebuilds the city, roads and safe zone."), regenerate);

            EditorGUILayout.Space();
            string why = Blocked(current);
            if (why != null) EditorGUILayout.HelpBox(why, MessageType.Warning);
            using (new EditorGUI.DisabledScope(why != null))
                if (GUILayout.Button("Swap airport", GUILayout.Height(34)) &&
                    (old == OldAirport.SwitchOffAndKeep || EditorUtility.DisplayDialog("Swap airport", "Delete the old airport from the scene? The prefab asset is not deleted.", "Swap and delete", "Cancel")))
                {
                    var made = Swap(source, current, place, yaw, height, old, lamps, regenerate, report);
                    Selection.activeGameObject = made;
                    GUIUtility.ExitGUI();
                }
            EditorGUILayout.EndScrollView();
        }

        string Blocked(GameObject current)
        {
            if (Application.isPlaying) return "Leave Play mode first.";
            if (source == null) return "Choose the new airport.";
            if (source == current) return "This airport is already in use.";
            if (AirportSetup.FindOptionalSceneObject("CityGenerator") == null && Object.FindFirstObjectByType<AirportNightLights>() == null)
                return "The open scene has no City Generator or AirportNightLights.";
            if (report != null && !report.hasBounds) return "The new airport has no mesh renderers.";
            return null;
        }

        void DrawReport()
        {
            if (report == null) report = AirportSetup.Analyse(source);
            var b = report.bounds.size;
            EditorGUILayout.LabelField("Size", $"{b.x:0} × {b.z:0} m");
            EditorGUILayout.LabelField("Detail", $"{report.renderers} renderers, {report.triangles / 1000:n0}k triangles");
            EditorGUILayout.LabelField("Landside", report.landside ?? "none (needs an object with 'landside' in its name)");
            if (report.missingScripts + report.missingMaterials + report.errorShaders > 0)
                EditorGUILayout.HelpBox($"Problems in this airport: {report.missingScripts} missing scripts, {report.missingMaterials} empty material slots, {report.errorShaders} broken shaders.", MessageType.Warning);
            if (report.triangles > 3000000) EditorGUILayout.HelpBox("Heavy for WebGL and Android.", MessageType.Info);
            if (b.z > b.x * 1.3f) EditorGUILayout.HelpBox("This airport is longer along Z. If its runways run along Z, set Turn to 90.", MessageType.Info);
            showLamps = EditorGUILayout.Foldout(showLamps, $"Lamp materials found: {report.lamps.Count(l => l.use)} of {report.lamps.Count}", true);
            if (!showLamps) return;
            foreach (var l in report.lamps)
                using (new EditorGUILayout.HorizontalScope())
                {
                    l.use = EditorGUILayout.Toggle(l.use, GUILayout.Width(18));
                    EditorGUILayout.ObjectField(l.material, typeof(Material), false);
                    EditorGUILayout.LabelField(l.group, GUILayout.Width(180));
                }
        }

        public static GameObject Swap(GameObject source, GameObject current, Place place, float yaw, float height, OldAirport old, bool lamps, bool regenerate, AirportSetup.Report report = null)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Swap airport");

            GameObject made;
            if (source.scene.IsValid()) { made = source; Undo.RecordObject(made.transform, "Swap airport"); }
            else
            {
                made = (GameObject)PrefabUtility.InstantiatePrefab(source);
                if (made == null) made = Object.Instantiate(source);
                Undo.RegisterCreatedObjectUndo(made, "Swap airport");
            }
            var pos = made.transform.position;
            if (yaw != 0f) made.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * made.transform.rotation;
            if (place == Place.SamePivotAsOld && current != null) pos = current.transform.position;
            made.transform.position = pos;
            if (place == Place.CentreOnOldAirport)
            {
                Vector3 target = Vector3.zero;
                var city = AirportSetup.FindOptionalSceneObject("CityGenerator");
                if (city != null)
                {
                    Vector2 ac = AirportSetup.GetOptionalMember(city, "airportCenter", Vector2.zero);
                    target = new Vector3(ac.x, 0f, ac.y);
                }
                var c = FlatBounds(made).center;
                made.transform.position += new Vector3(target.x - c.x, 0f, target.z - c.z);
            }
            made.transform.position += Vector3.up * height;
            made.SetActive(true);
            made.tag = "Untagged";

            if (current != null && current != made)
            {
                if (old == OldAirport.Delete) Undo.DestroyObjectImmediate(current);
                else
                {
                    Undo.RecordObject(current, "Swap airport");
                    current.SetActive(false);
                    current.tag = "EditorOnly";            // stays in the scene, left out of builds
                }
            }
            if (report == null) report = AirportSetup.Analyse(made);
            AirportSetup.Connect(made, report, lamps);
            if (regenerate)
            {
                var city = AirportSetup.FindOptionalSceneObject("CityGenerator");
                if (city != null) AirportSetup.InvokeOptionalStatic("CityGeneratorEditor", "Bake", city, AirportSetup.GetOptionalMember(city, "seed", 0));
            }
            EditorSceneManager.MarkSceneDirty(made.scene);
            Undo.CollapseUndoOperations(group);
            var g = AirportSetup.FindOptionalSceneObject("CityGenerator");
            Debug.Log($"[Airport swap] '{made.name}' is in use. {report.lamps.Count(l => l.use)} lamp materials" + (g != null ? $", city: {AirportSetup.GetOptionalMember(g, "Violations", 0)} rule violations, nearest building {AirportSetup.GetOptionalMember(g, "Nearest", 0f):0} m." : "."));
            return made;
        }

        /// <summary>Airfield bounds without the landside, as the city measures it.</summary>
        static Bounds FlatBounds(GameObject go)
        {
            Transform landside = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.ToLowerInvariant().Contains("landside"));
            bool any = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (landside != null && r.transform.IsChildOf(landside)) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }
}
