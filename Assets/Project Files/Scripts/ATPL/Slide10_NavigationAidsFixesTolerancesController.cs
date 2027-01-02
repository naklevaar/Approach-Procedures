using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum NavaidAidType
    {
        NDB = 0,
        VOR = 1,
        ILS = 2
    }

    /// <summary>
    /// Slide 10: Navigation Aids, Fixes & Tolerances (Figures 8.5 & 8.6 • ICAO Doc 8168 Table A-2-1).
    /// 
    /// Aviation Core Principles:
    /// - Radio navigation fixes are not pinpoints; they are quadrilateral Fix Tolerance Areas formed
    ///   by intersecting angular beams with 2 SD (95% containment) system accuracies:
    ///   * NDB:          ±6.9° track guidance | ±6.2° fix intersection (Amber #F59E0B)
    ///   * VOR:          ±5.2° track guidance | ±4.5° fix intersection (Sky Blue #38BDF8)
    ///   * ILS Localizer: ±2.4° track guidance | ±2.0° fix intersection (Emerald Green #10B981)
    /// - Geometry:
    ///   * As distance from tracking station to fix increases (4 NM to 24 NM), angular fan widens
    ///     linearly (W = 2 * D * tan(theta)), expanding the Fix Tolerance quadrilateral footprint.
    /// - Features:
    ///   1. 3D procedural angular error fans for Station 1 (Tracking) and Station 2 (Cross-radial).
    ///   2. Glowing red 3D Fix Tolerance Area box that dynamically scales with distance and aid type.
    ///   3. 3D ground beacons for Station 1 and Station 2 with pulsing radio wave rings.
    ///   4. Continuous looping aircraft flight down Runway 09 inbound radial through the fix tolerance area.
    ///   5. Scale 2000 dedicated aircraft with proper FBX pitch compensation (-90° X).
    ///   6. Camera views: Top Radar (Figure 8.5 chart plan), Front Inbound, Fix Close-Up, Cockpit Chase.
    /// </summary>
    public class Slide10_NavigationAidsFixesTolerancesController : MonoBehaviour
    {
        [Header("Slide 10 State")]
        [SerializeField] private bool isSlide10Active = false;
        [SerializeField] private NavaidAidType activeAidType = NavaidAidType.VOR;
        [Range(4f, 24f)]
        [SerializeField] private float distanceFromTrackingNavaidNM = 12f;
        [SerializeField] private bool isPaused = false;

        public bool IsSlide10Active => isSlide10Active;
        public NavaidAidType ActiveAidType => activeAidType;
        public int ActiveAidIndex => (int)activeAidType;
        public float DistanceNM => distanceFromTrackingNavaidNM;
        public bool IsPaused => isPaused;

        [Header("Runway 09 Alignment & Coordinates")]
        [SerializeField] private float runwayCenterlineX = -842f;
        [SerializeField] private float groundBaseY = 125f;
        public float GroundBaseY => groundBaseY;
        [SerializeField] private float flightAltitudeY = 1500f;
        [SerializeField] private float metersPerNM = 400f; // Scale calibration: 1 NM = 400 scene units

        [Header("Ground Station Positions")]
        [SerializeField] private Vector3 station1TrackingPos = new Vector3(-842f, 125f, 500f);
        [SerializeField] private Vector3 station2CrossPos = new Vector3(3500f, 125f, 5300f);

        [Header("Side Follow Camera (Inspector Controlled)")]
        [SerializeField] private bool followAircraftInSideView = true;
        [SerializeField] private Vector3 sideViewFollowOffset = new Vector3(2600f, 450f, 0f);
        [SerializeField] private Vector3 sideViewFollowEuler = new Vector3(8f, -90f, 0f);
        public bool FollowAircraftInSideView => followAircraftInSideView && aircraftSlide10 != null;

        [Header("Flight Dynamics & Dedicated Aircraft")]
        [SerializeField] private GameObject aircraftSlide10;
        [Range(500f, 3000f)]
        [SerializeField] private float aircraftScaleMultiplier = 2000f;
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);
        [SerializeField] private float flightSpeed = 1600f; // World units per second
        [SerializeField] private float flightCorridorStartZ = 12000f;
        [SerializeField] private float flightCorridorEndZ = 800f;
        private float currentAircraftZ = 12000f;

        // Visual Objects
        private GameObject slide10Root;
        private GameObject st1TrackingFanObj;
        private GameObject st2CrossFanObj;
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject fixToleranceBoxObj;
        private GameObject station1BeaconObj;
        private GameObject station2BeaconObj;
        private GameObject pulsingRing1Obj;
        private GameObject pulsingRing2Obj;
        private GameObject billboardTextObj;
        private TextMesh billboardTextMesh;
        private LineRenderer st1LeftBoundaryLine;
        private LineRenderer st1RightBoundaryLine;
        private LineRenderer st2LeftBoundaryLine;
        private LineRenderer st2RightBoundaryLine;
        private LineRenderer inboundCenterline;

        private readonly List<GameObject> otherActiveAircraft = new List<GameObject>();

        // System Accuracy Specs (ICAO Doc 8168 Table A-2-1)
        public struct AidSpec
        {
            public string name;
            public float trackDeg;
            public float fixDeg;
            public Color color;
        }

        private static readonly Dictionary<NavaidAidType, AidSpec> AidSpecs = new Dictionary<NavaidAidType, AidSpec>()
        {
            { NavaidAidType.NDB, new AidSpec { name = "NDB", trackDeg = 6.9f, fixDeg = 6.2f, color = new Color(0.96f, 0.62f, 0.07f) } },
            { NavaidAidType.VOR, new AidSpec { name = "VOR", trackDeg = 5.2f, fixDeg = 4.5f, color = new Color(0.22f, 0.74f, 0.97f) } },
            { NavaidAidType.ILS, new AidSpec { name = "ILS LOC", trackDeg = 2.4f, fixDeg = 2.0f, color = new Color(0.06f, 0.73f, 0.51f) } }
        };

        public AidSpec CurrentSpec => AidSpecs[activeAidType];

        // Calculated values for UI
        public float CrossTrackWidthMeters { get; private set; }
        public float CrossTrackWidthNM { get; private set; }
        public float AlongTrackLengthMeters { get; private set; }
        public float AlongTrackLengthNM { get; private set; }
        public float FixToleranceAreaNM2 { get; private set; }
        public Vector3 CurrentFixPosition { get; private set; }

        private void Awake()
        {
            // Initial positioning
            currentAircraftZ = flightCorridorStartZ;
        }

        private void Update()
        {
            if (!isSlide10Active) return;

            // 1. Advance aircraft kinematics continuously
            if (!isPaused && aircraftSlide10 != null)
            {
                currentAircraftZ -= flightSpeed * Time.deltaTime;
                if (currentAircraftZ <= flightCorridorEndZ)
                {
                    currentAircraftZ = flightCorridorStartZ;
                }

                Vector3 acPos = new Vector3(runwayCenterlineX, flightAltitudeY, currentAircraftZ);
                aircraftSlide10.transform.position = acPos;
                aircraftSlide10.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(aircraftEulerOffset);
            }

            // 2. Animate radio waves pulsing from ground stations
            AnimateRadioPulses();

            // 3. Keep billboard text facing camera
            Camera cam = Camera.main;
            if (cam != null && billboardTextObj != null)
            {
                billboardTextObj.transform.rotation = Quaternion.LookRotation(
                    billboardTextObj.transform.position - cam.transform.position
                );
            }
        }

        #region Activation & Lifecycle

        public void ActivateSlide10()
        {
            isSlide10Active = true;
            isPaused = false;
            currentAircraftZ = flightCorridorStartZ;

            // Slide 10: ensure Cockpit_POV_Camera far clipping plane is 100000
            SetCockpitCameraFarClip(100000f);

            EnsureSlide10Diorama();
            if (!show3DTexts)
            {
                Remove3DTexts();
            }
            EnsureDedicatedAircraft();
            IsolateOtherSlideAircraft();

            UpdateDioramaGeometry();
        }

        public void DeactivateSlide10()
        {
            isSlide10Active = false;

            if (slide10Root != null)
            {
                slide10Root.SetActive(false);
            }

            if (aircraftSlide10 != null)
            {
                aircraftSlide10.SetActive(false);
            }

            RestoreOtherSlideAircraft();

            // Restore Cockpit_POV_Camera far clipping plane to normal 10000 when leaving Slide 10
            SetCockpitCameraFarClip(10000f);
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

        public void SetAidType(NavaidAidType newType)
        {
            activeAidType = newType;
            UpdateDioramaGeometry();
        }

        public void SetDistanceNM(float nm)
        {
            distanceFromTrackingNavaidNM = Mathf.Clamp(nm, 4f, 24f);
            UpdateDioramaGeometry();
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void ResetFlight()
        {
            currentAircraftZ = flightCorridorStartZ;
        }

        #endregion

        #region Geometry & Math Updates

        public void UpdateDioramaGeometry()
        {
            EnsureSlide10Diorama();

            AidSpec spec = CurrentSpec;
            float distFromSt1Meters = distanceFromTrackingNavaidNM * metersPerNM;
            float fixZ = station1TrackingPos.z + distFromSt1Meters;
            CurrentFixPosition = new Vector3(runwayCenterlineX, flightAltitudeY, fixZ);

            // 1. Station 1 Tracking Width (Cross-Track)
            float thetaTrackRad = spec.trackDeg * Mathf.Deg2Rad;
            float halfCrossWidth = distFromSt1Meters * Mathf.Tan(thetaTrackRad);
            CrossTrackWidthMeters = halfCrossWidth * 2f;
            CrossTrackWidthNM = CrossTrackWidthMeters / metersPerNM;

            // 2. Station 2 Fix Width (Along-Track)
            float distToSt2Meters = Vector3.Distance(station2CrossPos, CurrentFixPosition);
            float thetaFixRad = spec.fixDeg * Mathf.Deg2Rad;
            float halfFixWidth = distToSt2Meters * Mathf.Tan(thetaFixRad);
            // Angle between Station 2 line and centerline
            float deltaX = Mathf.Abs(station2CrossPos.x - runwayCenterlineX);
            float deltaZ = Mathf.Abs(station2CrossPos.z - fixZ);
            float sinAngle = Mathf.Max(0.45f, deltaX / Mathf.Max(1f, distToSt2Meters));
            AlongTrackLengthMeters = (halfFixWidth * 2f) / sinAngle;
            AlongTrackLengthNM = AlongTrackLengthMeters / metersPerNM;

            // 3. Fix Tolerance Area Footprint
            FixToleranceAreaNM2 = CrossTrackWidthNM * AlongTrackLengthNM;

            // 4. Update Fix Tolerance 3D Box
            if (fixToleranceBoxObj != null)
            {
                fixToleranceBoxObj.transform.position = CurrentFixPosition;
                fixToleranceBoxObj.transform.localScale = new Vector3(
                    Mathf.Max(20f, CrossTrackWidthMeters),
                    120f,
                    Mathf.Max(20f, AlongTrackLengthMeters)
                );
            }

            // 5. Update Station 1 Tracking Wedge Mesh & Laser Lines
            UpdateStation1Wedge(spec, fixZ);

            // 6. Update Station 2 Cross-Radial Wedge Mesh & Laser Lines
            UpdateStation2Wedge(spec, CurrentFixPosition);

            // 7. Update Centerline Inbound Track
            if (inboundCenterline != null)
            {
                inboundCenterline.startColor = spec.color;
                inboundCenterline.endColor = spec.color;
                inboundCenterline.SetPosition(0, new Vector3(runwayCenterlineX, flightAltitudeY, flightCorridorStartZ));
                inboundCenterline.SetPosition(1, new Vector3(runwayCenterlineX, flightAltitudeY, flightCorridorEndZ));
            }

            // 8. Update 3D Billboard Text
            if (billboardTextObj != null && billboardTextMesh != null)
            {
                billboardTextObj.transform.position = CurrentFixPosition + new Vector3(0f, 220f, 0f);
                string hexCol = ColorUtility.ToHtmlStringRGB(spec.color);
                billboardTextMesh.text =
                    $"<b><color=#EF4444>FIG 8.5 FIX TOLERANCE AREA</color></b>\n" +
                    $"<color=#{hexCol}>FIX \"DELTA\" • {spec.name} (±{spec.trackDeg:F1}° Track / ±{spec.fixDeg:F1}° Fix)</color>\n" +
                    $"<color=#FCD34D>Cross-Track: ±{CrossTrackWidthNM * 0.5f:F2} NM ({CrossTrackWidthMeters * 0.5f:F0} m) | Along-Track: ±{AlongTrackLengthNM * 0.5f:F2} NM ({AlongTrackLengthMeters * 0.5f:F0} m)</color>\n" +
                    $"<color=#38BDF8>Uncertainty Footprint: <b>{FixToleranceAreaNM2:F2} NM²</b> (Dist to Navaid: {distanceFromTrackingNavaidNM:F0} NM)</color>";
            }
        }

        private void UpdateStation1Wedge(AidSpec spec, float fixZ)
        {
            if (st1TrackingFanObj == null) return;

            float endZ = Mathf.Max(fixZ + 2500f, flightCorridorStartZ);
            float totalLen = endZ - station1TrackingPos.z;
            float thetaRad = spec.trackDeg * Mathf.Deg2Rad;
            float endHalfW = totalLen * Mathf.Tan(thetaRad);

            Vector3 pApex = new Vector3(station1TrackingPos.x, flightAltitudeY, station1TrackingPos.z);
            Vector3 pLeft = new Vector3(station1TrackingPos.x - endHalfW, flightAltitudeY, endZ);
            Vector3 pRight = new Vector3(station1TrackingPos.x + endHalfW, flightAltitudeY, endZ);

            BuildTriangleMesh(st1TrackingFanObj, pApex, pLeft, pRight, spec.color, 0.22f);

            if (st1LeftBoundaryLine != null)
            {
                st1LeftBoundaryLine.startColor = spec.color;
                st1LeftBoundaryLine.endColor = spec.color;
                st1LeftBoundaryLine.SetPosition(0, pApex);
                st1LeftBoundaryLine.SetPosition(1, pLeft);
            }

            if (st1RightBoundaryLine != null)
            {
                st1RightBoundaryLine.startColor = spec.color;
                st1RightBoundaryLine.endColor = spec.color;
                st1RightBoundaryLine.SetPosition(0, pApex);
                st1RightBoundaryLine.SetPosition(1, pRight);
            }
        }

        private void UpdateStation2Wedge(AidSpec spec, Vector3 fixPos)
        {
            if (st2CrossFanObj == null) return;

            Color purpleCross = new Color(0.66f, 0.33f, 0.97f);
            Vector3 st2PosAtAlt = new Vector3(station2CrossPos.x, flightAltitudeY, station2CrossPos.z);
            Vector3 dirToFix = (fixPos - st2PosAtAlt).normalized;
            Vector3 perpDir = new Vector3(-dirToFix.z, 0f, dirToFix.x);

            float distBeyondFix = 2500f;
            Vector3 pFarCenter = fixPos + (dirToFix * distBeyondFix);
            float totalLen = Vector3.Distance(st2PosAtAlt, pFarCenter);
            float thetaRad = spec.fixDeg * Mathf.Deg2Rad;
            float endHalfW = totalLen * Mathf.Tan(thetaRad);

            Vector3 pLeft = pFarCenter + (perpDir * endHalfW);
            Vector3 pRight = pFarCenter - (perpDir * endHalfW);

            BuildTriangleMesh(st2CrossFanObj, st2PosAtAlt, pLeft, pRight, purpleCross, 0.22f);

            if (st2LeftBoundaryLine != null)
            {
                st2LeftBoundaryLine.startColor = purpleCross;
                st2LeftBoundaryLine.endColor = purpleCross;
                st2LeftBoundaryLine.SetPosition(0, st2PosAtAlt);
                st2LeftBoundaryLine.SetPosition(1, pLeft);
            }

            if (st2RightBoundaryLine != null)
            {
                st2RightBoundaryLine.startColor = purpleCross;
                st2RightBoundaryLine.endColor = purpleCross;
                st2RightBoundaryLine.SetPosition(0, st2PosAtAlt);
                st2RightBoundaryLine.SetPosition(1, pRight);
            }
        }

        #endregion

        #region Radio Pulses Animation

        private void AnimateRadioPulses()
        {
            float t = Time.time * 1.5f;
            float phase1 = (t % 1f);
            float phase2 = ((t + 0.5f) % 1f);

            if (pulsingRing1Obj != null)
            {
                float s1 = Mathf.Lerp(100f, 1400f, phase1);
                pulsingRing1Obj.transform.localScale = new Vector3(s1, 10f, s1);
                var rend = pulsingRing1Obj.GetComponent<Renderer>();
                if (rend != null && rend.material != null)
                {
                    Color c = CurrentSpec.color;
                    c.a = Mathf.Lerp(0.6f, 0f, phase1);
                    rend.material.color = c;
                }
            }

            if (pulsingRing2Obj != null)
            {
                float s2 = Mathf.Lerp(100f, 1400f, phase2);
                pulsingRing2Obj.transform.localScale = new Vector3(s2, 10f, s2);
                var rend = pulsingRing2Obj.GetComponent<Renderer>();
                if (rend != null && rend.material != null)
                {
                    Color c = new Color(0.66f, 0.33f, 0.97f);
                    c.a = Mathf.Lerp(0.6f, 0f, phase2);
                    rend.material.color = c;
                }
            }
        }

        #endregion

        #region Diorama Creation & Primitives

        private void EnsureSlide10Diorama()
        {
            if (slide10Root == null)
            {
                slide10Root = new GameObject("Slide10_DioramaRoot");
                slide10Root.transform.position = Vector3.zero;
            }
            slide10Root.SetActive(true);

            // 1. Station 1 Ground Beacon
            if (station1BeaconObj == null)
            {
                station1BeaconObj = CreateBeaconMarker("Slide10_Station1_Beacon", station1TrackingPos, CurrentSpec.color, "STATION 1: TRACKING NAVAID (RWY 09)");
                station1BeaconObj.transform.SetParent(slide10Root.transform, false);
            }

            // 2. Station 2 Ground Beacon
            if (station2BeaconObj == null)
            {
                station2BeaconObj = CreateBeaconMarker("Slide10_Station2_Beacon", station2CrossPos, new Color(0.66f, 0.33f, 0.97f), "STATION 2: CROSS-RADIAL NAVAID");
                station2BeaconObj.transform.SetParent(slide10Root.transform, false);
            }

            // 3. Station 1 Pulsing Radio Ring
            if (pulsingRing1Obj == null)
            {
                pulsingRing1Obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pulsingRing1Obj.name = "Slide10_PulsingRing_St1";
                pulsingRing1Obj.transform.SetParent(slide10Root.transform, false);
                pulsingRing1Obj.transform.position = station1TrackingPos + new Vector3(0f, 5f, 0f);
                var col = pulsingRing1Obj.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var rend = pulsingRing1Obj.GetComponent<Renderer>();
                rend.material = CreateTransparentMaterial(CurrentSpec.color, 0.4f);
            }

            // 4. Station 2 Pulsing Radio Ring
            if (pulsingRing2Obj == null)
            {
                pulsingRing2Obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pulsingRing2Obj.name = "Slide10_PulsingRing_St2";
                pulsingRing2Obj.transform.SetParent(slide10Root.transform, false);
                pulsingRing2Obj.transform.position = station2CrossPos + new Vector3(0f, 5f, 0f);
                var col = pulsingRing2Obj.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var rend = pulsingRing2Obj.GetComponent<Renderer>();
                rend.material = CreateTransparentMaterial(new Color(0.66f, 0.33f, 0.97f), 0.4f);
            }

            // 5. Station 1 Angular Fan Mesh
            if (st1TrackingFanObj == null)
            {
                st1TrackingFanObj = new GameObject("Slide10_St1_TrackingFan");
                st1TrackingFanObj.transform.SetParent(slide10Root.transform, false);
                st1TrackingFanObj.AddComponent<MeshFilter>();
                var mr = st1TrackingFanObj.AddComponent<MeshRenderer>();
                mr.material = CreateTransparentMaterial(CurrentSpec.color, 0.22f);

                st1LeftBoundaryLine = CreateLaserLine("St1_Left_Boundary", slide10Root.transform, CurrentSpec.color, 12f);
                st1RightBoundaryLine = CreateLaserLine("St1_Right_Boundary", slide10Root.transform, CurrentSpec.color, 12f);
            }

            // 6. Station 2 Angular Fan Mesh
            if (st2CrossFanObj == null)
            {
                st2CrossFanObj = new GameObject("Slide10_St2_CrossFan");
                st2CrossFanObj.transform.SetParent(slide10Root.transform, false);
                st2CrossFanObj.AddComponent<MeshFilter>();
                var mr = st2CrossFanObj.AddComponent<MeshRenderer>();
                mr.material = CreateTransparentMaterial(new Color(0.66f, 0.33f, 0.97f), 0.22f);

                st2LeftBoundaryLine = CreateLaserLine("St2_Left_Boundary", slide10Root.transform, new Color(0.66f, 0.33f, 0.97f), 12f);
                st2RightBoundaryLine = CreateLaserLine("St2_Right_Boundary", slide10Root.transform, new Color(0.66f, 0.33f, 0.97f), 12f);
            }

            // 7. Fix Tolerance Box
            if (fixToleranceBoxObj == null)
            {
                fixToleranceBoxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fixToleranceBoxObj.name = "Slide10_FixTolerance_Box";
                fixToleranceBoxObj.transform.SetParent(slide10Root.transform, false);
                var col = fixToleranceBoxObj.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var rend = fixToleranceBoxObj.GetComponent<Renderer>();
                rend.material = CreateTransparentMaterial(new Color(0.94f, 0.27f, 0.27f), 0.50f);
            }

            // 8. Inbound Centerline
            if (inboundCenterline == null)
            {
                inboundCenterline = CreateLaserLine("Slide10_Inbound_Centerline", slide10Root.transform, CurrentSpec.color, 16f);
            }

            // 9. Billboard 3D Readout Text (Disabled if show3DTexts is false)
            if (show3DTexts && billboardTextObj == null)
            {
                billboardTextObj = new GameObject("Slide10_Billboard_Text");
                billboardTextObj.transform.SetParent(slide10Root.transform, false);
                billboardTextMesh = billboardTextObj.AddComponent<TextMesh>();
                billboardTextMesh.fontSize = 28;
                billboardTextMesh.characterSize = 5.5f;
                billboardTextMesh.anchor = TextAnchor.MiddleCenter;
                billboardTextMesh.alignment = TextAlignment.Center;
                billboardTextMesh.color = Color.white;
            }
        }

        public void Remove3DTexts()
        {
            if (billboardTextObj != null)
            {
                Destroy(billboardTextObj);
                billboardTextObj = null;
                billboardTextMesh = null;
            }

            if (slide10Root != null)
            {
                var textMeshes = slide10Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null && tm.gameObject != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        private GameObject CreateBeaconMarker(string name, Vector3 pos, Color themeColor, string labelText)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;

            // Mast
            GameObject mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mast.name = "Mast";
            mast.transform.SetParent(root.transform, false);
            mast.transform.localPosition = new Vector3(0f, 60f, 0f);
            mast.transform.localScale = new Vector3(30f, 60f, 30f);
            var colM = mast.GetComponent<Collider>();
            if (colM != null) Destroy(colM);
            var rendM = mast.GetComponent<Renderer>();
            rendM.material = CreateTransparentMaterial(Color.white, 0.9f);

            // Dome / Top Sphere
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Dome";
            dome.transform.SetParent(root.transform, false);
            dome.transform.localPosition = new Vector3(0f, 130f, 0f);
            dome.transform.localScale = new Vector3(70f, 70f, 70f);
            var colD = dome.GetComponent<Collider>();
            if (colD != null) Destroy(colD);
            var rendD = dome.GetComponent<Renderer>();
            rendD.material = CreateTransparentMaterial(themeColor, 0.95f);

            // Beacon Text
            if (show3DTexts)
            {
                GameObject txtObj = new GameObject("Beacon_Label");
                txtObj.transform.SetParent(root.transform, false);
                txtObj.transform.localPosition = new Vector3(0f, 210f, 0f);
                var tm = txtObj.AddComponent<TextMesh>();
                tm.text = $"<b>{labelText}</b>";
                tm.fontSize = 26;
                tm.characterSize = 5.0f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = themeColor;
            }

            return root;
        }

        private LineRenderer CreateLaserLine(string name, Transform parent, Color color, float width)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.material = CreateTransparentMaterial(color, 0.95f);
            lr.startColor = color;
            lr.endColor = color;
            return lr;
        }

        private Material CreateTransparentMaterial(Color color, float alpha)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Standard");

            Material mat = new Material(s);
            color.a = alpha;
            mat.color = color;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);

            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        private void BuildTriangleMesh(GameObject targetObj, Vector3 p0, Vector3 p1, Vector3 p2, Color color, float alpha)
        {
            MeshFilter mf = targetObj.GetComponent<MeshFilter>();
            if (mf == null) return;

            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = targetObj.name + "_Mesh";
                mf.sharedMesh = mesh;
            }
            mesh.Clear();

            // Double sided triangle
            Vector3[] vertices = new Vector3[]
            {
                p0, p1, p2, // Front
                p0, p2, p1  // Back
            };

            int[] triangles = new int[]
            {
                0, 1, 2,
                3, 4, 5
            };

            Vector2[] uvs = new Vector2[]
            {
                new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            };

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var rend = targetObj.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = CreateTransparentMaterial(color, alpha);
            }
        }

        #endregion

        #region Dedicated Aircraft Setup & Isolation

        private void EnsureDedicatedAircraft()
        {
            if (aircraftSlide10 != null)
            {
                aircraftSlide10.SetActive(true);
                aircraftSlide10.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_10");
            if (existing != null)
            {
                aircraftSlide10 = existing;
                aircraftSlide10.SetActive(true);
                aircraftSlide10.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                return;
            }

            GameObject template = null;
            var candidates = new string[]
            {
                "Low Poly Filler Flight_for_slide_09",
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (5)"
            };

            foreach (var c in candidates)
            {
                template = GameObject.Find(c);
                if (template != null) break;
            }

            if (template == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name.Contains("Low Poly Filler Flight"))
                    {
                        template = go;
                        break;
                    }
                }
            }

            if (template != null)
            {
                aircraftSlide10 = Instantiate(template);
                aircraftSlide10.name = "Low Poly Filler Flight_for_slide_10";
                aircraftSlide10.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                aircraftSlide10.SetActive(true);
            }
            else
            {
                Debug.LogError("[Slide 10] Could not find template to instantiate aircraft!");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            otherActiveAircraft.Clear();

            string[] candidateNames = new string[]
            {
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (5)",
                "Low Poly Filler Flight_2",
                "Low Poly Filler Flight_for_slide_16",
                "Low Poly Filler Flight_for_slide_15",
                "Low Poly Filler Flight_for_slide_14",
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_09",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_for_slide_07",
                "Low Poly Filler Flight_for_slide_06",
                "Low Poly Filler Flight_for_slide_05",
                "Low Poly Filler Flight_for_slide_04",
                "Low Poly Filler Flight_ for_slide_03",
                "A320_General",
                "F-15Eagle"
            };

            foreach (var n in candidateNames)
            {
                var go = GameObject.Find(n);
                if (go != null && go != aircraftSlide10)
                {
                    if (go.activeSelf) otherActiveAircraft.Add(go);
                    go.SetActive(false);
                }
            }

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go.scene.isLoaded && go != aircraftSlide10)
                {
                    if ((go.name.StartsWith("Low Poly Filler Flight") || go.name.Contains("A320") || go.name.Contains("F-15")) && go.activeSelf)
                    {
                        if (!otherActiveAircraft.Contains(go)) otherActiveAircraft.Add(go);
                        go.SetActive(false);
                    }
                }
            }
        }

        private void RestoreOtherSlideAircraft()
        {
            foreach (var go in otherActiveAircraft)
            {
                if (go != null) go.SetActive(true);
            }
            otherActiveAircraft.Clear();
        }

        #endregion

        #region Camera Anchors

        public Vector3 GetActiveTopViewPosition()
        {
            float fixZ = station1TrackingPos.z + (distanceFromTrackingNavaidNM * metersPerNM);
            return new Vector3(runwayCenterlineX + 1000f, 17000f, fixZ);
        }

        public Vector3 GetActiveTopViewEuler()
        {
            return new Vector3(90f, 180f, 0f);
        }

        public Vector3 GetActiveFrontViewPosition()
        {
            float fixZ = station1TrackingPos.z + (distanceFromTrackingNavaidNM * metersPerNM);
            return new Vector3(runwayCenterlineX, 2600f, fixZ + 3600f);
        }

        public Vector3 GetActiveFrontViewEuler()
        {
            return new Vector3(15f, 180f, 0f);
        }

        public Vector3 GetActiveFixViewPosition()
        {
            if (followAircraftInSideView && aircraftSlide10 != null)
            {
                return aircraftSlide10.transform.position + sideViewFollowOffset;
            }
            float fixZ = station1TrackingPos.z + (distanceFromTrackingNavaidNM * metersPerNM);
            return new Vector3(runwayCenterlineX + 850f, flightAltitudeY + 380f, fixZ + 1200f);
        }

        public Vector3 GetActiveFixViewEuler()
        {
            if (followAircraftInSideView && aircraftSlide10 != null)
            {
                return sideViewFollowEuler;
            }
            float fixZ = station1TrackingPos.z + (distanceFromTrackingNavaidNM * metersPerNM);
            Vector3 camPos = GetActiveFixViewPosition();
            Vector3 target = new Vector3(runwayCenterlineX, flightAltitudeY, fixZ);
            return Quaternion.LookRotation(target - camPos).eulerAngles;
        }

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide10 != null)
            {
                return aircraftSlide10.transform.position + new Vector3(0f, 180f, 480f);
            }
            return new Vector3(runwayCenterlineX, flightAltitudeY + 180f, currentAircraftZ + 480f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            return new Vector3(10f, 180f, 0f);
        }

        #endregion
    }
}
