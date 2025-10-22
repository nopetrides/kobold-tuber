using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UniGLTF;
using UniGLTF.Utils;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VRM
{
	[CreateAssetMenu(menuName = "VRM/BlendShapeAvatar")]
	public class BlendShapeAvatar : ScriptableObject
	{
		[SerializeField]
		public List<BlendShapeClip> Clips = new();

		/// <summary>
		///     Unknown以外で存在しないものを全て作る
		/// </summary>
		public void CreateDefaultPreset()
		{
			var presets = CachedEnum.GetValues<BlendShapePreset>();

			foreach (var preset in presets)
			{
				if (preset == BlendShapePreset.Unknown) continue;
				CreateDefaultPreset(preset);
			}
		}

		private void CreateDefaultPreset(BlendShapePreset preset)
		{
			BlendShapeClip clip = null;

			foreach (var c in Clips)
				if (c.Preset == preset)
				{
					clip = c;
					break;
				}

			if (clip != null) return;

			clip = CreateInstance<BlendShapeClip>();
			clip.name = preset.ToString();
			clip.BlendShapeName = preset.ToString();
			clip.Preset = preset;
			Clips.Add(clip);
		}

		public void SetClip(BlendShapeKey key, BlendShapeClip clip)
		{
			var index = -1;
			try
			{
				index = Clips.FindIndex(x => key.Match(x));
			}
			catch (Exception)
			{
			}

			if (index == -1)
				Clips.Add(clip);
			else
				Clips[index] = clip;
		}

		public BlendShapeClip GetClip(BlendShapeKey key)
		{
			if (Clips == null) return null;
			return Clips.FirstOrDefault(x => key.Match(x));
		}

		public BlendShapeClip GetClip(BlendShapePreset preset)
		{
			return GetClip(BlendShapeKey.CreateFromPreset(preset));
		}

		public BlendShapeClip GetClip(string name)
		{
			return GetClip(BlendShapeKey.CreateUnknown(name));
		}

#if UNITY_EDITOR
		[ContextMenu("Restore")]
		private void Restore()
		{
			var assetPath = UnityPath.FromAsset(this);
			if (assetPath.IsNull) return;


			foreach (var x in assetPath.Parent.ChildFiles)
			{
				var clip = AssetDatabase.LoadAssetAtPath<BlendShapeClip>(x.Value);
				if (clip == null) continue;

				if (!Clips.Contains(clip)) Clips.Add(clip);

				UniGLTFLogger.Log(clip.name);
			}

			Clips = Clips.OrderBy(x => BlendShapeKey.CreateFromClip(x)).ToList();
		}

		public static BlendShapeClip CreateBlendShapeClip(string path)
		{
			var clip = CreateInstance<BlendShapeClip>();
			clip.BlendShapeName = Path.GetFileNameWithoutExtension(path);
			AssetDatabase.CreateAsset(clip, path);
			AssetDatabase.ImportAsset(path);
			return clip;
			//Clips.Add(clip);
			//EditorUtility.SetDirty(this);
			//AssetDatabase.SaveAssets();
		}
#endif
	}
}
