using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class FlowObjectPoolManager : MonoBehaviour
{
    // ============================================================
    // FLOW SET
    // ============================================================

    [System.Serializable]
    public class FlowSet
    {
        [Header("SET INFORMATION")]
        public string setName = "Flow Set";

        public bool enabled = true;

        [Header("PATH")]
        public Transform startPoint;

        [Tooltip("Middle points in flow order.")]
        public List<Transform> middlePoints = new List<Transform>();

        public Transform endPoint;

        [Header("OBJECT FLOW")]
        [Min(1)]
        [Tooltip("How many prefab objects should continuously flow in this set.")]
        public int objectCount = 5;

        [Min(0.01f)]
        [Tooltip("Distance between flowing objects.")]
        public float objectSpacing = 0.5f;

        [Min(0.01f)]
        [Tooltip("Movement speed.")]
        public float speed = 2f;

        [Header("SET EVENT")]
        public UnityEvent onObjectReachedEnd;

        // Runtime path
        [HideInInspector]
        public List<Vector3> path = new List<Vector3>();

        // Runtime flow distance
        [HideInInspector]
        public float pathLength;

        // Runtime initialization
        [HideInInspector]
        public bool initialized;
    }


    // ============================================================
    // POOLED OBJECT
    // ============================================================

    private class PooledObject
    {
        public GameObject gameObject;
        public bool active;

        public FlowMovement movement;
    }


    // ============================================================
    // INSPECTOR
    // ============================================================

    [Header("FLOW PREFAB")]
    [SerializeField] private GameObject flowPrefab;


    [Header("FLOW SETS")]
    [SerializeField]
    private List<FlowSet> flowSets =
        new List<FlowSet>();


    [Header("POOL")]
    [Min(1)]
    [SerializeField] private int initialPoolSize = 30;

    [Tooltip("Automatically create more pooled objects if required.")]
    [SerializeField] private bool expandPool = true;


    [Header("CURVE")]
    [SerializeField] private bool useSmoothCurve = true;

    [Range(2, 50)]
    [SerializeField] private int curveResolution = 20;


    [Header("ROTATION")]
    [SerializeField] private bool rotateAlongFlow = true;

    [Min(0.01f)]
    [SerializeField] private float rotationSpeed = 10f;


    [Header("FLOW CONTROL")]
    [SerializeField] private bool playOnStart = true;


    [Header("EVENTS")]
    public UnityEvent onFlowStarted;

    public UnityEvent onFlowStopped;


    // ============================================================
    // INTERNAL
    // ============================================================

    private readonly List<PooledObject> pool =
        new List<PooledObject>();

    private Transform poolParent;

    private Vector3 prefabScale;

    private bool isFlowing;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        InitializePool();

        BuildAllPaths();
    }


    private void Start()
    {
        if (playOnStart)
        {
            StartFlow();
        }
    }


    private void Update()
    {
        if (!isFlowing)
            return;

        UpdateAllFlows();
    }


    // ============================================================
    // POOL INITIALIZATION
    // ============================================================

    private void InitializePool()
    {
        if (flowPrefab == null)
        {
            Debug.LogError(
                "FlowObjectPoolManager: Flow Prefab is not assigned.",
                this
            );

            return;
        }


        poolParent =
            new GameObject("Flow Object Pool").transform;

        poolParent.SetParent(transform);


        prefabScale =
            flowPrefab.transform.localScale;


        // Create initial pool

        for (int i = 0; i < initialPoolSize; i++)
        {
            CreatePooledObject();
        }
    }


    // ============================================================
    // CREATE OBJECT
    // ============================================================

    private PooledObject CreatePooledObject()
    {
        GameObject obj =
            Instantiate(
                flowPrefab,
                Vector3.zero,
                Quaternion.identity,
                poolParent
            );


        obj.name =
            flowPrefab.name + "_Pooled";


        obj.transform.localScale =
            prefabScale;


        obj.SetActive(false);


        FlowMovement movement =
            obj.GetComponent<FlowMovement>();


        if (movement == null)
        {
            movement =
                obj.AddComponent<FlowMovement>();
        }


        PooledObject pooled =
            new PooledObject();


        pooled.gameObject = obj;

        pooled.movement = movement;

        pooled.active = false;


        movement.Initialize(this);


        pool.Add(pooled);


        return pooled;
    }


    // ============================================================
    // BUILD ALL PATHS
    // ============================================================

    public void BuildAllPaths()
    {
        for (int i = 0; i < flowSets.Count; i++)
        {
            BuildPath(flowSets[i]);
        }
    }


    // ============================================================
    // BUILD PATH
    // ============================================================

    private void BuildPath(FlowSet set)
    {
        set.path.Clear();

        set.pathLength = 0f;

        set.initialized = false;


        if (set.startPoint == null)
        {
            Debug.LogWarning(
                "Flow Set '" +
                set.setName +
                "' has no Start Point.",
                this
            );

            return;
        }


        if (set.endPoint == null)
        {
            Debug.LogWarning(
                "Flow Set '" +
                set.setName +
                "' has no End Point.",
                this
            );

            return;
        }


        List<Vector3> rawPoints =
            new List<Vector3>();


        // START

        rawPoints.Add(
            set.startPoint.position
        );


        // MIDDLE

        if (set.middlePoints != null)
        {
            for (
                int i = 0;
                i < set.middlePoints.Count;
                i++
            )
            {
                Transform point =
                    set.middlePoints[i];


                if (point != null)
                {
                    rawPoints.Add(
                        point.position
                    );
                }
            }
        }


        // END

        rawPoints.Add(
            set.endPoint.position
        );


        // ========================================================
        // PATH GENERATION
        // ========================================================

        if (useSmoothCurve)
        {
            GenerateSmoothPath(
                rawPoints,
                set.path
            );
        }
        else
        {
            set.path.AddRange(rawPoints);
        }


        CalculatePathLength(set);


        if (set.path.Count >= 2 &&
            set.pathLength > 0.001f)
        {
            set.initialized = true;
        }
    }


    // ============================================================
    // GENERATE CURVE
    // ============================================================

    private void GenerateSmoothPath(
        List<Vector3> points,
        List<Vector3> output)
    {
        output.Clear();


        if (points.Count < 2)
            return;


        if (points.Count == 2)
        {
            output.Add(points[0]);

            output.Add(points[1]);

            return;
        }


        for (
            int i = 0;
            i < points.Count - 1;
            i++
        )
        {
            Vector3 p0 =
                i == 0
                ? points[i]
                : points[i - 1];


            Vector3 p1 =
                points[i];


            Vector3 p2 =
                points[i + 1];


            Vector3 p3 =
                i + 2 < points.Count
                ? points[i + 2]
                : points[i + 1];


            for (
                int j = 0;
                j < curveResolution;
                j++
            )
            {
                float t =
                    j /
                    (float)curveResolution;


                Vector3 point =
                    CatmullRom(
                        p0,
                        p1,
                        p2,
                        p3,
                        t
                    );


                output.Add(point);
            }
        }


        output.Add(
            points[points.Count - 1]
        );
    }


    // ============================================================
    // CATMULL ROM
    // ============================================================

    private Vector3 CatmullRom(
        Vector3 p0,
        Vector3 p1,
        Vector3 p2,
        Vector3 p3,
        float t)
    {
        float t2 = t * t;

        float t3 = t2 * t;


        return 0.5f *
        (
            (2f * p1) +

            (-p0 + p2) * t +

            (2f * p0 -
             5f * p1 +
             4f * p2 -
             p3) * t2 +

            (-p0 +
             3f * p1 -
             3f * p2 +
             p3) * t3
        );
    }


    // ============================================================
    // CALCULATE PATH LENGTH
    // ============================================================

    private void CalculatePathLength(FlowSet set)
    {
        set.pathLength = 0f;


        for (
            int i = 0;
            i < set.path.Count - 1;
            i++
        )
        {
            set.pathLength +=
                Vector3.Distance(
                    set.path[i],
                    set.path[i + 1]
                );
        }
    }


    // ============================================================
    // START FLOW
    // ============================================================

    public void StartFlow()
    {
        if (isFlowing)
            return;


        isFlowing = true;


        // Clear existing objects

        ClearAllObjects();


        // Create objects for every enabled set

        for (
            int setIndex = 0;
            setIndex < flowSets.Count;
            setIndex++
        )
        {
            InitializeSetObjects(
                setIndex
            );
        }


        onFlowStarted?.Invoke();
    }


    // ============================================================
    // STOP FLOW
    // ============================================================

    public void StopFlow()
    {
        if (!isFlowing)
            return;


        isFlowing = false;


        onFlowStopped?.Invoke();
    }


    // ============================================================
    // INITIALIZE SET OBJECTS
    // ============================================================

    private void InitializeSetObjects(
        int setIndex)
    {
        if (!IsValidSetIndex(setIndex))
            return;


        FlowSet set =
            flowSets[setIndex];


        if (!set.enabled)
            return;


        if (!set.initialized)
        {
            BuildPath(set);
        }


        if (!set.initialized)
            return;


        int objectCount =
            Mathf.Max(
                1,
                set.objectCount
            );


        for (
            int i = 0;
            i < objectCount;
            i++
        )
        {
            PooledObject pooled =
                GetAvailableObject();


            if (pooled == null)
            {
                Debug.LogWarning(
                    "Flow Object Pool is full. " +
                    "Increase Initial Pool Size " +
                    "or enable Expand Pool.",
                    this
                );

                break;
            }


            // ----------------------------------------------------
            // IMPORTANT
            // ----------------------------------------------------
            // Objects are distributed along the path
            // according to spacing.
            // ----------------------------------------------------

            float distance =
                i *
                set.objectSpacing;


            // Keep objects inside path

            distance =
                Mathf.Repeat(
                    distance,
                    set.pathLength
                );


            ActivateFlowObject(
                pooled,
                set,
                setIndex,
                distance
            );
        }
    }


    // ============================================================
    // ACTIVATE OBJECT
    // ============================================================

    private void ActivateFlowObject(
        PooledObject pooled,
        FlowSet set,
        int setIndex,
        float distance)
    {
        pooled.active = true;


        GameObject obj =
            pooled.gameObject;


        Vector3 position =
            GetPositionAtDistance(
                set.path,
                distance
            );


        Vector3 direction =
            GetDirectionAtDistance(
                set.path,
                distance
            );


        obj.transform.position =
            position;


        if (direction.sqrMagnitude > 0.0001f)
        {
            obj.transform.rotation =
                Quaternion.LookRotation(
                    direction
                );
        }


        obj.transform.localScale =
            prefabScale;


        obj.SetActive(true);


        pooled.movement.StartMovement(
            set.path,
            set.pathLength,
            distance,
            set.speed,
            setIndex,
            rotateAlongFlow,
            rotationSpeed
        );
    }


    // ============================================================
    // UPDATE ALL FLOWS
    // ============================================================

    private void UpdateAllFlows()
    {
        // FlowMovement handles actual movement.
        //
        // This manager only maintains the flow.
    }


    // ============================================================
    // GET POSITION FROM DISTANCE
    // ============================================================

    private Vector3 GetPositionAtDistance(
        List<Vector3> path,
        float distance)
    {
        if (path == null ||
            path.Count == 0)
        {
            return Vector3.zero;
        }


        if (path.Count == 1)
        {
            return path[0];
        }


        float remaining =
            distance;


        for (
            int i = 0;
            i < path.Count - 1;
            i++
        )
        {
            float segmentLength =
                Vector3.Distance(
                    path[i],
                    path[i + 1]
                );


            if (remaining <= segmentLength)
            {
                float t =
                    segmentLength > 0.0001f
                    ? remaining / segmentLength
                    : 0f;


                return Vector3.Lerp(
                    path[i],
                    path[i + 1],
                    t
                );
            }


            remaining -=
                segmentLength;
        }


        return path[path.Count - 1];
    }


    // ============================================================
    // GET DIRECTION FROM DISTANCE
    // ============================================================

    private Vector3 GetDirectionAtDistance(
        List<Vector3> path,
        float distance)
    {
        if (path == null ||
            path.Count < 2)
        {
            return Vector3.forward;
        }


        float sampleDistance =
            Mathf.Min(
                distance + 0.05f,
                GetPathLength(path)
            );


        Vector3 current =
            GetPositionAtDistance(
                path,
                distance
            );


        Vector3 next =
            GetPositionAtDistance(
                path,
                sampleDistance
            );


        Vector3 direction =
            next - current;


        if (direction.sqrMagnitude < 0.0001f)
        {
            direction =
                path[1] - path[0];
        }


        return direction.normalized;
    }


    // ============================================================
    // GET PATH LENGTH
    // ============================================================

    private float GetPathLength(
        List<Vector3> path)
    {
        float length = 0f;


        for (
            int i = 0;
            i < path.Count - 1;
            i++
        )
        {
            length +=
                Vector3.Distance(
                    path[i],
                    path[i + 1]
                );
        }


        return length;
    }


    // ============================================================
    // GET AVAILABLE OBJECT
    // ============================================================

    private PooledObject GetAvailableObject()
    {
        for (
            int i = 0;
            i < pool.Count;
            i++
        )
        {
            if (!pool[i].active)
            {
                return pool[i];
            }
        }


        if (expandPool)
        {
            return CreatePooledObject();
        }


        return null;
    }


    // ============================================================
    // RETURN TO POOL
    // ============================================================

    public void ReturnToPool(
        FlowMovement movement,
        int setIndex)
    {
        for (
            int i = 0;
            i < pool.Count;
            i++
        )
        {
            if (pool[i].movement == movement)
            {
                pool[i].active = false;


                movement.StopMovement();


                movement.gameObject.SetActive(false);


                movement.transform.SetParent(
                    poolParent
                );


                if (IsValidSetIndex(setIndex))
                {
                    flowSets[setIndex]
                        .onObjectReachedEnd
                        ?.Invoke();
                }


                // ------------------------------------------------
                // IMPORTANT
                // ------------------------------------------------
                // Reuse the same object again.
                // This makes the flow continuous.
                // ------------------------------------------------

                if (
                    isFlowing &&
                    IsValidSetIndex(setIndex)
                )
                {
                    FlowSet set =
                        flowSets[setIndex];


                    if (set.enabled)
                    {
                        PooledObject reused =
                            GetAvailableObject();


                        if (reused != null)
                        {
                            ActivateFlowObject(
                                reused,
                                set,
                                setIndex,
                                0f
                            );
                        }
                    }
                }


                return;
            }
        }
    }


    // ============================================================
    // CLEAR ALL OBJECTS
    // ============================================================

    public void ClearAllObjects()
    {
        for (
            int i = 0;
            i < pool.Count;
            i++
        )
        {
            pool[i].movement.StopMovement();

            pool[i].active = false;

            pool[i].gameObject.SetActive(false);
        }
    }


    // ============================================================
    // SPAWN ONE OBJECT ON SET
    // ============================================================

    public void SpawnFlow(int setIndex)
    {
        if (!IsValidSetIndex(setIndex))
            return;


        FlowSet set =
            flowSets[setIndex];


        if (!set.enabled)
            return;


        if (!set.initialized)
        {
            BuildPath(set);
        }


        PooledObject pooled =
            GetAvailableObject();


        if (pooled == null)
            return;


        ActivateFlowObject(
            pooled,
            set,
            setIndex,
            0f
        );
    }


    // ============================================================
    // ENABLE SET
    // ============================================================

    public void EnableSet(int setIndex)
    {
        if (!IsValidSetIndex(setIndex))
            return;


        flowSets[setIndex].enabled = true;


        if (isFlowing)
        {
            InitializeSetObjects(
                setIndex
            );
        }
    }


    // ============================================================
    // DISABLE SET
    // ============================================================

    public void DisableSet(int setIndex)
    {
        if (!IsValidSetIndex(setIndex))
            return;


        flowSets[setIndex].enabled = false;


        // Stop objects belonging to this set

        for (
            int i = 0;
            i < pool.Count;
            i++
        )
        {
            if (
                pool[i].active &&
                pool[i].movement.GetSetIndex() == setIndex
            )
            {
                pool[i].movement.StopMovement();

                pool[i].active = false;

                pool[i].gameObject.SetActive(false);
            }
        }
    }


    // ============================================================
    // REBUILD PATHS
    // ============================================================

    public void RebuildPaths()
    {
        BuildAllPaths();
    }


    // ============================================================
    // SET OBJECT COUNT
    // ============================================================

    public void SetObjectCount(
        int setIndex,
        int count)
    {
        if (!IsValidSetIndex(setIndex))
            return;


        flowSets[setIndex].objectCount =
            Mathf.Max(1, count);
    }


    // ============================================================
    // GETTERS
    // ============================================================

    public int GetPoolCount()
    {
        return pool.Count;
    }


    public int GetActiveObjectCount()
    {
        int count = 0;


        for (
            int i = 0;
            i < pool.Count;
            i++
        )
        {
            if (pool[i].active)
            {
                count++;
            }
        }


        return count;
    }


    public int GetSetCount()
    {
        return flowSets.Count;
    }


    public bool IsFlowing()
    {
        return isFlowing;
    }


    // ============================================================
    // VALIDATE INDEX
    // ============================================================

    private bool IsValidSetIndex(int index)
    {
        return index >= 0 &&
               index < flowSets.Count;
    }
}


// ==================================================================
// FLOW MOVEMENT
// ==================================================================

public class FlowMovement : MonoBehaviour
{
    private FlowObjectPoolManager manager;


    private IReadOnlyList<Vector3> path;


    private float pathLength;

    private float distance;

    private float speed;


    private int setIndex;


    private bool rotateAlongFlow;

    private float rotationSpeed;


    private bool moving;


    // ==============================================================
    // INITIALIZE
    // ==============================================================

    public void Initialize(
        FlowObjectPoolManager flowManager)
    {
        manager =
            flowManager;
    }


    // ==============================================================
    // START MOVEMENT
    // ==============================================================

    public void StartMovement(
        IReadOnlyList<Vector3> newPath,
        float newPathLength,
        float startDistance,
        float movementSpeed,
        int flowSetIndex,
        bool shouldRotate,
        float rotateSpeed)
    {
        path =
            newPath;


        pathLength =
            newPathLength;


        distance =
            startDistance;


        speed =
            movementSpeed;


        setIndex =
            flowSetIndex;


        rotateAlongFlow =
            shouldRotate;


        rotationSpeed =
            rotateSpeed;


        moving = true;
    }


    // ==============================================================
    // STOP
    // ==============================================================

    public void StopMovement()
    {
        moving = false;

        path = null;

        distance = 0f;
    }


    // ==============================================================
    // UPDATE
    // ==============================================================

    private void Update()
    {
        if (!moving)
            return;


        if (
            path == null ||
            path.Count < 2 ||
            pathLength <= 0f
        )
        {
            StopMovement();

            return;
        }


        // ==========================================================
        // MOVE
        // ==========================================================

        distance +=
            speed *
            Time.deltaTime;


        // ==========================================================
        // END
        // ==========================================================

        if (distance >= pathLength)
        {
            ReachEnd();

            return;
        }


        // ==========================================================
        // POSITION
        // ==========================================================

        Vector3 position =
            GetPositionAtDistance(
                distance
            );


        transform.position =
            position;


        // ==========================================================
        // ROTATION
        // ==========================================================

        if (rotateAlongFlow)
        {
            Vector3 direction =
                GetDirectionAtDistance(
                    distance
                );


            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(
                        direction
                    );


                transform.rotation =
                    Quaternion.Slerp(
                        transform.rotation,
                        targetRotation,
                        rotationSpeed *
                        Time.deltaTime
                    );
            }
        }
    }


    // ==============================================================
    // POSITION
    // ==============================================================

    private Vector3 GetPositionAtDistance(
        float targetDistance)
    {
        float remaining =
            targetDistance;


        for (
            int i = 0;
            i < path.Count - 1;
            i++
        )
        {
            Vector3 a =
                path[i];


            Vector3 b =
                path[i + 1];


            float segmentLength =
                Vector3.Distance(
                    a,
                    b
                );


            if (remaining <= segmentLength)
            {
                float t =
                    segmentLength > 0.0001f
                    ? remaining / segmentLength
                    : 0f;


                return Vector3.Lerp(
                    a,
                    b,
                    t
                );
            }


            remaining -=
                segmentLength;
        }


        return path[path.Count - 1];
    }


    // ==============================================================
    // DIRECTION
    // ==============================================================

    private Vector3 GetDirectionAtDistance(
        float targetDistance)
    {
        float sampleDistance =
            Mathf.Min(
                targetDistance + 0.05f,
                pathLength
            );


        Vector3 current =
            GetPositionAtDistance(
                targetDistance
            );


        Vector3 next =
            GetPositionAtDistance(
                sampleDistance
            );


        Vector3 direction =
            next - current;


        if (direction.sqrMagnitude <= 0.0001f)
        {
            if (path.Count >= 2)
            {
                direction =
                    path[1] - path[0];
            }
        }


        return direction.normalized;
    }


    // ==============================================================
    // END
    // ==============================================================

    private void ReachEnd()
    {
        moving = false;


        manager.ReturnToPool(
            this,
            setIndex
        );
    }


    // ==============================================================
    // GET SET INDEX
    // ==============================================================

    public int GetSetIndex()
    {
        return setIndex;
    }
}