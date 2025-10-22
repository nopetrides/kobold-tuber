using UniVRM10.Migration;

namespace UniVRM10
{
	public class MigrationData
	{
		/// <summary>
		///     マイグレーション失敗など
		/// </summary>
		public readonly string Message;

		/// <summary>
		///     Migration した結果のバイト列(デバッグ用)
		/// </summary>
		public readonly byte[] MigratedBytes;

		/// <summary>
		///     vrm0 からマイグレーションした場合に、vrm0 版の meta 情報
		/// </summary>
		public readonly Vrm0Meta OriginalMetaBeforeMigration;

		public MigrationData(string msg, Vrm0Meta meta = default, byte[] bytes = default)
		{
			Message = msg;
			OriginalMetaBeforeMigration = meta;
			MigratedBytes = bytes;
		}
	}
}
