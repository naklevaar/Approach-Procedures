using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public class ATPL_ProceduralDioramaManager : MonoBehaviour
    {
        [Header("Target Aircraft")]
        [SerializeField] private Transform aircraft;
        [SerializeField] private Vector3 runwayThreshold = new Vector3(-842f, 130f, -1100f);
        [SerializeField] private Vector3 modelBaseEuler = new Vector3(-90f, 0f, 0f);

        [Header("Procedural Root")]
        [SerializeField] private Transform dioramaRoot;
        [SerializeField] private Slide01_ProblemFramingController slide01Controller;
        [SerializeField] private Slide02_StraightInAndMinimaController slide02Controller;
        [SerializeField] private Slide03_SpeedCategoriesController slide03Controller;
        [SerializeField] private Slide04_MinimumSectorAltitudeController slide04Controller;
        [SerializeField] private Slide05_ILSGlideslopeController slide05Controller;
        [SerializeField] private Slide06_PrecisionCategoriesController slide06Controller;
        [SerializeField] private Slide07_CirclingApproachesController slide07Controller;
        [SerializeField] private Slide08_ApproachBanController slide08Controller;
        [SerializeField] private Slide09_ProcedureDesignCharacteristicsController slide09Controller;
        [SerializeField] private Slide10_NavigationAidsFixesTolerancesController slide10Controller;
        [SerializeField] private Slide11_StandardTerminalArrivalController slide11Controller;
        [SerializeField] private Slide12_FiveApproachSegmentsController slide12Controller;
        [SerializeField] private Slide13_MinimaDatumStackerController slide13Controller;
        [SerializeField] private Slide14_TrackReversalsController slide14Controller;
        [SerializeField] private Slide15_MissedApproachSegmentsController slide15Controller;
        [SerializeField] private Slide16_RNAVBasicTController slide16Controller;

        [Header("Materials / Colors")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Material transparentMaterial;

        // Aircraft motion along procedural spline
        private List<Vector3> currentSplinePoints = new List<Vector3>();
        private float splineProgress = 0f;
        private float splineSpeed = 0.05f;
        private bool followSpline = false;

        private void Awake()
        {
            if (dioramaRoot == null)
            {
                GameObject rootObj = new GameObject("ProceduralDioramaRoot");
                dioramaRoot = rootObj.transform;
            }
            FindAircraftIfMissing();
            CreateDefaultMaterialsIfMissing();
        }

        public void FindAircraftIfMissing()
        {
            if (aircraft == null)
            {
                GameObject plane = GameObject.Find("Low Poly Filler Flight");
                if (plane == null) plane = GameObject.Find("Low Poly Filler Flight (5)");
                if (plane != null) aircraft = plane.transform;
            }
        }

        private void CreateDefaultMaterialsIfMissing()
        {
            if (lineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                lineMaterial = new Material(shader);
                lineMaterial.color = new Color(0f, 0.9f, 1f, 1f);
            }
        }

        public void ClearDiorama()
        {
            followSpline = false;
            currentSplinePoints.Clear();
            if (slide01Controller != null) slide01Controller.DeactivateSlide01();
            if (slide02Controller != null) slide02Controller.DeactivateSlide02();
            if (slide03Controller != null) slide03Controller.DeactivateSlide03();
            if (slide04Controller != null) slide04Controller.DeactivateSlide04();
            if (slide05Controller != null) slide05Controller.DeactivateSlide05();
            if (slide06Controller != null) slide06Controller.DeactivateSlide06();
            if (slide07Controller != null) slide07Controller.DeactivateSlide07();
            if (slide08Controller != null) slide08Controller.DeactivateSlide08();
            if (slide09Controller != null) slide09Controller.DeactivateSlide09();
            if (slide10Controller != null) slide10Controller.DeactivateSlide10();
            if (slide11Controller != null) slide11Controller.DeactivateSlide11();
            if (slide12Controller != null) slide12Controller.DeactivateSlide12();
            if (slide13Controller != null) slide13Controller.DeactivateSlide13();
            if (slide14Controller != null) slide14Controller.DeactivateSlide14();
            if (slide15Controller != null) slide15Controller.DeactivateSlide15();
            if (slide16Controller != null) slide16Controller.DeactivateSlide16();

            if (dioramaRoot != null)
            {
                for (int i = dioramaRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(dioramaRoot.GetChild(i).gameObject);
                }
            }

            // Reset standard fog
            RenderSettings.fog = false;

            // Restore Cockpit_POV_Camera far clipping plane to normal 10000 when clearing diorama
            SetCockpitCameraFarClip(10000f);
        }

        public void BuildDioramaForScene(ATPLSceneData scene)
        {
            ClearDiorama();
            FindAircraftIfMissing();

            switch (scene.id)
            {
                case 1: BuildScene1_VisibilityDegradation(); break;
                case 2: BuildScene2_StraightInVsCircling(); break;
                case 3: BuildScene3_TurnRadiusRings(); break;
                case 4: BuildScene4_MSARadarSectors(); break;
                case 5: BuildScene5_ILSVolumetricCones(); break;
                case 6: BuildScene6_PrecisionCatLighting(); break;
                case 7: BuildScene7_CirclingVMC(); break;
                case 8: BuildScene8_ApproachBanGate(); break;
                case 9: BuildScene9_MOCTaperAreas(); break;
                case 10: BuildScene11_STARWaypoints(); break;
                case 11: BuildScene12_5ApproachSegments(); break;
                case 12: BuildScene13_MinimaDatumStacker(); break;
                case 13: BuildScene14_ProcedureTurnSplines(); break;
                case 14: BuildScene15_MissedApproach3Phases(); break;
                case 15: BuildScene16_RNAVBasicT(); break;
                default: BuildDefaultApproachLine(); break;
            }
        }

        #region Aircraft Pose Helpers

        public void SetAircraftPose(Vector3 pos, float pitch = 0f, float yaw = 0f, float roll = 0f)
        {
            if (aircraft == null) return;
            aircraft.position = pos;
            aircraft.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(modelBaseEuler.x + pitch, modelBaseEuler.y, modelBaseEuler.z + roll);
        }

        public void SetAircraftLookAt(Vector3 pos, Vector3 target)
        {
            if (aircraft == null) return;
            aircraft.position = pos;
            Vector3 dir = target - pos;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
                aircraft.rotation = look * Quaternion.Euler(modelBaseEuler);
            }
        }

        #endregion

        #region Procedural Builders

        private void BuildScene1_VisibilityDegradation()
        {
            if (slide01Controller == null) slide01Controller = GetComponent<Slide01_ProblemFramingController>();
            if (slide01Controller == null) slide01Controller = gameObject.AddComponent<Slide01_ProblemFramingController>();

            slide01Controller.ActivateSlide01(200f, 80f);
        }

        private void BuildScene2_StraightInVsCircling()
        {
            if (slide02Controller == null) slide02Controller = GetComponent<Slide02_StraightInAndMinimaController>();
            if (slide02Controller == null) slide02Controller = gameObject.AddComponent<Slide02_StraightInAndMinimaController>();

            slide02Controller.ActivateSlide02();
        }

        private void BuildScene3_TurnRadiusRings()
        {
            if (slide03Controller == null) slide03Controller = GetComponent<Slide03_SpeedCategoriesController>();
            if (slide03Controller == null) slide03Controller = gameObject.AddComponent<Slide03_SpeedCategoriesController>();

            slide03Controller.ActivateSlide03();
        }

        private void BuildScene4_MSARadarSectors()
        {
            if (slide04Controller == null) slide04Controller = GetComponent<Slide04_MinimumSectorAltitudeController>();
            if (slide04Controller == null) slide04Controller = gameObject.AddComponent<Slide04_MinimumSectorAltitudeController>();

            slide04Controller.ActivateSlide04();
        }

        private void BuildScene5_ILSVolumetricCones()
        {
            if (slide05Controller == null) slide05Controller = GetComponent<Slide05_ILSGlideslopeController>();
            if (slide05Controller == null) slide05Controller = gameObject.AddComponent<Slide05_ILSGlideslopeController>();

            slide05Controller.ActivateSlide05();
        }

        private void BuildScene6_PrecisionCatLighting()
        {
            if (slide06Controller == null) slide06Controller = GetComponent<Slide06_PrecisionCategoriesController>();
            if (slide06Controller == null) slide06Controller = gameObject.AddComponent<Slide06_PrecisionCategoriesController>();

            slide06Controller.ActivateSlide06();
        }

        private void BuildScene7_CirclingVMC()
        {
            if (slide07Controller == null) slide07Controller = GetComponent<Slide07_CirclingApproachesController>();
            if (slide07Controller == null) slide07Controller = gameObject.AddComponent<Slide07_CirclingApproachesController>();

            slide07Controller.ActivateSlide07();
        }

        private void BuildScene8_ApproachBanGate()
        {
            if (slide08Controller == null) slide08Controller = GetComponent<Slide08_ApproachBanController>();
            if (slide08Controller == null) slide08Controller = gameObject.AddComponent<Slide08_ApproachBanController>();

            SetCockpitCameraFarClip(100000f);
            slide08Controller.ActivateSlide08();
        }

        private void BuildScene9_MOCTaperAreas()
        {
            if (slide09Controller == null) slide09Controller = GetComponent<Slide09_ProcedureDesignCharacteristicsController>();
            if (slide09Controller == null) slide09Controller = gameObject.AddComponent<Slide09_ProcedureDesignCharacteristicsController>();

            slide09Controller.ActivateSlide09();
        }

        private void BuildScene10_FixTolerances()
        {
            if (slide10Controller == null) slide10Controller = GetComponent<Slide10_NavigationAidsFixesTolerancesController>();
            if (slide10Controller == null) slide10Controller = gameObject.AddComponent<Slide10_NavigationAidsFixesTolerancesController>();

            SetCockpitCameraFarClip(100000f);
            slide10Controller.ActivateSlide10();
        }

        private void BuildScene11_STARWaypoints()
        {
            if (slide11Controller == null) slide11Controller = GetComponent<Slide11_StandardTerminalArrivalController>();
            if (slide11Controller == null) slide11Controller = gameObject.AddComponent<Slide11_StandardTerminalArrivalController>();

            SetCockpitCameraFarClip(100000f);
            slide11Controller.ActivateSlide11();
        }

        private void SetCockpitCameraFarClip(float farDist)
        {
            var camObj = GameObject.Find("Cockpit_POV_Camera");
            if (camObj != null)
            {
                var cam = camObj.GetComponent<Camera>();
                if (cam != null) cam.farClipPlane = farDist;
            }
        }

        private void BuildScene12_5ApproachSegments()
        {
            if (slide12Controller == null) slide12Controller = GetComponent<Slide12_FiveApproachSegmentsController>();
            if (slide12Controller == null) slide12Controller = gameObject.AddComponent<Slide12_FiveApproachSegmentsController>();

            slide12Controller.ActivateSlide12();
        }

        private void BuildScene13_MinimaDatumStacker()
        {
            if (slide13Controller == null) slide13Controller = GetComponent<Slide13_MinimaDatumStackerController>();
            if (slide13Controller == null) slide13Controller = gameObject.AddComponent<Slide13_MinimaDatumStackerController>();

            slide13Controller.ActivateSlide13();
        }

        private void BuildScene14_ProcedureTurnSplines()
        {
            if (slide14Controller == null) slide14Controller = GetComponent<Slide14_TrackReversalsController>();
            if (slide14Controller == null) slide14Controller = gameObject.AddComponent<Slide14_TrackReversalsController>();

            slide14Controller.ActivateSlide14();
        }

        private void BuildScene15_MissedApproach3Phases()
        {
            if (slide15Controller == null) slide15Controller = GetComponent<Slide15_MissedApproachSegmentsController>();
            if (slide15Controller == null) slide15Controller = gameObject.AddComponent<Slide15_MissedApproachSegmentsController>();

            slide15Controller.ActivateSlide15();
        }

        private void BuildScene16_RNAVBasicT()
        {
            if (slide16Controller == null) slide16Controller = GetComponent<Slide16_RNAVBasicTController>();
            if (slide16Controller == null) slide16Controller = gameObject.AddComponent<Slide16_RNAVBasicTController>();

            slide16Controller.ActivateSlide16();
        }

        private void BuildDefaultApproachLine()
        {
            CreateFlightSpline(new List<Vector3>
            {
                runwayThreshold + new Vector3(0f, 400f, -7000f),
                runwayThreshold + new Vector3(0f, 200f, -3500f),
                runwayThreshold + new Vector3(0f, 15f, -200f)
            }, new Color(0f, 0.9f, 1f));
        }

        #endregion

        #region Geometry Helpers

        private void CreateLine(Vector3 start, Vector3 end, Color color)
        {
            GameObject lineObj = new GameObject("ProceduralLine");
            lineObj.transform.SetParent(dioramaRoot, false);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.material = lineMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = 4f;
            lr.endWidth = 4f;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
        }

        private void CreateFlightSpline(List<Vector3> waypoints, Color color)
        {
            GameObject splineObj = new GameObject("FlightSpline");
            splineObj.transform.SetParent(dioramaRoot, false);

            LineRenderer lr = splineObj.AddComponent<LineRenderer>();
            lr.material = lineMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = 6f;
            lr.endWidth = 6f;

            // Sample Catmull-Rom
            int samplesPerSegment = 15;
            int totalSamples = (waypoints.Count - 1) * samplesPerSegment + 1;
            lr.positionCount = totalSamples;

            int index = 0;
            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                Vector3 p0 = i > 0 ? waypoints[i - 1] : waypoints[i];
                Vector3 p1 = waypoints[i];
                Vector3 p2 = waypoints[i + 1];
                Vector3 p3 = (i + 2 < waypoints.Count) ? waypoints[i + 2] : p2;

                for (int s = 0; s < samplesPerSegment; s++)
                {
                    float t = (float)s / samplesPerSegment;
                    lr.SetPosition(index++, CatmullRom(p0, p1, p2, p3, t));
                }
            }
            lr.SetPosition(index, waypoints[waypoints.Count - 1]);
        }

        private Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        private void CreateCircleRing(Vector3 center, float radius, Color color, string label = "")
        {
            GameObject ringObj = new GameObject($"Ring_{label}");
            ringObj.transform.SetParent(dioramaRoot, false);

            LineRenderer lr = ringObj.AddComponent<LineRenderer>();
            lr.material = lineMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = 3f;
            lr.endWidth = 3f;
            lr.loop = true;

            int segments = 48;
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                lr.SetPosition(i, pos);
            }
        }

        private void CreateProtractorArc(Vector3 center, float radius, float maxAngleDeg, Color color)
        {
            GameObject arcObj = new GameObject($"Protractor_{maxAngleDeg}deg");
            arcObj.transform.SetParent(dioramaRoot, false);

            LineRenderer lr = arcObj.AddComponent<LineRenderer>();
            lr.material = lineMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = 4f;
            lr.endWidth = 4f;

            int segments = 24;
            lr.positionCount = segments + 1;
            float startAngle = -maxAngleDeg * Mathf.Deg2Rad;
            float endAngle = maxAngleDeg * Mathf.Deg2Rad;

            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(startAngle, endAngle, (float)i / segments);
                Vector3 pos = center + new Vector3(Mathf.Sin(a) * radius, 1f, -Mathf.Cos(a) * radius);
                lr.SetPosition(i, pos);
            }
        }

        private void CreateAltitudePlane(Vector3 pos, Vector2 size, Color color, string label)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = $"Plane_{label}";
            quad.transform.SetParent(dioramaRoot, false);
            quad.transform.position = pos;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);

            Renderer r = quad.GetComponent<Renderer>();
            if (r != null)
            {
                Material mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = color;
                r.material = mat;
            }
            Collider col = quad.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        #endregion
    }
}

