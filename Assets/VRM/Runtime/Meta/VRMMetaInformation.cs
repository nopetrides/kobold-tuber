using System;
using System.IO;
using UniGLTF;
using UnityEditor;
using UnityEngine;

namespace VRM
{
	[Obsolete("reimport, use VRMMeta. Please reimport")]
	[Serializable]
	[DisallowMultipleComponent]
	public class VRMMetaInformation : MonoBehaviour, IEquatable<VRMMetaInformation>
	{
		private void Reset()
		{
			Title = name;
		}

		public void OnValidate()
		{
			if (Thumbnail != null)
				if (Thumbnail.width != 2048 || Thumbnail.height != 2048)
				{
					Thumbnail = null;
					UniGLTFLogger.Error("Thumbnail must 2048 x 2048");
				}
		}

		public bool Equals(VRMMetaInformation other)
		{
			return
				Author == other.Author
				&& Title == other.Title
				&& MonoBehaviourComparator.AssetAreEquals(Thumbnail, other.Thumbnail)
				;
		}

#if UNITY_EDITOR
		[ContextMenu("CreateThumbnail")]
		private void CreateThumbnailMenu()
		{
			if (TryGetComponent<VRMLookAt>(out var lookAt))
			{
				var texture = lookAt.CreateThumbnail();

#if false
                var assetPath = string.Format("Assets/{0}.thumbnail.asset", name);
                assetPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(assetPath);
                UnityEditor.AssetDatabase.CreateAsset(texture, assetPath);
#else
				var assetPath = string.Format("Assets/{0}.thumbnail.jpg", name);
				assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);
				File.WriteAllBytes(assetPath.AssetPathToFullPath(), texture.EncodeToJPG());

				if (Application.isPlaying)
					Destroy(texture);
				else
					DestroyImmediate(texture);

				AssetDatabase.ImportAsset(assetPath);
				Thumbnail = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
#endif
			}
		}
#endif

		public void CopyTo(GameObject _dst)
		{
			var dst = _dst.AddComponent<VRMMetaInformation>();
			dst.Title = Title;
			dst.Author = Author;
			dst.Thumbnail = Thumbnail;
		}

#region Info

		[SerializeField] [Header("Information")]
		public string Title;

		[SerializeField]
		public string Author;

		[SerializeField]
		public string ContactInformation;

		[SerializeField]
		public Texture2D Thumbnail;

		[SerializeField]
		public string Reference;

#endregion

#region License

		[SerializeField] [Header("License")]
		public LicenseType LicenseType;

		[SerializeField]
		public string OtherLicenseUrl;

#endregion
	}
}
