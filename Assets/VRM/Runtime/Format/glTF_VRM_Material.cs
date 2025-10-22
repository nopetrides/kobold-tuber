using System;
using System.Collections.Generic;
using UniGLTF;
using UniJSON;

namespace VRM
{
	[Serializable]
	[JsonSchema(Title = "vrm.material")]
	public class glTF_VRM_Material
	{
		public static readonly string VRM_USE_GLTFSHADER = "VRM_USE_GLTFSHADER";

		private static Utf8String s_floatProperties = Utf8String.From("floatProperties");
		private static Utf8String s_vectorProperties = Utf8String.From("vectorProperties");
		private static Utf8String s_keywordMap = Utf8String.From("keywordMap");
		private static Utf8String s_tagMap = Utf8String.From("tagMap");
		private static Utf8String s_textureProperties = Utf8String.From("textureProperties");
		public string name;
		public string shader;
		public int renderQueue = -1;

		public Dictionary<string, float> floatProperties = new();
		public Dictionary<string, bool> keywordMap = new();
		public Dictionary<string, string> tagMap = new();
		public Dictionary<string, int> textureProperties = new();
		public Dictionary<string, float[]> vectorProperties = new();
	}
}
