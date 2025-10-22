using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UniVRM10
{
	/// <summary>
	///     SpringBone の情報をすべて保持する
	///     * SpringBoneCollider
	///     * SpringBoneJoint
	///     は、個別の MonoBehaviour として設定する
	/// </summary>
	[Serializable]
	public sealed class Vrm10InstanceSpringBone
	{
		[SerializeField]
		public List<VRM10SpringBoneColliderGroup> ColliderGroups = new();

		[SerializeField]
		public List<Spring> Springs = new();

		public (Spring spring, int springIndex, int jointIndex)? FindJoint(VRM10SpringBoneJoint joint)
		{
			for (var i = 0; i < Springs.Count; ++i)
			{
				var j = Springs[i].Joints.IndexOf(joint);
				if (j >= 0) return new ValueTuple<Spring, int, int>(Springs[i], i, j);
			}

			return default;
		}

		[Serializable]
		public class Spring
		{
			[SerializeField]
			public string Name;

			[SerializeField]
			public List<VRM10SpringBoneColliderGroup> ColliderGroups = new();

			[SerializeField]
			public List<VRM10SpringBoneJoint> Joints = new();

			[SerializeField]
			public Transform Center;

			public Spring(string name)
			{
				Name = name;
			}

			public string GUIName(int i)
			{
				return $"{i:00}:{Name}";
			}

			private static Color JointColor(VRM10SpringBoneJoint joint)
			{
#if UNITY_EDITOR
				if (joint != null && Selection.activeGameObject == joint.gameObject) return Color.green;
#endif
				return Color.yellow;
			}

			public void DrawGizmos()
			{
				if (Joints.Count > 0)
				{
					var backup = Gizmos.matrix;
					Gizmos.matrix = Matrix4x4.identity;
					var lastJoint = Joints[0];
					for (var i = 1; i < Joints.Count; ++i)
					{
						var joint = Joints[i];
						Gizmos.color = JointColor(lastJoint);
						if (joint != null && lastJoint != null)
							Gizmos.DrawLine(lastJoint.transform.position, joint.transform.position);
						lastJoint = joint;
					}

					Gizmos.matrix = backup;
				}
			}
		}
	}
}
