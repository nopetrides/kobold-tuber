using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UniVRM10
{
	[Serializable]
	public class VRM10SpringBoneColliderGroup : MonoBehaviour
	{
		[SerializeField]
		public string Name;

		[SerializeField]
		public List<VRM10SpringBoneCollider> Colliders = new();

		public void OnDrawGizmosSelected()
		{
			foreach (var collider in Colliders)
				if (collider != null)
					collider.DrawGizmos();
		}

		public string GUIName(int i)
		{
			return $"{i:00}:{Name}";
		}

		private string GetName()
		{
			if (!string.IsNullOrEmpty(Name)) return Name;
			return Colliders[0].name;
		}

#if UNITY_EDITOR
		[ContextMenu("Create child and move to that")]
		public void Separate()
		{
			var vrm = GetComponentInParent<Vrm10Instance>();
			if (vrm == null) return;
			if (Colliders == null || Colliders.Count == 0) return;

			Undo.IncrementCurrentGroup();
			Undo.SetCurrentGroupName("VRM10SpringBoneColliderGroup.Separate");
			var undo = Undo.GetCurrentGroup();

			var child = new GameObject($"group: {GetName()}");
			Undo.RegisterCreatedObjectUndo(child, "child");
			Undo.SetTransformParent(child.transform, transform, "setParent");

			var group = Undo.AddComponent<VRM10SpringBoneColliderGroup>(child);
			group.Name = Name;
			group.Colliders = Colliders.ToList();
			for (var i = 0; i < vrm.SpringBone.ColliderGroups.Count; ++i)
				if (vrm.SpringBone.ColliderGroups[i] == this)
					vrm.SpringBone.ColliderGroups[i] = group;

			foreach (var spring in vrm.SpringBone.Springs)
				for (var i = 0; i < spring.ColliderGroups.Count; ++i)
					if (spring.ColliderGroups[i] == this)
						spring.ColliderGroups[i] = group;

			if (Application.isPlaying)
				Destroy(this);
			else
				Undo.DestroyObjectImmediate(this);

			Undo.RegisterFullObjectHierarchyUndo(vrm.gameObject, "VRM10SpringBoneColliderGroup.Separate");

			Undo.CollapseUndoOperations(undo);
		}
#endif
	}
}
