using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UniGLTF;
using UniGLTF.Extensions.VRMC_vrm;
using UniGLTF.MeshUtility;
using UnityEngine;

namespace UniVRM10
{
	[Serializable]
	public class VRM10ObjectFirstPerson
	{
		[SerializeField]
		public List<RendererFirstPersonFlags> Renderers = new();

		private bool m_done;

		public void SetDefault(Transform root)
		{
			Renderers.Clear();

			var renderers = root.GetComponentsInChildren<Renderer>();
			var paths = renderers.Select(x => x.transform.RelativePathFrom(root)).ToArray();
			foreach (var path in paths)
				Renderers.Add(
					new RendererFirstPersonFlags
					{
						FirstPersonFlag = FirstPersonType.auto,
						Renderer = path
					});
		}

		private static int[] GetBonesThatHasAncestor(SkinnedMeshRenderer smr, Transform ancestor)
		{
			var eraseBones = smr.bones
				.Where(x => x.Ancestor().Any(y => y == ancestor))
				.Select(x => Array.IndexOf(smr.bones, x))
				.Distinct()
				.ToArray();
			return eraseBones;
		}

		public static async Task<Mesh> CreateErasedMeshAsync(
			SkinnedMeshRenderer smr,
			Transform firstPersonBone,
			IAwaitCaller awaitCaller)
		{
			var eraseBones = GetBonesThatHasAncestor(smr, firstPersonBone);
			if (eraseBones.Any())
				return await BoneMeshEraser.CreateErasedMeshAsync(smr.sharedMesh, eraseBones, awaitCaller);

			return null;
		}

		// <summary>
		// 頭部を取り除いたモデルを複製する
		// </summary>
		// <parameter>renderer: 元になるSkinnedMeshRenderer</parameter>
		// <parameter>eraseBones: 削除対象になるボーンのindex</parameter>
		public static async Task<SkinnedMeshRenderer> CreateHeadlessMeshAsync(
			SkinnedMeshRenderer renderer,
			Transform firstPersonBone, IAwaitCaller awaitCaller)
		{
			var mesh = await CreateErasedMeshAsync(renderer, firstPersonBone, awaitCaller);
			if (mesh != null)
			{
				var go = new GameObject("_headless_" + renderer.name);
				var erased = go.AddComponent<SkinnedMeshRenderer>();
				erased.enabled = false; // hide
				erased.sharedMesh = mesh;
				erased.sharedMaterials = renderer.sharedMaterials;
				erased.bones = renderer.bones;
				erased.rootBone = renderer.rootBone;
				return erased;
			}

			// 削除対象が含まれないので何もしない
			return null;
		}

		private async Task SetupSelfRendererAsync(
			GameObject go, RuntimeGltfInstance runtime,
			Transform firstPersonBone, RendererFirstPersonFlags x,
			(int FirstPersonOnly, int ThirdPersonOnly) layer, IAwaitCaller awaitCaller = null)
		{
			switch (x.FirstPersonFlag)
			{
				case FirstPersonType.auto:
				{
					if (x.GetRenderer(go.transform) is SkinnedMeshRenderer smr)
					{
						// 頭を取り除いた複製モデルを作成し、１人称用にする
						var headless = await CreateHeadlessMeshAsync(smr, firstPersonBone, awaitCaller);
						if (headless != null)
						{
							// オリジナルのモデルを３人称用にする                                
							smr.gameObject.layer = layer.ThirdPersonOnly;

							headless.gameObject.layer = layer.FirstPersonOnly;
							headless.transform.SetParent(smr.transform, false);
							if (runtime != null)
							{
								runtime.AddResource(headless.sharedMesh);
								runtime.AddRenderer(headless);
							}
						}
						// ヘッドレスを作成しなかった場合は何もしない => both と同じ
					}
					else if (x.GetRenderer(go.transform) is MeshRenderer mr)
					{
						if (mr.transform.Ancestors().Any(y => y == firstPersonBone))
							// 頭の子孫なので１人称では非表示に
							mr.gameObject.layer = layer.ThirdPersonOnly;
						// 特に変更しない => 両方表示
					}
					else
					{
						throw new NotImplementedException();
					}
				}
					break;

				case FirstPersonType.firstPersonOnly:
					// １人称のカメラでだけ描画されるようにする
					x.GetRenderer(go.transform).gameObject.layer = layer.FirstPersonOnly;
					break;

				case FirstPersonType.thirdPersonOnly:
					// ３人称のカメラでだけ描画されるようにする
					x.GetRenderer(go.transform).gameObject.layer = layer.ThirdPersonOnly;
					break;

				case FirstPersonType.both:
					// 特に何もしない。すべてのカメラで描画される
					break;
			}
		}

		/// <summary>
		///     Each renderer is set according to the first person flag.
		///     If the flag is `auto`, headless mesh creation will be performed.
		///     Creating a headless mesh(Renderer) is a heavy process and can be done in threads.
		/// </summary>
		/// <param name="go">The target model root</param>
		/// <param name="isSelf">The target model is the VR user himself</param>
		/// <param name="firstPersonOnlyLayer">layer VRMFirstPersonOnly or 9</param>
		/// <param name="thirdPersonOnlyLayer">layer VRMThirdPersonOnly ir 10</param>
		/// <param name="awaitCaller">Headless mesh creation task scheduler. By default, creation is immediate</param>
		/// <returns></returns>
		public async Task SetupAsync(
			GameObject go, IAwaitCaller awaitCaller, bool isSelf = true, int? firstPersonOnlyLayer = default,
			int? thirdPersonOnlyLayer = default)
		{
			if (awaitCaller == null) throw new ArgumentNullException();

			var layer = (
				Vrm10FirstPersonLayerSettings.GetFirstPersonOnlyLayer(firstPersonOnlyLayer),
				Vrm10FirstPersonLayerSettings.GetThirdPersonOnlyLayer(thirdPersonOnlyLayer));

			if (m_done) return;
			m_done = true;

			var runtime = go.GetComponentOrThrow<RuntimeGltfInstance>();
			var vrmInstance = go.GetComponentOrThrow<Vrm10Instance>();
			// NOTE: This bone must be referenced by renderers instead of the control rig bone.
			var firstPersonBone = vrmInstance.Humanoid.Head;

			var used = new HashSet<string>();
			foreach (var x in Renderers)
			{
				if (!used.Add(x.Renderer))
				{
					// 同じ対象が複数回現れた
					UniGLTFLogger.Warning($"VRM10ObjectFirstPerson.SetupAsync: duplicated {x.Renderer}");
					continue;
				}

				if (isSelf)
					await SetupSelfRendererAsync(go, runtime, firstPersonBone, x, layer, awaitCaller);
				else
					switch (x.FirstPersonFlag)
					{
						case FirstPersonType.firstPersonOnly:
							if (x.GetRenderer(go.transform) is Renderer r)
							{
								// invisible
								r.enabled = false;
								runtime.VisibleRenderers.Remove(r);
							}

							break;

						case FirstPersonType.auto:
						// => Same as Both
						case FirstPersonType.both:
						case FirstPersonType.thirdPersonOnly:
							// do nothing
							break;
					}
			}
		}
	}
}
