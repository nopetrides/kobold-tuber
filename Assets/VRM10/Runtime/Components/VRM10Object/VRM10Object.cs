using UniGLTF;
using UnityEngine;

namespace UniVRM10
{
	/// <summary>
	///     VRM関連の情報を保持するオブジェクト
	///     ScriptedImporter から Extract して
	///     Editor経由で Edit可能にするのが目的。
	///     ヒエラルキーに対する参照を保持できないので Humanoid, Spring, Constraint は含まず
	///     下記の項目を保持することとした。
	///     シーンに出さずにアセットとして編集できる。
	///     * Meta
	///     * Expressions(enum + custom list)
	///     * LookAt
	///     * FirstPerson
	/// </summary>
	public class VRM10Object : PrefabRelatedScriptableObject
	{
		[SerializeField]
		public VRM10ObjectMeta Meta = new();

		[SerializeField]
		public VRM10ObjectExpression Expression = new();

		[SerializeField]
		public VRM10ObjectLookAt LookAt = new();

		[SerializeField]
		public VRM10ObjectFirstPerson FirstPerson = new();

		public static SubAssetKey SubAssetKey => new(typeof(VRM10Object), "_vrm1_");

		private void OnValidate()
		{
			if (LookAt != null)
			{
				LookAt.HorizontalInner.OnValidate();
				LookAt.HorizontalOuter.OnValidate();
				LookAt.VerticalUp.OnValidate();
				LookAt.VerticalDown.OnValidate();
			}
		}
	}
}
