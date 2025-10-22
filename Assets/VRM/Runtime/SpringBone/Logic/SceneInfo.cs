using System.Collections.Generic;
using UnityEngine;

namespace VRM.SpringBone
{
	internal readonly struct SceneInfo
	{
		public readonly IReadOnlyList<Transform> RootBones;
		public readonly Transform Center;
		public readonly VRMSpringBoneColliderGroup[] ColliderGroups;
		public readonly Vector3 ExternalForce;
		public readonly IReadOnlyList<Transform> IgnoreTransforms;

		public SceneInfo(
			IReadOnlyList<Transform> rootBones,
			Transform center,
			VRMSpringBoneColliderGroup[] colliderGroups,
			Vector3 externalForce,
			IReadOnlyList<Transform> ignore)
		{
			(RootBones, Center, ColliderGroups, ExternalForce, IgnoreTransforms)
				= (rootBones, center, colliderGroups, externalForce, ignore);
		}
	}
}
