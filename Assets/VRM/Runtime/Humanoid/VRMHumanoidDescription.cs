using UniHumanoid;
using UnityEngine;

namespace VRM
{
	public class VRMHumanoidDescription : MonoBehaviour
	{
		[SerializeField]
		public Avatar Avatar;

		[SerializeField]
		public AvatarDescription Description;

		private void Reset()
		{
			if (TryGetComponent<Animator>(out var animator))
			{
				Avatar = animator.avatar;
				if (Avatar == null)
				{
				}
			}
		}

		private void OnValidate()
		{
			if (Avatar != null && (!Avatar.isValid || !Avatar.isHuman)) Avatar = null;
		}

		public AvatarDescription GetDescription(out bool isCreated)
		{
			isCreated = false;
			if (Description != null) return Description;

#if UNITY_EDITOR
			if (Avatar != null)
			{
				isCreated = true;
				return AvatarDescription.CreateFrom(Avatar);
			}
#endif

			return null;
		}
	}
}
