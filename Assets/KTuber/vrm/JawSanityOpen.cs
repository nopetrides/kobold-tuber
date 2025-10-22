using UnityEngine;

namespace VRM.Kobolds
{
	public class JawSanityOpen : MonoBehaviour
	{
		public Transform jaw;
		[Range(0, 1)] public float open01;
		public float maxOpenDegrees = 25f;
		public Vector3 localAxis = new Vector3(1, 0, 0);
		Quaternion _base;

		void Start()
		{
			if (jaw) _base = jaw.localRotation;
		}

		void LateUpdate()
		{
			if (!jaw) return;
			jaw.localRotation = _base * Quaternion.AngleAxis(open01 * maxOpenDegrees, localAxis.normalized);
		}
	}
}