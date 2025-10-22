using UnityEngine;

namespace UniVRM10
{
	public class ConstraintSource
	{
		public readonly TR LocalInitial;

		public readonly TR ModelInitial;
		public readonly Transform ModelRoot;
		private readonly Transform Source;

		public ConstraintSource(Transform t, Transform modelRoot = null)
		{
			{
				Source = t;
				LocalInitial = TR.FromLocal(t);
			}

			if (modelRoot != null)
			{
				ModelRoot = modelRoot;
				ModelInitial = TR.FromLocal(t);
			}
		}

		public TR Delta(Quaternion sourceRotationOffset)
		{
			return TR.FromLocal(Source) * (LocalInitial * new TR(sourceRotationOffset)).Inverse();
		}
	}
}
