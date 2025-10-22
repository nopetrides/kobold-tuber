using System.Collections.Generic;
using UniGLTF.Extensions.VRMC_vrm_animation;
using UnityEngine;
using HumanBone = UniGLTF.Extensions.VRMC_vrm_animation.HumanBone;

namespace UniVRM10
{
	public static class VrmAnimationUtil
	{
		public static VRMC_vrm_animation Create(
			Dictionary<HumanBodyBones, Transform> map,
			List<string> names)
		{
			var vrmAnimation = new VRMC_vrm_animation
			{
				SpecVersion = "1.0",
				Humanoid = new Humanoid
				{
					HumanBones = new HumanBones()
				}
			};
			foreach (var kv in map)
				switch (kv.Key)
				{
					case HumanBodyBones.Hips:
						vrmAnimation.Humanoid.HumanBones.Hips =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftUpperLeg:
						vrmAnimation.Humanoid.HumanBones.LeftUpperLeg =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightUpperLeg:
						vrmAnimation.Humanoid.HumanBones.RightUpperLeg =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftLowerLeg:
						vrmAnimation.Humanoid.HumanBones.LeftLowerLeg =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightLowerLeg:
						vrmAnimation.Humanoid.HumanBones.RightLowerLeg =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftFoot:
						vrmAnimation.Humanoid.HumanBones.LeftFoot =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightFoot:
						vrmAnimation.Humanoid.HumanBones.RightFoot =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.Spine:
						vrmAnimation.Humanoid.HumanBones.Spine =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.Chest:
						vrmAnimation.Humanoid.HumanBones.Chest =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.UpperChest:
						vrmAnimation.Humanoid.HumanBones.UpperChest =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.Neck:
						vrmAnimation.Humanoid.HumanBones.Neck =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.Head:
						vrmAnimation.Humanoid.HumanBones.Head =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftShoulder:
						vrmAnimation.Humanoid.HumanBones.LeftShoulder =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightShoulder:
						vrmAnimation.Humanoid.HumanBones.RightShoulder =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftUpperArm:
						vrmAnimation.Humanoid.HumanBones.LeftUpperArm =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightUpperArm:
						vrmAnimation.Humanoid.HumanBones.RightUpperArm =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftLowerArm:
						vrmAnimation.Humanoid.HumanBones.LeftLowerArm =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightLowerArm:
						vrmAnimation.Humanoid.HumanBones.RightLowerArm =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftHand:
						vrmAnimation.Humanoid.HumanBones.LeftHand =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightHand:
						vrmAnimation.Humanoid.HumanBones.RightHand =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftToes:
						vrmAnimation.Humanoid.HumanBones.LeftToes =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightToes:
						vrmAnimation.Humanoid.HumanBones.RightToes =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.Jaw:
						vrmAnimation.Humanoid.HumanBones.Jaw =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftThumbProximal:
						vrmAnimation.Humanoid.HumanBones.LeftThumbMetacarpal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftThumbIntermediate:
						vrmAnimation.Humanoid.HumanBones.LeftThumbProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftThumbDistal:
						vrmAnimation.Humanoid.HumanBones.LeftThumbDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftIndexProximal:
						vrmAnimation.Humanoid.HumanBones.LeftIndexProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftIndexIntermediate:
						vrmAnimation.Humanoid.HumanBones.LeftIndexIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftIndexDistal:
						vrmAnimation.Humanoid.HumanBones.LeftIndexDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftMiddleProximal:
						vrmAnimation.Humanoid.HumanBones.LeftMiddleProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftMiddleIntermediate:
						vrmAnimation.Humanoid.HumanBones.LeftMiddleIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftMiddleDistal:
						vrmAnimation.Humanoid.HumanBones.LeftMiddleDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftRingProximal:
						vrmAnimation.Humanoid.HumanBones.LeftRingProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftRingIntermediate:
						vrmAnimation.Humanoid.HumanBones.LeftRingIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftRingDistal:
						vrmAnimation.Humanoid.HumanBones.LeftRingDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftLittleProximal:
						vrmAnimation.Humanoid.HumanBones.LeftLittleProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftLittleIntermediate:
						vrmAnimation.Humanoid.HumanBones.LeftLittleIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.LeftLittleDistal:
						vrmAnimation.Humanoid.HumanBones.LeftLittleDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightThumbProximal:
						vrmAnimation.Humanoid.HumanBones.RightThumbMetacarpal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightThumbIntermediate:
						vrmAnimation.Humanoid.HumanBones.RightThumbProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightThumbDistal:
						vrmAnimation.Humanoid.HumanBones.RightThumbDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightIndexProximal:
						vrmAnimation.Humanoid.HumanBones.RightIndexProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightIndexIntermediate:
						vrmAnimation.Humanoid.HumanBones.RightIndexIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightIndexDistal:
						vrmAnimation.Humanoid.HumanBones.RightIndexDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightMiddleProximal:
						vrmAnimation.Humanoid.HumanBones.RightMiddleProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightMiddleIntermediate:
						vrmAnimation.Humanoid.HumanBones.RightMiddleIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightMiddleDistal:
						vrmAnimation.Humanoid.HumanBones.RightMiddleDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightRingProximal:
						vrmAnimation.Humanoid.HumanBones.RightRingProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightRingIntermediate:
						vrmAnimation.Humanoid.HumanBones.RightRingIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightRingDistal:
						vrmAnimation.Humanoid.HumanBones.RightRingDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightLittleProximal:
						vrmAnimation.Humanoid.HumanBones.RightLittleProximal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightLittleIntermediate:
						vrmAnimation.Humanoid.HumanBones.RightLittleIntermediate =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
					case HumanBodyBones.RightLittleDistal:
						vrmAnimation.Humanoid.HumanBones.RightLittleDistal =
							new HumanBone {Node = names.IndexOf(kv.Value.name)}; break;
				}

			return vrmAnimation;
		}
	}
}
