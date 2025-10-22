using System;
using System.Collections.Generic;
using System.Linq;
using UniGLTF;
using UniGLTF.Extensions.VRMC_materials_mtoon;
using UniGLTF.Extensions.VRMC_node_constraint;
using UniGLTF.Extensions.VRMC_springBone_extended_collider;
using UniGLTF.Extensions.VRMC_springBone_limit;
using UniGLTF.Extensions.VRMC_springBone;
using UniGLTF.Extensions.VRMC_vrm;
using UniGLTF.SpringBoneJobs;
using UnityEngine;
using VrmLib;
using Collider = UniGLTF.Extensions.VRMC_springBone.Collider;
using GltfSerializer = UniGLTF.Extensions.VRMC_vrm.GltfSerializer;
using HumanBone = UniGLTF.Extensions.VRMC_vrm.HumanBone;
using Humanoid = UniGLTF.Extensions.VRMC_vrm.Humanoid;

namespace UniVRM10
{
	public class Vrm10Exporter : IDisposable
	{
		public const string VRM_SPEC_VERSION = "1.0";
		public const string SPRINGBONE_SPEC_VERSION = "1.0";
		public const string SPRINGBONE_EXTENDED_COLLIDER_SPEC_VERSION = "1.0";
		public const string NODE_CONSTRAINT_SPEC_VERSION = "1.0";
		public const string MTOON_SPEC_VERSION = "1.0";

		public const string LICENSE_URL_JA = "https://vrm.dev/licenses/1.0/";
		public const string LICENSE_URL_EN = "https://vrm.dev/licenses/1.0/en/";

		private readonly IMaterialExporter m_materialExporter;

		private readonly GltfExportSettings m_settings;
		private readonly TextureExporter m_textureExporter;
		private readonly ITextureSerializer m_textureSerializer;

		public readonly ExportingGltfData Storage = new();

		public readonly string VrmExtensionName = "VRMC_vrm";

		public Vrm10Exporter(
			GltfExportSettings settings,
			IMaterialExporter materialExporter = null,
			ITextureSerializer textureSerializer = null
		)
		{
			m_settings = settings ?? throw new ArgumentException(nameof(settings));
			m_materialExporter = materialExporter ?? Vrm10MaterialExporterUtility.GetValidVrm10MaterialExporter();
			m_textureSerializer = textureSerializer ?? new RuntimeTextureSerializer();
			m_textureExporter = new TextureExporter(m_textureSerializer);

			Storage.Gltf.extensionsUsed.Add(glTF_KHR_texture_transform.ExtensionName);
			Storage.Gltf.extensionsUsed.Add(VRMC_vrm.ExtensionName);
			Storage.Gltf.extensionsUsed.Add(glTF_KHR_materials_unlit.ExtensionName);
			Storage.Gltf.extensionsUsed.Add(VRMC_materials_mtoon.ExtensionName);
			Storage.Gltf.extensionsUsed.Add(VRMC_springBone.ExtensionName);
			Storage.Gltf.extensionsUsed.Add(VRMC_node_constraint.ExtensionName);
		}

		public void Dispose()
		{
			m_textureExporter.Dispose();
		}

		public static glTFAssets ExportAsset(Model model)
		{
			var asset = new glTFAssets();
			if (!string.IsNullOrEmpty(model.AssetVersion)) asset.version = model.AssetVersion;
			if (!string.IsNullOrEmpty(model.AssetMinVersion)) asset.minVersion = model.AssetMinVersion;
			if (!string.IsNullOrEmpty(model.AssetGenerator)) asset.generator = model.AssetGenerator;
			if (!string.IsNullOrEmpty(model.AssetCopyright)) asset.copyright = model.AssetCopyright;
			return asset;
		}

		public static IEnumerable<glTFMesh> ExportMeshes(
			List<MeshGroup> groups, List<object> materials, ExportingGltfData data, ExportArgs option)
		{
			foreach (var group in groups) yield return group.ExportMeshGroup(materials, data, option);
		}

		public static IEnumerable<(glTFNode, glTFSkin)> ExportNodes(
			INativeArrayManager arrayManager, List<Node> nodes, List<MeshGroup> groups, ExportingGltfData data,
			ExportArgs option)
		{
			foreach (var node in nodes)
			{
				var gltfNode = new glTFNode
				{
					name = node.Name
				};
				glTFSkin gltfSkin = default;

				gltfNode.translation = node.LocalTranslation.ToFloat3();
				gltfNode.rotation = node.LocalRotation.ToFloat4();
				gltfNode.scale = node.LocalScaling.ToFloat3();

				if (node.MeshGroup != null)
				{
					gltfNode.mesh = groups.IndexOfThrow(node.MeshGroup);
					var skin = node.MeshGroup.Skin;
					if (skin != null)
					{
						gltfSkin = new glTFSkin
						{
							joints = skin.Joints.Select(joint =>
							{
								var index = nodes.IndexOf(joint);
								if (index < 0) return 0;

								return index;
							}).ToArray()
						};
						if (skin.InverseMatrices == null) skin.CalcInverseMatrices(arrayManager);
						if (skin.InverseMatrices != null)
							gltfSkin.inverseBindMatrices = skin.InverseMatrices.AddAccessorTo(data, 0, option.sparse);
						if (skin.Root != null)
						{
							var rootIndex = nodes.IndexOf(skin.Root);
							if (rootIndex != -1) gltfSkin.skeleton = rootIndex;
						}
					}
				}

				gltfNode.children = node.Children.Select(child => nodes.IndexOfThrow(child)).ToArray();

				yield return (gltfNode, gltfSkin);
			}
		}

		/// <summary>
		///     revere X
		/// </summary>
		/// <param name="v"></param>
		/// <returns></returns>
		private static float[] ReverseX(Vector3 v)
		{
			return new[] {-v.x, v.y, v.z};
		}

		private static float[] ReverseX(Quaternion q)
		{
			q = Axes.X.Create().InvertQuaternion(q);
			return new[] {q.x, q.y, q.z, q.w};
		}

		/// 必要な容量を計算
		/// (sparseは考慮してないので大きめ)
		private static int CalcReserveBytes(Model model)
		{
			var reserveBytes = 0;
			// mesh
			foreach (var g in model.MeshGroups)
			{
				foreach (var mesh in g.Meshes)
				{
					// 頂点バッファ
					reserveBytes += mesh.IndexBuffer.ByteLength;
					foreach (var kv in mesh.VertexBuffer) reserveBytes += kv.Value.ByteLength;
					// morph
					foreach (var morph in mesh.MorphTargets)
					{
						foreach (var kv in morph.VertexBuffer) reserveBytes += kv.Value.ByteLength;
					}
				}
			}

			return reserveBytes;
		}

		private static IEnumerable<glTFMaterial> ExportMaterials(
			Model model, IMaterialExporter materialExporter, ITextureExporter textureExporter,
			GltfExportSettings settings)
		{
			foreach (Material material in model.Materials)
				yield return materialExporter.ExportMaterial(material, textureExporter, settings);
		}

		public void Export(
			GameObject root, Model model, ModelExporter converter, ExportArgs option, VRM10ObjectMeta vrmMeta = null)
		{
			Storage.Gltf.asset = ExportAsset(model);

			Storage.Reserve(CalcReserveBytes(model));

			foreach (var material in ExportMaterials(model, m_materialExporter, m_textureExporter, m_settings))
				Storage.Gltf.materials.Add(material);

			foreach (var mesh in ExportMeshes(model.MeshGroups, model.Materials, Storage, option))
				Storage.Gltf.meshes.Add(mesh);

			using (var arrayManager = new NativeArrayManager())
			{
				foreach (var (node, skin) in ExportNodes(arrayManager, model.Nodes, model.MeshGroups, Storage, option))
				{
					Storage.Gltf.nodes.Add(node);
					if (skin != null)
					{
						var skinIndex = Storage.Gltf.skins.Count;
						Storage.Gltf.skins.Add(skin);
						node.skin = skinIndex;
					}
				}
			}

			Storage.Gltf.scenes.Add(
				new gltfScene
				{
					nodes = model.Root.Children.Select(child => model.Nodes.IndexOfThrow(child)).ToArray()
				});

			var (vrm, vrmSpringBone, thumbnailTextureIndex) = ExportVrm(
				root, model, converter, vrmMeta, Storage.Gltf.nodes, m_textureExporter);

			// Extension で Texture が増える場合があるので最後に呼ぶ
			var exportedTextures = m_textureExporter.Export();
			for (var exportedTextureIdx = 0; exportedTextureIdx < exportedTextures.Count; ++exportedTextureIdx)
			{
				var (unityTexture, texColorSpace) = exportedTextures[exportedTextureIdx];
				GltfTextureExporter.PushGltfTexture(Storage, unityTexture, texColorSpace, m_textureSerializer);
			}

			if (thumbnailTextureIndex.HasValue)
				vrm.Meta.ThumbnailImage = Storage.Gltf.textures[thumbnailTextureIndex.Value].source;

			GltfSerializer.SerializeTo(ref Storage.Gltf.extensions, vrm);

			if (vrmSpringBone != null)
				UniGLTF.Extensions.VRMC_springBone.GltfSerializer.SerializeTo(
					ref Storage.Gltf.extensions, vrmSpringBone);

			// Fix Duplicated name
			gltfExporter.FixName(Storage.Gltf);
		}


		/// <summary>
		///     VRMコンポーネントのエクスポート
		/// </summary>
		/// <param name="vrm"></param>
		/// <param name="springBone"></param>
		/// <param name="constraint"></param>
		/// <param name="root"></param>
		/// <param name="model"></param>
		/// <param name="converter"></param>
		/// <param name="vrmObject"></param>
		/// <returns></returns>
		private (VRMC_vrm vrm,
			VRMC_springBone springBone,
			int? thumbnailIndex) ExportVrm(
				GameObject root, Model model, ModelExporter converter,
				VRM10ObjectMeta vrmMeta, List<glTFNode> nodes, ITextureExporter textureExporter)
		{
			if (root == null) throw new ArgumentNullException("root");

			if (root.TryGetComponent<Vrm10Instance>(out var vrmController))
				if (vrmMeta == null)
				{
					if (vrmController.Vrm?.Meta == null) throw new NullReferenceException("metaObject is null");
					vrmMeta = vrmController.Vrm.Meta;
				}

			var vrm = new VRMC_vrm
			{
				SpecVersion = VRM_SPEC_VERSION,
				Humanoid = new Humanoid
				{
					HumanBones = new HumanBones()
				},
				Meta = new Meta
				{
					LicenseUrl = LICENSE_URL_JA,
					AllowExcessivelySexualUsage = false,
					AllowExcessivelyViolentUsage = false,
					AllowPoliticalOrReligiousUsage = false,
					AllowRedistribution = false
				}
			};

			//
			// required
			//
			ExportHumanoid(vrm, model);
			var thumbnailTextureIndex = ExportMeta(vrm, vrmMeta, textureExporter);

			//
			// optional
			//
			VRMC_springBone vrmSpringBone = default;
			if (vrmController != null)
			{
				ExportExpression(vrm, vrmController, model, converter);
				ExportLookAt(vrm, vrmController);
				ExportFirstPerson(vrm, vrmController, model, converter);

				vrmSpringBone = ExportSpringBone(vrmController, model, converter);
				ExportConstraints(vrmController, model, converter, nodes);
			}

			return (vrm, vrmSpringBone, thumbnailTextureIndex);
		}

		private static ColliderShape ExportShape(VRM10SpringBoneCollider z)
		{
			var shape = new ColliderShape();
			switch (z.ColliderType)
			{
				case VRM10SpringBoneColliderTypes.Sphere:
				{
					shape.Sphere = new ColliderShapeSphere
					{
						Radius = z.Radius,
						Offset = ReverseX(z.Offset)
					};
					break;
				}

				case VRM10SpringBoneColliderTypes.Capsule:
				{
					shape.Capsule = new ColliderShapeCapsule
					{
						Radius = z.Radius,
						Offset = ReverseX(z.Offset),
						Tail = ReverseX(z.Tail)
					};
					break;
				}

				case VRM10SpringBoneColliderTypes.Plane:
				{
					const float DISTANCE = 1000.0f;
					shape.Sphere = new ColliderShapeSphere
					{
						Radius = 1000.0f,
						Offset = ReverseX(z.Offset - z.TailOrNormal.normalized * DISTANCE)
					};
					break;
				}

				default:
				{
					// 既存実装で未知の collider が来た時に throw しているので
					// 回避するために適当な Shpere を作る。
					shape.Sphere = new ColliderShapeSphere
					{
						Radius = 0,
						Offset = new float[] {0, -10000, 0}
					};
					break;
				}
			}

			return shape;
		}

		private static ExtendedColliderShape ExportShapeExtended(VRM10SpringBoneCollider z)
		{
			var shape = new ExtendedColliderShape();
			switch (z.ColliderType)
			{
				case VRM10SpringBoneColliderTypes.Sphere:
				{
					shape.Sphere = new ExtendedColliderShapeSphere
					{
						Radius = z.Radius,
						Offset = ReverseX(z.Offset)
					};
					break;
				}

				case VRM10SpringBoneColliderTypes.Capsule:
				{
					shape.Capsule = new ExtendedColliderShapeCapsule
					{
						Radius = z.Radius,
						Offset = ReverseX(z.Offset),
						Tail = ReverseX(z.Tail)
					};
					break;
				}

				case VRM10SpringBoneColliderTypes.SphereInside:
				{
					shape.Sphere = new ExtendedColliderShapeSphere
					{
						Radius = z.Radius,
						Offset = ReverseX(z.Offset),
						Inside = true
					};
					break;
				}

				case VRM10SpringBoneColliderTypes.CapsuleInside:
				{
					shape.Capsule = new ExtendedColliderShapeCapsule
					{
						Radius = z.Radius,
						Offset = ReverseX(z.Offset),
						Tail = ReverseX(z.Tail),
						Inside = true
					};
					break;
				}

				case VRM10SpringBoneColliderTypes.Plane:
				{
					shape.Plane = new ExtendedColliderShapePlane
					{
						Offset = ReverseX(z.Offset),
						Normal = ReverseX(z.Normal)
					};
					break;
				}
			}

			return shape;
		}

		private static SpringBoneJoint ExportJoint(VRM10SpringBoneJoint y, Func<Transform, int?> getIndexFromTransform)
		{
			var nodeIndex = getIndexFromTransform(y.transform);
			if (!nodeIndex.HasValue) return default;
			var joint = new SpringBoneJoint
			{
				Node = nodeIndex,
				HitRadius = y.m_jointRadius,
				DragForce = y.m_dragForce,
				Stiffness = y.m_stiffnessForce,
				GravityDir = ReverseX(y.m_gravityDir),
				GravityPower = y.m_gravityPower
			};

			switch (y.m_anglelimitType)
			{
				case AnglelimitTypes.Cone:
				{
					var limit = new VRMC_springBone_limit
					{
						Limit = new Limit
						{
							Cone = new ConeLimit
							{
								Rotation = ReverseX(y.m_limitSpaceOffset),
								Angle = y.m_pitch
							}
						}
					};
					glTFExtension extensions = default;
					UniGLTF.Extensions.VRMC_springBone_limit.GltfSerializer.SerializeTo(ref extensions, limit);
					joint.Extensions = extensions;
					break;
				}
				case AnglelimitTypes.Hinge:
				{
					var limit = new VRMC_springBone_limit
					{
						Limit = new Limit
						{
							Hinge = new HingeLimit
							{
								Rotation = ReverseX(y.m_limitSpaceOffset),
								Angle = y.m_pitch
							}
						}
					};
					glTFExtension extensions = default;
					UniGLTF.Extensions.VRMC_springBone_limit.GltfSerializer.SerializeTo(ref extensions, limit);
					joint.Extensions = extensions;
					break;
				}
				case AnglelimitTypes.Spherical:
				{
					var limit = new VRMC_springBone_limit
					{
						Limit = new Limit
						{
							Spherical = new SphericalLimit
							{
								Rotation = ReverseX(y.m_limitSpaceOffset),
								Pitch = y.m_pitch,
								Yaw = y.m_yaw
							}
						}
					};
					glTFExtension extensions = default;
					UniGLTF.Extensions.VRMC_springBone_limit.GltfSerializer.SerializeTo(ref extensions, limit);
					joint.Extensions = extensions;
					break;
				}
			}

			return joint;
		}

		private static VRMC_springBone ExportSpringBone(Vrm10Instance controller, Model model, ModelExporter converter)
		{
			var colliders = controller.GetComponentsInChildren<VRM10SpringBoneCollider>();

			// if colliders, collider groups and springs don't exist, don't export the extension
			if (
				colliders.Length == 0 &&
				controller.SpringBone.ColliderGroups.Count == 0 &&
				controller.SpringBone.Springs.Count == 0
			)
				return null;

			var springBone = new VRMC_springBone
			{
				SpecVersion = SPRINGBONE_SPEC_VERSION,
				Colliders = new List<Collider>(),
				ColliderGroups = new List<ColliderGroup>(),
				Springs = new List<Spring>()
			};

			// colliders
			Func<Transform, int?> getNodeIndexFromTransform = t =>
			{
				var node = converter.Nodes[t.gameObject];
				var nodeIndex = model.Nodes.IndexOf(node);
				if (nodeIndex == -1) return default;
				return nodeIndex;
			};

			foreach (var c in colliders)
			{
				var nodeIndex = getNodeIndexFromTransform(c.transform);
				if (!nodeIndex.HasValidIndex(model.Nodes.Count)) continue;
				var exportCollider = new Collider
				{
					Node = nodeIndex.Value,
					Shape = ExportShape(c)
				};

				if (c.ColliderType == VRM10SpringBoneColliderTypes.SphereInside
					|| c.ColliderType == VRM10SpringBoneColliderTypes.CapsuleInside
					|| c.ColliderType == VRM10SpringBoneColliderTypes.Plane
					)
				{
					var extendedCollider = new VRMC_springBone_extended_collider
					{
						SpecVersion = SPRINGBONE_EXTENDED_COLLIDER_SPEC_VERSION,
						Shape = ExportShapeExtended(c)
					};
					glTFExtension extensions = default;
					UniGLTF.Extensions.VRMC_springBone_extended_collider.GltfSerializer.SerializeTo(
						ref extensions, extendedCollider);
					exportCollider.Extensions = extensions;
				}

				springBone.Colliders.Add(exportCollider);
			}

			// colliderGroups
			foreach (var x in controller.SpringBone.ColliderGroups)
				springBone.ColliderGroups.Add(
					new ColliderGroup
					{
						Name = x.Name,
						Colliders = x.Colliders
							.Select(y => Array.IndexOf(colliders, y))
							.Where(y => y != -1)
							.ToArray()
					});

			// springs
			foreach (var runtimeSpring in controller.SpringBone.Springs)
			{
				var vrmSpring = new Spring
				{
					Name = runtimeSpring.Name,
					Joints = runtimeSpring.Joints
						.Select(y => ExportJoint(y, getNodeIndexFromTransform))
						.Where(y => y != null)
						.ToList(),
					ColliderGroups = runtimeSpring.ColliderGroups
						.Select(y => controller.SpringBone.ColliderGroups.IndexOf(y))
						.Where(y => y != -1)
						.ToArray()
				};

				if (runtimeSpring.Center != null)
				{
					var center = model.Nodes.IndexOf(converter.Nodes[runtimeSpring.Center.gameObject]);
					if (center != -1) vrmSpring.Center = center;
				}

				springBone.Springs.Add(vrmSpring);
			}

			return springBone;
		}

		private static void ExportConstraints(
			Vrm10Instance vrmController, Model model, ModelExporter converter, List<glTFNode> nodes)
		{
			var constraints = vrmController.GetComponentsInChildren<IVrm10Constraint>();
			foreach (var constraint in constraints)
			{
				var vrmConstraint = new VRMC_node_constraint
				{
					SpecVersion = NODE_CONSTRAINT_SPEC_VERSION,
					Constraint = new Constraint()
				};

				switch (constraint)
				{
					case Vrm10AimConstraint aimConstraint:
						vrmConstraint.Constraint.Aim = new AimConstraint
						{
							Source = model.Nodes.IndexOf(converter.Nodes[aimConstraint.Source.gameObject]),
							Weight = aimConstraint.Weight,
							AimAxis = Vrm10ConstraintUtil.ReverseX(aimConstraint.AimAxis)
						};
						break;

					case Vrm10RollConstraint rollConstraint:
						vrmConstraint.Constraint.Roll = new RollConstraint
						{
							Source = model.Nodes.IndexOf(converter.Nodes[rollConstraint.Source.gameObject]),
							Weight = rollConstraint.Weight,
							RollAxis = rollConstraint.RollAxis
						};
						break;

					case Vrm10RotationConstraint rotationConstraint:
						vrmConstraint.Constraint.Rotation = new RotationConstraint
						{
							Source = model.Nodes.IndexOf(converter.Nodes[rotationConstraint.Source.gameObject]),
							Weight = rotationConstraint.Weight
						};
						break;

					default:
						throw new NotImplementedException();
				}

				// serialize to gltfNode
				var node = converter.Nodes[constraint.ConstraintTarget.gameObject];
				var nodeIndex = model.Nodes.IndexOf(node);
				var gltfNode = nodes[nodeIndex];
				UniGLTF.Extensions.VRMC_node_constraint.GltfSerializer.SerializeTo(
					ref gltfNode.extensions, vrmConstraint);
			}
		}

		private static bool[] ToArray(AxisMask mask)
		{
			return new[]
			{
				mask.HasFlag(AxisMask.X),
				mask.HasFlag(AxisMask.Y),
				mask.HasFlag(AxisMask.Z)
			};
		}


		private static MeshAnnotation ExportMeshAnnotation(
			RendererFirstPersonFlags flags, Transform root, Func<Renderer, int> getIndex)
		{
			return new MeshAnnotation
			{
				Node = getIndex(flags.GetRenderer(root)),
				Type = flags.FirstPersonFlag
			};
		}

		private void ExportFirstPerson(VRMC_vrm vrm, Vrm10Instance vrmController, Model model, ModelExporter converter)
		{
			if (!(vrmController?.Vrm?.FirstPerson is VRM10ObjectFirstPerson firstPerson)) return;

			vrm.FirstPerson = new FirstPerson
			{
				MeshAnnotations = new List<MeshAnnotation>()
			};
			Func<Renderer, int> getIndex = r =>
			{
				var node = converter.Nodes[r.gameObject];
				return model.Nodes.IndexOf(node);
			};
			foreach (var f in firstPerson.Renderers)
			{
				var annotation = ExportMeshAnnotation(f, vrmController.transform, getIndex);
				if (annotation.Node < 0)
					// maybe disabled Rendeer
					continue;
				vrm.FirstPerson.MeshAnnotations.Add(annotation);
			}
		}

		private static LookAtRangeMap ExportLookAtRangeMap(CurveMapper mapper)
		{
			return new LookAtRangeMap
			{
				InputMaxValue = mapper.CurveXRangeDegree,
				OutputScale = mapper.CurveYRangeDegree
			};
		}

		private static void ExportLookAt(VRMC_vrm vrm, Vrm10Instance vrmController)
		{
			if (!(vrmController?.Vrm?.LookAt is VRM10ObjectLookAt lookAt)) return;

			vrm.LookAt = new LookAt
			{
				Type = lookAt.LookAtType,
				OffsetFromHeadBone = lookAt.OffsetFromHead.ReverseX().ToFloat3(),
				RangeMapHorizontalInner = ExportLookAtRangeMap(lookAt.HorizontalInner),
				RangeMapHorizontalOuter = ExportLookAtRangeMap(lookAt.HorizontalOuter),
				RangeMapVerticalDown = ExportLookAtRangeMap(lookAt.VerticalDown),
				RangeMapVerticalUp = ExportLookAtRangeMap(lookAt.VerticalUp)
			};
		}

		private static MorphTargetBind ExportMorphTargetBinding(MorphTargetBinding binding, Func<string, int> getIndex)
		{
			return new MorphTargetBind
			{
				Node = getIndex(binding.RelativePath),
				Index = binding.Index,
				Weight = binding.Weight
			};
		}

		private static MaterialColorBind ExportMaterialColorBinding(
			MaterialColorBinding binding, Func<string, int> getIndex)
		{
			return new MaterialColorBind
			{
				Material = getIndex(binding.MaterialName),
				Type = binding.BindType,
				TargetValue = new[]
					{binding.TargetValue.x, binding.TargetValue.y, binding.TargetValue.z, binding.TargetValue.w}
			};
		}

		private static TextureTransformBind ExportTextureTransformBinding(
			MaterialUVBinding binding, Func<string, int> getIndex)
		{
			var (scale, offset) = TextureTransform.VerticalFlipScaleOffset(binding.Scaling, binding.Offset);
			return new TextureTransformBind
			{
				Material = getIndex(binding.MaterialName),
				Offset = new[] {offset.x, offset.y},
				Scale = new[] {scale.x, scale.y}
			};
		}

		private static Expression ExportExpression(
			VRM10Expression e, Vrm10Instance vrmController, Model model, ModelExporter converter)
		{
			if (e == null) return null;

			Func<string, int> getIndexFromRelativePath = relativePath =>
			{
				var rendererNode = vrmController.transform.GetFromPath(relativePath);
				var renderer = rendererNode.GetComponent<Renderer>();
				if (renderer == null) return -1;
				if (!renderer.enabled) return -1;
				var node = converter.Nodes[rendererNode.gameObject];
				return model.Nodes.IndexOf(node);
			};

			var vrmExpression = new Expression
			{
				// Preset = e.Preset,
				// Name = e.ExpressionName,
				IsBinary = e.IsBinary,
				OverrideBlink = e.OverrideBlink,
				OverrideLookAt = e.OverrideLookAt,
				OverrideMouth = e.OverrideMouth,
				MorphTargetBinds = new List<MorphTargetBind>(),
				MaterialColorBinds = new List<MaterialColorBind>(),
				TextureTransformBinds = new List<TextureTransformBind>()
			};
			Func<string, int> getIndexFromMaterialName = materialName =>
			{
				for (var i = 0; i < model.Materials.Count; ++i)
				{
					var m = model.Materials[i] as Material;
					if (m.name == materialName) return i;
				}

				throw new KeyNotFoundException();
			};

			foreach (var b in e.MorphTargetBindings)
				try
				{
					var binding = ExportMorphTargetBinding(b, getIndexFromRelativePath);
					if (binding.Node < 0)
						// node もしくは renderer が存在しない
						continue;

					vrmExpression.MorphTargetBinds.Add(binding);
				}
				catch (Exception ex)
				{
					UniGLTFLogger.Warning($"{ex}");
				}

			foreach (var b in e.MaterialColorBindings)
				try
				{
					vrmExpression.MaterialColorBinds.Add(ExportMaterialColorBinding(b, getIndexFromMaterialName));
				}
				catch (Exception ex)
				{
					UniGLTFLogger.Warning($"{ex}");
				}

			foreach (var b in e.MaterialUVBindings)
				try
				{
					vrmExpression.TextureTransformBinds.Add(ExportTextureTransformBinding(b, getIndexFromMaterialName));
				}
				catch (Exception ex)
				{
					UniGLTFLogger.Warning($"{ex}");
				}

			return vrmExpression;
		}

		private static void ExportExpression(
			VRMC_vrm vrm, Vrm10Instance vrmController, Model model, ModelExporter converter)
		{
			if (vrmController?.Vrm?.Expression?.Clips == null) return;

			vrm.Expressions = new Expressions
			{
				Preset = new Preset
				{
					Happy = ExportExpression(vrmController.Vrm.Expression.Happy, vrmController, model, converter),
					Angry = ExportExpression(vrmController.Vrm.Expression.Angry, vrmController, model, converter),
					Sad = ExportExpression(vrmController.Vrm.Expression.Sad, vrmController, model, converter),
					Relaxed = ExportExpression(vrmController.Vrm.Expression.Relaxed, vrmController, model, converter),
					Surprised = ExportExpression(
						vrmController.Vrm.Expression.Surprised, vrmController, model, converter),
					Aa = ExportExpression(vrmController.Vrm.Expression.Aa, vrmController, model, converter),
					Ih = ExportExpression(vrmController.Vrm.Expression.Ih, vrmController, model, converter),
					Ou = ExportExpression(vrmController.Vrm.Expression.Ou, vrmController, model, converter),
					Ee = ExportExpression(vrmController.Vrm.Expression.Ee, vrmController, model, converter),
					Oh = ExportExpression(vrmController.Vrm.Expression.Oh, vrmController, model, converter),
					Blink = ExportExpression(vrmController.Vrm.Expression.Blink, vrmController, model, converter),
					BlinkLeft = ExportExpression(
						vrmController.Vrm.Expression.BlinkLeft, vrmController, model, converter),
					BlinkRight = ExportExpression(
						vrmController.Vrm.Expression.BlinkRight, vrmController, model, converter),
					LookUp = ExportExpression(vrmController.Vrm.Expression.LookUp, vrmController, model, converter),
					LookDown = ExportExpression(vrmController.Vrm.Expression.LookDown, vrmController, model, converter),
					LookLeft = ExportExpression(vrmController.Vrm.Expression.LookLeft, vrmController, model, converter),
					LookRight = ExportExpression(
						vrmController.Vrm.Expression.LookRight, vrmController, model, converter),
					Neutral = ExportExpression(vrmController.Vrm.Expression.Neutral, vrmController, model, converter)
				},
				Custom = vrmController.Vrm.Expression.CustomClips.ToDictionary(
					c => c.name, c => ExportExpression(c, vrmController, model, converter))
			};
		}

		public static int? ExportMeta(VRMC_vrm vrm, VRM10ObjectMeta meta, ITextureExporter textureExporter)
		{
			vrm.Meta.Name = meta.Name;
			vrm.Meta.Version = meta.Version;
			vrm.Meta.Authors = meta.Authors.ToList();
			vrm.Meta.CopyrightInformation = meta.CopyrightInformation;
			vrm.Meta.ContactInformation = meta.ContactInformation;
			vrm.Meta.References = meta.References.ToList();
			vrm.Meta.ThirdPartyLicenses = meta.ThirdPartyLicenses;
			vrm.Meta.AvatarPermission = meta.AvatarPermission;
			vrm.Meta.AllowExcessivelyViolentUsage = meta.ViolentUsage;
			vrm.Meta.AllowExcessivelySexualUsage = meta.SexualUsage;
			vrm.Meta.CommercialUsage = meta.CommercialUsage;
			vrm.Meta.AllowPoliticalOrReligiousUsage = meta.PoliticalOrReligiousUsage;
			vrm.Meta.AllowAntisocialOrHateUsage = meta.AntisocialOrHateUsage;
			vrm.Meta.CreditNotation = meta.CreditNotation;
			vrm.Meta.AllowRedistribution = meta.Redistribution;
			vrm.Meta.Modification = meta.Modification;
			vrm.Meta.OtherLicenseUrl = meta.OtherLicenseUrl;
			int? thumbnailTextureIndex = default;
			if (meta.Thumbnail != null)
				thumbnailTextureIndex = textureExporter.RegisterExportingAsSRgb(meta.Thumbnail, true);
			return thumbnailTextureIndex;
		}

		private static void ExportHumanoid(VRMC_vrm vrm, Model model)
		{
			// humanoid
			for (var i = 0; i < model.Nodes.Count; ++i)
			{
				var bone = model.Nodes[i];
				switch (bone.HumanoidBone)
				{
					case HumanoidBones.hips: vrm.Humanoid.HumanBones.Hips = new HumanBone {Node = i}; break;
					case HumanoidBones.spine: vrm.Humanoid.HumanBones.Spine = new HumanBone {Node = i}; break;
					case HumanoidBones.chest: vrm.Humanoid.HumanBones.Chest = new HumanBone {Node = i}; break;
					case HumanoidBones.upperChest: vrm.Humanoid.HumanBones.UpperChest = new HumanBone {Node = i}; break;
					case HumanoidBones.neck: vrm.Humanoid.HumanBones.Neck = new HumanBone {Node = i}; break;
					case HumanoidBones.head: vrm.Humanoid.HumanBones.Head = new HumanBone {Node = i}; break;
					case HumanoidBones.leftEye: vrm.Humanoid.HumanBones.LeftEye = new HumanBone {Node = i}; break;
					case HumanoidBones.rightEye: vrm.Humanoid.HumanBones.RightEye = new HumanBone {Node = i}; break;
					case HumanoidBones.jaw: vrm.Humanoid.HumanBones.Jaw = new HumanBone {Node = i}; break;
					case HumanoidBones.leftUpperLeg:
						vrm.Humanoid.HumanBones.LeftUpperLeg = new HumanBone {Node = i}; break;
					case HumanoidBones.leftLowerLeg:
						vrm.Humanoid.HumanBones.LeftLowerLeg = new HumanBone {Node = i}; break;
					case HumanoidBones.leftFoot: vrm.Humanoid.HumanBones.LeftFoot = new HumanBone {Node = i}; break;
					case HumanoidBones.leftToes: vrm.Humanoid.HumanBones.LeftToes = new HumanBone {Node = i}; break;
					case HumanoidBones.rightUpperLeg:
						vrm.Humanoid.HumanBones.RightUpperLeg = new HumanBone {Node = i}; break;
					case HumanoidBones.rightLowerLeg:
						vrm.Humanoid.HumanBones.RightLowerLeg = new HumanBone {Node = i}; break;
					case HumanoidBones.rightFoot: vrm.Humanoid.HumanBones.RightFoot = new HumanBone {Node = i}; break;
					case HumanoidBones.rightToes: vrm.Humanoid.HumanBones.RightToes = new HumanBone {Node = i}; break;
					case HumanoidBones.leftShoulder:
						vrm.Humanoid.HumanBones.LeftShoulder = new HumanBone {Node = i}; break;
					case HumanoidBones.leftUpperArm:
						vrm.Humanoid.HumanBones.LeftUpperArm = new HumanBone {Node = i}; break;
					case HumanoidBones.leftLowerArm:
						vrm.Humanoid.HumanBones.LeftLowerArm = new HumanBone {Node = i}; break;
					case HumanoidBones.leftHand: vrm.Humanoid.HumanBones.LeftHand = new HumanBone {Node = i}; break;
					case HumanoidBones.rightShoulder:
						vrm.Humanoid.HumanBones.RightShoulder = new HumanBone {Node = i}; break;
					case HumanoidBones.rightUpperArm:
						vrm.Humanoid.HumanBones.RightUpperArm = new HumanBone {Node = i}; break;
					case HumanoidBones.rightLowerArm:
						vrm.Humanoid.HumanBones.RightLowerArm = new HumanBone {Node = i}; break;
					case HumanoidBones.rightHand: vrm.Humanoid.HumanBones.RightHand = new HumanBone {Node = i}; break;
					case HumanoidBones.leftThumbMetacarpal:
						vrm.Humanoid.HumanBones.LeftThumbMetacarpal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftThumbProximal:
						vrm.Humanoid.HumanBones.LeftThumbProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftThumbDistal:
						vrm.Humanoid.HumanBones.LeftThumbDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftIndexProximal:
						vrm.Humanoid.HumanBones.LeftIndexProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftIndexIntermediate:
						vrm.Humanoid.HumanBones.LeftIndexIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.leftIndexDistal:
						vrm.Humanoid.HumanBones.LeftIndexDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftMiddleProximal:
						vrm.Humanoid.HumanBones.LeftMiddleProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftMiddleIntermediate:
						vrm.Humanoid.HumanBones.LeftMiddleIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.leftMiddleDistal:
						vrm.Humanoid.HumanBones.LeftMiddleDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftRingProximal:
						vrm.Humanoid.HumanBones.LeftRingProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftRingIntermediate:
						vrm.Humanoid.HumanBones.LeftRingIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.leftRingDistal:
						vrm.Humanoid.HumanBones.LeftRingDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftLittleProximal:
						vrm.Humanoid.HumanBones.LeftLittleProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.leftLittleIntermediate:
						vrm.Humanoid.HumanBones.LeftLittleIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.leftLittleDistal:
						vrm.Humanoid.HumanBones.LeftLittleDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightThumbMetacarpal:
						vrm.Humanoid.HumanBones.RightThumbMetacarpal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightThumbProximal:
						vrm.Humanoid.HumanBones.RightThumbProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightThumbDistal:
						vrm.Humanoid.HumanBones.RightThumbDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightIndexProximal:
						vrm.Humanoid.HumanBones.RightIndexProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightIndexIntermediate:
						vrm.Humanoid.HumanBones.RightIndexIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.rightIndexDistal:
						vrm.Humanoid.HumanBones.RightIndexDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightMiddleProximal:
						vrm.Humanoid.HumanBones.RightMiddleProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightMiddleIntermediate:
						vrm.Humanoid.HumanBones.RightMiddleIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.rightMiddleDistal:
						vrm.Humanoid.HumanBones.RightMiddleDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightRingProximal:
						vrm.Humanoid.HumanBones.RightRingProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightRingIntermediate:
						vrm.Humanoid.HumanBones.RightRingIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.rightRingDistal:
						vrm.Humanoid.HumanBones.RightRingDistal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightLittleProximal:
						vrm.Humanoid.HumanBones.RightLittleProximal = new HumanBone {Node = i}; break;
					case HumanoidBones.rightLittleIntermediate:
						vrm.Humanoid.HumanBones.RightLittleIntermediate = new HumanBone {Node = i}; break;
					case HumanoidBones.rightLittleDistal:
						vrm.Humanoid.HumanBones.RightLittleDistal = new HumanBone {Node = i}; break;
				}
			}
		}

		/// <summary>
		///     便利関数
		/// </summary>
		/// <param name="go"></param>
		/// <param name="getTextureBytes"></param>
		/// <returns></returns>
		public static byte[] Export(
			GltfExportSettings settings,
			GameObject go,
			IMaterialExporter materialExporter = null,
			ITextureSerializer textureSerializer = null,
			VRM10ObjectMeta vrmMeta = null)
		{
			using (var arrayManager = new NativeArrayManager())
			{
				// ヒエラルキーからジオメトリーを収集
				var converter = new ModelExporter();
				var model = converter.Export(settings, arrayManager, go);

				// 右手系に変換
				model.ConvertCoordinate(Coordinates.Vrm1);

				// Model と go から VRM-1.0 にExport
				var exporter10 = new Vrm10Exporter(settings, materialExporter, textureSerializer);
				var option = new ExportArgs();
				exporter10.Export(go, model, converter, option, vrmMeta);
				return exporter10.Storage.ToGlbBytes();
			}
		}
	}
}
