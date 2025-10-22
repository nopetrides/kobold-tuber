using UniGLTF.Extensions.VRMC_node_constraint;

namespace UniVRM10
{
	public static class Vrm10ConstraintUtil
	{
		/// <summary>
		///     右手系と左手系を相互に変換する
		/// </summary>
		public static AimAxis ReverseX(AimAxis src)
		{
			switch (src)
			{
				case AimAxis.PositiveX: return AimAxis.NegativeX;
				case AimAxis.NegativeX: return AimAxis.PositiveX;
				default: return src;
			}
		}
	}
}
