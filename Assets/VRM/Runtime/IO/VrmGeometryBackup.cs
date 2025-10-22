using System;
using System.Collections.Generic;
using System.Linq;
using UniGLTF;
using UnityEngine;

namespace VRM
{
	/// <summary>
	///     SpringBone, LookAt の座標を記録しておき、Dispose で復帰する。
	/// </summary>
	public class VrmGeometryBackup : IDisposable
	{
		private readonly VRMFirstPerson _firstPerson;
		private readonly Vector3 _firstPersonOffsetInWorld;

		private readonly Dictionary<VRMSpringBoneColliderGroup, VrmSpringBoneColliderBackup> _springBoneColliders;
		private readonly Dictionary<VRMSpringBone, VrmSpringBoneBackup> _springBones;

		public VrmGeometryBackup(GameObject root)
		{
			_springBoneColliders = root.GetComponentsInChildren<VRMSpringBoneColliderGroup>()
				.ToDictionary(x => x, x => new VrmSpringBoneColliderBackup(x));
			_springBones = root.GetComponentsInChildren<VRMSpringBone>()
				.ToDictionary(x => x, x => new VrmSpringBoneBackup(x));

			_firstPerson = root.GetComponent<VRMFirstPerson>();
			if (_firstPerson != null)
				_firstPersonOffsetInWorld = _firstPerson.transform.TransformPoint(_firstPerson.FirstPersonOffset);
		}

		public void Dispose()
		{
			foreach (var (k, v) in _springBoneColliders) v.Restore(k);
			foreach (var (k, v) in _springBones) v.Restore(k);

			if (_firstPerson != null)
				_firstPerson.FirstPersonOffset =
					_firstPerson.transform.worldToLocalMatrix.MultiplyPoint(_firstPersonOffsetInWorld);
		}

		private struct VrmSpringBoneColliderBackup
		{
			private struct Collider
			{
				private readonly Vector3 _offsetInWorld;
				private readonly float _radiusMultLossyScale;

				public Collider(Transform transform, VRMSpringBoneColliderGroup.SphereCollider collider)
				{
					_offsetInWorld = transform.TransformPoint(collider.Offset);
					_radiusMultLossyScale = transform.UniformedLossyScale() * collider.Radius;
				}

				public void Restore(Transform transform, VRMSpringBoneColliderGroup.SphereCollider collider)
				{
					collider.Offset = transform.worldToLocalMatrix.MultiplyPoint(_offsetInWorld);
					collider.Radius = _radiusMultLossyScale / transform.UniformedLossyScale();
				}
			}

			private readonly Collider[] _colliers;

			public VrmSpringBoneColliderBackup(VRMSpringBoneColliderGroup colliderGroup)
			{
				_colliers = colliderGroup.Colliders.Select(x => new Collider(colliderGroup.transform, x)).ToArray();
			}

			public void Restore(VRMSpringBoneColliderGroup colliderGroup)
			{
				for (var i = 0; i < colliderGroup.Colliders.Length; ++i)
					_colliers[i].Restore(colliderGroup.transform, colliderGroup.Colliders[i]);
			}
		}

		private struct VrmSpringBoneBackup
		{
			private readonly Vector3 _gravityDirInWorld;
			private readonly float _radiusMultLossyScale;

			public VrmSpringBoneBackup(VRMSpringBone springBone)
			{
				_gravityDirInWorld = springBone.transform.TransformDirection(springBone.m_gravityDir);
				_radiusMultLossyScale = springBone.transform.UniformedLossyScale() * springBone.m_hitRadius;
			}

			public void Restore(VRMSpringBone springBone)
			{
				springBone.m_gravityDir = springBone.transform.worldToLocalMatrix.MultiplyVector(_gravityDirInWorld);
				springBone.m_hitRadius = _radiusMultLossyScale / springBone.transform.UniformedLossyScale();
			}
		}
	}
}
