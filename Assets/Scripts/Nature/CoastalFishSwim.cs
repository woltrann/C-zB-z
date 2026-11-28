using UnityEngine;

[DisallowMultipleComponent]
public sealed class CoastalFishSwim : MonoBehaviour
{
    [SerializeField] private MeshFilter visualMesh;
    [SerializeField] private Vector2 swimRadius = new Vector2(4f, 2.5f);
    [SerializeField, Min(1f)] private float orbitDuration = 24f;
    [SerializeField, Range(0f, 360f)] private float startingAngle;
    [SerializeField, Min(0f)] private float verticalSway = .08f;
    [SerializeField, Min(0f)] private float tailFrequency = 3.2f;
    [SerializeField, Range(0f, 35f)] private float tailAngle = 18f;

    private Mesh animatedMesh;
    private Vector3[] restVertices;
    private Vector3[] animatedVertices;
    private float[] tailWeights;
    private Vector3 orbitCenter;
    private float phase;
    private float tailPivot;
    private float elapsed;

    private void Start()
    {
        if (visualMesh == null)
            visualMesh = GetComponentInChildren<MeshFilter>();
        if (visualMesh == null || visualMesh.sharedMesh == null || !visualMesh.sharedMesh.isReadable)
        {
            enabled = false;
            return;
        }

        animatedMesh = visualMesh.mesh;
        animatedMesh.MarkDynamic();
        restVertices = animatedMesh.vertices;
        animatedVertices = new Vector3[restVertices.Length];
        tailWeights = new float[restVertices.Length];
        Bounds bounds = animatedMesh.bounds;
        tailPivot = Mathf.Lerp(bounds.min.x, bounds.max.x, .48f);
        for (int i = 0; i < restVertices.Length; i++)
            tailWeights[i] = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(tailPivot, bounds.max.x, restVertices[i].x));

        bounds.Expand(bounds.size.x * .5f);
        animatedMesh.bounds = bounds;
        phase = startingAngle * Mathf.Deg2Rad;
        orbitCenter = transform.localPosition - OrbitOffset(phase);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        phase += Time.deltaTime * Mathf.PI * 2f / Mathf.Max(1f, orbitDuration);
        transform.localPosition = orbitCenter + OrbitOffset(phase);
        Vector3 direction = new Vector3(-Mathf.Sin(phase) * swimRadius.x, 0f,
            Mathf.Cos(phase) * swimRadius.y);
        if (direction.sqrMagnitude > .0001f)
            transform.localRotation = Quaternion.LookRotation(direction);

        float beat = elapsed * tailFrequency * Mathf.PI * 2f + startingAngle * Mathf.Deg2Rad;
        for (int i = 0; i < restVertices.Length; i++)
        {
            Vector3 vertex = restVertices[i];
            float weight = tailWeights[i];
            if (weight > 0f)
            {
                // These meshes face -X, with +Z up and the tail at +X.
                float angle = Mathf.Sin(beat - weight * .8f) * tailAngle * Mathf.Deg2Rad * weight;
                float x = vertex.x - tailPivot;
                float sine = Mathf.Sin(angle);
                float cosine = Mathf.Cos(angle);
                vertex.x = tailPivot + x * cosine - vertex.y * sine;
                vertex.y = x * sine + vertex.y * cosine;
            }
            animatedVertices[i] = vertex;
        }

        animatedMesh.vertices = animatedVertices;
        animatedMesh.RecalculateNormals();
    }

    private Vector3 OrbitOffset(float angle)
    {
        return new Vector3(Mathf.Cos(angle) * swimRadius.x,
            Mathf.Sin(angle * 2f) * verticalSway, Mathf.Sin(angle) * swimRadius.y);
    }

    private void OnDestroy()
    {
        if (animatedMesh != null)
            Destroy(animatedMesh);
    }
}
