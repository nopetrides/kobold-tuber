using UniGLTF;
using UnityEngine;

namespace VRM
{
	public class LookTarget : MonoBehaviour
	{
		[SerializeField]
		public Transform Target;

		[SerializeField] private Vector3 m_offset = new(0, 0.05f, 0);

		[SerializeField] [Range(0, 3.0f)] private float m_distance = 0.7f;

		public OffsetOnTransform m_offsetTransform;

		private void Update()
		{
			if (Target != m_offsetTransform.Transform) m_offsetTransform = OffsetOnTransform.Create(Target);

			var target = m_offsetTransform.Transform;
			if (target != null)
			{
				var targetPosition = target.position + m_offset;
				transform.position = targetPosition +
									m_offsetTransform.WorldMatrix.ExtractRotation() * Vector3.forward * m_distance;
				transform.LookAt(targetPosition);
			}
		}
	}
}
