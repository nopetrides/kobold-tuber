using System;
using UniGLTF;
using UnityEngine;

namespace VRM
{
	[Serializable]
	public class VRMExportSettings : ScriptableObject
	{
		/// <summary>
		///     エクスポート時に強制的にT-Pose化する
		/// </summary>
		[Tooltip("Option")]
		public bool ForceTPose;

		/// <summary>
		///     エクスポート時にヒエラルキーの正規化を実施する
		/// </summary>
		[Tooltip("Require only first time")]
		public bool PoseFreeze = true;

		/// <summary>
		///     FreezeBlendShape
		/// </summary>
		[Tooltip("when freeze mesh, blendShpae base use current weight")]
		public bool FreezeMeshUseCurrentBlendShapeWeight = true;

		/// <summary>
		///     BlendShapeのシリアライズにSparseAccessorを使う
		/// </summary>
		[Tooltip("Use sparse accessor for blendshape. This may reduce vrm size")]
		public bool UseSparseAccessor;

		/// <summary>
		///     BlendShapeのPositionのみをエクスポートする
		/// </summary>
		[Tooltip("UniVRM-0.54 or later can load it. Otherwise fail to load")]
		public bool OnlyBlendshapePosition;

		/// <summary>
		///     エクスポート時にBlendShapeClipから参照されないBlendShapeを削除する
		/// </summary>
		[Tooltip("Remove blendshape that is not used from BlendShapeClip")]
		public bool ReduceBlendshape;

		/// <summary>
		///     skip if BlendShapeClip.Preset == Unknown
		/// </summary>
		[Tooltip("Remove blendShapeClip that preset is Unknown")]
		public bool ReduceBlendshapeClip;

		/// <summary>
		///     Export時に頂点バッファをsubmeshで分割する。GLTF互換性
		/// </summary>
		[Tooltip("Divide vertex buffer. For more gltf compatibility")]
		public bool DivideVertexBuffer;

		/// <summary>
		///     Export時にVertexColorを落とさない。特別な用途で使えるように敢えて残す設定
		/// </summary>
		[Tooltip("Keep vertex color attribute")]
		public bool KeepVertexColor;

		/// <summary>
		///     Export時にAnimationを落とさない。特別な用途で使えるように敢えて残す設定
		/// </summary>
		[Tooltip("Keep animation")]
		public bool KeepAnimation;

		public GltfExportSettings GltfExportSettings =>
			new()
			{
				UseSparseAccessorForMorphTarget = UseSparseAccessor,
				ExportOnlyBlendShapePosition = OnlyBlendshapePosition,
				DivideVertexBuffer = DivideVertexBuffer,
				ExportVertexColor = KeepVertexColor
			};

		public GameObject Root { get; set; }
	}
}
