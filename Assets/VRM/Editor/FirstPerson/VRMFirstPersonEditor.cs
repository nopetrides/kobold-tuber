using UniGLTF;
using UnityEditor;
using UnityEngine;

namespace VRM
{
	[CustomEditor(typeof(VRMFirstPerson))]
	internal class VRMFirstPersonEditor : Editor
	{
		private VRMFirstPerson m_target;

		private void OnEnable()
		{
			m_target = target as VRMFirstPerson;
		}

		private void OnDisable()
		{
		}

		/// <summary>
		///     SceneView gizmo
		/// </summary>
		private void OnSceneGUI()
		{
			var head = m_target.FirstPersonBone;
			if (head == null) return;

			EditorGUI.BeginChangeCheck();

			var worldOffset = head.localToWorldMatrix.MultiplyPoint(m_target.FirstPersonOffset);
			worldOffset = Handles.PositionHandle(worldOffset, head.rotation);

			Handles.Label(worldOffset, "FirstPersonOffset");

			if (EditorGUI.EndChangeCheck())
			{
				Undo.RecordObject(m_target, "Changed FirstPerson");

				m_target.FirstPersonOffset = head.worldToLocalMatrix.MultiplyPoint(worldOffset);
			}
		}

		public static void Separator(int indentLevel = 0)
		{
			EditorGUILayout.BeginHorizontal();
			GUILayout.Space(indentLevel * 15);
			GUILayout.Box("", GUILayout.ExpandWidth(true), GUILayout.Height(1));
			EditorGUILayout.EndHorizontal();
		}

		public override void OnInspectorGUI()
		{
			VRMFirstPersonValidator.Hierarchy = m_target.transform.GetComponentsInChildren<Transform>(true);

			// show vaildation
			var isValid = true;
			for (var i = 0; i < m_target.Renderers.Count; ++i)
			{
				if (m_target.Renderers[i].IsValid($"Renderers[{i}]", out var v)) continue;
				if (isValid) EditorGUILayout.LabelField("Validation Errors");
				v.DrawGUI();
				isValid = false;
			}

			base.OnInspectorGUI();
		}
	}
}
