// =============================================================
// LightShaft
// PURPOSE: A faint ray of starlight cutting past a huge wreck. The long side
//          of the quad points along the sun's light, and it turns around
//          that line to face the camera, so it reads as a soft shaft from
//          any angle. Fades when seen end-on.
// ATTACH TO: each Light Shaft child of the Wrecked Cruiser prefab.
// REQUIRED: MeshRenderer with the Light Shaft material (additive).
// =============================================================
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class LightShaft : MonoBehaviour
{
    [SerializeField] private Color colour = new Color(1f, 0.86f, 0.7f, 0.16f);

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    MeshRenderer rend;
    MaterialPropertyBlock block;
    Vector3 axis = Vector3.up;

    void Start()
    {
        rend = GetComponent<MeshRenderer>();
        block = new MaterialPropertyBlock();
        if (RenderSettings.sun != null) axis = -RenderSettings.sun.transform.forward;   // points back toward the sun
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 toCam = cam.transform.position - transform.position;
        Vector3 side = Vector3.ProjectOnPlane(toCam, axis);
        if (side.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.LookRotation(-side.normalized, axis);
        float endOn = Mathf.Abs(Vector3.Dot(toCam.normalized, axis));
        Color c = colour;
        c.a *= 1f - endOn * endOn;
        block.SetColor(BaseColorId, c);
        rend.SetPropertyBlock(block);
    }
}
