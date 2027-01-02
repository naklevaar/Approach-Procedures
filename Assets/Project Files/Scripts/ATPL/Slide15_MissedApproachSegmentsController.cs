using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum Slide15Mode
    {
        FlyToMaptFirst = 0,    // Legal & Safe: fly straight over MAPt before commencing turn
        TurnEarlyAt2_5NM = 1   // Hazardous: turns early at 2.5 NM directly toward Wheel of Brisbane
    }

    /// <summary>
    /// Slide 15: The 3 Segments of a Missed Approach (Oxford ATPL Figure 8.25)
    /// Features:
    /// - 3-Segment Missed Approach Breakdown:
    ///   1. Initial Segment: MAPt to SOC with aerodynamic Momentum Dip below DA.
    ///   2. Intermediate Segment: SOC to 50m MOC with straight 2.5%+ climb.
    ///   3. Final Segment: 50m MOC to holding altitude (turns permitted).
    /// - Early Missed Approach Hazard Demonstration:
    ///   - Turn Early at 2.5 NM (Hazard): Immediate right turn toward "Wheel of Brisbane" obstacle.
    ///     Visual path line directly collides with Wheel of Brisbane, while aircraft flies near-miss
    ///     and triggers GPWS "TERRAIN AHEAD - PULL UP" alert.
    ///   - Fly to MAPt First (Legal & Safe): Aircraft continues straight to MAPt on centerline,
    ///     climbs through initial momentum dip and intermediate segment, then turns safely clear of obstacles.
    /// - Wheel of Brisbane Obstacle: locked to exact world placement:
    ///   Position: (-9524, 95, -5130), Rotation: (0, 90, 0), Scale: (5.01234, 5.01234, 5.01234).
    /// - Dedicated aircraft: Low Poly Filler Flight_for_slide_15 (scale 500).
    /// - High quality 3-camera rig: Side Profile (Default), Cockpit POV, Top Radar Overview.
    /// </summary>
    public class Slide15_MissedApproachSegmentsController : MonoBehaviour
    {
        [Header("Slide 15 State")]
        [SerializeField] private bool isSlide15Active = false;
        [SerializeField] private Slide15Mode activeMode = Slide15Mode.FlyToMaptFirst;
        [SerializeField] private bool isPaused = false;

        public bool IsSlide15Active => isSlide15Active;
        public Slide15Mode ActiveMode => activeMode;
        public bool IsPaused => isPaused;

        [Header("Runway & Approach Geometry (Parity with Slide 01)")]
        [SerializeField] private Vector3 runwayTouchdownPos = new Vector3(-842f, 135f, 316f);
        [SerializeField] private float runwayCenterlineX = -842f;
        [SerializeField] private float glidepathAngle = 3.0f; // 3.0° descent

        [Header("Wheel of Brisbane Obstacle (Exact World Placement)")]
        [SerializeField] private Vector3 brisbanePosition = new Vector3(-9524.0f, 95.0f, -5130.0f);
        [SerializeField] private Vector3 brisbaneEuler = new Vector3(0f, 90.0f, 0f);
        [SerializeField] private Vector3 brisbaneScale = new Vector3(5.01234f, 5.01234f, 5.01234f);
        [SerializeField] private GameObject wheelOfBrisbaneObject;

        [Header("Early Turn Exclusive Mountain")]
        [SerializeField] private GameObject mountainForEarlyTurn;

        [Header("Slide 14 - Objects To Disable")]
        [Tooltip("GameObjects (e.g. building blocks around the Early Turn mountain) to disable when Early Turn mountain is active, and automatically restore on exit")]
        [SerializeField] private List<GameObject> objectsToDisableDuringSlide14 = new List<GameObject>();
        private readonly Dictionary<GameObject, bool> savedDisabledStates = new Dictionary<GameObject, bool>();

        [Header("Turn Early Path & Height Tuning")]
        [Tooltip("Additional vertical height offset applied to early turn approach and turn path")]
        [SerializeField] private float turnEarlyHeightOffset = 180f;

        [Tooltip("Target impact altitude (Y MSL) on Wheel of Brisbane structure")]
        [SerializeField] private float brisbaneTargetAltitude = 1800f;

        [Header("Obstacle Collision Stop Tuning")]
        [Tooltip("Distance in world units to stop the aircraft before the Wheel of Brisbane obstacle")]
        [Range(100f, 800f)]
        [SerializeField] private float stopDistanceBeforeObstacle = 350f;

        [Tooltip("Automatically stop aircraft before impact so imminent collision is demonstrated")]
        [SerializeField] private bool stopBeforeObstacle = true;

        private bool hasReachedObstacleStop = false;

        public float TurnEarlyHeightOffset => turnEarlyHeightOffset;
        public float BrisbaneTargetAltitude => brisbaneTargetAltitude;
        public float StopDistanceBeforeObstacle => stopDistanceBeforeObstacle;
        public bool StopBeforeObstacle => stopBeforeObstacle;
        public bool HasReachedObstacleStop => hasReachedObstacleStop;

        [Header("Initial Phase Elevation Tuning")]
        [Tooltip("Additional elevation offset for the Initial Phase (MAPt & momentum dip) to keep aircraft well clear of ground")]
        [Range(0f, 300f)]
        [SerializeField] private float initialPhaseElevationOffset = 140.0f;

        public float InitialPhaseElevationOffset
        {
            get => initialPhaseElevationOffset;
            set
            {
                initialPhaseElevationOffset = Mathf.Clamp(value, 0f, 300f);
                if (isSlide15Active) RebuildSplines();
            }
        }

        [Header("Go-Around & Climb Parameters (Interactive Tuning)")]
        [Tooltip("Distance before MAPt where early go-around is initiated in NM (default 2.5 NM)")]
        [Range(0.5f, 5.0f)]
        [SerializeField] private float goAroundDistNM = 2.5f;

        [Tooltip("Climb gradient percentage during missed approach (default 3.5%, min 2.5%)")]
        [Range(2.5f, 7.0f)]
        [SerializeField] private float climbGradientPercent = 3.5f;

        [Tooltip("Aircraft approach & climb flight speed in world units per second")]
        [Range(50f, 600f)]
        [SerializeField] private float flightSpeed = 220f;

        [Header("Standard Missed Approach (Near Tower Go-Around & 3 Phases)")]
        [Tooltip("Distance before runway threshold where Standard Missed Approach initiates climb (near tower)")]
        [Range(1500f, 8000f)]
        [SerializeField] private float standardMaptDistBeforeRunway = 4200f;
        [Tooltip("Full-throttle climb angle (degrees) during Standard Missed Approach")]
        [Range(3.5f, 15.0f)]
        [SerializeField] private float standardClimbAngleDeg = 7.5f;
        [Tooltip("Length of Phase 1 (Initial Segment: pull-up to SOC)")]
        [Range(400f, 4000f)]
        [SerializeField] private float standardInitialLegDist = 1400f;
        [Tooltip("Length of Phase 2 (Intermediate Segment: SOC to 50m MOC)")]
        [Range(600f, 5000f)]
        [SerializeField] private float standardIntermediateLegDist = 2200f;
        [Tooltip("Length of Phase 3 (Final Segment: 50m MOC climb-out)")]
        [Range(1000f, 8000f)]
        [SerializeField] private float standardFinalLegDist = 3800f;
        [Tooltip("Optional gentle turn angle in Final Segment (up to ±15°)")]
        [Range(-15f, 15f)]
        [SerializeField] private float standardFinalTurnAngle = 12f;

        [Header("Early Turn Bank & Curve Tuning")]
        [Tooltip("Maximum bank angle (degrees) during Early Turn")]
        [Range(5f, 40f)]
        [SerializeField] private float earlyTurnMaxBankAngle = 22f;
        [Tooltip("Tangent length multiplier at Early Turn entry (higher = wider, smoother turn arc)")]
        [Range(0.4f, 1.8f)]
        [SerializeField] private float earlyTurnLeadTangentScale = 1.05f;

        public float GoAroundDistNM => goAroundDistNM;
        public float ClimbGradientPercent => climbGradientPercent;

        [Header("Dedicated Slide 15 Aircraft")]
        [SerializeField] private GameObject aircraftSlide15;
        [SerializeField] private float aircraftScaleMultiplier = 500f;
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        [Header("Screen Space Images")]
        [SerializeField] private GameObject screenSpaceImageRoot;
        [SerializeField] private GameObject imgEarlyTurn;

        [Header("3D Waypoint Gates & Rings")]
        [Tooltip("If true, holographic waypoint rings and 3D billboard text are generated. Default false to remove rings and 3D text in Slide 15.")]
        [SerializeField] private bool showWaypointRingsAndText = false;
        public bool ShowWaypointRingsAndText { get => showWaypointRingsAndText; set => showWaypointRingsAndText = value; }

        [Header("Camera Rigs")]
        [SerializeField] private bool followAircraftInSideView = true;
        [SerializeField] private float sideFollowDistance = 1200f;
        [SerializeField] private float sideFollowHeight = 220f;
        [SerializeField] private float sideFollowTrailOffset = 180f;
        [SerializeField] private float sideFollowLookHeight = 15f;
        [SerializeField] private float sideFollowSmoothSpeed = 4.0f;
        // Side Profile: frames descent, threshold/MAPt, momentum dip, and climb out (used when follow is disabled)
        [SerializeField] private Vector3 sideViewPosition = new Vector3(4500f, 1600f, 2200f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(12f, -90f, 0f);
        public bool FollowAircraftInSideView => followAircraftInSideView && aircraftSlide15 != null;
        private Vector3 smoothedSideFollowForward = Vector3.back;

        // Top Radar: frames both runway corridor (X=-842) and Wheel of Brisbane (X=-9524)
        [SerializeField] private Vector3 topRadarPosition = new Vector3(-5183f, 13500f, -500f);
        [SerializeField] private Vector3 topRadarEuler = new Vector3(90f, 180f, 0f);

        // Cockpit camera offset ahead of aircraft nose
        [SerializeField] private Vector3 cockpitOffset = new Vector3(0f, 12f, 40f);

        [Header("Visual Styling")]
        [SerializeField] private Color colLegalPath = new Color(0.15f, 0.95f, 0.75f, 1.0f);     // Teal / Green
        [SerializeField] private Color colHazardPath = new Color(1.0f, 0.22f, 0.22f, 1.0f);     // Red
        [SerializeField] private Color colInitialSeg = new Color(1.0f, 0.78f, 0.15f, 1.0f);     // Amber (Momentum Dip)
        [SerializeField] private Color colIntermediateSeg = new Color(0.18f, 0.85f, 1.0f, 1.0f); // Cyan (2.5% Climb)
        [SerializeField] private Color colFinalSeg = new Color(0.85f, 0.35f, 1.0f, 1.0f);        // Magenta (Turns Permitted)
        [SerializeField] private float pathLineWidth = 16f;

        // Diorama objects
        private GameObject slide15Root;
        private LineRenderer legalLineRenderer;
        private LineRenderer descentLineRenderer;
        private LineRenderer initialPhaseLineRenderer;
        private LineRenderer intermediatePhaseLineRenderer;
        private LineRenderer finalPhaseLineRenderer;
        private LineRenderer hazardLineRenderer;
        private GameObject billboardRoot;
        private GameObject obstacleWarningRoot;

        // Active path points & aircraft animation
        private List<Vector3> activeSplinePoints = new List<Vector3>();
        private float totalSplineDistance = 0f;
        private float currentDistance = 0f;
        private float currentBankAngle = 0f;
        private float currentHeading = 180f;
        private float currentPitch = 0f;
        private string activePhaseDescription = "";
        private float lastElevationOffset = -999f;

        private void Awake()
        {
            FindSceneReferences();
        }

        private void Start()
        {
            if (isSlide15Active)
            {
                ActivateSlide15();
            }
            else
            {
                UpdateMountainForEarlyTurn();
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying && isSlide15Active)
            {
                RebuildSplines();
            }
        }

        private void Update()
        {
            if (!isSlide15Active) return;

            if (Mathf.Abs(lastElevationOffset - initialPhaseElevationOffset) > 0.1f)
            {
                lastElevationOffset = initialPhaseElevationOffset;
                RebuildSplines();
            }

            if (!isPaused && activeSplinePoints != null && activeSplinePoints.Count > 1 && totalSplineDistance > 1f)
            {
                currentDistance += flightSpeed * Time.deltaTime;

                float maxDistance = totalSplineDistance;
                if (activeMode == Slide15Mode.TurnEarlyAt2_5NM && stopBeforeObstacle)
                {
                    maxDistance = Mathf.Max(0f, totalSplineDistance - stopDistanceBeforeObstacle);
                }

                if (currentDistance >= maxDistance)
                {
                    currentDistance = maxDistance;

                    if (activeMode == Slide15Mode.TurnEarlyAt2_5NM)
                    {
                        isPaused = true;
                        hasReachedObstacleStop = true;
                        var ui = FindFirstObjectByType<ATPL_UIManager>();
                        if (ui != null)
                        {
                            ui.UpdatePlayPauseButtonState(isPaused);
                        }
                    }
                    else
                    {
                        currentDistance = 0f; // Smooth continuous loop for Mode 0
                    }
                }

                UpdateAircraftTransform(currentDistance);
            }

            UpdateAvionicsHUD();
        }

        public void FindSceneReferences()
        {
            EnsureSlide15AircraftExists();
            EnsureWheelOfBrisbaneExists();
        }

        #region Public Activation & Mode Control

        public void ActivateSlide15()
        {
            isSlide15Active = true;
            isPaused = false;
            hasReachedObstacleStop = false;
            currentDistance = 0f;

            EnsureSlide15AircraftExists();
            EnsureWheelOfBrisbaneExists();
            IsolateOtherSlideAircraft();

            EnsureSlide15Diorama();
            RebuildSplines();
            if (!showWaypointRingsAndText)
            {
                RemoveGatesAndTexts();
            }

            // Set default Side Profile camera
            var cam = FindFirstObjectByType<ATPL_CameraController>();
            if (cam != null)
            {
                cam.SetAircraftTarget(aircraftSlide15 != null ? aircraftSlide15.transform : null);
                cam.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
            }

            // Sync UI
            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide15UI(activeMode, goAroundDistNM, climbGradientPercent);
            }

            UpdateScreenSpaceImages();
            UpdateMountainForEarlyTurn();
        }

        public void DeactivateSlide15()
        {
            isSlide15Active = false;
            UpdateMountainForEarlyTurn();

            if (slide15Root != null)
            {
                slide15Root.SetActive(false);
            }

            if (aircraftSlide15 != null)
            {
                aircraftSlide15.SetActive(false);
            }

            if (screenSpaceImageRoot != null)
            {
                screenSpaceImageRoot.SetActive(false);
            }
        }

        public void FindScreenSpaceImages()
        {
            if (screenSpaceImageRoot == null)
            {
                screenSpaceImageRoot = GameObject.Find("Slide14_image") ?? GameObject.Find("Slide14_Image");
                if (screenSpaceImageRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide14_image" || go.name == "Slide14_Image"))
                        {
                            screenSpaceImageRoot = go;
                            break;
                        }
                    }
                }
            }

            if (screenSpaceImageRoot != null)
            {
                Transform tEarly = screenSpaceImageRoot.transform.Find("Early_Turn");
                if (tEarly != null) imgEarlyTurn = tEarly.gameObject;
            }
        }

        public void UpdateScreenSpaceImages()
        {
            if (screenSpaceImageRoot == null || imgEarlyTurn == null)
            {
                FindScreenSpaceImages();
            }

            if (screenSpaceImageRoot != null)
            {
                bool show = isSlide15Active && (activeMode == Slide15Mode.TurnEarlyAt2_5NM);
                screenSpaceImageRoot.SetActive(show);

                if (imgEarlyTurn != null)
                {
                    imgEarlyTurn.SetActive(show);
                }
            }
        }

        private void UpdateMountainForEarlyTurn()
        {
            if (mountainForEarlyTurn == null)
            {
                mountainForEarlyTurn = GameObject.Find("mountain for early turn");
                if (mountainForEarlyTurn == null)
                {
                    foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                    {
                        if (go.scene.isLoaded && go.name.Equals("mountain for early turn", StringComparison.OrdinalIgnoreCase))
                        {
                            mountainForEarlyTurn = go;
                            break;
                        }
                    }
                }
            }

            if (mountainForEarlyTurn != null)
            {
                bool showMountain = isSlide15Active && activeMode == Slide15Mode.TurnEarlyAt2_5NM;
                if (mountainForEarlyTurn.activeSelf != showMountain)
                {
                    mountainForEarlyTurn.SetActive(showMountain);
                }
            }

            if (isSlide15Active && activeMode == Slide15Mode.TurnEarlyAt2_5NM)
            {
                DisableConfiguredObjects();
            }
            else
            {
                RestoreConfiguredObjects();
            }
        }

        private void DisableConfiguredObjects()
        {
            if (objectsToDisableDuringSlide14 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide14.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide14[i];
                if (go == null) continue;
                if (!savedDisabledStates.ContainsKey(go))
                {
                    savedDisabledStates[go] = go.activeSelf;
                }
                if (go.activeSelf) go.SetActive(false);
            }
        }

        private void RestoreConfiguredObjects()
        {
            if (savedDisabledStates.Count == 0) return;
            foreach (var kvp in savedDisabledStates)
            {
                if (kvp.Key != null) kvp.Key.SetActive(kvp.Value);
            }
            savedDisabledStates.Clear();
        }

        public void SetMode(Slide15Mode mode)
        {
            activeMode = mode;
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;
            RebuildSplines();
            UpdateScreenSpaceImages();
            UpdateMountainForEarlyTurn();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide15UI(activeMode, goAroundDistNM, climbGradientPercent);
                ui.UpdatePlayPauseButtonState(isPaused);
            }
        }

        public void SetGoAroundDistance(float distNM)
        {
            goAroundDistNM = Mathf.Clamp(distNM, 0.5f, 5.0f);
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;
            RebuildSplines();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide15UI(activeMode, goAroundDistNM, climbGradientPercent);
            }
        }

        public void SetClimbGradient(float gradientPercent)
        {
            climbGradientPercent = Mathf.Clamp(gradientPercent, 2.5f, 7.0f);
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;
            RebuildSplines();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide15UI(activeMode, goAroundDistNM, climbGradientPercent);
            }
        }

        public void SetTurnEarlyHeightOffset(float val)
        {
            turnEarlyHeightOffset = Mathf.Clamp(val, 0f, 600f);
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;
            RebuildSplines();
        }

        public void SetBrisbaneTargetAltitude(float val)
        {
            brisbaneTargetAltitude = Mathf.Clamp(val, 150f, 3500f);
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;
            RebuildSplines();
        }

        public void SetStopDistanceBeforeObstacle(float val)
        {
            stopDistanceBeforeObstacle = Mathf.Clamp(val, 50f, 1500f);
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;
            RebuildSplines();
        }

        public void TogglePlayPause()
        {
            if (hasReachedObstacleStop || currentDistance >= totalSplineDistance - 1f)
            {
                currentDistance = 0f;
                hasReachedObstacleStop = false;
                isPaused = false;
            }
            else
            {
                isPaused = !isPaused;
            }

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdatePlayPauseButtonState(isPaused);
            }
        }

        public void TogglePause()
        {
            TogglePlayPause();
        }

        public void Replay()
        {
            currentDistance = 0f;
            hasReachedObstacleStop = false;
            isPaused = false;

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdatePlayPauseButtonState(isPaused);
            }
        }

        #endregion

        #region Diorama & Visual Splines Construction

        private void EnsureSlide15Diorama()
        {
            if (slide15Root == null)
            {
                slide15Root = new GameObject("Slide15_DioramaRoot");
                slide15Root.transform.position = Vector3.zero;
            }
            slide15Root.SetActive(true);

            // 1. Legal Path LineRenderers (Split into 3 distinct phases + approach descent)
            if (descentLineRenderer == null)
            {
                GameObject lineObj = new GameObject("Slide15_Descent_Line");
                lineObj.transform.SetParent(slide15Root.transform, false);
                descentLineRenderer = lineObj.AddComponent<LineRenderer>();
                descentLineRenderer.material = CreateLineMaterial(colLegalPath);
                descentLineRenderer.startWidth = pathLineWidth;
                descentLineRenderer.endWidth = pathLineWidth;
                descentLineRenderer.useWorldSpace = true;
            }

            if (initialPhaseLineRenderer == null)
            {
                GameObject lineObj = new GameObject("Slide15_InitialPhase_Line");
                lineObj.transform.SetParent(slide15Root.transform, false);
                initialPhaseLineRenderer = lineObj.AddComponent<LineRenderer>();
                initialPhaseLineRenderer.material = CreateLineMaterial(colInitialSeg);
                initialPhaseLineRenderer.startWidth = pathLineWidth;
                initialPhaseLineRenderer.endWidth = pathLineWidth;
                initialPhaseLineRenderer.useWorldSpace = true;
            }

            if (intermediatePhaseLineRenderer == null)
            {
                GameObject lineObj = new GameObject("Slide15_IntermediatePhase_Line");
                lineObj.transform.SetParent(slide15Root.transform, false);
                intermediatePhaseLineRenderer = lineObj.AddComponent<LineRenderer>();
                intermediatePhaseLineRenderer.material = CreateLineMaterial(colIntermediateSeg);
                intermediatePhaseLineRenderer.startWidth = pathLineWidth;
                intermediatePhaseLineRenderer.endWidth = pathLineWidth;
                intermediatePhaseLineRenderer.useWorldSpace = true;
            }

            if (finalPhaseLineRenderer == null)
            {
                GameObject lineObj = new GameObject("Slide15_FinalPhase_Line");
                lineObj.transform.SetParent(slide15Root.transform, false);
                finalPhaseLineRenderer = lineObj.AddComponent<LineRenderer>();
                finalPhaseLineRenderer.material = CreateLineMaterial(colFinalSeg);
                finalPhaseLineRenderer.startWidth = pathLineWidth;
                finalPhaseLineRenderer.endWidth = pathLineWidth;
                finalPhaseLineRenderer.useWorldSpace = true;
            }

            // Sync line material colors in case Inspector colors were modified
            if (descentLineRenderer != null && descentLineRenderer.material != null) descentLineRenderer.material.color = colLegalPath;
            if (initialPhaseLineRenderer != null && initialPhaseLineRenderer.material != null) initialPhaseLineRenderer.material.color = colInitialSeg;
            if (intermediatePhaseLineRenderer != null && intermediatePhaseLineRenderer.material != null) intermediatePhaseLineRenderer.material.color = colIntermediateSeg;
            if (finalPhaseLineRenderer != null && finalPhaseLineRenderer.material != null) finalPhaseLineRenderer.material.color = colFinalSeg;

            if (legalLineRenderer == null)
            {
                GameObject lineObj = new GameObject("Slide15_LegalFlightPath_Line");
                lineObj.transform.SetParent(slide15Root.transform, false);
                legalLineRenderer = lineObj.AddComponent<LineRenderer>();
                legalLineRenderer.material = CreateLineMaterial(colLegalPath);
                legalLineRenderer.startWidth = pathLineWidth;
                legalLineRenderer.endWidth = pathLineWidth;
                legalLineRenderer.useWorldSpace = true;
            }

            // 2. Hazard Path LineRenderer
            if (hazardLineRenderer == null)
            {
                GameObject lineObj = new GameObject("Slide15_HazardFlightPath_Line");
                lineObj.transform.SetParent(slide15Root.transform, false);
                hazardLineRenderer = lineObj.AddComponent<LineRenderer>();
                hazardLineRenderer.material = CreateLineMaterial(colHazardPath);
                hazardLineRenderer.startWidth = pathLineWidth * 1.1f;
                hazardLineRenderer.endWidth = pathLineWidth * 1.1f;
                hazardLineRenderer.useWorldSpace = true;
            }

            // 3. Billboards & 3D Waypoint Rings
            if (billboardRoot == null)
            {
                billboardRoot = new GameObject("Slide15_BillboardsRoot");
                billboardRoot.transform.SetParent(slide15Root.transform, false);
            }

            // 4. Obstacle Warning Halo on Wheel of Brisbane
            EnsureObstacleWarningHalo();
        }

        private void EnsureObstacleWarningHalo()
        {
            if (!showWaypointRingsAndText)
            {
                if (obstacleWarningRoot != null)
                {
                    Destroy(obstacleWarningRoot);
                    obstacleWarningRoot = null;
                }
                return;
            }

            if (obstacleWarningRoot == null)
            {
                obstacleWarningRoot = new GameObject("Slide15_BrisbaneObstacleWarning");
                obstacleWarningRoot.transform.SetParent(slide15Root.transform, false);

                // Warning Halo Ring (Radius ~180m)
                GameObject ringObj = new GameObject("WarningRing");
                ringObj.transform.SetParent(obstacleWarningRoot.transform, false);
                LineRenderer ringLr = ringObj.AddComponent<LineRenderer>();
                ringLr.material = CreateLineMaterial(new Color(1f, 0.15f, 0.15f, 0.9f));
                ringLr.startWidth = 14f;
                ringLr.endWidth = 14f;
                ringLr.useWorldSpace = false;
                ringLr.loop = true;

                int segments = 48;
                ringLr.positionCount = segments;
                float radius = 180f;
                for (int i = 0; i < segments; i++)
                {
                    float ang = (float)i / segments * Mathf.PI * 2f;
                    ringLr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius));
                }

                // 3D Text Label (Disabled if showWaypointRingsAndText is false)
                if (showWaypointRingsAndText)
                {
                    GameObject txtObj = new GameObject("ObstacleLabel");
                    txtObj.transform.SetParent(obstacleWarningRoot.transform, false);
                    txtObj.transform.localPosition = new Vector3(0f, 150f, 0f);
                    TextMesh tm = txtObj.AddComponent<TextMesh>();
                    tm.text = $"OBSTACLE: WHEEL OF BRISBANE\n<color=#FF2222>HAZARD: {brisbaneTargetAltitude:F0}m MSL / UNPROTECTED AIRSPACE</color>";
                    tm.fontSize = 42;
                    tm.characterSize = 3.5f;
                    tm.anchor = TextAnchor.MiddleCenter;
                    tm.alignment = TextAlignment.Center;
                    tm.color = new Color(1.0f, 0.3f, 0.3f, 1.0f);
                }
            }

            if (obstacleWarningRoot != null)
            {
                obstacleWarningRoot.transform.position = new Vector3(brisbanePosition.x, brisbaneTargetAltitude, brisbanePosition.z);
                var tm = obstacleWarningRoot.GetComponentInChildren<TextMesh>();
                if (tm != null)
                {
                    tm.text = $"OBSTACLE: WHEEL OF BRISBANE\n<color=#FF2222>HAZARD: {brisbaneTargetAltitude:F0}m MSL / UNPROTECTED AIRSPACE</color>";
                }
            }
        }

        public void RebuildSplines()
        {
            EnsureSlide15Diorama();

            // Clear billboard root children except persistent ones
            if (billboardRoot != null)
            {
                for (int i = billboardRoot.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(billboardRoot.transform.GetChild(i).gameObject);
                }
            }

            activeSplinePoints.Clear();

            float Xrwy = runwayCenterlineX; // -842f
            float Yrwy = runwayTouchdownPos.y; // 135f
            float Zrwy = runwayTouchdownPos.z; // 316f (MAPt threshold)

            float radDesc = glidepathAngle * Mathf.Deg2Rad;
            float climbRad = Mathf.Atan(climbGradientPercent / 100f);

            // Distance of early go-around in world meters (1 NM = 1852 m)
            float gaDistMeters = goAroundDistNM * 1852f;
            float Z_ga = Zrwy + gaDistMeters;
            float Y_ga = Yrwy + gaDistMeters * Mathf.Tan(radDesc);

            // Approach start: 5.5 NM out
            float approachStartDist = 5.5f * 1852f;
            float Z_start = Zrwy + approachStartDist;
            float Y_start = Yrwy + approachStartDist * Mathf.Tan(radDesc);

            if (activeMode == Slide15Mode.FlyToMaptFirst)
            {
                if (legalLineRenderer != null) legalLineRenderer.gameObject.SetActive(false);
                if (descentLineRenderer != null) descentLineRenderer.gameObject.SetActive(true);
                if (initialPhaseLineRenderer != null) initialPhaseLineRenderer.gameObject.SetActive(true);
                if (intermediatePhaseLineRenderer != null) intermediatePhaseLineRenderer.gameObject.SetActive(true);
                if (finalPhaseLineRenderer != null) finalPhaseLineRenderer.gameObject.SetActive(true);
                if (hazardLineRenderer != null) hazardLineRenderer.gameObject.SetActive(false);

                // Go-around / MAPt initiates near the tower (well before the runway threshold)
                float Z_mapt = Zrwy + standardMaptDistBeforeRunway;
                float Y_mapt = Yrwy + standardMaptDistBeforeRunway * Mathf.Tan(radDesc) + initialPhaseElevationOffset;
                float fullThrottleClimbRad = Mathf.Max(climbRad, standardClimbAngleDeg * Mathf.Deg2Rad);

                // --- 1. Descent Leg to MAPt near Tower (Teal / colLegalPath) ---
                float approachTopZ = Mathf.Max(Z_start, Z_mapt + 3000f);
                float approachTopY = Yrwy + (approachTopZ - Zrwy) * Mathf.Tan(radDesc) + initialPhaseElevationOffset;
                List<Vector3> ptsDescent = new List<Vector3>();
                for (int i = 0; i <= 20; i++)
                {
                    float t = (float)i / 20f;
                    float z = Mathf.Lerp(approachTopZ, Z_mapt, t);
                    float y = Mathf.Lerp(approachTopY, Y_mapt, t);
                    ptsDescent.Add(new Vector3(Xrwy, y, z));
                }

                // --- 2. Phase 1 - Initial Segment (Amber / colInitialSeg): Full-throttle pull-up MAPt -> SOC ---
                float Z_soc = Z_mapt - standardInitialLegDist;
                float Y_soc = Y_mapt + standardInitialLegDist * 0.45f * Mathf.Tan(fullThrottleClimbRad);
                float m0Init = -standardInitialLegDist * Mathf.Tan(radDesc);
                float m1Init = standardInitialLegDist * Mathf.Tan(fullThrottleClimbRad);

                List<Vector3> ptsInitial = new List<Vector3>();
                ptsInitial.Add(ptsDescent[ptsDescent.Count - 1]);
                for (int i = 1; i <= 16; i++)
                {
                    float t = (float)i / 16f;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    float y = (2f * t3 - 3f * t2 + 1f) * Y_mapt +
                              (t3 - 2f * t2 + t) * m0Init +
                              (-2f * t3 + 3f * t2) * Y_soc +
                              (t3 - t2) * m1Init;
                    float z = Mathf.Lerp(Z_mapt, Z_soc, t);
                    ptsInitial.Add(new Vector3(Xrwy, y, z));
                }

                // --- 3. Phase 2 - Intermediate Segment (Cyan / colIntermediateSeg): SOC -> 50m MOC straight climb ---
                float Z_moc = Z_soc - standardIntermediateLegDist;
                float Y_moc = Y_soc + standardIntermediateLegDist * Mathf.Tan(fullThrottleClimbRad);

                List<Vector3> ptsIntermediate = new List<Vector3>();
                ptsIntermediate.Add(ptsInitial[ptsInitial.Count - 1]);
                for (int i = 1; i <= 16; i++)
                {
                    float t = (float)i / 16f;
                    float z = Mathf.Lerp(Z_soc, Z_moc, t);
                    float y = Mathf.Lerp(Y_soc, Y_moc, t);
                    ptsIntermediate.Add(new Vector3(Xrwy, y, z));
                }

                // --- 4. Phase 3 - Final Segment (Magenta / colFinalSeg): 50m MOC climb-out (turn up to 15°) ---
                float clampedTurnRad = Mathf.Clamp(standardFinalTurnAngle, -15f, 15f) * Mathf.Deg2Rad;
                float turnDirX = -Mathf.Sin(clampedTurnRad);
                float turnDirZ = -Mathf.Cos(clampedTurnRad);

                List<Vector3> ptsFinal = new List<Vector3>();
                ptsFinal.Add(ptsIntermediate[ptsIntermediate.Count - 1]);
                for (int i = 1; i <= 24; i++)
                {
                    float t = (float)i / 24f;
                    float d = standardFinalLegDist * t;
                    float ang = Mathf.SmoothStep(0f, clampedTurnRad, Mathf.Clamp01(t * 1.5f));
                    float x = Xrwy - Mathf.Sin(ang) * (d * 0.55f);
                    float z = Z_moc - Mathf.Cos(ang * 0.5f) * d;
                    float y = Y_moc + d * Mathf.Tan(fullThrottleClimbRad);
                    ptsFinal.Add(new Vector3(x, y, z));
                }
                Vector3 finalEndPt = ptsFinal[ptsFinal.Count - 1];
                float Z_final = finalEndPt.z;
                float Y_final = finalEndPt.y;

                // Render each phase in its distinct ATPL color
                if (descentLineRenderer != null)
                {
                    descentLineRenderer.positionCount = ptsDescent.Count;
                    descentLineRenderer.SetPositions(ptsDescent.ToArray());
                }
                if (initialPhaseLineRenderer != null)
                {
                    initialPhaseLineRenderer.positionCount = ptsInitial.Count;
                    initialPhaseLineRenderer.SetPositions(ptsInitial.ToArray());
                }
                if (intermediatePhaseLineRenderer != null)
                {
                    intermediatePhaseLineRenderer.positionCount = ptsIntermediate.Count;
                    intermediatePhaseLineRenderer.SetPositions(ptsIntermediate.ToArray());
                }
                if (finalPhaseLineRenderer != null)
                {
                    finalPhaseLineRenderer.positionCount = ptsFinal.Count;
                    finalPhaseLineRenderer.SetPositions(ptsFinal.ToArray());
                }

                // Stitch together into activeSplinePoints for flight animation
                activeSplinePoints.AddRange(ptsDescent);
                for (int i = 1; i < ptsInitial.Count; i++) activeSplinePoints.Add(ptsInitial[i]);
                for (int i = 1; i < ptsIntermediate.Count; i++) activeSplinePoints.Add(ptsIntermediate[i]);
                for (int i = 1; i < ptsFinal.Count; i++) activeSplinePoints.Add(ptsFinal[i]);

                // Build 3D Holographic Gates & Labels
                BuildGate(new Vector3(Xrwy, Y_mapt, Z_mapt), "MAPt / GO-AROUND\nFULL THROTTLE CLIMB", colInitialSeg);
                BuildGate(new Vector3(Xrwy, Y_soc, Z_soc), "SOC (PHASE 1 -> 2)\nINITIAL -> INTERMEDIATE", colIntermediateSeg);
                BuildGate(new Vector3(Xrwy, Y_moc, Z_moc), "50m MOC (PHASE 2 -> 3)\nINTERMEDIATE -> FINAL", colFinalSeg);
                BuildGate(finalEndPt, "FINAL SEGMENT\nCLIMB-OUT COMPLETE", colFinalSeg);
            }
            else // Slide15Mode.TurnEarlyAt2_5NM (Hazardous)
            {
                if (legalLineRenderer != null) legalLineRenderer.gameObject.SetActive(false);
                if (descentLineRenderer != null) descentLineRenderer.gameObject.SetActive(false);
                if (initialPhaseLineRenderer != null) initialPhaseLineRenderer.gameObject.SetActive(false);
                if (intermediatePhaseLineRenderer != null) intermediatePhaseLineRenderer.gameObject.SetActive(false);
                if (finalPhaseLineRenderer != null) finalPhaseLineRenderer.gameObject.SetActive(false);
                if (hazardLineRenderer != null) hazardLineRenderer.gameObject.SetActive(true);

                float elevatedStart = Y_start + turnEarlyHeightOffset;
                float elevatedGA = Y_ga + turnEarlyHeightOffset;

                // --- 1. Elevated approach descent to Go-Around Point (at specified distance, e.g. 2.5 NM) ---
                List<Vector3> pts = new List<Vector3>();
                for (int i = 0; i <= 15; i++)
                {
                    float t = (float)i / 15f;
                    float z = Mathf.Lerp(Z_start, Z_ga, t);
                    float y = Mathf.Lerp(elevatedStart, elevatedGA, t);
                    pts.Add(new Vector3(Xrwy, y, z));
                }

                // --- 2. Hazardous Early Turn: Initiates right turn immediately toward Wheel of Brisbane ---
                // Targeted directly at the upper structure of Wheel of Brisbane at high altitude
                Vector3 gaPt = new Vector3(Xrwy, elevatedGA, Z_ga);
                Vector3 brisbaneTarget = new Vector3(brisbanePosition.x, brisbaneTargetAltitude, brisbanePosition.z);

                // Cubic Hermite Spline smoothly bending toward Wheel of Brisbane (C1-continuous entry)
                Vector3 p0 = gaPt;
                Vector3 p1 = brisbaneTarget;
                float legDist = Mathf.Max(1500f, Vector3.Distance(p0, p1));
                Vector3 entryDir = new Vector3(0f, -Mathf.Sin(radDesc), -Mathf.Cos(radDesc)).normalized;
                Vector3 m0 = entryDir * (legDist * earlyTurnLeadTangentScale);
                Vector3 dirToBrisbane = (brisbaneTarget - gaPt).normalized;
                Vector3 m1 = dirToBrisbane * (legDist * 0.85f);

                int curveSteps = 72;
                for (int i = 1; i <= curveSteps; i++)
                {
                    float t = (float)i / (float)curveSteps;
                    float t2 = t * t;
                    float t3 = t2 * t;

                    float h00 = 2f * t3 - 3f * t2 + 1f;
                    float h10 = t3 - 2f * t2 + t;
                    float h01 = -2f * t3 + 3f * t2;
                    float h11 = t3 - t2;

                    Vector3 pos = h00 * p0 + h10 * m0 + h01 * p1 + h11 * m1;
                    // Maintain elevated flight path transitioning smoothly to target altitude at the obstacle
                    pos.y = Mathf.Lerp(elevatedGA, brisbaneTargetAltitude, Mathf.SmoothStep(0f, 1f, t));
                    pts.Add(pos);
                }

                // Spline terminates directly at Wheel of Brisbane collision target (fly-by removed)
                activeSplinePoints = pts;
                hazardLineRenderer.positionCount = pts.Count;
                hazardLineRenderer.SetPositions(pts.ToArray());

                // Build 3D Holographic Gate at Early Turn Point & Brisbane Obstacle Target
                BuildGate(gaPt, $"EARLY GO-AROUND ({goAroundDistNM:F1} NM)\n<color=#FF2222>UNLAWFUL EARLY TURN INITIATION</color>", colHazardPath);
                BuildGate(brisbaneTarget, $"PROJECTED COLLISION POINT\nWHEEL OF BRISBANE ({brisbaneTargetAltitude:F0}m MSL)", colHazardPath);
            }

            // Calculate total spline distance
            totalSplineDistance = 0f;
            for (int i = 0; i < activeSplinePoints.Count - 1; i++)
            {
                totalSplineDistance += Vector3.Distance(activeSplinePoints[i], activeSplinePoints[i + 1]);
            }
        }

        public void RemoveGatesAndTexts()
        {
            if (billboardRoot != null)
            {
                for (int i = billboardRoot.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(billboardRoot.transform.GetChild(i).gameObject);
                }
            }

            if (obstacleWarningRoot != null)
            {
                Destroy(obstacleWarningRoot);
                obstacleWarningRoot = null;
            }

            if (slide15Root != null)
            {
                TextMesh[] texts = slide15Root.GetComponentsInChildren<TextMesh>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].gameObject != null)
                    {
                        Destroy(texts[i].gameObject);
                    }
                }
            }
        }

        public void Remove3DTexts()
        {
            RemoveGatesAndTexts();
        }

        private void BuildGate(Vector3 pos, string label, Color c)
        {
            if (!showWaypointRingsAndText) return;
            if (billboardRoot == null) return;

            GameObject gateObj = new GameObject("Gate_" + label.Split('\n')[0]);
            gateObj.transform.SetParent(billboardRoot.transform, false);
            gateObj.transform.position = pos;

            // Gate Ring
            LineRenderer lr = gateObj.AddComponent<LineRenderer>();
            lr.material = CreateLineMaterial(c);
            lr.startWidth = 10f;
            lr.endWidth = 10f;
            lr.useWorldSpace = false;
            lr.loop = true;

            int segs = 32;
            lr.positionCount = segs;
            float r = 120f;
            for (int i = 0; i < segs; i++)
            {
                float ang = (float)i / segs * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f));
            }

            // Text Label
            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(gateObj.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 150f, 0f);
            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.text = label;
            tm.fontSize = 38;
            tm.characterSize = 3.5f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
        }

        #endregion

        #region Aircraft Animation & Kinematics

        private void UpdateAircraftTransform(float dist)
        {
            if (aircraftSlide15 == null || activeSplinePoints == null || activeSplinePoints.Count < 2) return;

            float acc = 0f;
            int segIdx = 0;
            float segFrac = 0f;

            for (int i = 0; i < activeSplinePoints.Count - 1; i++)
            {
                float d = Vector3.Distance(activeSplinePoints[i], activeSplinePoints[i + 1]);
                if (acc + d >= dist)
                {
                    segIdx = i;
                    segFrac = (dist - acc) / Mathf.Max(0.001f, d);
                    break;
                }
                acc += d;
            }

            Vector3 pA = activeSplinePoints[segIdx];
            Vector3 pB = activeSplinePoints[Mathf.Min(segIdx + 1, activeSplinePoints.Count - 1)];
            Vector3 worldPos = Vector3.Lerp(pA, pB, segFrac);
            aircraftSlide15.transform.position = worldPos;

            // Tangent direction
            Vector3 forward = (pB - pA).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.back;

            // Determine heading & pitch
            float targetHeading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;

            // Target bank roll into turns (wings level during straight approach, bank smoothly into actual turn direction)
            float targetBank = 0f;
            bool inTurnPhase = (activeMode == Slide15Mode.TurnEarlyAt2_5NM && segIdx >= 15)
                            || (activeMode == Slide15Mode.FlyToMaptFirst && segIdx >= 52 && Mathf.Abs(standardFinalTurnAngle) > 0.5f);
            if (inTurnPhase && segIdx > 0 && segIdx + 1 < activeSplinePoints.Count)
            {
                Vector3 pPrev = activeSplinePoints[Mathf.Max(0, segIdx - 1)];
                Vector3 flatPrev = new Vector3(pA.x - pPrev.x, 0f, pA.z - pPrev.z);
                Vector3 flatCurr = new Vector3(forward.x, 0f, forward.z);
                if (flatPrev.sqrMagnitude > 0.0001f && flatCurr.sqrMagnitude > 0.0001f)
                {
                    float signedTurn = Vector3.SignedAngle(flatPrev.normalized, flatCurr.normalized, Vector3.up);
                    float maxBank = (activeMode == Slide15Mode.TurnEarlyAt2_5NM) ? earlyTurnMaxBankAngle : 15f;
                    targetBank = Mathf.Clamp(-signedTurn * 18f, -maxBank, maxBank);
                }
            }

            currentHeading = Mathf.LerpAngle(currentHeading, targetHeading, Time.deltaTime * 4.5f);
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * 5f);
            currentBankAngle = Mathf.Lerp(currentBankAngle, targetBank, Time.deltaTime * 3.5f);

            Quaternion orientation = Quaternion.Euler(currentPitch, currentHeading, currentBankAngle);
            aircraftSlide15.transform.rotation = orientation * Quaternion.Euler(aircraftEulerOffset);

            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatFwd.sqrMagnitude > 0.001f)
            {
                flatFwd.Normalize();
                smoothedSideFollowForward = Vector3.Slerp(smoothedSideFollowForward, flatFwd, Time.deltaTime * Mathf.Max(0.5f, sideFollowSmoothSpeed));
                if (smoothedSideFollowForward.sqrMagnitude > 0.001f) smoothedSideFollowForward.Normalize();
            }

            // Phase description
            if (activeMode == Slide15Mode.FlyToMaptFirst)
            {
                if (segIdx < 20) activePhaseDescription = "FINAL APPROACH DESCENT (3° GLIDEPATH)";
                else if (segIdx < 36) activePhaseDescription = "PHASE 1 (INITIAL): FULL-THROTTLE GO-AROUND -> SOC";
                else if (segIdx < 52) activePhaseDescription = $"PHASE 2 (INTERMEDIATE): {standardClimbAngleDeg:F1}° CLIMB -> 50m MOC";
                else activePhaseDescription = "PHASE 3 (FINAL): CLIMB-OUT TO MISSED APPROACH ALTITUDE";
            }
            else
            {
                Vector3 obstacleTarget = new Vector3(brisbanePosition.x, brisbaneTargetAltitude, brisbanePosition.z);
                float distToObstacle = Vector3.Distance(worldPos, obstacleTarget);
                if (hasReachedObstacleStop || (stopBeforeObstacle && distToObstacle <= stopDistanceBeforeObstacle + 50f))
                {
                    activePhaseDescription = $"<b>IMMINENT COLLISION! AIRCRAFT STOPPED {distToObstacle:F0}M BEFORE WHEEL OF BRISBANE</b>";
                }
                else if (distToObstacle < 2200f)
                {
                    activePhaseDescription = "GPWS PULL UP! OBSTACLE PROXIMITY: WHEEL OF BRISBANE";
                }
                else
                {
                    activePhaseDescription = "HAZARD: UNLAWFUL EARLY TURN AT 2.5 NM (TERRAIN THREAT)";
                }
            }
        }

        private void UpdateAvionicsHUD()
        {
            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud == null || aircraftSlide15 == null) return;

            hud.SetActiveAircraft(aircraftSlide15.transform);
            hud.SetRunwayThreshold(runwayTouchdownPos);

            Vector3 obstacleTarget = new Vector3(brisbanePosition.x, brisbaneTargetAltitude, brisbanePosition.z);
            if (activeMode == Slide15Mode.TurnEarlyAt2_5NM && Vector3.Distance(aircraftSlide15.transform.position, obstacleTarget) < 2500f)
            {
                hud.SetGlideslopeFailure(true);
            }
            else
            {
                hud.SetGlideslopeFailure(false);
            }
        }

        #endregion

        #region Scene Reference & Wheel of Brisbane Management

        private void EnsureWheelOfBrisbaneExists()
        {
            if (wheelOfBrisbaneObject == null)
            {
                wheelOfBrisbaneObject = GameObject.Find("Wheel of Brisbane");
            }

            if (wheelOfBrisbaneObject == null)
            {
#if UNITY_EDITOR
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project Files/3D Assets/Airport City New/Assets/fbx/Wheel of Brisbane.fbx");
                if (prefab != null)
                {
                    wheelOfBrisbaneObject = Instantiate(prefab);
                    wheelOfBrisbaneObject.name = "Wheel of Brisbane";
                }
#endif
            }

            if (wheelOfBrisbaneObject != null)
            {
                wheelOfBrisbaneObject.transform.position = brisbanePosition;
                wheelOfBrisbaneObject.transform.rotation = Quaternion.Euler(brisbaneEuler);
                wheelOfBrisbaneObject.transform.localScale = brisbaneScale;
                wheelOfBrisbaneObject.SetActive(true);
            }
        }

        private void EnsureSlide15AircraftExists()
        {
            Vector3 targetScale = Vector3.one * aircraftScaleMultiplier;

            if (aircraftSlide15 != null)
            {
                aircraftSlide15.transform.localScale = targetScale;
                aircraftSlide15.SetActive(true);
                return;
            }

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go.scene.isLoaded && go.name == "Low Poly Filler Flight_for_slide_15")
                {
                    aircraftSlide15 = go;
                    aircraftSlide15.transform.localScale = targetScale;
                    aircraftSlide15.SetActive(true);
                    return;
                }
            }

            // Find template
            string[] templates = new string[]
            {
                "Low Poly Filler Flight",
                "Low Poly Filler Flight_for_slide_14",
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_ for_slide_03"
            };

            GameObject template = null;
            foreach (var name in templates)
            {
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == name)
                    {
                        template = go;
                        break;
                    }
                }
                if (template != null) break;
            }

            if (template == null)
            {
#if UNITY_EDITOR
                template = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Filler Flight.prefab");
#endif
            }

            if (template != null)
            {
                aircraftSlide15 = Instantiate(template);
                aircraftSlide15.name = "Low Poly Filler Flight_for_slide_15";
                aircraftSlide15.transform.localScale = targetScale;
                aircraftSlide15.SetActive(true);
            }
            else
            {
                Debug.LogWarning("[Slide 15] Could not find aircraft template to clone.");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            string[] extra = new string[]
            {
                "Low Poly Filler Flight_for_slide_14",
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_for_slide_07",
                "Low Poly Filler Flight_for_slide_06",
                "Low Poly Filler Flight_for_slide_05",
                "Low Poly Filler Flight_for_slide_04",
                "Low Poly Filler Flight_ for_slide_03",
                "Low Poly Filler Flight",
                "A320_General",
                "F-15Eagle"
            };

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var n in extra)
            {
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == n && go != aircraftSlide15)
                    {
                        go.SetActive(false);
                    }
                }
            }
        }

        private Material CreateLineMaterial(Color c)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Color");

            Material mat = new Material(s);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            return mat;
        }

        #endregion

        #region Camera Rig Accessors for ATPL_CameraController

        public Vector3 GetActiveSideViewPosition()
        {
            if (followAircraftInSideView && aircraftSlide15 != null)
            {
                Vector3 flatFwd = new Vector3(smoothedSideFollowForward.x, 0f, smoothedSideFollowForward.z);
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.back;
                flatFwd.Normalize();
                Vector3 sideNormal = Vector3.Cross(Vector3.up, flatFwd).normalized;
                return aircraftSlide15.transform.position
                    + sideNormal * sideFollowDistance
                    + Vector3.up * sideFollowHeight
                    - flatFwd * sideFollowTrailOffset;
            }
            return sideViewPosition;
        }

        public Vector3 GetActiveSideViewEuler()
        {
            if (followAircraftInSideView && aircraftSlide15 != null)
            {
                Vector3 camPos = GetActiveSideViewPosition();
                Vector3 lookTarget = aircraftSlide15.transform.position + Vector3.up * sideFollowLookHeight;
                Vector3 dir = lookTarget - camPos;
                if (dir.sqrMagnitude > 0.001f)
                {
                    return Quaternion.LookRotation(dir.normalized, Vector3.up).eulerAngles;
                }
            }
            return sideViewEuler;
        }

        public Vector3 GetActiveTopViewPosition() => topRadarPosition;
        public Vector3 GetActiveTopViewEuler() => topRadarEuler;

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide15 == null) return new Vector3(runwayCenterlineX, 750f, 3500f);
            return aircraftSlide15.transform.position + aircraftSlide15.transform.TransformDirection(cockpitOffset);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            if (aircraftSlide15 == null) return new Vector3(8f, 180f, 0f);
            return new Vector3(currentPitch, currentHeading, currentBankAngle);
        }

        public string GetActivePhaseDescription() => activePhaseDescription;

        #endregion
    }
}

