using System;
using System.Collections.Generic;
using UniGLTF.Utils;
using UniHumanoid;
using UnityEngine;

namespace UniVRM10
{
	/// <summary>
	///     VRM0TPose と異なる初期回転を持ったヒエラルキー
	///     - XR_EXT_hand_tracking
	///     - XR_FB_body_tracking
	///     - vrm-animation
	///     から VRM0TPose 互換の NormalizedLocalRotation(VRM0互換)を取り出す。
	///     BoneInitialRotation が値を計算できる。
	/// </summary>
	public sealed class InitRotationPoseProvider : INormalizedPoseProvider, ITPoseProvider
	{
		private readonly Dictionary<HumanBodyBones, BoneInitialRotation> m_bones = new();
		private readonly Transform m_hips;
		private readonly Transform m_root;
		private readonly Dictionary<HumanBodyBones, EuclideanTransform> m_worldMap = new();

		public InitRotationPoseProvider(Transform root, Humanoid humanoid)
		{
			m_root = root;
			foreach (var (t, bone) in humanoid.BoneMap)
			{
				m_bones.Add(bone, new BoneInitialRotation(t));
				m_worldMap.Add(bone, new EuclideanTransform(root.localToWorldMatrix * t.localToWorldMatrix));
			}

			m_hips = m_bones[HumanBodyBones.Hips].Transform;
		}

		public Vector3 HipTPoseWorldPosition => throw new NotImplementedException();

		Quaternion INormalizedPoseProvider.GetNormalizedLocalRotation(HumanBodyBones bone, HumanBodyBones parentBone)
		{
			if (m_bones.TryGetValue(bone, out var c)) return c.NormalizedLocalRotation;

			return Quaternion.identity;
		}

		Vector3 INormalizedPoseProvider.GetRawHipsPosition()
		{
			if (m_hips.parent == m_root) return m_hips.localPosition;

			return m_root.worldToLocalMatrix.MultiplyPoint(m_hips.position);
		}

		EuclideanTransform? ITPoseProvider.GetWorldTransform(HumanBodyBones bone)
		{
			if (m_worldMap.TryGetValue(bone, out var t)) return t;

			return default;
		}
	}
}
