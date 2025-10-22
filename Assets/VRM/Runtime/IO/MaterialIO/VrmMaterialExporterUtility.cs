using System;
using UniGLTF;

namespace VRM
{
	public static class VrmMaterialExporterUtility
	{
		public static IMaterialExporter GetValidVrmMaterialExporter()
		{
			return RenderPipelineUtility.GetRenderPipelineType() switch
			{
				RenderPipelineTypes.UniversalRenderPipeline => throw new NotImplementedException(
					"URP exporter not implemented"),
				RenderPipelineTypes.BuiltinRenderPipeline => new BuiltInVrmMaterialExporter(),
				_ => new BuiltInVrmMaterialExporter()
			};
		}
	}
}
