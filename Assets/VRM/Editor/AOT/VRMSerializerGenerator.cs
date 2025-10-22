using System.IO;
using System.Reflection;
using System.Text;
using UniGLTF;
using UnityEngine;

namespace VRM
{
	internal static class VRMSerializerGenerator
	{
		private const BindingFlags FIELD_FLAGS = BindingFlags.Instance | BindingFlags.Public;

		private const string Begin = @"
using System;
using System.Collections.Generic;
using UniJSON;
using UnityEngine;
using VRM;

namespace VRM {

    static public class VRMSerializer
    {

";

		private const string End = @"
    } // class
} // namespace
";

		private static string OutPath =>
			Path.Combine(
				Application.dataPath,
				"VRM/Runtime/Format/VRMSerializer.g.cs");

		/// <summary>
		///     AOT向けにシリアライザを生成する
		/// </summary>
		public static void GenerateCode()
		{
			var info = new ObjectSerialization(typeof(glTF_VRM_extensions), "vrm", "Serialize_");
			UniGLTFLogger.Log($"{info}");

			using (var s = File.Open(OutPath, FileMode.Create))
			{
				using (var w = new StreamWriter(s, new UTF8Encoding(false)))
				{
					w.Write(Begin);
					info.GenerateSerializer(w, "Serialize");
					w.Write(End);
				}
			}

			UniGLTFLogger.Log($"write: {OutPath}");
			UnityPath.FromFullpath(OutPath).ImportAsset();
		}
	}
}
