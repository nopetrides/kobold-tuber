namespace VRM
{
	/// <summary>
	///     0系では運用されなかった。基本的に凍結。今後も変更しない
	/// </summary>
	public class VRMSpecVersion
	{
		public const int Major = 0;
		public const int Minor = 0;

		public const string VERSION = "0.0";

		public static string Version => string.Format("{0}.{1}", Major, Minor);
	}
}
