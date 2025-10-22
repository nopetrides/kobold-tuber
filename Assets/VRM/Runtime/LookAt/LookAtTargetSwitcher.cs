using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRM
{
	public class LookAtTargetSwitcher : MonoBehaviour
	{
		[SerializeField] private List<Transform> m_targets = new();

		[SerializeField] [Range(0, 90.0f)] private float m_thresholdDegrees = 60.0f;

		[SerializeField] private VRMLookAtHead m_lookAtHead;

		[SerializeField] private Blinker m_blinker;

		private Transform m_lastTarget;

		private void Reset()
		{
#if UNITY_2022_3_OR_NEWER
			m_lookAtHead = FindFirstObjectByType<VRMLookAtHead>();
			m_blinker = FindFirstObjectByType<Blinker>();
#else
            m_lookAtHead = GameObject.FindObjectOfType<VRMLookAtHead>();
            m_blinker = GameObject.FindObjectOfType<Blinker>();
#endif
		}

		private void Update()
		{
			if (m_targets == null || m_targets.Count == 0) return;

			var target = ChooseTarget();
			if (target != m_lastTarget)
			{
				// blink
				m_lastTarget = target;
				m_blinker.Request = true;
			}

			Vector3 targetPosition;
			if (target == null)
				// forward
				targetPosition = m_lookAtHead.Head.position + m_lookAtHead.Head.forward * 20.0f;
			else
				targetPosition = target.position;
			// half move
			transform.position += (targetPosition - transform.position) * 0.5f;
		}

		private float CalcScore(Transform target)
		{
			return Vector3.Dot(m_lookAtHead.Head.forward, target.position - m_lookAtHead.Head.position);
		}

		private Transform ChooseTarget()
		{
			Transform target = null;
			float maxScore = 0;
			var min = Math.Cos(m_thresholdDegrees * Mathf.Deg2Rad);
			foreach (var x in m_targets)
			{
				var score = CalcScore(x);
				if (score > min && score > maxScore)
				{
					maxScore = score;
					target = x;
				}
			}

			return target;
		}
	}
}
