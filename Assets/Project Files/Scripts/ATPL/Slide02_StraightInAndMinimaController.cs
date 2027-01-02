using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ATPL.Core
{
    public class Slide02_StraightInAndMinimaController : MonoBehaviour
    {
        [Header("Scene Object Links")]
        [SerializeField] private Transform aircraft;
        [SerializeField] private Transform touchdownPointTransform;
        [SerializeField] private Transform towerObstacle;

        [Header("Meeting & Starting Anchors (Pilot Requirements)")]
        [SerializeField] private Transform startingPointTransform;
        [SerializeField] private Transform meetingPointTransform;
        [SerializeField] private GameObject highlightDAPlane;
        [SerializeField] private GameObject highlightNPAPlane;

        [Header("Active State")]
        [SerializeField] private bool isSlide02Active = false;
        public bool IsSlide02Active => isSlide02Active;

        [Header("Geometry & Runway Coordinates")]
        [SerializeField] private Vector3 touchdownWorldPos = new Vector3(-845f, 185f, 192f);
        [SerializeField] private float glidepathAngle = 3.0f;
        [Tooltip("Runway rollout distance after touchdown before resetting")]
        [SerializeField] private float rolloutDistance = 1500f;
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        [Tooltip("Vertical Y settle across nose-down derotation (matches Slide 07 Direct VOR -30 offset)")]
        [SerializeField] private float postTouchdownRolloutYOffset = -30f;
        [Tooltip("Minimum speed multiplier at end of runway rollout deceleration")]
        [Range(0.05f, 1.0f)]
        [SerializeField] private float rolloutMinSpeedRatio = 0.14f;

        [Header("Slide 02 Camera Views (Inspector Controlled)")]
        [Tooltip("Offset ahead of aircraft nose/cockpit along flight direction")]
        [SerializeField] private float cockpitForwardOffset = 110f;
        [Tooltip("Height above aircraft origin")]
        [SerializeField] private float cockpitHeightOffset = 20f;
        [Tooltip("Pitch downward in degrees for sight picture")]
        [SerializeField] private float cockpitDownwardPitch = 3.0f;

        [Tooltip("Side Profile camera position (Fixed vantage point when Follow Aircraft is disabled)")]
        [SerializeField] private Vector3 sideViewPosition = new Vector3(1256f, 749f, 1202f);
        [Tooltip("Side Profile camera rotation (when Follow Aircraft is disabled)")]
        [SerializeField] private Vector3 sideViewEuler = new Vector3(5f, -54f, 0f);
        [SerializeField] private bool followAircraftInSideView = true;
        [SerializeField] private Vector3 sideViewFollowOffset = new Vector3(1060f, 140f, 0f);
        [SerializeField] private Vector3 sideViewFollowEuler = new Vector3(8f, -90f, 0f);

        [Tooltip("Top Radar camera position (Top-down overview)")]
        [SerializeField] private Vector3 topRadarPosition = new Vector3(-450f, 5500f, 3200f);
        [Tooltip("Top Radar camera rotation")]
        [SerializeField] private Vector3 topRadarEuler = new Vector3(90f, 180f, 0f);

        [Header("Slide 02 Interactive Parameters (Inspector Controlled)")]
        [Range(-45f, 45f)]
        [SerializeField] private float trackOffsetAngle = 15f; // degrees (-45..+45, green ±15 straight-in)
        [Tooltip("Extra distance (meters along approach toward Starting_point) placing the bend vertex farther from the threshold.")]
        [SerializeField] private float bendPointExtraDistance = 2000f;
        [SerializeField] private bool showPrecisionApproach = true; // true = DA/DH (3 points), false = MDA/MDH (5 points)
        [Tooltip("Target Z coordinate for NPA Index 2 (end of the horizontal MDA shelf at 0 deg offset). Pilot specified 3700.")]
        [SerializeField] private float npaIndex2Z = 3700f;

        private const float StraightInHalfAngle = 15f;
        private const float MaxOffsetHalfAngle = 45f;

        [Header("Aircraft Flight Animation (Inspector Adjustable)")]
        [Tooltip("Minimum distance (meters) ahead of the bend/meeting point where the aircraft starts on the angled leg.")]
        [SerializeField] private float minApproachLegDistance = 6500f;
        [SerializeField] private float descentSpeed = 120f;
        [Range(0.2f, 5.0f)]
        [SerializeField] private float flightSpeedMultiplier = 1.0f;
        [SerializeField] private float approachDistance = 6200f;
        [SerializeField] private bool autoDescent = true;
        [SerializeField] private bool isPaused = false;

        [Header("Minima Heights & Tower Geometry")]
        [SerializeField] private float daAltitudeAGL = 60f;   // ~200 ft AGL
        [SerializeField] private float mdaAltitudeAGL = 135f; // ~440 ft AGL (safely clearing obstacle tower)
        [SerializeField] private float momentaryDipDepth = 15f; // Brief dip during precision go-around
        [SerializeField] private Vector3 towerPosition = new Vector3(-333f, 122f, 6243f);
        [SerializeField] private float towerHeightMeters = 85f;

        [Header("3D Altitude Planes (Live Transform in Inspector)")]
        [SerializeField] private float daPlanePosX = -816f;
        [Tooltip("Live world Y altitude of the Yellow DA/DH plane (adjust in Inspector live in Play Mode)")]
        [SerializeField] private float daPlaneAltitudeY = 435f;
        [Tooltip("World Z center of the Yellow DA/DH plane (DA_DH_Gate_200ft)")]
        [SerializeField] private float daPlanePosZ = 5069f;
        [Tooltip("Live world scale (Width X, Thickness Y, Length Z) of the Yellow DA/DH plane")]
        [SerializeField] private Vector3 daPlaneSize = new Vector3(1200f, 2.5f, 900f);

        [SerializeField] private float mdaPlanePosX = -816f;
        [Tooltip("Live world Y altitude of the Red MDA/MDH plane (adjust in Inspector live in Play Mode)")]
        [SerializeField] private float mdaPlaneAltitudeY = 270f;
        [Tooltip("World Z center of the Red MDA/MDH plane (MDA_MDH_Gate_400ft)")]
        [SerializeField] private float mdaPlanePosZ = 4710.5f;
        [Tooltip("Live world scale (Width X, Thickness Y, Length Z) of the Red MDA/MDH plane")]
        [SerializeField] private Vector3 mdaPlaneSize = new Vector3(1600f, 2.5f, 2600f);

        [Header("NPA Dip / Descent Curve Target (Live in Play Mode)")]
        [Tooltip("Vertical clearance (meters) above the MDA plane so the aircraft flies cleanly above it instead of inside it.")]
        [SerializeField] private float npaAircraftClearanceY = 30f;
        [Tooltip("World Z position where the NPA curved descent finishes joining the final approach.")]
        [SerializeField] private float npaDipTargetZ = 2282f;
        [Tooltip("World Y height where the NPA curved descent finishes joining the final approach.")]
        [SerializeField] private float npaDipTargetHeight = 430f;

        [Header("3rd Point Z Tuning (Live in Play Mode)")]
        [Tooltip("Additional Z offset added to the 3rd point (p2) on both approach lines. Pilot requested +600 units.")]
        [SerializeField] private float point3ZOffset = 600f;
        [Tooltip("If true, uses separate offsets below. If false, both lines use point3ZOffset.")]
        [SerializeField] private bool useSeparateZOffsets = false;
        [SerializeField] private float precisionPoint3Z = 600f;
        [SerializeField] private float nonPrecisionPoint3Z = 600f;

        [Header("Slide 02 World Space UI Images")]
        [SerializeField] private GameObject worldSpaceImagesRoot;
        [SerializeField] private GameObject wsImageOffset;
        [SerializeField] private TextMeshProUGUI wsOffsetTMP;
        [Tooltip("When enabled, colors the status green for STRAIGHT-IN and yellow for CIRCLING in the 3D world space badge.")]
        [SerializeField] private bool useColorTagsInOffsetLabel = true;
        [SerializeField] private GameObject wsImagePA;
        [SerializeField] private GameObject wsImageNPA;

        [Header("Slide 02 Exclusively Disabled Objects")]
        [Tooltip("GameObjects to disable exclusively during Slide 02 (automatically restored on exit)")]
        [SerializeField] private List<GameObject> objectsToDisableDuringSlide02 = new List<GameObject>();
        private readonly Dictionary<GameObject, bool> savedDisabledStates = new Dictionary<GameObject, bool>();

        private float lastUpdatedOffsetAngle = -999f;
        private float prevDustDistance = 6200f;

        // Visual Roots
        private GameObject slide02Root;
        private LineRenderer approachTrackLine;
        private LineRenderer centerlineLine;
        private LineRenderer protractorArcGreen;
        private LineRenderer protractorArcAmber;
        private LineRenderer protractorArcAmberRight;
        private GameObject daPlaneObj;
        private GameObject mdaPlaneObj;
        private GameObject towerDatumObj;
        private MeshRenderer daPlaneRenderer;
        private MeshRenderer mdaPlaneRenderer;
        private Material lastLineMat;
        private bool? lastMinimaPrecisionState;
        private bool? lastWsPrecisionState;
        private bool sceneRefsAttempted = false;
        private bool wsLookupAttempted = false;
        private float[] cumDistBuffer = new float[24];

        // Geometry dirty-check cache to avoid rebuilding lines/UI every frame
        private bool geometryDirty = true;
        private float lastGeomAngle = float.NaN;
        private bool lastGeomPrecision;
        private float lastGeomBendExtra = float.NaN;
        private float lastGeomP3Z = float.NaN;
        private float lastGeomPrecP3Z = float.NaN;
        private float lastGeomNpaP3Z = float.NaN;
        private bool lastGeomUseSepZ;
        private float lastGeomNpaClearance = float.NaN;
        private float lastGeomNpaIdx2Z = float.NaN;
        private float lastGeomNpaDipZ = float.NaN;
        private float lastGeomNpaDipH = float.NaN;
        private Vector3 lastGeomStartPos;
        private Vector3 lastGeomMeetPos;

        // Active calculated track waypoints (5-point profile)
        private Vector3[] activeTrackPoints = new Vector3[5];
        private Vector3 currentFlightForward = new Vector3(0f, 0f, -1f);

        // Shared materials
        private Material lineMatGreen;
        private Material lineMatAmber;
        private Material lineMatCyan;
        private Material planeMatAmber;
        private Material planeMatRed;

        public float TrackOffsetAngle => trackOffsetAngle;
        public bool ShowPrecisionApproach => showPrecisionApproach;
        public bool IsPaused => isPaused;
        public bool FollowAircraftInSideView => followAircraftInSideView && aircraft != null;
        public float Point3ZOffset => point3ZOffset;
        public float GlidepathAngle => glidepathAngle;
        public float MomentaryDipDepth => momentaryDipDepth;
        public float DaAltitudeAGL => daAltitudeAGL;
        public float NpaIndex2Z
        {
            get => npaIndex2Z;
            set
            {
                npaIndex2Z = value;
                UpdateApproachGeometry();
                PositionAircraftOnTrack(approachDistance, snapRotation: true);
            }
        }

        public void SetPoint3ZOffset(float offset)
        {
            point3ZOffset = offset;
            UpdateApproachGeometry();
        }

        private void Awake()
        {
            FindSceneReferences();
            CreateMaterials();
            UpdateMinimaPlanes();
        }

        public void FindSceneReferences(bool forceRescan = false)
        {
            if (forceRescan) sceneRefsAttempted = false;
            if (touchdownPointTransform == null)
            {
                GameObject tdObj = GameObject.Find("Touchdown_point");
                if (tdObj != null) touchdownPointTransform = tdObj.transform;
            }

            // Runway 1 threshold coordinates (-845, 164, 192)
            touchdownWorldPos = ATPL_LandingKinematics.Runway1TouchdownPos;

            if (aircraft == null && !sceneRefsAttempted)
            {
                GameObject plane = FindGameObjectEvenIfInactive("Low Poly Filler Flight");
                if (plane == null) plane = FindGameObjectEvenIfInactive("Low Poly Filler Flight (5)");
                if (plane != null) aircraft = plane.transform;
            }

            if (towerObstacle == null && !sceneRefsAttempted)
            {
                GameObject towerObj = GameObject.Find("tower -2 (1)");
                if (towerObj == null) towerObj = GameObject.Find("tower -2");
                if (towerObj != null)
                {
                    towerObstacle = towerObj.transform;
                    towerPosition = towerObstacle.position;
                }
            }

            // Resolve Meeting_point: CRITICAL - Ensure we never pick up the Meeting_point child under Points_for_Slide07!
            if (meetingPointTransform == null || (meetingPointTransform.parent != null && meetingPointTransform.parent.name == "Points_for_Slide07"))
            {
                meetingPointTransform = null;
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name == "Meeting_point" || root.name == "Meeting_Point")
                    {
                        meetingPointTransform = root.transform;
                        break;
                    }
                }

                if (meetingPointTransform == null && !sceneRefsAttempted)
                {
                    var allGos = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in allGos)
                    {
                        if (go.hideFlags != HideFlags.None) continue;
                        if (go.name == "Meeting_point" || go.name == "Meeting_Point")
                        {
                            if (go.transform.parent == null || go.transform.parent.name != "Points_for_Slide07")
                            {
                                meetingPointTransform = go.transform;
                                break;
                            }
                        }
                    }
                }
            }

            if (startingPointTransform == null && !sceneRefsAttempted)
            {
                GameObject sp = FindGameObjectEvenIfInactive("Starting_point");
                if (sp == null) sp = FindGameObjectEvenIfInactive("Starting_Point");
                if (sp != null) startingPointTransform = sp.transform;
            }

            if (highlightDAPlane == null && !sceneRefsAttempted)
            {
                highlightDAPlane = FindGameObjectEvenIfInactive("Highlight DA/DH plane");
                if (highlightDAPlane == null) highlightDAPlane = FindGameObjectEvenIfInactive("Highlight DA/DH Plane");
                if (highlightDAPlane == null) highlightDAPlane = FindGameObjectEvenIfInactive("Highlight DA plane");
            }

            if (highlightNPAPlane == null && !sceneRefsAttempted)
            {
                highlightNPAPlane = FindGameObjectEvenIfInactive("Highlight DA/DH plane (NPA)");
                if (highlightNPAPlane == null) highlightNPAPlane = FindGameObjectEvenIfInactive("Highlight DA/DH Plane (NPA)");
                if (highlightNPAPlane == null) highlightNPAPlane = FindGameObjectEvenIfInactive("Highlight MDA/MDH plane");
                if (highlightNPAPlane == null) highlightNPAPlane = FindGameObjectEvenIfInactive("Highlight MDA plane");
            }

            // Slide 02 World Space Images Wiring
            if (worldSpaceImagesRoot == null && !sceneRefsAttempted)
            {
                worldSpaceImagesRoot = FindGameObjectEvenIfInactive("Slide02_world_space_images");
            }
            sceneRefsAttempted = true;

            if (worldSpaceImagesRoot != null)
            {
                if (wsImageOffset == null)
                {
                    var t = FindInChildren(worldSpaceImagesRoot.transform, "Offset");
                    if (t != null) wsImageOffset = t.gameObject;
                }
                if (wsImageOffset != null && wsOffsetTMP == null)
                {
                    wsOffsetTMP = wsImageOffset.GetComponentInChildren<TextMeshProUGUI>(true);
                }
                if (wsImagePA == null)
                {
                    var t = FindInChildren(worldSpaceImagesRoot.transform, "PA");
                    if (t != null) wsImagePA = t.gameObject;
                }
                if (wsImageNPA == null)
                {
                    var t = FindInChildren(worldSpaceImagesRoot.transform, "NPA");
                    if (t != null) wsImageNPA = t.gameObject;
                }
            }
        }

        private void CreateMaterials()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

            lineMatGreen = new Material(unlitShader) { color = new Color(0.06f, 0.95f, 0.45f, 1f) };
            lineMatAmber = new Material(unlitShader) { color = new Color(1f, 0.65f, 0.05f, 1f) };
            lineMatCyan = new Material(unlitShader) { color = new Color(0f, 0.85f, 1f, 0.7f) };

            planeMatAmber = CreateTransparentMaterial(unlitShader, new Color(1f, 0.75f, 0.1f, 0.45f));
            planeMatRed = CreateTransparentMaterial(unlitShader, new Color(0.95f, 0.15f, 0.15f, 0.48f));
        }

        private Material CreateTransparentMaterial(Shader shader, Color col)
        {
            Material mat = new Material(shader);
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);   // Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            return mat;
        }

        public void ActivateSlide02()
        {
            isSlide02Active = true;
            FindSceneReferences();
            if (aircraft != null)
            {
                aircraft.gameObject.SetActive(true);
            }

            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (s3 != null)
            {
                s3.DeactivateSlide03();
            }

            var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s7 != null)
            {
                s7.DeactivateSlide07();
            }

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null && aircraft != null)
            {
                camCtrl.SetAircraftTarget(aircraft);
            }

            if (slide02Root == null)
            {
                BuildSlide02Diorama();
            }
            else
            {
                slide02Root.SetActive(true);
            }

            geometryDirty = true;
            lastMinimaPrecisionState = null;
            lastWsPrecisionState = null;
            UpdateApproachGeometry();
            approachDistance = GetTotalTrackDistance();
            prevDustDistance = approachDistance;
            autoDescent = true;
            isPaused = false;

            PositionAircraftOnTrack(approachDistance);
            UpdateMinimaPlanes();
            UpdateWorldSpaceImages();
            DisableConfiguredObjects();
        }

        public void DeactivateSlide02()
        {
            isSlide02Active = false;
            autoDescent = false;
            isPaused = false;
            RestoreConfiguredObjects();
            if (slide02Root != null)
            {
                slide02Root.SetActive(false);
            }

            if (highlightDAPlane != null) highlightDAPlane.SetActive(false);
            if (highlightNPAPlane != null) highlightNPAPlane.SetActive(false);
            if (daPlaneObj != null) daPlaneObj.SetActive(false);
            if (mdaPlaneObj != null) mdaPlaneObj.SetActive(false);

            if (worldSpaceImagesRoot != null) worldSpaceImagesRoot.SetActive(false);
            if (wsImageOffset != null) wsImageOffset.SetActive(false);
            if (wsImagePA != null) wsImagePA.SetActive(false);
            if (wsImageNPA != null) wsImageNPA.SetActive(false);
        }

        private void DisableConfiguredObjects()
        {
            if (objectsToDisableDuringSlide02 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide02.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide02[i];
                if (go == null) continue;
                if (!savedDisabledStates.ContainsKey(go))
                {
                    savedDisabledStates[go] = go.activeSelf;
                }
                if (go.activeSelf) go.SetActive(false);
            }
        }

        private void EnforceConfiguredObjectsDisabled()
        {
            if (objectsToDisableDuringSlide02 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide02.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide02[i];
                if (go != null && go.activeSelf) go.SetActive(false);
            }
        }

        private void RestoreConfiguredObjects()
        {
            foreach (var kvp in savedDisabledStates)
            {
                if (kvp.Key != null) kvp.Key.SetActive(kvp.Value);
            }
            savedDisabledStates.Clear();
        }

        private Vector3 GetEffectiveMeetingPosition()
        {
            Vector3 baseMeet = meetingPointTransform != null
                ? meetingPointTransform.position
                : new Vector3(-811f, 395f, 1178f);

            if (Mathf.Approximately(bendPointExtraDistance, 0f))
                return baseMeet;

            float startHeight = startingPointTransform != null ? startingPointTransform.position.y : 851f;
            float startRefZ = startingPointTransform != null ? startingPointTransform.position.z : 5788f;

            float spanZ = Mathf.Max(1f, startRefZ - baseMeet.z);
            float t = Mathf.Clamp(bendPointExtraDistance / spanZ, 0f, 0.85f);
            float effectiveZ = baseMeet.z + bendPointExtraDistance;
            float effectiveY = Mathf.Lerp(baseMeet.y, startHeight, t);
            return new Vector3(baseMeet.x, effectiveY, effectiveZ);
        }

        private void BuildSlide02Diorama()
        {
            slide02Root = new GameObject("Slide02_Visuals_Root");

            Vector3 meetingPos = GetEffectiveMeetingPosition();

            // 1. Extended Centerline Line
            centerlineLine = CreateLine(slide02Root.transform, "ExtendedCenterline", lineMatCyan, 3.5f);
            centerlineLine.positionCount = 3;
            UpdateExtendedCenterline(meetingPos);

            // 2. Dynamic Approach Track Line
            approachTrackLine = CreateLine(slide02Root.transform, "DynamicApproachTrack", lineMatGreen, 6.0f);

            // 3. Protractor Arcs on Ground (Radiating from bend vertex: ±15° green, ±15°..±45° amber on both sides)
            protractorArcGreen = CreateLine(slide02Root.transform, "Protractor_Arc_Green_Minus15ToPlus15", lineMatGreen, 4.0f);
            protractorArcAmber = CreateLine(slide02Root.transform, "Protractor_Arc_Amber_Plus15To45", lineMatAmber, 4.0f);
            protractorArcAmberRight = CreateLine(slide02Root.transform, "Protractor_Arc_Amber_Minus45ToMinus15", lineMatAmber, 4.0f);
            BuildGroundProtractorArcs();

            // 4. Tower Obstacle Clearance Datum (Establishes MDA)
            BuildTowerObstacleDatum();

            // 5. DA/DH Altitude Plane (Use user's manually positioned & scaled plane if present)
            if (highlightDAPlane != null)
            {
                daPlaneObj = highlightDAPlane;
                Transform existingLbl = daPlaneObj.transform.Find("DA_Plane_Label");
                if (existingLbl != null) DestroyImmediate(existingLbl.gameObject);
            }
            else
            {
                Vector3 daCenter = new Vector3(daPlanePosX, daPlaneAltitudeY, daPlanePosZ);
                daPlaneObj = CreateAltitudePlane(slide02Root.transform, "DA_DH_Gate_200ft",
                    daCenter, new Vector2(daPlaneSize.x, daPlaneSize.z), planeMatAmber);
                daPlaneObj.transform.localScale = daPlaneSize;
            }

            // 6. MDA/MDH Altitude Plane (Non-Precision - user's placed NPA plane if present)
            if (highlightNPAPlane != null)
            {
                mdaPlaneObj = highlightNPAPlane;
                Transform existingLbl = mdaPlaneObj.transform.Find("MDA_Plane_Label");
                if (existingLbl != null) DestroyImmediate(existingLbl.gameObject);
            }
            else
            {
                Vector3 mdaCenter = new Vector3(mdaPlanePosX, mdaPlaneAltitudeY, mdaPlanePosZ);
                mdaPlaneObj = CreateAltitudePlane(slide02Root.transform, "MDA_MDH_Gate_400ft",
                    mdaCenter, new Vector2(mdaPlaneSize.x, mdaPlaneSize.z), planeMatRed);
                mdaPlaneObj.transform.localScale = mdaPlaneSize;
            }
        }

        private void UpdateExtendedCenterline(Vector3 meetingPos)
        {
            if (centerlineLine == null) return;
            float startRefZ = startingPointTransform != null ? startingPointTransform.position.z : 5788f;
            centerlineLine.positionCount = 3;
            centerlineLine.SetPosition(0, touchdownWorldPos);
            centerlineLine.SetPosition(1, new Vector3(meetingPos.x, touchdownWorldPos.y, meetingPos.z));
            centerlineLine.SetPosition(2, new Vector3(meetingPos.x, touchdownWorldPos.y, Mathf.Max(meetingPos.z + 500f, startRefZ + 1200f)));
        }

        private void BuildGroundProtractorArcs()
        {
            float radius = 1800f;
            Vector3 arcCenter = GetEffectiveMeetingPosition();
            float groundY = touchdownWorldPos.y + 1.5f;

            // Green Sector: -15° to +15° (Straight-In corridor, closed wedge from apex -> arc -> apex)
            BuildProtractorSector(protractorArcGreen, arcCenter, groundY, radius, -StraightInHalfAngle, StraightInHalfAngle, closeStartRay: true, closeEndRay: true);

            // Amber Outer Sectors on BOTH sides: +15°..+45° and -15°..-45° (Circling mandatory zones)
            BuildProtractorSector(protractorArcAmber, arcCenter, groundY, radius, StraightInHalfAngle, MaxOffsetHalfAngle, closeStartRay: false, closeEndRay: true);
            BuildProtractorSector(protractorArcAmberRight, arcCenter, groundY, radius, -StraightInHalfAngle, -MaxOffsetHalfAngle, closeStartRay: false, closeEndRay: true);
        }

        private void BuildProtractorSector(LineRenderer lr, Vector3 arcCenter, float groundY, float radius, float startDeg, float endDeg, bool closeStartRay, bool closeEndRay)
        {
            if (lr == null) return;

            int steps = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(endDeg - startDeg)));
            int extraStart = closeStartRay ? 1 : 0;
            int extraEnd = closeEndRay ? 1 : 0;
            lr.positionCount = steps + 1 + extraStart + extraEnd;

            Vector3 apex = new Vector3(arcCenter.x, groundY, arcCenter.z);
            int idx = 0;
            if (closeStartRay)
            {
                lr.SetPosition(idx++, apex);
            }

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float ang = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                float x = arcCenter.x + radius * Mathf.Sin(ang);
                float z = arcCenter.z + radius * Mathf.Cos(ang);
                lr.SetPosition(idx++, new Vector3(x, groundY, z));
            }

            if (closeEndRay)
            {
                lr.SetPosition(idx, apex);
            }
        }

        private void BuildTowerObstacleDatum()
        {
            towerDatumObj = new GameObject("Tower_Obstacle_Clearance_Datum");
            towerDatumObj.transform.SetParent(slide02Root.transform, false);

            Vector3 basePos = towerPosition;
            float topY = basePos.y + towerHeightMeters;

            if (towerObstacle != null)
            {
                Renderer[] rends = towerObstacle.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    topY = b.max.y;
                    basePos = new Vector3(b.center.x, b.min.y, b.center.z);
                    towerHeightMeters = b.size.y;
                    towerPosition = basePos;
                }
            }

            // MOC is 250 ft = 76.2 m above controlling obstacle in final approach area
            float mocMeters = 76.2f;
            mdaAltitudeAGL = Mathf.Max(60f, (topY + mocMeters) - touchdownWorldPos.y);
            float mdaY = touchdownWorldPos.y + mdaAltitudeAGL;

            // Vertical datum line from tower top to MDA floor
            LineRenderer vertLine = CreateLine(towerDatumObj.transform, "VerticalDatumLine", lineMatAmber, 4.0f);
            vertLine.positionCount = 2;
            vertLine.SetPosition(0, new Vector3(basePos.x, topY, basePos.z));
            vertLine.SetPosition(1, new Vector3(basePos.x, mdaY, basePos.z));
        }

        public void SetTrackAngle(float angle)
        {
            trackOffsetAngle = Mathf.Clamp(angle, -MaxOffsetHalfAngle, MaxOffsetHalfAngle);
            UpdateApproachGeometry();
            PositionAircraftOnTrack(approachDistance, snapRotation: true);
            UpdateOffsetWorldSpaceText();
        }

        public void SetPrecisionMode(bool isPrecision)
        {
            showPrecisionApproach = isPrecision;
            UpdateMinimaPlanes();
            UpdateApproachGeometry();
            UpdateWorldSpaceImages();
            PositionAircraftOnTrack(approachDistance, snapRotation: true);
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        private void UpdateApproachGeometry()
        {
            if (approachTrackLine == null) return;

            bool isStraightIn = Mathf.Abs(trackOffsetAngle) <= StraightInHalfAngle;
            Material activeMat = isStraightIn ? lineMatGreen : lineMatAmber;
            if (activeMat != null && lastLineMat != activeMat)
            {
                approachTrackLine.sharedMaterial = activeMat;
                lastLineMat = activeMat;
            }

            // Record current geometry inputs so Update() only rebuilds when something changes
            geometryDirty = false;
            lastGeomAngle = trackOffsetAngle;
            lastGeomPrecision = showPrecisionApproach;
            lastGeomBendExtra = bendPointExtraDistance;
            lastGeomP3Z = point3ZOffset;
            lastGeomPrecP3Z = precisionPoint3Z;
            lastGeomNpaP3Z = nonPrecisionPoint3Z;
            lastGeomUseSepZ = useSeparateZOffsets;
            lastGeomNpaClearance = npaAircraftClearanceY;
            lastGeomNpaIdx2Z = npaIndex2Z;
            lastGeomNpaDipZ = npaDipTargetZ;
            lastGeomNpaDipH = npaDipTargetHeight;
            lastGeomStartPos = startingPointTransform != null ? startingPointTransform.position : Vector3.zero;
            lastGeomMeetPos = meetingPointTransform != null ? meetingPointTransform.position : Vector3.zero;

            // 1. Resolve Anchor Positions (with bend point pushed farther from threshold)
            Vector3 meetingPos = GetEffectiveMeetingPosition();
            UpdateExtendedCenterline(meetingPos);
            BuildGroundProtractorArcs();

            float startHeight = startingPointTransform != null 
                ? startingPointTransform.position.y 
                : 851f;

            float startRefZ = startingPointTransform != null 
                ? startingPointTransform.position.z 
                : 5788f;

            // Horizontal radius from Meeting_point to Starting_point along approach (extended so user has plenty of time to drag angle)
            float R_approach = Mathf.Max(minApproachLegDistance, startRefZ - meetingPos.z);
            float rad = trackOffsetAngle * Mathf.Deg2Rad;

            // Start point: turns with trackOffsetAngle around meetingPos, climbing back along glidepathAngle
            float startX = meetingPos.x + R_approach * Mathf.Sin(rad);
            float startZ = meetingPos.z + R_approach * Mathf.Cos(rad);
            float glideSlopeY = meetingPos.y + R_approach * Mathf.Tan(glidepathAngle * Mathf.Deg2Rad);
            float startY = Mathf.Max(startHeight, glideSlopeY);

            Vector3 p0 = new Vector3(startX, startY, startZ);

            float p3ZOffset = useSeparateZOffsets
                ? (showPrecisionApproach ? precisionPoint3Z : nonPrecisionPoint3Z)
                : point3ZOffset;

            Vector3 pMeet = meetingPos;
            Vector3 pLand = touchdownWorldPos;

            if (showPrecisionApproach)
            {
                // Precision Approach (Highlight DA/DH): smooth tangent Bezier turn around pMeet onto runway centerline
                const int curveSegments = 16;
                int totalPoints = 1 + curveSegments + 2;
                if (activeTrackPoints == null || activeTrackPoints.Length != totalPoints)
                    activeTrackPoints = new Vector3[totalPoints];
                approachTrackLine.positionCount = totalPoints;

                float armIn = Mathf.Min(950f, Vector3.Distance(p0, pMeet) * 0.4f);
                float armOut = Mathf.Min(950f, Mathf.Max(200f, Vector3.Distance(pMeet, pLand) - 1600f));
                Vector3 turnStart = Vector3.MoveTowards(pMeet, p0, armIn);
                Vector3 turnEnd = Vector3.MoveTowards(pMeet, pLand, armOut);

                activeTrackPoints[0] = p0;
                for (int i = 0; i <= curveSegments; i++)
                {
                    float t = (float)i / curveSegments;
                    float u = 1f - t;
                    activeTrackPoints[1 + i] = (u * u * turnStart) + (2f * u * t * pMeet) + (t * t * turnEnd);
                }
                activeTrackPoints[totalPoints - 1] = pLand;
            }
            else
            {
                // Non-Precision Approach (Highlight MDA/MDH):
                // 1) Level flight slightly above MDA plane
                // 2) Wide, tangent Bezier turn + gentle S-curve descent onto final 3-deg glidepath
                float baseMdaY = (highlightNPAPlane != null) ? highlightNPAPlane.transform.position.y : mdaPlaneAltitudeY;
                float mdaY = baseMdaY + Mathf.Max(0f, npaAircraftClearanceY);

                float dMDAFlat = Mathf.Max(950f, npaIndex2Z - meetingPos.z);
                Vector3 p0Level = new Vector3(startX, mdaY, startZ);
                Vector3 pMDA_Flat = new Vector3(meetingPos.x + dMDAFlat * Mathf.Sin(rad), mdaY, meetingPos.z + dMDAFlat * Mathf.Cos(rad));

                Vector3 bendPivot = new Vector3(pMeet.x, mdaY, pMeet.z);
                float targetJoinZ = Mathf.Clamp(Mathf.Min(pMeet.z - 900f, npaDipTargetZ), pLand.z + 1600f, pMeet.z - 250f);
                float finalSpanZ = Mathf.Max(1f, pMeet.z - pLand.z);
                float finalT = Mathf.Clamp01((pMeet.z - targetJoinZ) / finalSpanZ);
                float joinX = Mathf.Lerp(pMeet.x, pLand.x, finalT);
                float joinY = Mathf.Min(mdaY, Mathf.Max(npaDipTargetHeight, pLand.y + (targetJoinZ - pLand.z) * Mathf.Tan(glidepathAngle * Mathf.Deg2Rad)));
                Vector3 pFinalJoin = new Vector3(joinX, joinY, targetJoinZ);

                const int curveSegments = 16;
                int totalPoints = 2 + curveSegments + 1;
                if (activeTrackPoints == null || activeTrackPoints.Length != totalPoints)
                    activeTrackPoints = new Vector3[totalPoints];
                approachTrackLine.positionCount = totalPoints;

                activeTrackPoints[0] = p0Level;
                activeTrackPoints[1] = pMDA_Flat;
                for (int i = 1; i <= curveSegments; i++)
                {
                    float t = (float)i / curveSegments;
                    float u = 1f - t;
                    Vector3 bezPt = (u * u * pMDA_Flat) + (2f * u * t * bendPivot) + (t * t * pFinalJoin);
                    bezPt.y = Mathf.Lerp(mdaY, joinY, Mathf.SmoothStep(0f, 1f, t));
                    activeTrackPoints[1 + i] = bezPt;
                }
                activeTrackPoints[totalPoints - 1] = pLand;
            }

            approachTrackLine.SetPositions(activeTrackPoints);

            UpdateMinimaPlanes();

            // When paused or during manual adjustments, keep the aircraft immediately synced with the track
            if (isPaused || !autoDescent)
            {
                PositionAircraftOnTrack(approachDistance, snapRotation: true);
            }
        }

        private void UpdateMinimaPlanes()
        {
            bool stateChanged = !lastMinimaPrecisionState.HasValue || lastMinimaPrecisionState.Value != showPrecisionApproach;
            lastMinimaPrecisionState = showPrecisionApproach;

            // Both 3D altitude planes are visible simultaneously with dynamic focus (matching the HTML prototype)
            if (daPlaneObj != null)
            {
                if (!daPlaneObj.activeSelf) daPlaneObj.SetActive(true);
                if (stateChanged)
                {
                    if (daPlaneRenderer == null) daPlaneRenderer = daPlaneObj.GetComponent<MeshRenderer>();
                    if (daPlaneRenderer != null && daPlaneRenderer.sharedMaterial != null)
                    {
                        Color c = showPrecisionApproach
                            ? new Color(1f, 0.75f, 0.1f, 0.45f)  // Selected: bright highlight amber
                            : new Color(1f, 0.75f, 0.1f, 0.14f); // Unselected: subtle transparent amber
                        daPlaneRenderer.sharedMaterial.color = c;
                        if (daPlaneRenderer.sharedMaterial.HasProperty("_BaseColor"))
                            daPlaneRenderer.sharedMaterial.SetColor("_BaseColor", c);
                    }
                }
            }

            if (mdaPlaneObj != null)
            {
                if (!mdaPlaneObj.activeSelf) mdaPlaneObj.SetActive(true);
                if (stateChanged)
                {
                    if (mdaPlaneRenderer == null) mdaPlaneRenderer = mdaPlaneObj.GetComponent<MeshRenderer>();
                    if (mdaPlaneRenderer != null && mdaPlaneRenderer.sharedMaterial != null)
                    {
                        Color c = !showPrecisionApproach
                            ? new Color(0.95f, 0.15f, 0.15f, 0.48f)  // Selected: bright highlight red
                            : new Color(0.95f, 0.15f, 0.15f, 0.14f); // Unselected: subtle transparent red
                        mdaPlaneRenderer.sharedMaterial.color = c;
                        if (mdaPlaneRenderer.sharedMaterial.HasProperty("_BaseColor"))
                            mdaPlaneRenderer.sharedMaterial.SetColor("_BaseColor", c);
                    }
                }
            }

            SyncPlaneAltitudes();
            if (stateChanged) UpdateWorldSpaceImages();
        }

        public void SyncPlaneAltitudes()
        {
            if (daPlaneObj != null)
            {
                if (daPlaneObj == highlightDAPlane)
                {
                    Vector3 p = daPlaneObj.transform.position;
                    if (Mathf.Abs(p.y - daPlaneAltitudeY) > 0.001f)
                        daPlaneObj.transform.position = new Vector3(p.x, daPlaneAltitudeY, p.z);
                }
                else
                {
                    SyncPlaneTransform(daPlaneObj, new Vector3(daPlanePosX, daPlaneAltitudeY, daPlanePosZ), daPlaneSize);
                }
            }

            if (mdaPlaneObj != null)
            {
                if (mdaPlaneObj == highlightNPAPlane)
                {
                    Vector3 p = mdaPlaneObj.transform.position;
                    if (Mathf.Abs(p.y - mdaPlaneAltitudeY) > 0.001f)
                        mdaPlaneObj.transform.position = new Vector3(p.x, mdaPlaneAltitudeY, p.z);
                }
                else
                {
                    SyncPlaneTransform(mdaPlaneObj, new Vector3(mdaPlanePosX, mdaPlaneAltitudeY, mdaPlanePosZ), mdaPlaneSize);
                }
            }
        }

        private void SyncPlaneTransform(GameObject planeObj, Vector3 targetPos, Vector3 targetScale)
        {
            if ((planeObj.transform.position - targetPos).sqrMagnitude > 0.0001f)
            {
                planeObj.transform.position = targetPos;
            }
            if ((planeObj.transform.localScale - targetScale).sqrMagnitude > 0.0001f)
            {
                planeObj.transform.localScale = targetScale;
            }
        }

        private void UpdateWorldSpaceImages()
        {
            if (!isSlide02Active) return;
            if (worldSpaceImagesRoot == null && !sceneRefsAttempted) FindSceneReferences();
            if (worldSpaceImagesRoot != null && !worldSpaceImagesRoot.activeSelf) worldSpaceImagesRoot.SetActive(true);
            if (wsImageOffset != null && !wsImageOffset.activeSelf) wsImageOffset.SetActive(true);
            if (wsImagePA != null && wsImagePA.activeSelf != showPrecisionApproach) wsImagePA.SetActive(showPrecisionApproach);
            if (wsImageNPA != null && wsImageNPA.activeSelf != !showPrecisionApproach) wsImageNPA.SetActive(!showPrecisionApproach);

            if (!lastWsPrecisionState.HasValue || lastWsPrecisionState.Value != showPrecisionApproach ||
                Mathf.Abs(trackOffsetAngle - lastUpdatedOffsetAngle) > 0.05f)
            {
                lastWsPrecisionState = showPrecisionApproach;
                UpdateOffsetWorldSpaceText();
            }
        }

        public void UpdateOffsetWorldSpaceText()
        {
            lastUpdatedOffsetAngle = trackOffsetAngle;

            if (wsOffsetTMP == null && !wsLookupAttempted)
            {
                wsLookupAttempted = true;
                if (wsImageOffset == null)
                {
                    if (worldSpaceImagesRoot == null)
                    {
                        worldSpaceImagesRoot = FindGameObjectEvenIfInactive("Slide02_world_space_images");
                    }
                    if (worldSpaceImagesRoot != null)
                    {
                        var t = FindInChildren(worldSpaceImagesRoot.transform, "Offset");
                        if (t != null) wsImageOffset = t.gameObject;
                    }
                }

                if (wsImageOffset != null)
                {
                    wsOffsetTMP = wsImageOffset.GetComponentInChildren<TextMeshProUGUI>(true);
                }
            }

            if (wsOffsetTMP == null) return;

            bool isStraightIn = Mathf.Abs(trackOffsetAngle) <= StraightInHalfAngle;
            string status = isStraightIn
                ? (useColorTagsInOffsetLabel ? "<color=#00FF88>STRAIGHT-IN (±15°)</color>" : "STRAIGHT-IN (±15°)")
                : (useColorTagsInOffsetLabel ? "<color=#FFCC00>CIRCLING (>15°)</color>" : "CIRCLING (>15°)");

            wsOffsetTMP.text = $"OFFSET: {trackOffsetAngle:F0}° -> {status}";
        }

        public float GetTotalTrackDistance()
        {
            if (activeTrackPoints == null || activeTrackPoints.Length < 2) return 6000f;
            float sum = 0f;
            for (int i = 0; i < activeTrackPoints.Length - 1; i++)
            {
                sum += Vector3.Distance(activeTrackPoints[i], activeTrackPoints[i + 1]);
            }
            return sum;
        }

        private bool IsGeometryDirty()
        {
            if (geometryDirty) return true;
            if (!Mathf.Approximately(lastGeomAngle, trackOffsetAngle)) return true;
            if (lastGeomPrecision != showPrecisionApproach) return true;
            if (!Mathf.Approximately(lastGeomBendExtra, bendPointExtraDistance)) return true;
            if (!Mathf.Approximately(lastGeomP3Z, point3ZOffset)) return true;
            if (!Mathf.Approximately(lastGeomPrecP3Z, precisionPoint3Z)) return true;
            if (!Mathf.Approximately(lastGeomNpaP3Z, nonPrecisionPoint3Z)) return true;
            if (lastGeomUseSepZ != useSeparateZOffsets) return true;
            if (!Mathf.Approximately(lastGeomNpaClearance, npaAircraftClearanceY)) return true;
            if (!Mathf.Approximately(lastGeomNpaIdx2Z, npaIndex2Z)) return true;
            if (!Mathf.Approximately(lastGeomNpaDipZ, npaDipTargetZ)) return true;
            if (!Mathf.Approximately(lastGeomNpaDipH, npaDipTargetHeight)) return true;
            Vector3 sp = startingPointTransform != null ? startingPointTransform.position : Vector3.zero;
            Vector3 mp = meetingPointTransform != null ? meetingPointTransform.position : Vector3.zero;
            if ((sp - lastGeomStartPos).sqrMagnitude > 0.0001f) return true;
            if ((mp - lastGeomMeetPos).sqrMagnitude > 0.0001f) return true;
            return false;
        }

        private void Update()
        {
            if (!isSlide02Active) return;

            EnforceConfiguredObjectsDisabled();

            // Live Inspector altitude plane positioning (Play Mode)
            SyncPlaneAltitudes();

            if (autoDescent && !isPaused && aircraft != null)
            {
                float speed = descentSpeed * flightSpeedMultiplier;
                float effectiveRollout = rolloutDistance + Mathf.Max(0f, extraRolloutAfterNoseDown);
                if (approachDistance < 0f && effectiveRollout > 1f)
                {
                    float decelT = Mathf.Clamp01((-approachDistance) / effectiveRollout);
                    speed *= Mathf.Lerp(1.0f, rolloutMinSpeedRatio, Mathf.SmoothStep(0f, 1f, decelT));
                }
                approachDistance -= speed * Time.deltaTime;
                float totalDist = GetTotalTrackDistance();
                if (approachDistance < -effectiveRollout) approachDistance = totalDist;
                PositionAircraftOnTrack(approachDistance);
            }

            // Rebuild lines/planes only when geometry parameters actually change
            if (IsGeometryDirty())
            {
                UpdateApproachGeometry();
            }

            if (Mathf.Abs(trackOffsetAngle - lastUpdatedOffsetAngle) > 0.05f)
            {
                UpdateOffsetWorldSpaceText();
            }
        }

        private void OnValidate()
        {
            SyncPlaneAltitudes();
            UpdateMinimaPlanes();
            if (Application.isPlaying && isSlide02Active)
            {
                UpdateOffsetWorldSpaceText();
            }
        }

        public void PositionAircraftOnTrack(float distanceMeters, bool snapRotation = false)
        {
            if (aircraft == null || activeTrackPoints == null || activeTrackPoints.Length < 2) return;

            int n = activeTrackPoints.Length;
            int lastIdx = n - 1;

            // Cumulative distance along segments backwards from touchdown (activeTrackPoints[lastIdx])
            if (cumDistBuffer == null || cumDistBuffer.Length < n) cumDistBuffer = new float[n];
            float[] cumDist = cumDistBuffer;
            cumDist[lastIdx] = 0f;
            for (int i = lastIdx - 1; i >= 0; i--)
            {
                cumDist[i] = cumDist[i + 1] + Vector3.Distance(activeTrackPoints[i], activeTrackPoints[i + 1]);
            }

            Vector3 planePos;
            Vector3 flightForward;

            if (distanceMeters <= 0f)
            {
                // Touchdown and runway rollout
                planePos = activeTrackPoints[lastIdx] + new Vector3(0f, 0f, distanceMeters);
                Vector3 runwayRoll = (activeTrackPoints[lastIdx] - activeTrackPoints[lastIdx - 1]).normalized;
                runwayRoll.y = 0f;
                flightForward = runwayRoll.sqrMagnitude > 0.01f ? runwayRoll : new Vector3(0f, 0f, -1f);
            }
            else if (distanceMeters >= cumDist[0])
            {
                // At or beyond start point
                planePos = activeTrackPoints[0];
                flightForward = (activeTrackPoints[1] - activeTrackPoints[0]).normalized;
            }
            else
            {
                // Find segment k where cumDist[k] >= distanceMeters > cumDist[k + 1]
                int k = 0;
                for (int i = 0; i < lastIdx; i++)
                {
                    if (distanceMeters <= cumDist[i] && distanceMeters >= cumDist[i + 1])
                    {
                        k = i;
                        break;
                    }
                }

                float segLen = cumDist[k] - cumDist[k + 1];
                float t = Mathf.Clamp01((cumDist[k] - distanceMeters) / Mathf.Max(0.001f, segLen));
                planePos = Vector3.Lerp(activeTrackPoints[k], activeTrackPoints[k + 1], t);
                Vector3 curDir = (activeTrackPoints[k + 1] - activeTrackPoints[k]).normalized;
                Vector3 nextDir = (k + 2 <= lastIdx) ? (activeTrackPoints[k + 2] - activeTrackPoints[k + 1]).normalized : curDir;
                flightForward = Vector3.Slerp(curDir, nextDir, t);
            }

            Vector3 finalSeg = activeTrackPoints[lastIdx] - activeTrackPoints[lastIdx - 1];
            float finalHoriz = Mathf.Max(1f, new Vector2(finalSeg.x, finalSeg.z).magnitude);
            float actualDescentDeg = Mathf.Atan2(Mathf.Max(0.1f, -finalSeg.y), finalHoriz) * Mathf.Rad2Deg;

            if (distanceMeters <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
            {
                ATPL_LandingKinematics.EvaluateUnifiedLanding(
                    distanceMeters, actualDescentDeg, out float flareHeight, out float unityEulerPitchX, postTouchdownRolloutYOffset);
                float planeY = activeTrackPoints[lastIdx].y + flareHeight;
                planePos.y = planeY;

                Vector3 flatFwd = new Vector3(flightForward.x, 0f, flightForward.z);
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.back;
                float yaw = Mathf.Atan2(flatFwd.x, flatFwd.z) * Mathf.Rad2Deg;

                aircraft.position = planePos;
                currentFlightForward = flightForward;
                if (autoDescent && !isPaused)
                {
                    ATPL_LandingKinematics.TriggerTouchdownDustIfCrossed(
                        ref prevDustDistance, distanceMeters, activeTrackPoints[lastIdx], flightForward, aircraft.localScale.x);
                }
                Quaternion targetFlareRot = Quaternion.Euler(unityEulerPitchX, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                aircraft.rotation = (snapRotation || Time.deltaTime <= 0f)
                    ? targetFlareRot
                    : Quaternion.Slerp(aircraft.rotation, targetFlareRot, Time.deltaTime * 12f);
                return;
            }

            aircraft.position = planePos;
            currentFlightForward = flightForward;

            if (autoDescent && !isPaused)
            {
                ATPL_LandingKinematics.TriggerTouchdownDustIfCrossed(
                    ref prevDustDistance, distanceMeters, activeTrackPoints[lastIdx], flightForward, aircraft.localScale.x);
            }

            // Phase 1: Actual A320 stabilized approach pitch (-2.5 deg = +2.5 deg nose-up) smoothly blended on descent + gentle bank on turns
            Vector3 horizFwd = new Vector3(flightForward.x, 0f, flightForward.z);
            if (horizFwd.sqrMagnitude > 0.001f)
            {
                float yaw = Mathf.Atan2(horizFwd.x, horizFwd.z) * Mathf.Rad2Deg;
                float slopeBlend = Mathf.Clamp01(-flightForward.y / 0.04f);
                float approachPitchX = Mathf.Lerp(0f, -ATPL_LandingKinematics.DefaultNoseUpTrimDeg, slopeBlend);
                float yawErr = Mathf.DeltaAngle(yaw, 180f);
                float bankRoll = Mathf.Clamp(-yawErr * 0.4f, -16f, 16f) * Mathf.Clamp01(Mathf.Abs(trackOffsetAngle) / 15f);
                Quaternion targetRot = Quaternion.Euler(approachPitchX, yaw, bankRoll) * Quaternion.Euler(-90f, 0f, 0f);
                if (snapRotation || Time.deltaTime <= 0f)
                {
                    aircraft.rotation = targetRot;
                }
                else
                {
                    aircraft.rotation = Quaternion.Slerp(aircraft.rotation, targetRot, Time.deltaTime * 5.5f);
                }
            }
        }

        #region Helper Visual Creators

        private LineRenderer CreateLine(Transform parent, string name, Material mat, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.material = mat;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private GameObject CreateAltitudePlane(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plane.name = name;
            plane.transform.SetParent(parent, false);
            plane.transform.position = pos;
            plane.transform.rotation = Quaternion.identity;
            plane.transform.localScale = new Vector3(size.x, 2.5f, size.y);

            // Remove collider
            Collider col = plane.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            MeshRenderer mr = plane.GetComponent<MeshRenderer>();
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return plane;
        }

        private GameObject FindGameObjectEvenIfInactive(string name)
        {
            var activeObj = GameObject.Find(name);
            if (activeObj != null) return activeObj;

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.name == name) return root;
                var found = FindInChildren(root.transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private Transform FindInChildren(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindInChildren(child, name);
                if (found != null) return found;
            }
            return null;
        }

        #region Camera Accessors for Slide 02

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraft != null)
            {
                Vector3 fwd = currentFlightForward.sqrMagnitude > 0.001f ? currentFlightForward.normalized : new Vector3(0f, 0f, -1f);
                return aircraft.position + (Vector3.up * cockpitHeightOffset) + (fwd * cockpitForwardOffset);
            }
            return touchdownWorldPos + new Vector3(0f, 250f, 3000f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            Vector3 fwd = currentFlightForward.sqrMagnitude > 0.001f ? currentFlightForward.normalized : new Vector3(0f, 0f, -1f);
            Quaternion look = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(cockpitDownwardPitch, 0f, 0f);
            return look.eulerAngles;
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (followAircraftInSideView && aircraft != null)
            {
                return aircraft.position + sideViewFollowOffset;
            }
            return sideViewPosition;
        }

        public Vector3 GetActiveSideViewEuler()
        {
            if (followAircraftInSideView && aircraft != null)
            {
                return sideViewFollowEuler;
            }
            return sideViewEuler;
        }

        public Vector3 GetActiveTopViewPosition() => topRadarPosition;
        public Vector3 GetActiveTopViewEuler() => topRadarEuler;

        #endregion

        #endregion
    }
}
