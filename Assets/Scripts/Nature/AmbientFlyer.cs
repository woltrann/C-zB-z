using UnityEngine;

[DisallowMultipleComponent]
public sealed class AmbientFlyer : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField] private Vector2 flightRadius = new Vector2(6f, 4f);
    [SerializeField, Min(1f)] private float orbitDuration = 18f;
    [SerializeField, Range(0f, 360f)] private float startingAngle;
    [SerializeField, Min(0f)] private float verticalSway = .4f;
    [SerializeField, Range(-20f, 20f)] private float bankingAngle = 8f;

    [Header("Wings")]
    [SerializeField] private MeshFilter visualMesh;
    [SerializeField, Min(0f)] private float wingFrequency = 4f;
    [SerializeField, Range(0f, 85f)] private float wingAngle = 35f;
    [SerializeField, Range(0f, 85f)] private float wingSpread;
    [SerializeField] private Vector3 wingPivot = new Vector3(.02f, 0f, .04f);
    [SerializeField, HideInInspector] private int[] leftWingVertices;
    [SerializeField, HideInInspector] private int[] rightWingVertices;

    private Vector3 orbitCenter;
    private float phase;
    private float elapsed;
    private float nextWingUpdate;
    private Mesh sourceMesh;
    private Mesh animatedMesh;
    private Renderer visualRenderer;
    private Vector3[] restVertices;
    private Vector3[] restNormals;
    private Vector3[] vertices;
    private Vector3[] normals;

    private void Start()
    {
        phase = startingAngle * Mathf.Deg2Rad;
        orbitCenter = transform.localPosition - OrbitOffset(phase);
        if (visualMesh == null)
            visualMesh = GetComponentInChildren<MeshFilter>();
        if (visualMesh == null || visualMesh.sharedMesh == null || !visualMesh.sharedMesh.isReadable)
            return;

        sourceMesh = visualMesh.sharedMesh;
        animatedMesh = Instantiate(sourceMesh);
        animatedMesh.name = sourceMesh.name + " (Flight)";
        animatedMesh.MarkDynamic();
        visualMesh.sharedMesh = animatedMesh;
        visualRenderer = visualMesh.GetComponent<Renderer>();
        restVertices = sourceMesh.vertices;
        restNormals = sourceMesh.normals;
        vertices = (Vector3[])restVertices.Clone();
        normals = (Vector3[])restNormals.Clone();
        // Wings unfold beyond the original resting bounds. Keep culling conservative.
        Bounds bounds = sourceMesh.bounds;
        bounds.Expand(sourceMesh.bounds.size.magnitude * 2f);
        animatedMesh.bounds = bounds;
        AnimateWings();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        phase += Time.deltaTime * Mathf.PI * 2f / Mathf.Max(1f, orbitDuration);
        transform.localPosition = orbitCenter + OrbitOffset(phase);
        Vector3 direction = new Vector3(-Mathf.Sin(phase) * flightRadius.x,
            Mathf.Cos(phase * 2f) * verticalSway * 2f, Mathf.Cos(phase) * flightRadius.y);
        if (direction.sqrMagnitude > .0001f)
            transform.localRotation = Quaternion.LookRotation(direction) *
                Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * bankingAngle);

        if (animatedMesh != null && elapsed >= nextWingUpdate &&
            (visualRenderer == null || visualRenderer.isVisible))
        {
            nextWingUpdate = elapsed + 1f / 30f;
            AnimateWings();
        }
    }

    private Vector3 OrbitOffset(float angle)
    {
        return new Vector3(Mathf.Cos(angle) * flightRadius.x,
            Mathf.Sin(angle * 2f) * verticalSway, Mathf.Sin(angle) * flightRadius.y);
    }

    private void AnimateWings()
    {
        float flap = Mathf.Sin(elapsed * wingFrequency * Mathf.PI * 2f + startingAngle * Mathf.Deg2Rad) * wingAngle;
        RotateWing(leftWingVertices, -1f, flap);
        RotateWing(rightWingVertices, 1f, flap);
        animatedMesh.vertices = vertices;
        if (normals.Length == vertices.Length)
            animatedMesh.normals = normals;
    }

    private void RotateWing(int[] indices, float side, float flap)
    {
        if (indices == null)
            return;
        // Source models use local +Z up, -Y forward and +X right.
        Vector3 pivot = new Vector3(wingPivot.x * side, wingPivot.y, wingPivot.z);
        Quaternion rotation = Quaternion.AngleAxis(-side * flap, Vector3.up) *
            Quaternion.AngleAxis(-side * wingSpread, Vector3.forward);
        for (int i = 0; i < indices.Length; i++)
        {
            int index = indices[i];
            if ((uint)index >= (uint)vertices.Length)
                continue;
            vertices[index] = pivot + rotation * (restVertices[index] - pivot);
            if (normals.Length == vertices.Length)
                normals[index] = rotation * restNormals[index];
        }
    }

    private void OnDrawGizmosSelected()
    {
        float start = startingAngle * Mathf.Deg2Rad;
        Vector3 center = Application.isPlaying ? orbitCenter : transform.localPosition - OrbitOffset(start);
        Matrix4x4 previous = Gizmos.matrix;
        Gizmos.matrix = transform.parent != null ? transform.parent.localToWorldMatrix : Matrix4x4.identity;
        Gizmos.color = new Color(.3f, .85f, 1f, .8f);
        Vector3 last = center + OrbitOffset(0f);
        for (int i = 1; i <= 64; i++)
        {
            Vector3 next = center + OrbitOffset(i * Mathf.PI * 2f / 64f);
            Gizmos.DrawLine(last, next);
            last = next;
        }
        Gizmos.matrix = previous;
    }

    private void OnDestroy()
    {
        if (animatedMesh == null)
            return;
        if (visualMesh != null)
            visualMesh.sharedMesh = sourceMesh;
        if (Application.isPlaying)
            Destroy(animatedMesh);
        else
            DestroyImmediate(animatedMesh);
    }
}
