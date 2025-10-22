using System;
using UniGLTF;
using UniGLTF.Extensions.VRMC_vrm;
using UnityEngine;

namespace UniVRM10
{
	[Serializable]
	public struct RendererFirstPersonFlags
	{
		/// <summary>
		///     RendererへのModelRootからの相対パス
		/// </summary>
		[SerializeField]
		public string Renderer;

		[SerializeField]
		public FirstPersonType FirstPersonFlag;

		public static RendererFirstPersonFlags Create(Transform root, Renderer r, FirstPersonType flag)
		{
			return new RendererFirstPersonFlags
			{
				Renderer = r.transform.RelativePathFrom(root),
				FirstPersonFlag = flag
			};
		}

		public Renderer GetRenderer(Transform root)
		{
			var node = root.Find(Renderer);
			return node?.GetComponentOrNull<Renderer>();
		}

		public Mesh GetSharedMesh(Transform root)
		{
			var renderer = GetRenderer(root);
			switch (renderer)
			{
				case SkinnedMeshRenderer smr:
					return smr.sharedMesh;

				case MeshRenderer meshRenderer:
					if (renderer.TryGetComponent<MeshFilter>(out var filter)) return filter.sharedMesh;
					return null;

				default:
					throw new NotImplementedException();
			}
		}
	}
}
