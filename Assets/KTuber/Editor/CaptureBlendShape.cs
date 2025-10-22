// File: Assets/Editor/CaptureBlendShape.cs

using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kobolds.Editor
{
	public static class CaptureBlendShape
	{
		[MenuItem("Tools/BlendShapes/Capture Current Pose → New BlendShape", true)]
		private static bool ValidateCapture()
		{
			return Selection.activeGameObject &&
					Selection.activeGameObject.GetComponentInChildren<SkinnedMeshRenderer>();
		}

		[MenuItem("Tools/BlendShapes/Capture Current Pose → New BlendShape")]
		private static void Capture()
		{
			var smr = Selection.activeGameObject.GetComponentInChildren<SkinnedMeshRenderer>();
			if (!smr)
			{
				Debug.LogError("Select an object with a SkinnedMeshRenderer.");
				return;
			}

			var baseMesh = smr.sharedMesh;
			if (!baseMesh)
			{
				Debug.LogError("SkinnedMeshRenderer has no sharedMesh.");
				return;
			}

			// Bake current deformed pose
			var baked = new Mesh();
			smr.BakeMesh(baked, true); // true = useScale

			// Ensure we write to a DUPLICATE mesh asset (never mutate originals)
			var newMesh = Object.Instantiate(baseMesh);
			newMesh.name = baseMesh.name + "_WithBlend";

			// Convert baked verts/normals/tangents to the SMR local space if needed
			// (BakeMesh returns in renderer local space in modern Unity; defensive fallback below)
			var toLocal = smr.transform.worldToLocalMatrix;

			var vBase = baseMesh.vertices;
			var nBase = baseMesh.normals.Length == vBase.Length ? baseMesh.normals : new Vector3[vBase.Length];
			var tBase = baseMesh.tangents.Length == vBase.Length ? baseMesh.tangents : new Vector4[vBase.Length];

			var vBaked = baked.vertices;
			var nBaked = baked.normals.Length == vBase.Length ? baked.normals : new Vector3[vBase.Length];
			var tBaked = baked.tangents.Length == vBase.Length ? baked.tangents : new Vector4[vBase.Length];

			// If it looks like baked verts are in world space (rare), transform to local
			if ((smr.transform.lossyScale - Vector3.one).sqrMagnitude > 1e-6f)
				for (var i = 0; i < vBaked.Length; i++)
					vBaked[i] = toLocal.MultiplyPoint3x4(smr.transform.TransformPoint(vBaked[i]));

			// Build deltas
			var dv = new Vector3[vBase.Length];
			var dn = new Vector3[vBase.Length];
			var dt = new Vector3[vBase.Length];

			for (var i = 0; i < vBase.Length; i++)
			{
				dv[i] = vBaked[i] - vBase[i];

				if (i < nBaked.Length && i < nBase.Length)
					dn[i] = nBaked[i] - nBase[i];

				if (i < tBaked.Length && i < tBase.Length)
					dt[i] = new Vector3(
						tBaked[i].x - tBase[i].x,
						tBaked[i].y - tBase[i].y,
						tBaked[i].z - tBase[i].z);
			}

			// Ask for a name
			var shapeName = EditorUtility.SaveFilePanel(
				"Name the new blend shape (file name is ignored)",
				"Assets", "JawOpen", "ignore");
			if (string.IsNullOrEmpty(shapeName))
			{
				Object.DestroyImmediate(baked);
				return;
			}

			shapeName = Path.GetFileNameWithoutExtension(shapeName);

			// Add the blend shape at 100% frame
			newMesh.AddBlendShapeFrame(shapeName, 100f, dv, dn, dt);

			// Save as asset and assign back to the SMR
			var dir = "Assets/GeneratedMeshes";
			if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "GeneratedMeshes");
			var assetPath = AssetDatabase.GenerateUniqueAssetPath($"{dir}/{newMesh.name}.asset");
			AssetDatabase.CreateAsset(newMesh, assetPath);
			AssetDatabase.SaveAssets();

			smr.sharedMesh = newMesh; // swap to the new mesh with the blend

			Debug.Log($"✅ Added blend shape '{shapeName}' to mesh: {assetPath}");
		}
	}
}
