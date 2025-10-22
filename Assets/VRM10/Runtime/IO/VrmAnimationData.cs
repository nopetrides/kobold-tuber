using UniGLTF;

namespace UniVRM10
{
	public class VrmAnimationData
	{
		public VrmAnimationData(GltfData data)
		{
			Data = data;

			// ヒューマノイド向け
			ForceGltfNodeUniqueName.Process(Data.GLTF.nodes);
		}

		public GltfData Data { get; }
	}
}
