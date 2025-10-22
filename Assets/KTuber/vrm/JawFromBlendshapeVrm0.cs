using UnityEngine;

namespace VRM.Kobolds
{
	/// Attach to your VRM root or any GameObject.
	/// Assign 'proxy' and 'jaw' in the inspector.
	public class JawFromBlendshapeVrm0 : MonoBehaviour
	{
		[Header("VRM")]
		public VRMBlendShapeProxy proxy; // VRMBlendShapeProxy on the VRM instance

		[Header("Rig")]
		public Transform jaw; // Unmapped jaw transform (child of head)

		public Vector3 localAxis = new Vector3(1, 0, 0); // hinge axis (usually +X)

		[Header("Angles (degrees)")]
		[Tooltip(
			"Small offset to close the jaw at neutral if T-pose is slightly open. Positive or negative depending on your rig.")]
		public float restCloseDegrees = 0f;

		[Tooltip("How far the jaw opens at full vowel (weight = 1).")]
		public float maxOpenDegrees = 25f;

		[Header("Per-vowel multipliers (optional)")]
		public float A_mul = 1.00f;

		public float E_mul = 0.85f;
		public float I_mul = 0.75f;
		public float O_mul = 0.95f;
		public float U_mul = 0.90f;

		[Header("Combine strategy")]
		[Tooltip("If true, take the maximum vowel weight; if false, use a clamped weighted sum.")]
		public bool useMax = true;

		private Quaternion _neutralLocalRot;

		void Start()
		{
			if (jaw != null) _neutralLocalRot = jaw.localRotation;
		}

		void LateUpdate()
		{
			if (proxy == null || jaw == null) return;

			float a = Mathf.Clamp01(proxy.GetValue(BlendShapeKey.CreateFromPreset(BlendShapePreset.A))) * A_mul;
			float e = Mathf.Clamp01(proxy.GetValue(BlendShapeKey.CreateFromPreset(BlendShapePreset.E))) * E_mul;
			float i = Mathf.Clamp01(proxy.GetValue(BlendShapeKey.CreateFromPreset(BlendShapePreset.I))) * I_mul;
			float o = Mathf.Clamp01(proxy.GetValue(BlendShapeKey.CreateFromPreset(BlendShapePreset.O))) * O_mul;
			float u = Mathf.Clamp01(proxy.GetValue(BlendShapeKey.CreateFromPreset(BlendShapePreset.U))) * U_mul;

			float open = useMax ? Mathf.Max(a, e, i, o, u) : Mathf.Clamp01(a + e + i + o + u);

			float angle = restCloseDegrees + (maxOpenDegrees * open);

			var rot = Quaternion.AngleAxis(angle, localAxis.normalized);
			jaw.localRotation = _neutralLocalRot * rot;
		}
	}
}