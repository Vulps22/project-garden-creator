using System;
using System.Collections.Generic;
using System.Text;
using SomniumSpace.Bridge.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>A second draw of one player's avatar: new renderers on the avatar's own mesh and bones, so Somnium's pose drives it, moved and scaled by the AvatarCopy shader's placement matrix. Nothing runs per frame.</summary>
    public sealed class AvatarCopy
    {
        private const string AvatarPrefix = "Avatar for Player [";
        private const string CopySuffix = " (bench copy)";

        private static readonly int PlacementId = Shader.PropertyToID("_Placement");
        private static readonly int HipUpId = Shader.PropertyToID("_HipUp");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int FadeTopId = Shader.PropertyToID("_FadeTop");
        private static readonly int FadeBottomId = Shader.PropertyToID("_FadeBottom");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 5000f);
        private static readonly Dictionary<Material, Material> Materials = new Dictionary<Material, Material>();
        private static readonly Dictionary<Animator, (AnimatorCullingMode Mode, int Users)> Animators = new Dictionary<Animator, (AnimatorCullingMode, int)>();
        private static readonly List<GameObject> Roots = new List<GameObject>();
        private static readonly List<Material> Stale = new List<Material>();
        private static readonly List<Collider> Colliders = new List<Collider>();

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Animator _animator;
        private Transform _hips;
        private Transform _hand;
        private GameObject _root;
        private Matrix4x4 _placement;
        private string _name;
        private int _skippedNoMesh;
        private int _skippedBelow;
        private int _materialsMade;

        private AvatarCopy() { }

        /// <summary>The avatar this copies, as found in the scene.</summary>
        public GameObject Root => _root;

        /// <summary>The source avatar's hips, or null for a non-human avatar.</summary>
        public Transform Hips => _hips;

        /// <summary>The source avatar's right hand, or null for a non-human avatar.</summary>
        public Transform Hand => _hand;

        /// <summary>Copies a player's avatar as it is now, placed by a world-to-world matrix; with fade, the legs fade out below the hips. Null while the avatar is not in the scene.</summary>
        public static AvatarCopy Make(ISomniumPlayer player, Material template, Matrix4x4 placement, bool fade, float fadeTop, float fadeBottom)
        {
            string nick = player.Properties.NickName;
            GameObject avatar = FindAvatar(player);
            if (avatar == null) return null;
            string stage = "start";
            try
            {
                stage = "drop stale materials";
                DropStaleMaterials();
                AvatarCopy copy = new AvatarCopy { _name = avatar.name };
                stage = "animator";
                Animator animator = avatar.GetComponentInChildren<Animator>(true);
                bool human = animator != null && animator.isHuman;
                Transform hips = human ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                Transform spine = human ? animator.GetBoneTransform(HumanBodyBones.Spine) : null;
                Vector3 hipUp = hips != null && spine != null ? hips.InverseTransformDirection(spine.position - hips.position).normalized : Vector3.zero;
                bool fades = fade && hipUp != Vector3.zero;
                copy._hips = hips;
                copy._hand = human ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                copy._root = avatar;
                stage = "sources";
                List<Renderer> sources = Sources(avatar, out int disabled, out int lowerLod);
                int skinnedSources = 0;
                int rigidSources = 0;
                foreach (Renderer source in sources)
                {
                    if (source is SkinnedMeshRenderer skinned)
                    {
                        skinnedSources++;
                        stage = $"copy skinned '{skinned.name}'";
                        copy.CopySkinned(skinned, hips, template, fades, hipUp, fadeTop, fadeBottom);
                    }
                    else if (source is MeshRenderer rigid)
                    {
                        rigidSources++;
                        if (fades && Below(rigid, hips, hipUp, fadeBottom)) copy._skippedBelow++;
                        else
                        {
                            stage = $"copy rigid '{rigid.name}'";
                            copy.CopyRigid(rigid, template);
                        }
                    }
                }
                stage = "hold animator";
                copy.Hold(animator);
                stage = "place";
                copy.Place(placement);
                Shader shader = template == null ? null : template.shader;
                Logger.Info($"Make() '{avatar.name}' for '{nick}' local {player.Properties.IsLocal} — {copy._renderers.Count} renderers from {skinnedSources} skinned + {rigidSources} rigid sources (skipped: {disabled} disabled, {lowerLod} lower LOD, {copy._skippedNoMesh} no mesh, {copy._skippedBelow} below hips), {copy._materialsMade} new materials ({Materials.Count} cached), animator '{(animator == null ? "none" : animator.name)}' human {human} culling {(animator == null ? "-" : animator.cullingMode.ToString())}, hips '{(hips == null ? "none" : hips.name)}' at {(hips == null ? "-" : hips.position.ToString("F2"))} lands at {(hips == null ? "-" : placement.MultiplyPoint3x4(hips.position).ToString("F2"))}, hipUp {hipUp:F2}, fade {fades}, placement scale {placement.lossyScale:F3}, template '{(template == null ? "none" : template.name)}' shader '{(shader == null ? "none" : shader.name)}' supported {(shader != null && shader.isSupported)}");
                return copy;
            }
            catch (Exception e)
            {
                Logger.Error($"Make() '{avatar.name}' for '{nick}' — threw at '{stage}': {e}");
                throw;
            }
        }

        /// <summary>One line on how the copy draws now: per renderer, whether it is on, seen by a camera, where its bounds are and its material's shader.</summary>
        public string Describe()
        {
            StringBuilder line = new StringBuilder();
            int visible = 0;
            foreach (Renderer renderer in _renderers)
            {
                if (renderer == null)
                {
                    line.Append(" | destroyed");
                    continue;
                }
                if (renderer.isVisible) visible++;
                Material material = renderer.sharedMaterial;
                Shader shader = material == null ? null : material.shader;
                line.Append($" | '{renderer.name}' {renderer.GetType().Name} enabled {renderer.enabled} active {renderer.gameObject.activeInHierarchy} visible {renderer.isVisible} layer {renderer.gameObject.layer} bounds {renderer.bounds.center:F1} size {renderer.bounds.size:F1} shader '{(shader == null ? "none" : shader.name)}' supported {(shader != null && shader.isSupported)}");
                if (renderer is SkinnedMeshRenderer skinned) line.Append($" mesh '{(skinned.sharedMesh == null ? "none" : skinned.sharedMesh.name)}' bones {skinned.bones.Length} root '{(skinned.rootBone == null ? "none" : skinned.rootBone.name)}'");
            }
            string hips = _hips == null ? "gone" : _hips.position.ToString("F2");
            string lands = _hips == null ? "-" : _placement.MultiplyPoint3x4(_hips.position).ToString("F2");
            return $"'{_name}' {visible} of {_renderers.Count} renderers visible, hips {hips} lands at {lands}{line}";
        }

        /// <summary>Moves the copy by a new world-to-world matrix, as when the island moves.</summary>
        public void Place(Matrix4x4 placement)
        {
            _placement = placement;
            foreach (Renderer renderer in _renderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(_block);
                _block.SetMatrix(PlacementId, placement);
                renderer.SetPropertyBlock(_block);
            }
        }

        public void Destroy()
        {
            foreach (GameObject made in _objects) if (made != null) UnityEngine.Object.Destroy(made);
            _objects.Clear();
            _renderers.Clear();
            Release();
        }

        /// <summary>The player's body root as Somnium reports it: its path, scene, and the Animators and colliders under its root.</summary>
        public static string Rig(ISomniumPlayer player)
        {
            Transform body = player.References?.Body?.Root;
            if (body == null) return "no Body.Root";
            Transform root = body.root;
            StringBuilder rig = new StringBuilder($"Body.Root '{Path(body)}' at {body.position:F2} scene '{body.gameObject.scene.name}', animators under its root:");
            Animator[] animators = root.GetComponentsInChildren<Animator>(true);
            if (animators.Length == 0) rig.Append(" none");
            for (int i = 0; i < animators.Length && i < 8; i++) rig.Append($" '{Path(animators[i].transform)}' (human {animators[i].isHuman})");
            root.GetComponentsInChildren(true, Colliders);
            rig.Append($"; {Colliders.Count} colliders under its root:");
            for (int i = 0; i < Colliders.Count && i < 12; i++)
            {
                Collider collider = Colliders[i];
                int layer = collider.gameObject.layer;
                rig.Append($" '{collider.name}' layer {layer} ({LayerMask.LayerToName(layer)}) {collider.GetType().Name} trigger {collider.isTrigger} enabled {collider.enabled} playerTrigger {collider.GetComponent<ISomniumPlayerTrigger>() != null} rigidbody {(collider.attachedRigidbody == null ? "none" : collider.attachedRigidbody.name)}");
            }
            return rig.ToString();
        }

        private void CopySkinned(SkinnedMeshRenderer source, Transform hips, Material template, bool fades, Vector3 hipUp, float fadeTop, float fadeBottom)
        {
            if (source.sharedMesh == null)
            {
                _skippedNoMesh++;
                return;
            }
            Transform anchor = hips != null ? hips : source.rootBone != null ? source.rootBone : source.transform;
            SkinnedMeshRenderer copy = Create<SkinnedMeshRenderer>(source, anchor);
            copy.sharedMesh = source.sharedMesh;
            copy.bones = source.bones;
            copy.rootBone = anchor;
            copy.quality = source.quality;
            copy.updateWhenOffscreen = false;
            copy.localBounds = Everywhere;
            Finish(source, copy, template);
            _block.Clear();
            _block.SetVector(HipUpId, hipUp);
            _block.SetFloat(FadeId, fades ? 1f : 0f);
            _block.SetFloat(FadeTopId, fadeTop);
            _block.SetFloat(FadeBottomId, fadeBottom);
            copy.SetPropertyBlock(_block);
        }

        private void CopyRigid(MeshRenderer source, Material template)
        {
            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                _skippedNoMesh++;
                return;
            }
            MeshRenderer copy = Create<MeshRenderer>(source, source.transform);
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            copy.localBounds = Everywhere;
            Finish(source, copy, template);
        }

        private T Create<T>(Renderer source, Transform parent) where T : Renderer
        {
            GameObject made = new GameObject(source.name + CopySuffix);
            made.transform.SetParent(parent, false);
            _objects.Add(made);
            return made.AddComponent<T>();
        }

        private void Finish(Renderer source, Renderer copy, Material template)
        {
            Material[] materials = source.sharedMaterials;
            int cached = Materials.Count;
            for (int i = 0; i < materials.Length; i++) materials[i] = Convert(materials[i], template);
            _materialsMade += Materials.Count - cached;
            copy.sharedMaterials = materials;
            copy.shadowCastingMode = ShadowCastingMode.Off;
            copy.receiveShadows = false;
            copy.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderers.Add(copy);
        }

        private void Hold(Animator animator)
        {
            if (animator == null) return;
            _animator = animator;
            Animators[animator] = Animators.TryGetValue(animator, out var held) ? (held.Mode, held.Users + 1) : (animator.cullingMode, 1);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void Release()
        {
            if (_animator == null || !Animators.TryGetValue(_animator, out var held)) return;
            if (held.Users > 1) Animators[_animator] = (held.Mode, held.Users - 1);
            else
            {
                Animators.Remove(_animator);
                _animator.cullingMode = held.Mode;
            }
            _animator = null;
        }

        private static bool Below(Renderer rigid, Transform hips, Vector3 hipUp, float fadeBottom) =>
            Vector3.Dot(rigid.bounds.center - hips.position, hips.TransformDirection(hipUp)) < fadeBottom;

        private static List<Renderer> Sources(GameObject avatar, out int disabled, out int lowerLod)
        {
            disabled = 0;
            lowerLod = 0;
            HashSet<Renderer> lower = new HashSet<Renderer>();
            foreach (LODGroup group in avatar.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++) lower.UnionWith(lods[i].renderers);
            }
            List<Renderer> sources = new List<Renderer>();
            foreach (Renderer renderer in avatar.GetComponentsInChildren<Renderer>())
            {
                if (renderer.name.EndsWith(CopySuffix)) continue;
                if (!renderer.enabled)
                {
                    disabled++;
                    continue;
                }
                if (lower.Contains(renderer))
                {
                    lowerLod++;
                    continue;
                }
                if (renderer is SkinnedMeshRenderer || renderer is MeshRenderer) sources.Add(renderer);
            }
            return sources;
        }

        private static Material Convert(Material source, Material template)
        {
            if (source == null) return template;
            if (Materials.TryGetValue(source, out Material made)) return made;
            made = new Material(template) { name = source.name + CopySuffix };
            string map = source.HasTexture("_BaseMap") ? "_BaseMap" : source.HasTexture("_MainTex") ? "_MainTex" : null;
            if (map != null)
            {
                made.SetTexture(BaseMapId, source.GetTexture(map));
                made.SetTextureScale(BaseMapId, source.GetTextureScale(map));
                made.SetTextureOffset(BaseMapId, source.GetTextureOffset(map));
            }
            string tint = source.HasColor("_BaseColor") ? "_BaseColor" : source.HasColor("_Color") ? "_Color" : null;
            if (tint != null) made.SetColor(BaseColorId, source.GetColor(tint));
            bool cut = source.IsKeywordEnabled("_ALPHATEST_ON") || source.renderQueue >= (int)RenderQueue.AlphaTest;
            made.SetFloat(CutoffId, cut ? (source.HasFloat("_Cutoff") ? source.GetFloat("_Cutoff") : 0.5f) : -1f);
            Materials[source] = made;
            return made;
        }

        private static void DropStaleMaterials()
        {
            Stale.Clear();
            foreach (Material source in Materials.Keys) if (source == null) Stale.Add(source);
            foreach (Material source in Stale)
            {
                UnityEngine.Object.Destroy(Materials[source]);
                Materials.Remove(source);
            }
        }

        private static GameObject FindAvatar(ISomniumPlayer player)
        {
            string start = AvatarPrefix + player.Properties.NickName + "] [";
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                scene.GetRootGameObjects(Roots);
                foreach (GameObject root in Roots)
                {
                    if (root == null || !root.name.StartsWith(start, StringComparison.Ordinal)) continue;
                    Logger.Info($"FindAvatar() '{player.Properties.NickName}' — scene root '{root.name}' in scene '{scene.name}'");
                    return root;
                }
            }
            Logger.Warn($"FindAvatar() '{player.Properties.NickName}' id {player.Properties.Id} local {player.Properties.IsLocal} — no scene root starts with '{start}'; {Search(player)}");
            return null;
        }

        /// <summary>Where the avatars are: loaded scenes' roots named like an avatar, Animators whose root is named like one or after the player (DontDestroyOnLoad included), and the player's rig.</summary>
        private static string Search(ISomniumPlayer player)
        {
            string nick = player.Properties.NickName ?? "";
            StringBuilder found = new StringBuilder($"{SceneManager.sceneCount} scenes, avatar-like roots:");
            int roots = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                scene.GetRootGameObjects(Roots);
                foreach (GameObject root in Roots)
                {
                    if (root == null || !root.name.StartsWith("Avatar", StringComparison.OrdinalIgnoreCase)) continue;
                    found.Append($" '{root.name}' ({scene.name})");
                    roots++;
                }
            }
            if (roots == 0) found.Append(" none");
            found.Append("; animators:");
            int animators = 0;
            foreach (Animator animator in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string root = animator.transform.root.name;
                bool named = root.StartsWith("Avatar", StringComparison.OrdinalIgnoreCase) || (nick.Length > 0 && root.Contains(nick));
                if (!named || animators >= 12) continue;
                found.Append($" '{Path(animator.transform)}' ({animator.gameObject.scene.name}, human {animator.isHuman}, active {animator.gameObject.activeInHierarchy})");
                animators++;
            }
            if (animators == 0) found.Append(" none");
            found.Append($"; rig {Rig(player)}");
            return found.ToString();
        }

        /// <summary>Every component under a root except Transforms and the bench copies: type, object, and whether it runs; Animators and renderers say more.</summary>
        public static string Components(GameObject root)
        {
            if (root == null) return "no root";
            StringBuilder line = new StringBuilder($"'{root.name}' active {root.activeInHierarchy} at {root.transform.position:F1}:");
            int listed = 0;
            int total = 0;
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform || component.gameObject.name.EndsWith(CopySuffix)) continue;
                total++;
                if (listed >= 80) continue;
                listed++;
                string state = component switch
                {
                    Animator a => $"enabled {a.enabled} culling {a.cullingMode} speed {a.speed:F2} update {a.updateMode} human {a.isHuman}",
                    Renderer r => $"enabled {r.enabled} visible {r.isVisible} forceOff {r.forceRenderingOff} layer {r.gameObject.layer}",
                    Behaviour b => $"enabled {b.enabled}",
                    Collider c => $"enabled {c.enabled}",
                    _ => ""
                };
                line.Append($" | {component.GetType().Name} on '{component.gameObject.name}' active {component.gameObject.activeInHierarchy} {state}");
            }
            if (total > listed) line.Append($" | ... {total - listed} more");
            return line.ToString();
        }

        private static string Path(Transform t)
        {
            string path = t.name;
            for (Transform up = t.parent; up != null; up = up.parent) path = up.name + "/" + path;
            return path;
        }
    }
}
