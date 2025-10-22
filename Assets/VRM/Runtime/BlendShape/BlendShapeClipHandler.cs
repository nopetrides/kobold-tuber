using System;
using System.Linq;
using UniGLTF;
using UnityEngine;

namespace VRM
{
	[Obsolete("Use VRMBlendShapeProxy")]
	public class BlendShapeClipHandler
	{
		private readonly SkinnedMeshRenderer[] m_renderers;

		public BlendShapeClipHandler(BlendShapeClip clip, Transform transform)
		{
			Clip = clip;

			if (Clip != null && Clip.Values != null && transform != null)
				m_renderers = Clip.Values.Select(x =>
					{
						var target = transform.GetFromPath(x.RelativePath);
						return target.GetComponentOrNull<SkinnedMeshRenderer>();
					})
					.ToArray();
		}

		[Obsolete("Use Clip")]
		public BlendShapeClip Cilp => Clip;

		public BlendShapeClip Clip { get; }

		public float LastValue { get; private set; }

		public void Apply(float value)
		{
			LastValue = value;

			if (Clip == null) return;
			if (m_renderers == null) return;

			for (var i = 0; i < Clip.Values.Length; ++i)
			{
				var binding = Clip.Values[i];
				var target = m_renderers[i];
				if (binding.Index >= 0 && binding.Index < target.sharedMesh.blendShapeCount)
					target.SetBlendShapeWeight(binding.Index, binding.Weight * value);
			}
		}
	}
}
