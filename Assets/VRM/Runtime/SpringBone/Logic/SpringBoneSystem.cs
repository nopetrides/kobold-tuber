using System.Collections.Generic;
using System.Linq;
using UniGLTF;
using UnityEngine;

namespace VRM.SpringBone
{
	/// <summary>
	///     Updated Oct 22, 2025 P3TGames, added ignore transforms
	/// </summary>
	internal class SpringBoneSystem
	{
		private readonly List<SphereCollider> m_colliders = new();
		private readonly Dictionary<Transform, int> m_jointIndexMap = new();
		private readonly List<(Transform, SpringBoneJointInit, SpringBoneJointState)> m_joints = new();
		private Dictionary<Transform, Quaternion> m_initialLocalRotationMap;

		public void Setup(SceneInfo scene, bool force)
		{
			if (force || m_initialLocalRotationMap == null)
			{
				m_initialLocalRotationMap = new Dictionary<Transform, Quaternion>();
			}
			else
			{
				foreach (var kv in m_initialLocalRotationMap) kv.Key.localRotation = kv.Value;
				m_initialLocalRotationMap.Clear();
			}

			m_joints.Clear();
			m_jointIndexMap.Clear();

			// Build a set of all ignored transforms (including their descendants)
			var ignoreSet = new HashSet<Transform>();
			if (scene.IgnoreTransforms != null)
				foreach (var t in scene.IgnoreTransforms)
				{
					if (!t) continue;
					foreach (var d in t.GetComponentsInChildren<Transform>(true))
						ignoreSet.Add(d);
				}

			foreach (var go in scene.RootBones)
			{
				if (go == null) continue;
				if (ignoreSet.Contains(go)) continue;

				foreach (var x in go.GetComponentsInChildren<Transform>(true))
				{
					if (ignoreSet.Contains(x)) continue;
					m_initialLocalRotationMap[x] = x.localRotation;
				}

				SetupRecursive(scene.Center, go, ignoreSet); // ← new signature
			}

			for (var i = 0; i < m_joints.Count; ++i) m_jointIndexMap[m_joints[i].Item1] = i;
		}

		public void ReinitializeRotation(SceneInfo scene)
		{
			// build ignoreSet (descendants included), same as in Setup(...)
			var ignoreSet = new HashSet<Transform>();
			if (scene.IgnoreTransforms != null)
				foreach (var t in scene.IgnoreTransforms)
				{
					if (!t) continue;
					foreach (var d in t.GetComponentsInChildren<Transform>(true))
						ignoreSet.Add(d);
				}

			foreach (var go in scene.RootBones)
			{
				if (go == null) continue;
				if (ignoreSet.Contains(go)) continue;
				ReinitializeRotationRecursive(scene.Center, go, ignoreSet); // ← pass it
			}
		}


		public void ReinitializeRotationRecursive(Transform center, Transform parent, HashSet<Transform> ignoreSet)
		{
			if (ignoreSet != null && ignoreSet.Contains(parent)) return;

			var index = m_jointIndexMap[parent];
			var (t, init, state) = m_joints[index];
			t.localRotation = m_initialLocalRotationMap[t];

			Vector3 localPosition;
			Vector3 scale;
			if (parent.childCount == 0)
			{
				var delta = parent.position - parent.parent.position;
				var childPosition = parent.position + delta.normalized * 0.07f * parent.UniformedLossyScale();
				localPosition = parent.worldToLocalMatrix.MultiplyPoint(childPosition);
				scale = parent.lossyScale;
			}
			else
			{
				var firstChild = GetChildren(parent).First();
				localPosition = firstChild.localPosition;
				scale = firstChild.lossyScale;
			}

			var localChildPosition = new Vector3(
				localPosition.x * scale.x,
				localPosition.y * scale.y,
				localPosition.z * scale.z
			);

			m_joints[index] = (t, init, new SpringBoneJointState(localChildPosition, localChildPosition));

			foreach (Transform child in parent)
			{
				if (ignoreSet != null && ignoreSet.Contains(child)) continue;
				SetupRecursive(center, child, ignoreSet); // ← pass it
			}
		}


		private static IEnumerable<Transform> GetChildren(Transform parent)
		{
			for (var i = 0; i < parent.childCount; ++i) yield return parent.GetChild(i);
		}

		private void SetupRecursive(Transform center, Transform parent, HashSet<Transform> ignoreSet)
		{
			if (ignoreSet != null && ignoreSet.Contains(parent)) return;

			Vector3 localPosition;
			Vector3 scale;
			if (parent.childCount == 0)
			{
				var delta = parent.position - parent.parent.position;
				var childPosition = parent.position + delta.normalized * 0.07f * parent.UniformedLossyScale();
				localPosition = parent.worldToLocalMatrix.MultiplyPoint(childPosition); // cancel scale
				scale = parent.lossyScale;
			}
			else
			{
				var firstChild = parent.GetChild(0);
				localPosition = firstChild.localPosition;
				scale = firstChild.lossyScale;
			}

			var localChildPosition = new Vector3(
				localPosition.x * scale.x,
				localPosition.y * scale.y,
				localPosition.z * scale.z
			);

			m_joints.Add(
				(
					parent,
					new SpringBoneJointInit(
						localRotation: parent.localRotation,
						boneAxis: localChildPosition.normalized,
						length: localChildPosition.magnitude
					),
					SpringBoneJointState.Init(center, parent, localChildPosition)));

			for (var i = 0; i < parent.childCount; i++)
			{
				var child = parent.GetChild(i);
				if (ignoreSet != null && ignoreSet.Contains(child)) continue;
				SetupRecursive(center, child, ignoreSet);
			}
		}

		public void UpdateProcess(
			float deltaTime,
			SceneInfo scene,
			SpringBoneSettings settings
		)
		{
			if (m_joints == null || m_joints.Count == 0)
			{
				if (scene.RootBones == null) return;
				Setup(scene, false);
			}

			// collider の収集
			m_colliders.Clear();
			if (scene.ColliderGroups != null)
				foreach (var group in scene.ColliderGroups)
					if (group != null)
						foreach (var collider in group.Colliders)
							m_colliders.Add(new SphereCollider(group.transform, collider));

			for (var i = 0; i < m_joints.Count; ++i)
			{
				var (transform, init, _state) = m_joints[i];
				var state = _state.ToWorld(scene.Center);

				// Spring処理
				var parentRotation = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
				// true の場合(v0.126)
				//   スケーリングされた SpringBone の角速度が同じくらいなることを念頭に実装した
				// false の場合
				//   拡大すると移動速度はだいたい同じ => SpringBone の角速度が遅くなる
				var scalingFactor = settings.UseRuntimeScalingSupport ? transform.UniformedLossyScale() : 1.0f;
				var nextTail = init.VerletIntegration(
					deltaTime, parentRotation, settings, state,
					scalingFactor, scene.ExternalForce);

				// 長さをboneLengthに強制
				nextTail = transform.position + (nextTail - transform.position).normalized * init.Length;

				// Collision
				foreach (var collider in m_colliders)
					if (collider.TryCollide(settings, transform, nextTail, out var posFromCollider))
						// 長さをboneLengthに強制
						nextTail = transform.position + (posFromCollider - transform.position).normalized * init.Length;

				// 状態更新
				m_joints[i] = (transform, init, SpringBoneJointState.Make(scene.Center, state.CurrentTail, nextTail));
				//回転を適用
				transform.rotation = init.WorldRotationFromTailPosition(transform, nextTail);
			}
		}

		public void PlayingGizmo(Transform m_center, SpringBoneSettings settings, Color m_gizmoColor)
		{
			foreach (var (transform, init, state) in m_joints)
				init.DrawGizmo(m_center, transform, settings, m_gizmoColor, state);
		}

		public void EditorGizmo(Transform head, float m_hitRadius)
		{
			Vector3 childPosition;
			Vector3 scale;
			if (head.childCount == 0)
			{
				// 子ノードが無い。7cm 固定
				var delta = head.position - head.parent.position;
				childPosition = head.position + delta.normalized * 0.07f * head.UniformedLossyScale();
				scale = head.lossyScale;
			}
			else
			{
				var firstChild = GetChildren(head).First();
				childPosition = firstChild.position;
				scale = firstChild.lossyScale;
			}

			Gizmos.DrawLine(head.position, childPosition);
			Gizmos.DrawWireSphere(childPosition, m_hitRadius * scale.x);

			foreach (Transform child in head) EditorGizmo(child, m_hitRadius);
		}
	}
}
