using System.Threading.Tasks;
using UniGLTF;
using UniGLTF.SpringBoneJobs;
using UniGLTF.SpringBoneJobs.Blittables;
using UniGLTF.SpringBoneJobs.InputPorts;
using UnityEngine;
using VRM.SpringBoneJobs;

namespace VRM
{
	/// <summary>
	///     FastSpringbone(job + singleton) で動作します。
	///     VRMSpringBone.m_updateType = Manual
	///     により、各VRMSpringBoneの自力Updateは停止します。
	///     FastSpringBoneService に登録します。
	///     FastSpringBoneService.LateUpdate[DefaultExecutionOrder(11000)] で動作します。
	/// </summary>
	public class Vrm0XFastSpringboneRuntime : IVrm0XSpringBoneRuntime
	{
		private readonly FastSpringBoneService m_service;
		private FastSpringBoneBuffer m_buffer;
		private GameObject m_vrm;

		public Vrm0XFastSpringboneRuntime()
		{
			m_service = FastSpringBoneService.Instance;
		}

		public async Task InitializeAsync(GameObject vrm, IAwaitCaller awaitCaller)
		{
			m_vrm = vrm;

			// default update の停止
			foreach (var sb in vrm.GetComponentsInChildren<VRMSpringBone>())
				sb.m_updateType = VRMSpringBone.SpringBoneUpdateType.Manual;

			// disposer
			var disposer = m_vrm.AddComponent<FastSpringBoneDisposer>()
					.AddAction(() => { Unregister(); })
				;

			// create
			await RegisterAsync(awaitCaller);
		}

		public void ReconstructSpringBone()
		{
			Unregister();
			var _ = RegisterAsync(new ImmediateCaller());
		}

		public void RestoreInitialTransform()
		{
			if (m_buffer != null) m_service.BufferCombiner.InitializeJointsLocalRotation(m_buffer);
		}

		public void SetJointLevel(Transform joint, BlittableJointMutable jointSettings)
		{
			m_service.BufferCombiner.Combined.SetJointLevel(joint, jointSettings);
		}

		public void SetModelLevel(Transform modelRoot, BlittableModelLevel modelSettings)
		{
			m_service.BufferCombiner.Combined?.SetModelLevel(modelRoot, modelSettings);
		}

		private void Unregister()
		{
			UniGLTFLogger.Log("Vrm0XFastSpringboneRuntime.Unregister");
			if (m_buffer == null) return;

			m_service.BufferCombiner.Register(null, m_buffer);
			m_buffer.Dispose();
			m_buffer = null;
		}

		private async Task RegisterAsync(IAwaitCaller awaitCaller)
		{
			Debug.Assert(m_buffer == null);
			var buffer = await FastSpringBoneReplacer.MakeBufferAsync(m_vrm, awaitCaller);
			m_buffer = buffer;
			FastSpringBoneService.Instance.BufferCombiner.Register(buffer, null);
		}
	}
}
