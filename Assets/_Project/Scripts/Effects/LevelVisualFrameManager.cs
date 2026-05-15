using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class LevelVisualFrameManager : MonoBehaviour
{
    public const float MinimumSafeBackgroundSize = 300f;
    public const float SafeBackgroundMultiplier = 8f;
    public const float RecommendedMinOrthographicSize = 7.5f;
    public const float RecommendedMaxOrthographicSize = 28f;
    public const float RecommendedMinPerspectiveDistance = 12f;
    public const float RecommendedMaxPerspectiveDistance = 70f;

    [Header("Floor")]
    [SerializeField] private Transform floorPlane;
    [SerializeField] private float floorY = -3.1f;
    [SerializeField] private float cubeFloorHeight = 0.2f;
    [SerializeField] private bool forceUnityPlaneScaling;

    [Header("Safe Frame")]
    [SerializeField] private float minimumSafeSize = MinimumSafeBackgroundSize;
    [SerializeField] private float safeSizeMultiplier = SafeBackgroundMultiplier;

    [Header("Grid")]
    [SerializeField] private bool generateGridOverlay = true;
    [SerializeField] private Transform gridRoot;
    [SerializeField] private Material gridMaterial;
    [SerializeField] private Color fallbackGridColor = new Color(0.06f, 0.2f, 0.32f, 1f);
    [SerializeField] private float gridCellSize = 3.5f;
    [SerializeField] private int maxGridLinesPerAxis = 121;
    [SerializeField] private int majorLineEvery = 4;
    [SerializeField] private float gridCoverage = 0.66f;
    [SerializeField] private float gridY = -2.88f;
    [SerializeField] private float gridLineThickness = 0.026f;
    [SerializeField] private float majorGridLineThickness = 0.042f;

    [Header("Legacy Cleanup")]
    [SerializeField] private bool disableLegacyOriginGrid = true;
    [SerializeField] private bool disableBackdropPanels = true;

    private readonly List<Transform> managedGridLines = new List<Transform>();
    private VisualFrameBounds currentBounds;
    private float currentSafeSize;
    private bool hasFrame;
    private bool cleanedLegacyObjects;
    private Material runtimeGridMaterial;
    private MeshFilter gridMeshFilter;
    private MeshRenderer gridMeshRenderer;
    private Mesh gridMesh;

    public VisualFrameBounds CurrentBounds => currentBounds;
    public float CurrentSafeSize => currentSafeSize;
    public bool HasFrame => hasFrame;

    private void Awake()
    {
        EnsureFloorReference();
        CleanupLegacyVisualsOnce();
    }

    public void Configure(Transform newFloorPlane)
    {
        floorPlane = newFloorPlane;
    }

    public void Configure(Transform newFloorPlane, Material newGridMaterial)
    {
        floorPlane = newFloorPlane;
        gridMaterial = newGridMaterial;
    }

    public bool FitToLevel(LevelDefinition level)
    {
        VisualFrameBounds bounds;
        return FitToLevel(level, out bounds);
    }

    public bool FitToLevel(LevelDefinition level, out VisualFrameBounds bounds)
    {
        if (!TryCalculateBounds(level, out bounds))
        {
            return false;
        }

        ApplyFrame(bounds);
        return true;
    }

    public void ApplyFrame(VisualFrameBounds bounds)
    {
        EnsureFloorReference();
        CleanupLegacyVisualsOnce();

        currentBounds = bounds;
        currentSafeSize = CalculateSafeSize(bounds.MaxDimension, minimumSafeSize, safeSizeMultiplier);
        hasFrame = true;

        Vector3 frameCenter = bounds.GetCenter(floorY);
        if (floorPlane != null)
        {
            floorPlane.position = frameCenter;
            if (ShouldScaleAsUnityPlane(floorPlane))
            {
                floorPlane.localScale = new Vector3(currentSafeSize / 10f, floorPlane.localScale.y, currentSafeSize / 10f);
            }
            else
            {
                floorPlane.localScale = new Vector3(currentSafeSize, cubeFloorHeight, currentSafeSize);
            }
        }

        UpdateGrid(bounds, currentSafeSize);
    }

    public static bool TryCalculateBounds(LevelDefinition level, out VisualFrameBounds bounds)
    {
        bounds = default(VisualFrameBounds);
        if (level == null)
        {
            return false;
        }

        bool hasAny = false;
        Encapsulate(ref bounds, ref hasAny, level.StartGridPosition);
        Encapsulate(ref bounds, ref hasAny, level.GoalGridPosition);

        Tile[] tiles = level.GetComponentsInChildren<Tile>(true);
        for (int i = 0; i < tiles.Length; i++)
        {
            if (tiles[i] != null)
            {
                Encapsulate(ref bounds, ref hasAny, tiles[i].GridPosition);
            }
        }

        return hasAny;
    }

    public static bool TryCalculateBounds(LevelData level, out VisualFrameBounds bounds)
    {
        bounds = default(VisualFrameBounds);
        if (level == null)
        {
            return false;
        }

        bool hasAny = false;
        Encapsulate(ref bounds, ref hasAny, level.StartPosition);
        Encapsulate(ref bounds, ref hasAny, level.GoalPosition);

        for (int i = 0; i < level.TilePositions.Count; i++)
        {
            Encapsulate(ref bounds, ref hasAny, level.TilePositions[i]);
        }

        for (int i = 0; i < level.SpecialTiles.Count; i++)
        {
            SpecialTileData special = level.SpecialTiles[i];
            if (special == null)
            {
                continue;
            }

            Encapsulate(ref bounds, ref hasAny, special.Position);
            if (special.Type == TileType.Teleport)
            {
                Encapsulate(ref bounds, ref hasAny, special.TargetPosition);
            }
        }

        return hasAny;
    }

    public static float CalculateSafeSize(float maxDimension)
    {
        return CalculateSafeSize(maxDimension, MinimumSafeBackgroundSize, SafeBackgroundMultiplier);
    }

    public static float CalculateSafeSize(float maxDimension, float minimumSize, float multiplier)
    {
        return Mathf.Max(minimumSize, maxDimension * multiplier);
    }

    public static float CalculateOrthographicSize(float maxDimension)
    {
        return CalculateOrthographicSize(maxDimension, RecommendedMinOrthographicSize, RecommendedMaxOrthographicSize);
    }

    public static float CalculateOrthographicSize(float maxDimension, float minSize, float maxSize)
    {
        float baseSize = maxDimension * 0.7f;
        float largeMapT = Mathf.InverseLerp(12f, 24f, maxDimension);
        float largeMapCloseFactor = Mathf.Lerp(1f, 0.7f, largeMapT);
        return Mathf.Clamp(baseSize * largeMapCloseFactor, minSize, maxSize);
    }

    public static float CalculatePerspectiveDistance(float maxDimension)
    {
        return CalculatePerspectiveDistance(maxDimension, RecommendedMinPerspectiveDistance, RecommendedMaxPerspectiveDistance);
    }

    public static float CalculatePerspectiveDistance(float maxDimension, float minDistance, float maxDistance)
    {
        return Mathf.Clamp(maxDimension * 1.6f, minDistance, maxDistance);
    }

    public static bool ValidateFrameData(LevelData level, out string error)
    {
        error = string.Empty;

        VisualFrameBounds bounds;
        if (!TryCalculateBounds(level, out bounds))
        {
            error = "Bounds could not be calculated.";
            return false;
        }

        float expectedSafeSize = Mathf.Max(MinimumSafeBackgroundSize, bounds.MaxDimension * SafeBackgroundMultiplier);
        float safeSize = CalculateSafeSize(bounds.MaxDimension);
        if (safeSize + 0.001f < expectedSafeSize)
        {
            error = "Background safe size is too small. Expected at least " + expectedSafeSize.ToString("0.##") + ", got " + safeSize.ToString("0.##") + ".";
            return false;
        }

        float halfSafe = safeSize * 0.5f;
        float halfWidth = bounds.Width * 0.5f;
        float halfDepth = bounds.Depth * 0.5f;
        if (halfSafe < halfWidth || halfSafe < halfDepth)
        {
            error = "Background coverage does not contain level bounds.";
            return false;
        }

        float gridCoverageSize = safeSize * 0.92f;
        if (gridCoverageSize > safeSize + 0.001f)
        {
            error = "Grid overlay would extend beyond the background.";
            return false;
        }

        float cameraSize = CalculateOrthographicSize(bounds.MaxDimension);
        if (cameraSize < RecommendedMinOrthographicSize || cameraSize > RecommendedMaxOrthographicSize)
        {
            error = "Camera orthographic size is outside safe limits: " + cameraSize.ToString("0.##") + ".";
            return false;
        }

        if (level.LevelIndex == 7 && cameraSize < RecommendedMinOrthographicSize)
        {
            error = "Level 8 camera would be too close.";
            return false;
        }

        if (level.LevelIndex >= 48 && level.LevelIndex <= 53)
        {
            float edgeRiskMargin = (safeSize - bounds.MaxDimension) * 0.5f;
            if (edgeRiskMargin < bounds.MaxDimension * 2f)
            {
                error = "Large level has background edge risk.";
                return false;
            }
        }

        return true;
    }

    private static void Encapsulate(ref VisualFrameBounds bounds, ref bool hasAny, Vector2Int position)
    {
        if (!hasAny)
        {
            bounds = new VisualFrameBounds(position);
            hasAny = true;
            return;
        }

        bounds.Encapsulate(position);
    }

    private void EnsureFloorReference()
    {
        if (floorPlane == null)
        {
            floorPlane = transform;
        }
    }

    private bool ShouldScaleAsUnityPlane(Transform target)
    {
        if (forceUnityPlaneScaling)
        {
            return true;
        }

        MeshFilter meshFilter = target.GetComponent<MeshFilter>();
        return meshFilter != null && meshFilter.sharedMesh != null && meshFilter.sharedMesh.name == "Plane";
    }

    private void UpdateGrid(VisualFrameBounds bounds, float safeSize)
    {
        if (!generateGridOverlay)
        {
            if (gridRoot != null)
            {
                gridRoot.gameObject.SetActive(false);
            }

            return;
        }

        EnsureGridRoot();
        if (gridRoot == null)
        {
            return;
        }

        float coverageSize = Mathf.Min(safeSize * Mathf.Clamp01(gridCoverage), safeSize);
        int resolvedLineCount = CalculateGridLineCount(coverageSize);
        float extent = coverageSize * 0.5f;
        float spacing = resolvedLineCount > 1 ? coverageSize / (resolvedLineCount - 1) : coverageSize;
        float resolvedGridY = gridY <= floorY ? floorY + 0.14f : gridY;
        gridRoot.position = bounds.GetCenter(resolvedGridY);
        gridRoot.rotation = Quaternion.identity;
        gridRoot.localScale = Vector3.one;

        EnsureGridMesh();
        HideLegacyManagedGridLines();
        BuildGridMesh(resolvedLineCount, extent, spacing);
    }

    private void EnsureGridRoot()
    {
        if (gridRoot != null)
        {
            return;
        }

        GameObject root = new GameObject("Level Visual Grid Overlay");
        Transform parent = floorPlane != null ? floorPlane.parent : transform.parent;
        root.transform.SetParent(parent, false);
        gridRoot = root.transform;
    }

    private int CalculateGridLineCount(float coverageSize)
    {
        float resolvedCellSize = Mathf.Max(2.5f, gridCellSize);
        int lineCount = Mathf.FloorToInt(coverageSize / resolvedCellSize) + 1;
        lineCount = Mathf.Clamp(lineCount, 9, Mathf.Max(9, maxGridLinesPerAxis));
        if (lineCount % 2 == 0)
        {
            lineCount++;
        }

        return lineCount;
    }

    private void EnsureGridMesh()
    {
        if (gridMeshFilter != null && gridMeshRenderer != null)
        {
            gridMeshRenderer.sharedMaterial = ResolveGridMaterial();
            gridMeshRenderer.gameObject.SetActive(true);
            return;
        }

        Transform existing = gridRoot.Find("Safe Frame Soft Blue Grid");
        GameObject meshObject = existing != null ? existing.gameObject : new GameObject("Safe Frame Soft Blue Grid");
        meshObject.transform.SetParent(gridRoot, false);
        meshObject.transform.localPosition = Vector3.zero;
        meshObject.transform.localRotation = Quaternion.identity;
        meshObject.transform.localScale = Vector3.one;

        gridMeshFilter = meshObject.GetComponent<MeshFilter>();
        if (gridMeshFilter == null)
        {
            gridMeshFilter = meshObject.AddComponent<MeshFilter>();
        }

        gridMeshRenderer = meshObject.GetComponent<MeshRenderer>();
        if (gridMeshRenderer == null)
        {
            gridMeshRenderer = meshObject.AddComponent<MeshRenderer>();
        }

        gridMeshRenderer.sharedMaterial = ResolveGridMaterial();
        gridMeshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        gridMeshRenderer.receiveShadows = false;

        if (gridMesh == null)
        {
            gridMesh = new Mesh();
            gridMesh.name = "BLOX3D Safe Frame Grid Mesh";
        }

        gridMeshFilter.sharedMesh = gridMesh;
    }

    private void BuildGridMesh(int lineCount, float extent, float spacing)
    {
        if (gridMesh == null)
        {
            return;
        }

        int quadCount = lineCount * 2;
        Vector3[] vertices = new Vector3[quadCount * 4];
        int[] triangles = new int[quadCount * 6];
        int quadIndex = 0;

        for (int i = 0; i < lineCount; i++)
        {
            float offset = -extent + spacing * i;
            bool isMajor = majorLineEvery > 0 && Mathf.Abs(i - lineCount / 2) % majorLineEvery == 0;
            float thickness = isMajor ? Mathf.Max(majorGridLineThickness, gridLineThickness) : gridLineThickness;

            AddGridQuad(vertices, triangles, quadIndex++, new Vector3(offset, 0f, 0f), thickness, extent, true);
            AddGridQuad(vertices, triangles, quadIndex++, new Vector3(0f, 0f, offset), thickness, extent, false);
        }

        gridMesh.Clear();
        gridMesh.vertices = vertices;
        gridMesh.triangles = triangles;
        gridMesh.RecalculateBounds();
    }

    private void AddGridQuad(Vector3[] vertices, int[] triangles, int quadIndex, Vector3 center, float thickness, float extent, bool runsAlongZ)
    {
        int vertexIndex = quadIndex * 4;
        int triangleIndex = quadIndex * 6;
        float halfThickness = thickness * 0.5f;

        if (runsAlongZ)
        {
            vertices[vertexIndex] = new Vector3(center.x - halfThickness, 0f, -extent);
            vertices[vertexIndex + 1] = new Vector3(center.x + halfThickness, 0f, -extent);
            vertices[vertexIndex + 2] = new Vector3(center.x + halfThickness, 0f, extent);
            vertices[vertexIndex + 3] = new Vector3(center.x - halfThickness, 0f, extent);
        }
        else
        {
            vertices[vertexIndex] = new Vector3(-extent, 0f, center.z - halfThickness);
            vertices[vertexIndex + 1] = new Vector3(extent, 0f, center.z - halfThickness);
            vertices[vertexIndex + 2] = new Vector3(extent, 0f, center.z + halfThickness);
            vertices[vertexIndex + 3] = new Vector3(-extent, 0f, center.z + halfThickness);
        }

        triangles[triangleIndex] = vertexIndex;
        triangles[triangleIndex + 1] = vertexIndex + 2;
        triangles[triangleIndex + 2] = vertexIndex + 1;
        triangles[triangleIndex + 3] = vertexIndex;
        triangles[triangleIndex + 4] = vertexIndex + 3;
        triangles[triangleIndex + 5] = vertexIndex + 2;
    }

    private void HideLegacyManagedGridLines()
    {
        for (int i = 0; i < managedGridLines.Count; i++)
        {
            if (managedGridLines[i] != null)
            {
                managedGridLines[i].gameObject.SetActive(false);
            }
        }
    }

    private void EnsureGridLines(int requiredCount)
    {
        Material material = ResolveGridMaterial();
        while (managedGridLines.Count < requiredCount)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = managedGridLines.Count % 2 == 0 ? "Safe Frame Grid X" : "Safe Frame Grid Z";
            line.transform.SetParent(gridRoot, false);
            Renderer renderer = line.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            Collider collider = line.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(collider);
                }
                else
                {
                    DestroyImmediate(collider);
                }
            }

            managedGridLines.Add(line.transform);
        }
    }

    private Material ResolveGridMaterial()
    {
        if (gridMaterial != null)
        {
            return gridMaterial;
        }

        if (runtimeGridMaterial != null)
        {
            return runtimeGridMaterial;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        runtimeGridMaterial = new Material(shader);
        runtimeGridMaterial.name = "BLOX3D_RuntimeSafeGrid";
        if (runtimeGridMaterial.HasProperty("_BaseColor"))
        {
            runtimeGridMaterial.SetColor("_BaseColor", fallbackGridColor);
        }

        if (runtimeGridMaterial.HasProperty("_Color"))
        {
            runtimeGridMaterial.SetColor("_Color", fallbackGridColor);
        }

        return runtimeGridMaterial;
    }

    private void CleanupLegacyVisualsOnce()
    {
        if (cleanedLegacyObjects)
        {
            return;
        }

        cleanedLegacyObjects = true;
        if (!disableLegacyOriginGrid && !disableBackdropPanels)
        {
            return;
        }

        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];
            if (candidate == null || !candidate.gameObject.scene.IsValid())
            {
                continue;
            }

            if (gridRoot != null && candidate.IsChildOf(gridRoot))
            {
                continue;
            }

            if (disableLegacyOriginGrid && (candidate.name == "Void Grid X" || candidate.name == "Void Grid Z"))
            {
                candidate.gameObject.SetActive(false);
                continue;
            }

            if (disableBackdropPanels &&
                (candidate.name == "Deep Backdrop" ||
                 candidate.name == "Lower Soft Glow" ||
                 candidate.name == "Upper Soft Glow"))
            {
                candidate.gameObject.SetActive(false);
            }
        }
    }

    public struct VisualFrameBounds
    {
        public int MinX;
        public int MaxX;
        public int MinZ;
        public int MaxZ;

        public VisualFrameBounds(Vector2Int firstPosition)
        {
            MinX = firstPosition.x;
            MaxX = firstPosition.x;
            MinZ = firstPosition.y;
            MaxZ = firstPosition.y;
        }

        public float Width => MaxX - MinX + 1f;
        public float Depth => MaxZ - MinZ + 1f;
        public float MaxDimension => Mathf.Max(Width, Depth);
        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterZ => (MinZ + MaxZ) * 0.5f;

        public Vector3 Center => new Vector3(CenterX, 0f, CenterZ);

        public Vector3 GetCenter(float y)
        {
            return new Vector3(CenterX, y, CenterZ);
        }

        public void Encapsulate(Vector2Int position)
        {
            MinX = Mathf.Min(MinX, position.x);
            MaxX = Mathf.Max(MaxX, position.x);
            MinZ = Mathf.Min(MinZ, position.y);
            MaxZ = Mathf.Max(MaxZ, position.y);
        }
    }
}
