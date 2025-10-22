using System;
using System.Collections.Generic;
using UniGLTF;
using UniGLTF.Extensions.VRMC_vrm;
using UnityEngine;

namespace UniVRM10
{
	public static class ExpressionExtensions
	{
		public static MorphTargetBinding? Build10(this MorphTargetBind bind, GameObject root, Vrm10Importer importer)
		{
			if (bind.Node.TryGetValidIndex(importer.Nodes.Count, out var nodeIndex))
			{
				var node = importer.Nodes[nodeIndex];
				var smr = node.GetComponent<SkinnedMeshRenderer>();
				if (smr == null) return default;
				var relativePath = node.RelativePathFrom(root.transform);
				return new MorphTargetBinding(relativePath, bind.Index.Value, bind.Weight.Value);
			}

			return default;
		}

		public static MaterialColorBinding? Build10(
			this MaterialColorBind bind, IReadOnlyList<MaterialFactory.MaterialLoadInfo> materials)
		{
			var value = new Vector4(bind.TargetValue[0], bind.TargetValue[1], bind.TargetValue[2], bind.TargetValue[3]);
			var material = materials[bind.Material.Value].Asset;

			var binding = default(MaterialColorBinding?);
			if (material != null)
				try
				{
					binding = new MaterialColorBinding
					{
						MaterialName = material.name, // 名前で持つべき？
						BindType = bind.Type,
						TargetValue = value
						// BaseValue = material.GetColor(kv.Key),
					};
				}
				catch (Exception)
				{
					// do nothing
				}

			return binding;
		}

		public static MaterialUVBinding? Build10(
			this TextureTransformBind bind, IReadOnlyList<MaterialFactory.MaterialLoadInfo> materials)
		{
			var material = materials[bind.Material.Value].Asset;

			var binding = default(MaterialUVBinding?);
			if (material != null)
			{
				var (scale, offset) = TextureTransform.VerticalFlipScaleOffset(
					new Vector2(bind.Scale[0], bind.Scale[1]), new Vector2(bind.Offset[0], bind.Offset[1]));

				try
				{
					binding = new MaterialUVBinding
					{
						MaterialName = material.name, // 名前で持つべき
						Scaling = scale,
						Offset = offset
					};
				}
				catch (Exception)
				{
					// do nothing
				}
			}

			return binding;
		}
	}
}
