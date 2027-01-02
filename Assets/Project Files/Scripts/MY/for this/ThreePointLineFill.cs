using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ThreePointLineFill : MonoBehaviour
{
    [Header("Path Points")]

    [SerializeField] private Transform startPoint;

    [Tooltip("Add as many middle points as you need.")]
    [SerializeField] private Transform[] middlePoints;

    [SerializeField] private Transform endPoint;

    [Header("Line")]

    [SerializeField] private LineRenderer lineRenderer;

    [Tooltip("Total time taken to draw the complete line.")]
    [SerializeField] private float lineDrawDuration = 2f;

    [Header("Fill")]

    [Tooltip("IMPORTANT: Assign a URP Unlit material here.")]
    [SerializeField] private Material fillMaterial;

    [SerializeField]
    private Color fillColor =
        new Color(0.3f, 1f, 0.3f, 0.35f);

    [SerializeField] private float fillDuration = 1f;

    [SerializeField] private bool animateFill = true;

    [Header("Fill Render Order")]

    [Tooltip("Keeps only the fill behind other objects/text.")]
    [SerializeField] private int fillSortingOrder = -100;

    [Header("Play")]

    [SerializeField] private bool playOnStart = true;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private Mesh fillMesh;

    private Material runtimeMaterial;

    private Vector3[] shapePoints;

    private Coroutine drawCoroutine;

    private void Awake()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        SetupFillMaterial();

        // Only the fill is pushed behind.
        meshRenderer.sortingOrder = fillSortingOrder;

        ClearAll();
    }

    private void Start()
    {
        if (playOnStart)
        {
            Play();
        }
    }

    // =========================================================
    // PLAY
    // =========================================================

    public void Play()
    {
        if (drawCoroutine != null)
        {
            StopCoroutine(drawCoroutine);
        }

        drawCoroutine = StartCoroutine(DrawShape());
    }

    // =========================================================
    // GET ALL POINTS
    // =========================================================

    private bool GetAllPoints()
    {
        if (startPoint == null)
        {
            Debug.LogWarning(
                "ThreePointLineFill: Start Point is not assigned."
            );

            return false;
        }

        if (endPoint == null)
        {
            Debug.LogWarning(
                "ThreePointLineFill: End Point is not assigned."
            );

            return false;
        }

        int middleCount =
            middlePoints != null
                ? middlePoints.Length
                : 0;

        shapePoints =
            new Vector3[middleCount + 2];

        // Start
        shapePoints[0] =
            startPoint.position;

        // Middle points
        for (int i = 0;
             i < middleCount;
             i++)
        {
            if (middlePoints[i] == null)
            {
                Debug.LogWarning(
                    "ThreePointLineFill: Middle Point " +
                    i +
                    " is not assigned."
                );

                return false;
            }

            shapePoints[i + 1] =
                middlePoints[i].position;
        }

        // End
        shapePoints[shapePoints.Length - 1] =
            endPoint.position;

        return true;
    }

    // =========================================================
    // DRAW SHAPE
    // =========================================================

    private IEnumerator DrawShape()
    {
        if (!GetAllPoints())
        {
            yield break;
        }

        // Hide fill while drawing.
        meshRenderer.enabled = false;

        int totalPoints =
            shapePoints.Length;

        lineRenderer.positionCount = 1;

        lineRenderer.SetPosition(
            0,
            shapePoints[0]
        );

        int segmentCount =
            totalPoints - 1;

        if (segmentCount <= 0)
        {
            yield break;
        }

        float segmentDuration =
            lineDrawDuration /
            segmentCount;

        // =====================================================
        // START -> MIDDLE[] -> END
        // =====================================================

        for (int segment = 0;
             segment < segmentCount;
             segment++)
        {
            Vector3 from =
                shapePoints[segment];

            Vector3 to =
                shapePoints[segment + 1];

            float timer = 0f;

            while (timer < segmentDuration)
            {
                timer += Time.deltaTime;

                float t =
                    Mathf.Clamp01(
                        timer /
                        Mathf.Max(
                            0.01f,
                            segmentDuration
                        )
                    );

                t =
                    Mathf.SmoothStep(
                        0f,
                        1f,
                        t
                    );

                Vector3 currentPosition =
                    Vector3.Lerp(
                        from,
                        to,
                        t
                    );

                int requiredPointCount =
                    segment + 2;

                lineRenderer.positionCount =
                    requiredPointCount;

                // Completed points
                for (int i = 0;
                     i <= segment;
                     i++)
                {
                    lineRenderer.SetPosition(
                        i,
                        shapePoints[i]
                    );
                }

                // Current drawing position
                lineRenderer.SetPosition(
                    segment + 1,
                    currentPosition
                );

                yield return null;
            }

            // Exact end of segment
            lineRenderer.positionCount =
                segment + 2;

            for (int i = 0;
                 i <= segment + 1;
                 i++)
            {
                lineRenderer.SetPosition(
                    i,
                    shapePoints[i]
                );
            }
        }

        // =====================================================
        // LINE FINISHED
        // =====================================================

        lineRenderer.positionCount =
            totalPoints;

        for (int i = 0;
             i < totalPoints;
             i++)
        {
            lineRenderer.SetPosition(
                i,
                shapePoints[i]
            );
        }

        // =====================================================
        // NOW CREATE FILL
        // =====================================================

        BuildFillMesh();

        if (animateFill)
        {
            yield return StartCoroutine(
                AnimateFill()
            );
        }
        else
        {
            ShowFullFill();
        }

        drawCoroutine = null;
    }

    // =========================================================
    // SETUP MATERIAL
    // =========================================================

    private void SetupFillMaterial()
    {
        if (fillMaterial == null)
        {
            Debug.LogError(
                "ThreePointLineFill: Fill Material is EMPTY. " +
                "Create a URP Unlit material and assign it."
            );

            return;
        }

        // Create an instance so changing alpha
        // does not modify the original asset.
        runtimeMaterial =
            new Material(fillMaterial);

        runtimeMaterial.name =
            "OIS PDG Fill Runtime";

        runtimeMaterial.color =
            fillColor;

        meshRenderer.sharedMaterial =
            runtimeMaterial;

        // Keep fill behind other renderers.
        meshRenderer.sortingOrder =
            fillSortingOrder;
    }

    // =========================================================
    // BUILD FILL MESH
    // =========================================================

    private void BuildFillMesh()
    {
        if (shapePoints == null ||
            shapePoints.Length < 3)
        {
            Debug.LogWarning(
                "ThreePointLineFill: At least 3 points " +
                "are required for a fill."
            );

            return;
        }

        if (runtimeMaterial == null)
        {
            Debug.LogError(
                "ThreePointLineFill: Fill material is missing."
            );

            return;
        }

        if (fillMesh != null)
        {
            Destroy(fillMesh);
        }

        fillMesh = new Mesh();

        fillMesh.name =
            "OIS PDG Fill Mesh";

        // =====================================================
        // VERTICES
        // =====================================================

        Vector3[] vertices =
            new Vector3[shapePoints.Length];

        for (int i = 0;
             i < shapePoints.Length;
             i++)
        {
            vertices[i] =
                transform.InverseTransformPoint(
                    shapePoints[i]
                );
        }

        // =====================================================
        // TRIANGLE FAN
        // =====================================================

        int triangleCount =
            shapePoints.Length - 2;

        int[] triangles =
            new int[triangleCount * 3];

        int triangleIndex = 0;

        for (int i = 1;
             i < shapePoints.Length - 1;
             i++)
        {
            triangles[triangleIndex++] = 0;

            triangles[triangleIndex++] = i;

            triangles[triangleIndex++] = i + 1;
        }

        fillMesh.vertices =
            vertices;

        fillMesh.triangles =
            triangles;

        fillMesh.RecalculateBounds();

        fillMesh.RecalculateNormals();

        meshFilter.sharedMesh =
            fillMesh;

        meshRenderer.sharedMaterial =
            runtimeMaterial;

        // ONLY FILL BACK
        meshRenderer.sortingOrder =
            fillSortingOrder;

        meshRenderer.enabled = true;

        if (animateFill)
        {
            SetFillAlpha(0f);
        }
    }

    // =========================================================
    // FILL ANIMATION
    // =========================================================

    private IEnumerator AnimateFill()
    {
        float timer = 0f;

        while (timer < fillDuration)
        {
            timer += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    timer /
                    Mathf.Max(
                        0.01f,
                        fillDuration
                    )
                );

            t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );

            SetFillAlpha(t);

            yield return null;
        }

        SetFillAlpha(1f);
    }

    // =========================================================
    // FULL FILL
    // =========================================================

    private void ShowFullFill()
    {
        meshRenderer.enabled = true;

        meshRenderer.sortingOrder =
            fillSortingOrder;

        SetFillAlpha(1f);
    }

    // =========================================================
    // SET FILL ALPHA
    // =========================================================

    private void SetFillAlpha(float amount)
    {
        if (runtimeMaterial == null)
        {
            return;
        }

        Color color =
            fillColor;

        color.a =
            fillColor.a * amount;

        runtimeMaterial.color =
            color;
    }

    // =========================================================
    // CLEAR
    // =========================================================

    public void ClearAll()
    {
        if (drawCoroutine != null)
        {
            StopCoroutine(
                drawCoroutine
            );

            drawCoroutine = null;
        }

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
        }

        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;

            meshRenderer.sortingOrder =
                fillSortingOrder;
        }

        if (fillMesh != null)
        {
            Destroy(fillMesh);

            fillMesh = null;
        }

        if (meshFilter != null)
        {
            meshFilter.sharedMesh = null;
        }
    }

    // =========================================================
    // RESET + PLAY
    // =========================================================

    public void ResetAndPlay()
    {
        ClearAll();

        Play();
    }

    // =========================================================
    // FINISH AND FILL
    // =========================================================

    public void FinishAndFill()
    {
        if (!GetAllPoints())
        {
            return;
        }

        lineRenderer.positionCount =
            shapePoints.Length;

        for (int i = 0;
             i < shapePoints.Length;
             i++)
        {
            lineRenderer.SetPosition(
                i,
                shapePoints[i]
            );
        }

        BuildFillMesh();

        ShowFullFill();
    }
}